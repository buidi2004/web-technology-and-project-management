using System.Globalization;
using System.Text.RegularExpressions;
using Internship.Application.Abstractions;
using Internship.Domain.Entities;
using Internship.Domain.Enums;
using Internship.Domain.Services;
using Microsoft.EntityFrameworkCore;

namespace Internship.Application.Services.Rag;

public sealed record BusinessFact(string Text, string Source);

public sealed record BusinessContextResult(IReadOnlyList<BusinessFact> Facts, string? Refusal);

/// <summary>
/// Truy vấn dữ liệu nghiệp vụ read-only theo đúng phân quyền (BA §3.2):
/// - Khách / SV: đợt mở, tin tuyển dụng công khai (lọc theo ngành/hình thức làm việc/doanh nghiệp)
/// - SV: tín chỉ, điều kiện, hồ sơ, nhật ký, điểm đã công bố, đơn ứng tuyển, chứng nhận của CHÍNH SV
/// - GV: danh sách SV hướng dẫn/phản biện, cảnh báo chậm tiến độ BR-24, nhật ký & báo cáo chờ duyệt, mốc chấm
/// - NTD (CompanyMember): trạng thái xác thực MST, thành viên HR/Mentor, chi tiết tin tuyển dụng & chỉ tiêu còn lại,
///   ứng viên chờ duyệt / phỏng vấn / Offer sắp hết hạn 72h, thực tập sinh chưa gán Mentor, nhật ký chờ Mentor xác nhận & hạn đánh giá cuối kỳ
/// - Giáo vụ (Admin): thống kê tổng hợp đợt, hồ sơ/DN/tin/yêu cầu chờ xử lý, chứng nhận số & ví ISSUER_ROLE
/// </summary>
public sealed partial class ChatBusinessContext(IAppDbContext db, TimeProvider clock)
{
    private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");
    private static readonly TimeSpan VnOffset = TimeSpan.FromHours(7);

    public async Task<BusinessContextResult> BuildAsync(string role, Guid? userId, string question, CancellationToken ct)
    {
        var q = VietnameseText.Fold(question);
        var facts = new List<BusinessFact>();

        var refusal = await CheckPrivacyAsync(role, userId, q, ct);
        if (refusal is not null) return new BusinessContextResult([], refusal);

        // Dữ liệu công khai cho Khách / SV (và khi hỏi chung về đợt mở).
        if (VietnameseText.HasAny(q, "dot", "mo dang ky", "dang mo", "thoi gian dang ky", "han dang ky"))
            await AddOpenPeriodsAsync(facts, ct);

        if (role is KbVisibility.Guest or KbVisibility.Student
            && VietnameseText.HasAny(q, "tin tuyen", "tuyen dung", "viec lam", "vi tri", "cong ty nao", "doanh nghiep nao", "remote", "hybrid", "onsite", "phu cap", "ung tuyen"))
            await AddOpenJobsAsync(facts, q, ct);

        switch (role)
        {
            case KbVisibility.Student when userId is { } sid:
                await AddStudentFactsAsync(facts, sid, q, ct);
                break;
            case KbVisibility.Lecturer when userId is { } lid:
                await AddLecturerFactsAsync(facts, lid, q, ct);
                break;
            case KbVisibility.CompanyMember when userId is { } cmid:
                await AddCompanyFactsAsync(facts, cmid, q, ct);
                break;
            case KbVisibility.Admin:
                await AddAdminFactsAsync(facts, q, ct);
                break;
        }
        return new BusinessContextResult(facts, null);
    }

