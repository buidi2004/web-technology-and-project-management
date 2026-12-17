using Internship.Application.Abstractions;
using Internship.Domain.Entities;
using Internship.Domain.Enums;
using Internship.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Internship.Application.Services;

internal static class RecruitmentAccess
{
    public static async Task<Guid> RecruiterAsync(IAppDbContext db, ICurrentUserService me, CancellationToken ct)
    {
        var uid = me.GetRequiredUserId();
        var m = await db.CompanyMembers.AsNoTracking().Include(x => x.Company)
            .SingleOrDefaultAsync(x => x.UserId == uid, ct)
            ?? throw new ForbiddenException("Bạn không thuộc doanh nghiệp nào");
        if (m.Company.VerifyStatus != CompanyVerifyStatus.Verified)
            throw new ForbiddenException("Doanh nghiệp chưa được xác thực hoặc đã bị khóa (BR-04)");
        if (m.MemberRole is not (CompanyMemberRole.Admin or CompanyMemberRole.Hr))
            throw new ForbiddenException("Chỉ quản trị doanh nghiệp và HR được quản lý tuyển dụng");
        return m.CompanyId;
    }

    public static void CheckWebUrl(string? value)
    {
        if (!string.IsNullOrWhiteSpace(value) && (!Uri.TryCreate(value, UriKind.Absolute, out var url) ||
            url.Scheme is not ("https" or "http")))
            throw new BadRequestException("Website và logo phải là đường dẫn HTTP hoặc HTTPS");
    }

    public static void RequireAdmin(ICurrentUserService me)
    {
        if (me.Role != Role.Admin) throw new ForbiddenException("Chỉ Giáo vụ được duyệt hồ sơ và tin tuyển dụng");
    }

    public static async Task<Attachment> FileAsync(IAppDbContext db, string url, string category, Guid owner, CancellationToken ct)
    {
        const string prefix = "/api/files/";
        if (!url.StartsWith(prefix, StringComparison.Ordinal) || !Guid.TryParseExact(url[prefix.Length..], "D", out var id))
            throw new BadRequestException("Hãy chọn tệp đã tải lên hệ thống");
        return await db.Attachments.SingleOrDefaultAsync(a => a.Id == id && a.Category == category &&
            a.UploadedByUserId == owner, ct) ?? throw new BadRequestException("Tệp không đúng loại hoặc không thuộc tài khoản của bạn");
    }
}
