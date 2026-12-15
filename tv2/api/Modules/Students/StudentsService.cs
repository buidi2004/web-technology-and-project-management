using System.Data;
using System.Text.Json;
using Internship.Infrastructure;
using Internship.SharedContracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using FluentValidation;

namespace Internship.Modules.Students;

public sealed class StudentsService(IStudentsDbContext db, IUserReadPort users, IApplicationReadPort applications,
    Catalogs catalogs, PrivateCvStorage storage, TimeProvider clock, IValidator<StudentProfileInput> profileValidator,
    IValidator<CvMetadataInput> metadataValidator) : IStudentReadPort, ICvReadPort
{
    // Keep the bounded profile/catalog collections in one result set, including on read-only GETs.
    private IQueryable<StudentProfile> Profiles => db.StudentProfiles.AsSingleQuery().Include(x => x.Skills).Include(x => x.Provinces).Include(x => x.Modes);
    private async Task<StudentIdentity> Identity(Guid id, CancellationToken ct) =>
        await users.GetStudentIdentityAsync(id, ct) ?? throw new ModuleError(409, "PROFILE_INCOMPLETE", "Danh tính sinh viên chưa được liên kết từ M1.");
    private static void CheckVersion(StudentProfile p, long version)
    { if (version < 1 || p.Version != version) throw ModuleError.Version(); }
    private async Task LockAccount(Guid id, CancellationToken ct)
    {
        var statuses = await users.LockAccountsAsync([id], ct);
        if (!statuses.Any(x => x.UserId == id && x.Status == "ACTIVE"))
            throw new ModuleError(401, "UNAUTHENTICATED", "Phiên đăng nhập không còn hợp lệ.");
    }
    private async Task LockProfile(Guid id, CancellationToken ct)
    { _ = await db.StudentProfiles.FromSqlInterpolated($"SELECT * FROM student_profiles WITH (UPDLOCK, HOLDLOCK) WHERE user_id = {id}").AsNoTracking().ToListAsync(ct); }
    private async Task<IDbContextTransaction> Begin(Guid id, CancellationToken ct)
    {
        var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        try { await LockAccount(id, ct); await LockProfile(id, ct); return tx; }
        catch { await tx.DisposeAsync(); throw; }
    }
    private async Task<StudentProfile> Existing(Guid id, CancellationToken ct) =>
        await Profiles.SingleOrDefaultAsync(x => x.UserId == id, ct) ?? throw ModuleError.Missing();
    private StudentMatch Match(StudentProfile p, StudentIdentity identity) => new(p.UserId, p.FullName, identity.StudentCode,
        p.MajorCode, p.Skills.Select(x => x.SkillCode).Order().ToArray(), p.Provinces.Select(x => x.ProvinceCode).Order().ToArray(),
        p.Modes.Select(x => x.WorkMode).Order().ToArray(), p.PreferredStartDate, p.PreferredDurationWeeks,
        p.FullName.Trim().Length is >= 1 and <= 100 && catalogs.Has("majors", p.MajorCode));
    private ProfileDto Dto(StudentProfile p, StudentIdentity identity)
    {
        var m = Match(p, identity);
        return new(m.StudentUserId, m.FullName, m.StudentCode, m.MajorCode, m.SkillCodes, m.PreferredProvinceCodes,
            m.PreferredWorkModes, m.PreferredStartDate, m.PreferredDurationWeeks, m.ProfileComplete, p.YearOfStudy, p.Bio, p.DefaultCvId, p.Version,
            p.YearOfStudyOther, p.Provinces.OrderBy(x => x.ProvinceCode).Select(x => new PreferredLocationInput(x.ProvinceCode,
                x.CityCodesJson is null ? [] : JsonSerializer.Deserialize<string[]>(x.CityCodesJson)!)).ToArray());
    }
    public async Task<ProfileDto> GetProfileAsync(Guid id, CancellationToken ct) =>
        Dto(await Profiles.AsNoTracking().SingleOrDefaultAsync(x => x.UserId == id, ct) ?? throw ModuleError.Missing(), await Identity(id, ct));
    public async Task<(ProfileDto Profile, bool Created)> SaveProfileAsync(Guid id, StudentProfileInput input, CancellationToken ct)
    {
        await profileValidator.ValidateAndThrowAsync(input, ct);
        input = Catalogs.Normalize(input);
        await using var tx = await Begin(id, ct);
        var identity = await Identity(id, ct);
        var p = await Profiles.SingleOrDefaultAsync(x => x.UserId == id, ct); var created = p is null;
        if (p is null)
        {
            if (input.ExpectedVersion != 0) throw ModuleError.Version();
            p = new() { UserId = id }; db.StudentProfiles.Add(p);
        }
        else { CheckVersion(p, input.ExpectedVersion); p.Version++; }
        p.FullName = input.FullName; p.MajorCode = input.MajorCode; p.YearOfStudy = input.YearOfStudy; p.Bio = input.Bio;
        p.YearOfStudyOther = input.YearOfStudyOther;
        p.PreferredStartDate = input.PreferredStartDate; p.PreferredDurationWeeks = input.PreferredDurationWeeks;
        p.Skills.RemoveAll(x => !input.SkillCodes.Contains(x.SkillCode));
        foreach (var code in input.SkillCodes.Where(code => p.Skills.All(x => x.SkillCode != code))) p.Skills.Add(new() { UserId = id, SkillCode = code });
        p.Provinces.RemoveAll(x => !input.PreferredProvinceCodes.Contains(x.ProvinceCode));
        foreach (var code in input.PreferredProvinceCodes.Where(code => p.Provinces.All(x => x.ProvinceCode != code))) p.Provinces.Add(new() { UserId = id, ProvinceCode = code });
        // Older consumers omit PreferredLocations: keep details for provinces they retain.
        if (input.PreferredLocations is not null)
            foreach (var province in p.Provinces)
                province.CityCodesJson = JsonSerializer.Serialize(input.PreferredLocations.Single(x => x.ProvinceCode == province.ProvinceCode).CityCodes);
        p.Modes.RemoveAll(x => !input.PreferredWorkModes.Contains(x.WorkMode));
        foreach (var mode in input.PreferredWorkModes.Where(mode => p.Modes.All(x => x.WorkMode != mode))) p.Modes.Add(new() { UserId = id, WorkMode = mode });
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        return (Dto(p, identity), created);
    }
    public async Task<CvRef> UploadAsync(Guid id, Stream content, string filename, string contentType, CancellationToken ct)
    {
        var file = await storage.StageAsync(content, filename, contentType, ct); bool committed = false; bool finalized = false;
        try
        {
            await using var tx = await Begin(id, ct);
            var p = await Existing(id, ct);
            var owned = db.StudentCvs.Where(x => x.StudentUserId == id);
            if (await owned.CountAsync(x => x.ArchivedAt == null, ct) >= 3 ||
                (await owned.SumAsync(x => (long?)x.SizeBytes, ct) ?? 0) + file.Size > PrivateCvStorage.MaxTotalBytes)
                throw new ModuleError(409, "CV_LIMIT_REACHED", "Tối đa 3 CV hoạt động và 50 MiB lưu trữ, bao gồm CV đã lưu trữ.");
            var cv = new StudentCv { Id = Guid.NewGuid(), StudentUserId = id, FileKey = file.Key, Filename = file.Filename,
                SizeBytes = file.Size, Sha256 = file.Hash, CreatedAt = clock.GetUtcNow().UtcDateTime };
            storage.Finalize(file); finalized = true; db.StudentCvs.Add(cv); p.Version++;
            await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); committed = true;
            return cv.ToRef();
        }
        finally
        {
            if (!committed)
            {
                storage.DiscardStage(file);
                // Commit acknowledgement may be ambiguous. Metadata-aware cleanup must decide.
                if (finalized) storage.QueueDeletion(file.Key);
            }
        }
    }
    public async Task<Page<OwnerCvDto>> ListAsync(Guid id, bool includeArchived, int page, int pageSize, CancellationToken ct)
    {
        if (page < 1 || pageSize is < 1 or > 100 || page > int.MaxValue / pageSize) throw ModuleError.Invalid("Phân trang không hợp lệ.");
        var q = db.StudentCvs.AsNoTracking().Where(x => x.StudentUserId == id && (includeArchived || x.ArchivedAt == null));
        var count = await q.CountAsync(ct);
        var rows = await q.OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new(rows.Select(x => x.ToOwnerDto()).ToArray(), page, pageSize, count);
    }
    private async Task<StudentCv> Owned(Guid cvId, Guid id, CancellationToken ct) =>
        await db.StudentCvs.SingleOrDefaultAsync(x => x.Id == cvId && x.StudentUserId == id, ct)
        ?? throw new ModuleError(404, "CV_NOT_FOUND", "Không tìm thấy CV.");
    public async Task<CvUsageDto> GetUsageAsync(Guid id, Guid cvId, CancellationToken ct)
    {
        _ = await Owned(cvId, id, ct);
        var referenced = await applications.IsCvReferencedAsync(cvId, ct);
        return new(cvId, referenced, !referenced);
    }
    public async Task<ProfileDto> DefaultAsync(Guid id, DefaultCvInput input, CancellationToken ct)
    {
        await using var tx = await Begin(id, ct); var p = await Existing(id, ct);
        if (input.CvId is Guid cvId && (await Owned(cvId, id, ct)).ArchivedAt != null)
            throw new ModuleError(409, "CV_NOT_SELECTABLE", "CV đã lưu trữ không thể được chọn.");
        CheckVersion(p, input.ExpectedVersion); p.DefaultCvId = input.CvId; p.Version++;
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return Dto(p, await Identity(id, ct));
    }
    public async Task ArchiveAsync(Guid id, Guid cvId, long version, CancellationToken ct)
    {
        await using var tx = await Begin(id, ct); var p = await Existing(id, ct); var cv = await Owned(cvId, id, ct);
        CheckVersion(p, version);
        if (cv.ArchivedAt != null) throw new ModuleError(409, "INVALID_STATE_TRANSITION", "CV đã được lưu trữ.");
        cv.ArchivedAt = clock.GetUtcNow().UtcDateTime;
        if (p.DefaultCvId == cvId) p.DefaultCvId = null;
        p.Version++; await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
    }
    public async Task<OwnerCvDto> UpdateMetadataAsync(Guid id, Guid cvId, CvMetadataInput input, CancellationToken ct)
    {
        await metadataValidator.ValidateAndThrowAsync(input, ct);
        await using var tx = await Begin(id, ct); var p = await Existing(id, ct); var cv = await Owned(cvId, id, ct);
        CheckVersion(p, input.ExpectedVersion);
        cv.DisplayName = string.IsNullOrWhiteSpace(input.DisplayName) ? null : input.DisplayName.Trim();
        cv.PrivateNote = string.IsNullOrWhiteSpace(input.PrivateNote) ? null : input.PrivateNote.Trim();
        p.Version++;
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        return cv.ToOwnerDto();
    }
    public async Task RestoreAsync(Guid id, Guid cvId, long version, CancellationToken ct)
    {
        await using var tx = await Begin(id, ct); var p = await Existing(id, ct); var cv = await Owned(cvId, id, ct);
        CheckVersion(p, version);
        if (cv.ArchivedAt is null) throw new ModuleError(409, "INVALID_STATE_TRANSITION", "CV đang hoạt động, không cần bỏ lưu trữ.");
        if (await db.StudentCvs.CountAsync(x => x.StudentUserId == id && x.ArchivedAt == null, ct) >= 3)
            throw new ModuleError(409, "CV_LIMIT_REACHED", "Đã có 3 CV hoạt động. Hãy lưu trữ một CV khác trước khi bỏ lưu trữ.");
        // No bytes are copied and total storage is unchanged. Never restore default implicitly.
        cv.ArchivedAt = null; p.Version++;
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
    }
    public async Task DeleteAsync(Guid id, Guid cvId, long version, CancellationToken ct)
    {
        await using var tx = await Begin(id, ct); var p = await Existing(id, ct); var cv = await Owned(cvId, id, ct);
        CheckVersion(p, version);
        if (await applications.IsCvReferencedAsync(cvId, ct)) throw new ModuleError(409, "CV_IN_USE", "CV đã nộp được giữ nguyên. Bạn có thể lưu trữ để tạo chỗ cho CV mới.");
        // Clear default FK before deleting CV, within the same transaction.
        p.DefaultCvId = p.DefaultCvId == cvId ? null : p.DefaultCvId; p.Version++;
        await db.SaveChangesAsync(ct);
        storage.QueueDeletion(cv.FileKey); db.StudentCvs.Remove(cv);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException e) when (e.InnerException?.GetType().GetProperty("Number")?.GetValue(e.InnerException) is 547)
        { throw new ModuleError(409, "CV_IN_USE", "CV đã được sử dụng trong đơn ứng tuyển."); }
        await tx.CommitAsync(ct);
    }
    public async Task<StudentMatch?> GetMatchAsync(Guid userId, CancellationToken ct)
    {
        var p = await Profiles.AsNoTracking().SingleOrDefaultAsync(x => x.UserId == userId, ct);
        var identity = await users.GetStudentIdentityAsync(userId, ct);
        return p is null || identity is null ? null : Match(p, identity);
    }
    public async Task<StudentSummary?> GetSummaryAsync(Guid userId, CancellationToken ct)
    { var p = await db.StudentProfiles.AsNoTracking().SingleOrDefaultAsync(x => x.UserId == userId, ct); return p is null ? null : new(p.UserId, p.FullName, p.MajorCode); }
    private void RequireTransaction()
    { if (db.Database.CurrentTransaction is null) throw new InvalidOperationException("Lock ports require the caller's shared transaction and global lock ordering."); }
    public async Task<StudentMatch?> LockStudentAsync(Guid userId, CancellationToken ct)
    { RequireTransaction(); await LockProfile(userId, ct); return await GetMatchAsync(userId, ct); }
    public async Task<CvRef?> GetOwnedAsync(Guid cvId, Guid userId, CancellationToken ct) =>
        (await db.StudentCvs.AsNoTracking().SingleOrDefaultAsync(x => x.Id == cvId && x.StudentUserId == userId, ct))?.ToRef();
    public async Task<CvRef?> LockOwnedForApplyAsync(Guid cvId, Guid userId, CancellationToken ct)
    {
        RequireTransaction();
        var rows = await db.StudentCvs.FromSqlInterpolated($"SELECT * FROM student_cvs WITH (UPDLOCK, HOLDLOCK) WHERE id = {cvId} AND student_user_id = {userId}").AsNoTracking().ToListAsync(ct);
        var cv = rows.SingleOrDefault();
        if (cv?.ArchivedAt != null) throw new ModuleError(409, "CV_NOT_SELECTABLE", "CV đã lưu trữ không thể ứng tuyển mới.");
        return cv?.ToRef();
    }
    public async Task<CvContent?> OpenContentAsync(Guid cvId, CancellationToken ct)
    {
        if (db.Database.CurrentTransaction != null) throw new InvalidOperationException("Open PDF bytes after completing the transaction.");
        var cv = await db.StudentCvs.AsNoTracking().SingleOrDefaultAsync(x => x.Id == cvId, ct);
        if (cv is null) return null;
        var stream = storage.Open(cv.FileKey); return stream is null ? null : new(stream, cv.Filename);
    }
}