    // ---- Chặn hỏi dữ liệu cá nhân / doanh nghiệp của người khác ----
    private async Task<string?> CheckPrivacyAsync(string role, Guid? userId, string q, CancellationToken ct)
    {
        var asksPersonal = VietnameseText.HasAny(q,
            "diem", "ho so", "ket qua", "thong tin", "nhat ky", "bao cao", "so dien thoai",
            "email", "dia chi", "cv", "ung vien", "luong", "thuc tap sinh", "tin tuyen",
            "du lieu", "danh sach", "chung nhan", "trang thai");
        if (!asksPersonal) return null;

        var mentionsOthers = VietnameseText.HasAny(q, "sinh vien khac", "ban khac", "nguoi khac", "cua ban ay", "cua ban do", "ca lop", "tat ca sinh vien", "danh sach diem");
        var mentionsSelf = VietnameseText.HasAny(q, "cua toi", "cua minh", "cua em");

        if (role == KbVisibility.Student)
        {
            var ownCode = userId is { } sid
                ? await db.Students.AsNoTracking().Where(s => s.UserId == sid).Select(s => s.StudentCode).FirstOrDefaultAsync(ct)
                : null;
            var otherCode = StudentCodeRegex().Matches(q).Select(m => m.Value)
                .Any(code => !string.Equals(code, ownCode, StringComparison.OrdinalIgnoreCase));
            if (mentionsOthers || otherCode)
                return "Mình không thể cung cấp điểm, hồ sơ hay thông tin cá nhân của sinh viên khác vì vượt phạm vi phân quyền dữ liệu. Bạn chỉ có thể tra cứu thông tin của chính mình thôi nhé.";
        }
        if (role == KbVisibility.Guest && (mentionsOthers || mentionsSelf || StudentCodeRegex().IsMatch(q)))
            return "Hiện bạn đang ở chế độ Khách nên chỉ xem được thông tin công khai. Bạn vui lòng đăng nhập bằng tài khoản của mình để tra cứu hồ sơ cá nhân nhé.";
        if (role == KbVisibility.Lecturer && mentionsOthers)
            return "Mình chỉ có thể cung cấp thông tin các sinh viên thuộc phạm vi bạn đang hướng dẫn hoặc phản biện để đảm bảo phân quyền dữ liệu.";
        if (role == KbVisibility.CompanyMember)
        {
            if (VietnameseText.HasAny(q, "doanh nghiep khac", "cong ty khac", "doi thu", "tat ca doanh nghiep"))
                return "Mình chỉ có thể cung cấp tin tuyển dụng, ứng viên và thực tập sinh thuộc doanh nghiệp của bạn để đảm bảo bảo mật dữ liệu đối tác.";
            var askedCodes = StudentCodeRegex().Matches(q).Select(m => m.Value.ToLowerInvariant()).Distinct().ToList();
            if (askedCodes.Count > 0 && userId is { } cmid)
            {
                var companyId = await db.CompanyMembers.AsNoTracking().Where(m => m.UserId == cmid).Select(m => (Guid?)m.CompanyId).FirstOrDefaultAsync(ct);
                var allowedCodes = companyId is { } cid
                    ? (await db.Internships.AsNoTracking().Where(i => i.CompanyId == cid).Select(i => i.Student.StudentCode).ToListAsync(ct))
                        .Concat(await db.Applications.AsNoTracking().Where(a => a.JobPost.CompanyId == cid).Select(a => a.Student.StudentCode).ToListAsync(ct))
                        .Select(c => c.ToLowerInvariant()).ToHashSet(StringComparer.Ordinal)
                    : new HashSet<string>(StringComparer.Ordinal);
                if (askedCodes.Any(c => !allowedCodes.Contains(c)))
                    return "Mình chỉ có thể cung cấp thông tin ứng viên và thực tập sinh thuộc doanh nghiệp của bạn để đảm bảo bảo mật dữ liệu.";
            }
        }
        return null;
    }

    private async Task AddOpenPeriodsAsync(List<BusinessFact> facts, CancellationToken ct)
    {
        var periods = await db.Periods.AsNoTracking().Where(p => p.Status == PeriodStatus.Open)
            .OrderBy(p => p.RegisterEnd).Take(5)
            .Select(p => new { p.Name, p.Type, p.RegisterStart, p.RegisterEnd, p.StartDate, p.EndDate }).ToListAsync(ct);
        facts.Add(periods.Count == 0
            ? new BusinessFact("Hiện chưa có đợt thực tập nào đang mở đăng ký.", "Đợt thực tập đang mở")
            : new BusinessFact($"Hiện có {periods.Count} đợt đang mở đăng ký: " + string.Join("; ", periods.Select(p =>
                $"{p.Name} ({TypeLabel(p.Type)}, đăng ký {D(p.RegisterStart)}–{D(p.RegisterEnd)}, thực tập {D(p.StartDate)}–{D(p.EndDate)})")) + ".",
                "Đợt thực tập đang mở"));
    }

    private async Task AddOpenJobsAsync(List<BusinessFact> facts, string q, CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var query = db.JobPosts.AsNoTracking().Where(j => j.Status == JobPostStatus.Open && j.Deadline >= now);

        // Hỗ trợ lọc theo hình thức làm việc (Remote/Hybrid/Onsite) hoặc loại TTCS/TTTN.
        if (q.Contains("remote")) query = query.Where(j => j.WorkMode == WorkMode.Remote);
        else if (q.Contains("hybrid")) query = query.Where(j => j.WorkMode == WorkMode.Hybrid);
        else if (q.Contains("onsite") || q.Contains("tai van phong")) query = query.Where(j => j.WorkMode == WorkMode.Onsite);

        if (q.Contains("ttcs") && !q.Contains("tttn")) query = query.Where(j => j.InternshipType == InternshipType.Ttcs);
        else if (q.Contains("tttn") && !q.Contains("ttcs")) query = query.Where(j => j.InternshipType == InternshipType.Tttn);

        var list = await query.OrderBy(j => j.Deadline).Take(20)
            .Select(j => new { j.Title, Company = j.Company.Name, j.Major, j.WorkMode, j.Allowance, j.Deadline, j.Quota, j.AcceptedCount })
            .ToListAsync(ct);

        // Nếu người dùng hỏi theo tên công ty hoặc kỹ năng/ngành cụ thể thì ưu tiên lọc khớp.
        var qTokens = VietnameseText.Tokenize(q).Where(t => t.Length >= 3 && t is not ("tin" or "tuyen" or "dung" or "cong" or "doanh" or "nghiep" or "viec" or "lam" or "vi" or "tri" or "thuc" or "tap")).ToList();
        var filtered = qTokens.Count > 0
            ? list.Where(j =>
            {
                var hay = VietnameseText.Fold($"{j.Title} {j.Company} {j.Major}");
                return qTokens.Any(t => hay.Contains(t, StringComparison.Ordinal));
            }).ToList()
            : list;
        var chosen = filtered.Count > 0 ? filtered : list;

        facts.Add(chosen.Count == 0
            ? new BusinessFact("Hiện chưa có tin tuyển dụng thực tập nào khớp yêu cầu đang mở trên hệ thống.", "Tin tuyển dụng công khai")
            : new BusinessFact($"Hiện có {chosen.Count} tin tuyển dụng phù hợp đang mở: " + string.Join("; ", chosen.Take(5).Select(j =>
                $"{j.Title} tại {j.Company} ({WorkModeLabel(j.WorkMode)}{(string.IsNullOrWhiteSpace(j.Allowance) ? "" : $", phụ cấp {j.Allowance}")}, còn {Math.Max(0, j.Quota - j.AcceptedCount)}/{j.Quota} suất, hạn {D(j.Deadline)})")) + ".",
                "Tin tuyển dụng công khai"));
    }

    // ---- Sinh viên: chỉ dữ liệu của chính SV ----
    private async Task AddStudentFactsAsync(List<BusinessFact> facts, Guid sid, string q, CancellationToken ct)
    {
        const string src = "Hồ sơ thực tập của bạn";
        var me = await db.Students.AsNoTracking().Where(s => s.UserId == sid)
            .Select(s => new { s.StudentCode, s.Credits, s.HasPassedTtcs, s.User.FullName }).FirstOrDefaultAsync(ct);
        if (me is null) return;

        if (VietnameseText.HasAny(q, "dieu kien", "tin chi", "du dieu kien", "ttcs", "tttn", "cong so", "tot nghiep"))
        {
            var ttcs = me.Credits >= 70;
            var tttn = me.Credits >= 110 && me.HasPassedTtcs;
            facts.Add(new BusinessFact(
                $"Bạn ({me.FullName} – {me.StudentCode}) hiện tích lũy {me.Credits} tín chỉ và {(me.HasPassedTtcs ? "đã" : "chưa")} đạt TTCS. " +
                $"Với TTCS (≥ 70 tín chỉ): bạn {(ttcs ? "đủ điều kiện" : $"còn thiếu {70 - me.Credits} tín chỉ")}. " +
                $"Với TTTN (≥ 110 tín chỉ và đạt TTCS): bạn {(tttn ? "đủ điều kiện" : "chưa đủ điều kiện")}.",
                src));
            var periods = await db.Periods.AsNoTracking().Where(p => p.Status == PeriodStatus.Open).ToListAsync(ct);
            foreach (var p in periods)
            {
                var cfg = p.GetConfig();
                var ok = me.Credits >= cfg.MinCredits && (!cfg.RequirePassedTtcs || me.HasPassedTtcs);
                facts.Add(new BusinessFact($"Đợt {p.Name} yêu cầu tối thiểu {cfg.MinCredits} tín chỉ{(cfg.RequirePassedTtcs ? " và đã đạt TTCS" : "")}: bạn {(ok ? "đủ điều kiện đăng ký" : "chưa đủ điều kiện đăng ký")}.", src));
            }
        }

        var internship = await db.Internships.AsNoTracking().Where(i => i.StudentId == sid)
            .OrderByDescending(i => i.CreatedAt)
            .Select(i => new
            {
                i.Id, i.Status, i.CompanyName, i.PositionTitle, i.StartDate, i.EndDate, PeriodName = i.Period.Name, i.Period.ReportDeadline,
                Lecturer = i.Lecturer != null ? i.Lecturer.User.FullName : null, i.FinalScore, i.IsScorePublished,
                Weeks = i.WeeklyLogs.Select(l => l.WeekNo).ToList()
            }).FirstOrDefaultAsync(ct);

        if (VietnameseText.HasAny(q, "trang thai", "ho so", "dang ky", "duyet", "thuc tap cua", "noi thuc tap", "giang vien huong dan", "gvhd"))
        {
            facts.Add(internship is null
                ? new BusinessFact("Bạn chưa có hồ sơ đăng ký thực tập nào trên hệ thống.", src)
                : new BusinessFact($"Hồ sơ gần nhất ({internship.PeriodName}) đang ở trạng thái \"{StatusLabel(internship.Status)}\", đơn vị tiếp nhận: {Or(internship.CompanyName)}" +
                    $"{(string.IsNullOrWhiteSpace(internship.PositionTitle) ? "" : $" – vị trí {internship.PositionTitle}")}, GVHD: {internship.Lecturer ?? "chưa phân công"}.", src));
        }

        if (internship is not null && VietnameseText.HasAny(q, "nhat ky", "bao cao", "han nop", "deadline", "han", "tien do"))
        {
            var total = Math.Max(1, (int)Math.Ceiling((internship.EndDate.Date - internship.StartDate.Date).TotalDays / 7.0));
            var submitted = internship.Weeks.Distinct().Count();
            var now = clock.GetUtcNow().UtcDateTime;
            var nextWeek = Enumerable.Range(1, total).FirstOrDefault(w => !internship.Weeks.Contains(w) && ScoringCalculator.GetWeeklyLogDeadlineUtc(internship.StartDate, w) >= now);
            var overdue = Enumerable.Range(1, total).Count(w => !internship.Weeks.Contains(w) && ScoringCalculator.GetWeeklyLogDeadlineUtc(internship.StartDate, w) < now);
            var pct = (int)Math.Round(submitted * 100.0 / total);
            var text = $"Bạn đã nộp {submitted}/{total} nhật ký tuần ({pct}%, cần ≥ 80% để nộp báo cáo cuối)";
            if (overdue > 0) text += $", đang thiếu {overdue} tuần quá hạn";
            if (nextWeek > 0) text += $". Nhật ký tuần {nextWeek} cần nộp trước {DT(ScoringCalculator.GetWeeklyLogDeadlineUtc(internship.StartDate, nextWeek))}";
            text += $". Hạn nộp báo cáo cuối của đợt là {D(internship.ReportDeadline)}.";
            facts.Add(new BusinessFact(text, src));
        }

        if (VietnameseText.HasAny(q, "diem", "ket qua", "dat hay", "do hay", "pass"))
        {
            facts.Add(internship is null
                ? new BusinessFact("Bạn chưa có hồ sơ thực tập nên chưa có điểm.", src)
                : internship.IsScorePublished && internship.FinalScore is { } score
                    ? new BusinessFact($"Điểm tổng kết đã công bố của bạn là {score.ToString("0.0", Vi)} – kết quả \"{StatusLabel(internship.Status)}\".", src)
                    : new BusinessFact("Điểm thực tập của bạn hiện chưa được Giáo vụ công bố.", src));
        }

        if (VietnameseText.HasAny(q, "ung tuyen", "don ung", "offer", "phong van"))
        {
            var apps = await db.Applications.AsNoTracking().Where(a => a.StudentId == sid)
                .Select(a => new { a.Status, a.JobPost.Title, Company = a.JobPost.Company.Name, a.OfferExpiresAt }).ToListAsync(ct);
            facts.Add(new BusinessFact(apps.Count == 0
                ? "Bạn chưa gửi đơn ứng tuyển nào trên hệ thống."
                : $"Bạn hiện có {apps.Count} đơn ứng tuyển: " + string.Join("; ", apps.Take(5).Select(a =>
                    $"{a.Title} – {a.Company}: {AppLabel(a.Status)}{(a.Status == ApplicationStatus.Offered && a.OfferExpiresAt is { } exp ? $" (cần phản hồi trước {DT(exp)})" : "")}")) + ".",
                "Đơn ứng tuyển của bạn"));
        }

        if (VietnameseText.HasAny(q, "chung nhan", "blockchain", "qr", "xac minh"))
        {
            var certs = await db.BlockchainRecords.AsNoTracking()
                .Where(b => b.Internship.StudentId == sid && b.RecordType == BlockchainRecordType.Certificate)
                .OrderByDescending(b => b.CreatedAt).Select(b => new { b.Status, b.RecordIdHex }).ToListAsync(ct);
            facts.Add(new BusinessFact(certs.Count == 0
                ? "Bạn chưa được cấp chứng nhận thực tập số (chứng nhận được cấp khi đạt, điểm đã công bố và đã khóa – BR-17)."
                : "Chứng nhận số của bạn: " + string.Join("; ", certs.Select(c => $"mã {c.RecordIdHex[..12]}… – {CertLabel(c.Status)}")) + ".",
                "Chứng nhận số của bạn"));
        }
    }

    // ---- Giảng viên: SV mình hướng dẫn / phản biện ----
    private async Task AddLecturerFactsAsync(List<BusinessFact> facts, Guid lid, string q, CancellationToken ct)
    {
        const string src = "Sinh viên bạn hướng dẫn/phản biện";
        var mine = db.Internships.AsNoTracking().Where(i => i.LecturerId == lid || i.ReviewerId == lid);

        if (VietnameseText.HasAny(q, "so luong", "bao nhieu", "danh sach", "huong dan", "phan bien", "sinh vien cua", "thong ke"))
        {
            var rows = await mine.Select(i => new { i.Status, IsSupervisor = i.LecturerId == lid }).ToListAsync(ct);
            var sup = rows.Count(r => r.IsSupervisor);
            var rev = rows.Count - sup;
            var byStatus = string.Join(", ", rows.Where(r => r.IsSupervisor).GroupBy(r => r.Status).Select(g => $"{StatusLabel(g.Key)}: {g.Count()}"));
            facts.Add(new BusinessFact($"Bạn đang hướng dẫn {sup} sinh viên{(byStatus.Length > 0 ? $" ({byStatus})" : "")} và phản biện {rev} sinh viên.", src));
        }

        if (VietnameseText.HasAny(q, "cham tien do", "tre", "canh bao", "thieu nhat ky", "cham nop", "lagging", "tien do"))
        {
            var now = clock.GetUtcNow().UtcDateTime;
            var active = await db.Internships.AsNoTracking().Where(i => i.LecturerId == lid && i.Status == InternshipStatus.Active)
                .Select(i => new { i.Student.User.FullName, i.Student.StudentCode, i.StartDate, i.EndDate, Weeks = i.WeeklyLogs.Select(l => l.WeekNo).ToList() })
                .ToListAsync(ct);
            var lagging = active.Select(i =>
            {
                var total = Math.Max(1, (int)Math.Ceiling((i.EndDate.Date - i.StartDate.Date).TotalDays / 7.0));
                var due = Enumerable.Range(1, total).Where(w => ScoringCalculator.GetWeeklyLogDeadlineUtc(i.StartDate, w) < now).ToList();
                return new { i.FullName, i.StudentCode, Missing = due.Count(w => !i.Weeks.Contains(w)) };
            }).Where(x => x.Missing >= 2).ToList();
            facts.Add(new BusinessFact(lagging.Count == 0
                ? "Hiện không có sinh viên nào bạn hướng dẫn bị chậm tiến độ (thiếu từ 2 nhật ký quá hạn – BR-24)."
                : $"Có {lagging.Count} sinh viên chậm tiến độ (thiếu ≥ 2 nhật ký): " + string.Join("; ", lagging.Select(x => $"{x.FullName} ({x.StudentCode}) thiếu {x.Missing} tuần")) + ".",
                "Cảnh báo chậm tiến độ (BR-24)"));
        }

        if (VietnameseText.HasAny(q, "cho duyet", "chua duyet", "nhat ky", "de cuong", "bao cao", "can duyet"))
        {
            var pendingLogs = await db.WeeklyLogs.AsNoTracking()
                .CountAsync(l => l.Internship.LecturerId == lid && (l.Status == WeeklyLogStatus.Submitted || l.Status == WeeklyLogStatus.Late), ct);
            var pendingReports = await db.Reports.AsNoTracking()
                .CountAsync(r => r.Internship.LecturerId == lid && r.Status == ReportStatus.Submitted, ct);
            facts.Add(new BusinessFact($"Bạn hiện có {pendingLogs} nhật ký tuần và {pendingReports} đề cương/báo cáo đang chờ duyệt.", src));
        }

        if (VietnameseText.HasAny(q, "han cham", "han nhap diem", "deadline", "han"))
        {
            var deadlines = await mine.Where(i => i.Status == InternshipStatus.Active || i.Status == InternshipStatus.Grading)
                .Select(i => new { i.Period.Name, i.Period.ReportDeadline, i.Period.GradingDeadline }).Distinct().ToListAsync(ct);
            if (deadlines.Count > 0)
                facts.Add(new BusinessFact("Mốc thời gian các đợt bạn tham gia: " + string.Join("; ", deadlines.Select(d =>
                    $"{d.Name}: hạn báo cáo {D(d.ReportDeadline)}, hạn chấm {D(d.GradingDeadline)}")) + ".", "Mốc thời gian đợt thực tập"));
        }
    }

    // ---- Nhà tuyển dụng: TỐI ƯU CHUYÊN SÂU cho toàn bộ quy trình DN (MST, HR/Mentor, tin, ứng viên, Offer 72h, TTS, đánh giá) ----
    private async Task AddCompanyFactsAsync(List<BusinessFact> facts, Guid memberId, string q, CancellationToken ct)
    {
        var member = await db.CompanyMembers.AsNoTracking().Where(m => m.UserId == memberId)
            .Select(m => new { m.CompanyId, m.MemberRole, CompanyName = m.Company.Name, m.Company.TaxCode, m.Company.VerifyStatus })
            .FirstOrDefaultAsync(ct);
        if (member is null) return;
        var cid = member.CompanyId;
        var src = $"Doanh nghiệp {member.CompanyName}";
        var now = clock.GetUtcNow().UtcDateTime;

        // 1) Trạng thái xác thực MST & đội ngũ HR/Mentor
        if (VietnameseText.HasAny(q, "xac thuc", "mst", "ma so thue", "trang thai doanh nghiep", "ho so cong ty", "tai khoan cong ty"))
        {
            facts.Add(new BusinessFact(
                $"Doanh nghiệp {member.CompanyName} (MST: {member.TaxCode}) đang ở trạng thái \"{CompanyVerifyLabel(member.VerifyStatus)}\"; vai trò của bạn là {member.MemberRole}.",
                src));
        }

        if (VietnameseText.HasAny(q, "mentor", "hr", "thanh vien", "moi thanh vien", "nhan su", "doi ngu"))
        {
            var members = await db.CompanyMembers.AsNoTracking().Where(m => m.CompanyId == cid)
                .Select(m => new { m.MemberRole, m.User.FullName }).ToListAsync(ct);
            var hrCount = members.Count(m => m.MemberRole == CompanyMemberRole.Hr);
            var mentorCount = members.Count(m => m.MemberRole == CompanyMemberRole.Mentor);
            var adminCount = members.Count(m => m.MemberRole == CompanyMemberRole.Admin);
            facts.Add(new BusinessFact(
                $"Đội ngũ doanh nghiệp hiện có {members.Count} thành viên ({adminCount} Quản trị, {hrCount} HR, {mentorCount} Mentor).",
                src));
        }

        // 2) Tin tuyển dụng & chi tiết chỉ tiêu còn lại / sắp hết hạn
        if (VietnameseText.HasAny(q, "tin", "tuyen", "dang tuyen", "chi tieu", "quota", "thong ke", "bao nhieu", "tong quan", "tinh hinh"))
        {
            var posts = await db.JobPosts.AsNoTracking().Where(j => j.CompanyId == cid)
                .Select(j => new { j.Title, j.Status, j.Quota, j.AcceptedCount, j.Deadline }).ToListAsync(ct);
            if (posts.Count == 0)
            {
                facts.Add(new BusinessFact("Doanh nghiệp hiện chưa đăng tin tuyển dụng nào.", src));
            }
            else
            {
                var summary = string.Join(", ", posts.GroupBy(p => p.Status).Select(g => $"{JobLabel(g.Key)}: {g.Count()}"));
                var openPosts = posts.Where(p => p.Status == JobPostStatus.Open).OrderBy(p => p.Deadline).Take(3).ToList();
                var openDetail = openPosts.Count > 0
                    ? " Đang mở: " + string.Join("; ", openPosts.Select(p => $"{p.Title} (còn {Math.Max(0, p.Quota - p.AcceptedCount)}/{p.Quota} suất, hạn {D(p.Deadline)})"))
                    : "";
                facts.Add(new BusinessFact($"Tin tuyển dụng của doanh nghiệp ({posts.Count} tin): {summary}.{openDetail}", src));
            }
        }

        // 3) Ứng viên, lịch phỏng vấn & Offer sắp hết hạn 72 giờ
        if (VietnameseText.HasAny(q, "ung vien", "ho so", "don", "cv", "offer", "de nghi", "phong van", "cho duyet", "thong ke", "bao nhieu", "tong quan", "tinh hinh"))
        {
            var apps = await db.Applications.AsNoTracking().Where(a => a.JobPost.CompanyId == cid)
                .Select(a => new { a.Status, StudentName = a.Student.User.FullName, a.JobPost.Title, a.OfferExpiresAt, a.InterviewAt })
                .ToListAsync(ct);
            if (apps.Count == 0)
            {
                facts.Add(new BusinessFact("Doanh nghiệp chưa có đơn ứng tuyển nào.", src));
            }
            else
            {
                var byStatus = string.Join(", ", apps.GroupBy(a => a.Status).Select(g => $"{AppLabel(g.Key)}: {g.Count()}"));
                var needAction = apps.Count(a => a.Status is ApplicationStatus.Sent or ApplicationStatus.UnderReview);
                var activeOffers = apps.Where(a => a.Status == ApplicationStatus.Offered && a.OfferExpiresAt >= now).OrderBy(a => a.OfferExpiresAt).Take(3).ToList();
                var extra = needAction > 0 ? $" Có {needAction} hồ sơ mới cần xem xét." : "";
                if (activeOffers.Count > 0)
                    extra += " Offer đang chờ SV phản hồi: " + string.Join("; ", activeOffers.Select(o => $"{o.StudentName} ({o.Title}, hết hạn {DT(o.OfferExpiresAt!.Value)})")) + ".";
                facts.Add(new BusinessFact($"Ứng viên ({apps.Count} đơn): {byStatus}.{extra}", src));
            }
        }

        // 4) Thực tập sinh, gán Mentor, nhật ký chờ Mentor xác nhận & hạn mở phiếu đánh giá
        if (VietnameseText.HasAny(q, "thuc tap sinh", "dang thuc tap", "intern", "mentor", "nhat ky", "danh gia", "phieu cham", "cham diem", "thong ke", "tong quan", "tinh hinh"))
        {
            var interns = await db.Internships.AsNoTracking().Where(i => i.CompanyId == cid)
                .Select(i => new
                {
                    i.Id, i.Status, i.MentorUserId, i.EndDate,
                    StudentName = i.Student.User.FullName,
                    HasCompanyEval = i.Evaluations.Any(e => e.EvaluatorRole == EvaluatorRole.Company && e.IsLocked)
                }).ToListAsync(ct);

            if (interns.Count == 0)
            {
                facts.Add(new BusinessFact("Doanh nghiệp chưa tiếp nhận thực tập sinh nào trong kỳ.", src));
            }
            else
            {
                var summary = string.Join(", ", interns.GroupBy(i => i.Status).Select(g => $"{StatusLabel(g.Key)}: {g.Count()}"));
                var noMentor = interns.Count(i => i.Status is InternshipStatus.Approved or InternshipStatus.Active && i.MentorUserId is null);
                var dueEval = interns.Count(i => (i.Status is InternshipStatus.Active or InternshipStatus.Grading) && !i.HasCompanyEval && i.EndDate <= now.AddDays(7));
                var pendingLogs = await db.WeeklyLogs.AsNoTracking()
                    .CountAsync(l => l.Internship.CompanyId == cid && !l.MentorConfirmed, ct);

                var parts = new List<string> { $"Thực tập sinh ({interns.Count} SV): {summary}." };
                if (noMentor > 0) parts.Add($"{noMentor} SV chưa được gán Mentor.");
                if (pendingLogs > 0) parts.Add($"{pendingLogs} nhật ký tuần đang chờ Mentor xác nhận.");
                if (dueEval > 0) parts.Add($"{dueEval} SV đã vào cửa sổ mở phiếu đánh giá cuối kỳ (trước ngày kết thúc ≤ 7 ngày) nhưng chưa nộp phiếu.");
                facts.Add(new BusinessFact(string.Join(" ", parts), src));
            }
        }
    }

    // ---- Giáo vụ: thống kê tổng hợp ----
    private async Task AddAdminFactsAsync(List<BusinessFact> facts, string q, CancellationToken ct)
    {
        const string src = "Thống kê hệ thống";
        if (VietnameseText.HasAny(q, "cho duyet", "thong ke", "tong hop", "tinh hinh", "can xu ly", "ho so"))
        {
            var pendingInternships = await db.Internships.CountAsync(i => i.Status == InternshipStatus.Pending, ct);
            var pendingCompanies = await db.Companies.CountAsync(c => c.VerifyStatus == CompanyVerifyStatus.Pending, ct);
            var pendingJobs = await db.JobPosts.CountAsync(j => j.Status == JobPostStatus.PendingApproval, ct);
            var pendingChanges = await db.ChangeRequests.CountAsync(c => c.Status == ChangeRequestStatus.Pending || c.Status == ChangeRequestStatus.LecturerApproved, ct);
            facts.Add(new BusinessFact($"Đang chờ Giáo vụ xử lý: {pendingInternships} hồ sơ thực tập, {pendingCompanies} doanh nghiệp chờ xác thực, {pendingJobs} tin tuyển dụng chờ duyệt, {pendingChanges} yêu cầu đổi/hủy.", src));
        }
        if (VietnameseText.HasAny(q, "thong ke", "tong hop", "tinh hinh", "dot", "sinh vien"))
        {
            var byStatus = await db.Internships.AsNoTracking().GroupBy(i => i.Status).Select(g => new { g.Key, Count = g.Count() }).ToListAsync(ct);
            if (byStatus.Count > 0)
                facts.Add(new BusinessFact("Hồ sơ thực tập theo trạng thái: " + string.Join(", ", byStatus.OrderBy(x => x.Key).Select(x => $"{StatusLabel(x.Key)}: {x.Count}")) + ".", src));
        }
        if (VietnameseText.HasAny(q, "chung nhan", "blockchain", "giao dich", "issuer", "vi phat hanh", "thu hoi", "hang doi"))
        {
            var certs = await db.BlockchainRecords.AsNoTracking().Where(b => b.RecordType == BlockchainRecordType.Certificate)
                .GroupBy(b => b.Status).Select(g => new { g.Key, Count = g.Count() }).ToListAsync(ct);
            var issuers = await db.BlockchainIssuers.CountAsync(i => i.IsActive, ct);
            facts.Add(new BusinessFact((certs.Count == 0 ? "Chưa cấp chứng nhận nào. " : "Chứng nhận số: " + string.Join(", ", certs.Select(c => $"{CertLabel(c.Key)}: {c.Count}")) + ". ") +
                $"Số ví đang có ISSUER_ROLE: {issuers}.", "Chứng nhận số (Blockchain)"));
        }
    }

    // ---- Nhãn tiếng Việt ----
    private static string D(DateTime utc) => (utc + VnOffset).ToString("dd/MM/yyyy", Vi);
    private static string DT(DateTime utc) => (utc + VnOffset).ToString("HH:mm dd/MM/yyyy", Vi);
    private static string Or(string? s) => string.IsNullOrWhiteSpace(s) ? "chưa cập nhật" : s;
    private static string TypeLabel(InternshipType t) => t == InternshipType.Ttcs ? "TTCS" : "TTTN";
    private static string WorkModeLabel(WorkMode m) => m switch { WorkMode.Remote => "Remote", WorkMode.Hybrid => "Hybrid", _ => "Tại văn phòng" };
    private static string CompanyVerifyLabel(CompanyVerifyStatus s) => s switch
    {
        CompanyVerifyStatus.Pending => "Chờ Giáo vụ xác thực",
        CompanyVerifyStatus.Verified => "Đã xác thực",
        CompanyVerifyStatus.Rejected => "Bị từ chối",
        CompanyVerifyStatus.Locked => "Đang bị khóa",
        _ => s.ToString()
    };

    public static string StatusLabel(InternshipStatus s) => s switch
    {
        InternshipStatus.Draft => "Nháp",
        InternshipStatus.Pending => "Chờ duyệt",
        InternshipStatus.NeedsRevision => "Cần bổ sung",
        InternshipStatus.Approved => "Đã duyệt",
        InternshipStatus.Active => "Đang thực tập",
        InternshipStatus.Grading => "Đang chấm",
        InternshipStatus.Passed => "Đạt",
        InternshipStatus.Failed => "Không đạt",
        InternshipStatus.Rejected => "Bị từ chối",
        InternshipStatus.Cancelled => "Đã hủy",
        _ => s.ToString()
    };

    private static string AppLabel(ApplicationStatus s) => s switch
    {
        ApplicationStatus.Sent => "Mới nộp",
        ApplicationStatus.UnderReview => "Đang xem xét",
        ApplicationStatus.Interview => "Phỏng vấn",
        ApplicationStatus.Offered => "Đã gửi Offer",
        ApplicationStatus.Accepted => "Đã nhận Offer",
        ApplicationStatus.Expired => "Offer hết hạn",
        ApplicationStatus.Withdrawn => "SV rút đơn",
        ApplicationStatus.Rejected => "Từ chối",
        _ => s.ToString()
    };

    private static string JobLabel(JobPostStatus s) => s switch
    {
        JobPostStatus.Draft => "Nháp",
        JobPostStatus.PendingApproval => "Chờ duyệt",
        JobPostStatus.Open => "Đang tuyển",
        JobPostStatus.QuotaReached => "Đủ chỉ tiêu",
        JobPostStatus.Expired => "Hết hạn",
        JobPostStatus.Closed => "Đã đóng",
        JobPostStatus.Rejected => "Bị từ chối",
        _ => s.ToString()
    };

    private static string CertLabel(BlockchainRecordStatus s) => s switch
    {
        BlockchainRecordStatus.Queued => "Đang chờ ghi chuỗi",
        BlockchainRecordStatus.Sent => "Đang gửi giao dịch",
        BlockchainRecordStatus.Confirmed => "Đã xác nhận trên chuỗi",
        BlockchainRecordStatus.Failed => "Ghi chuỗi lỗi",
        BlockchainRecordStatus.Revoked => "Đã thu hồi",
        _ => s.ToString()
    };

    /// <summary>MSSV dạng 8–12 chữ số hoặc mã demo "sv001".</summary>
    [GeneratedRegex(@"\b(\d{8,12}|sv\d{3,})\b")]
    private static partial Regex StudentCodeRegex();
}
