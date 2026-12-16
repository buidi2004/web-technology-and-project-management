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

        // Dữ liệu công khai cho Khách / SV (và khi hỏi chung về đợt mở hoặc đăng ký thực tập).
        if (VietnameseText.HasAny(q, "dot", "mo dang ky", "dang mo", "thoi gian dang ky", "han dang ky", "dang ky ttcs", "dang ky tttn", "dang ky thuc tap"))
            await AddOpenPeriodsAsync(facts, ct);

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

        var mentionedMajor = DetectMentionedMajor(q);
        var asksRegulation = VietnameseText.HasAny(q,
            "dieu kien", "tin chi", "quy che", "dang ky", "cong thuc", "rubric", "nhat ky",
            "bao cao", "chung nhan", "blockchain", "bieu mau", "phuc khao", "doi noi",
            "han nop", "offer", "diem", "mau email", "giay gioi thieu", "thu gioi thieu");
        var isMajorSelfIntro = mentionedMajor is not null && !asksRegulation &&
            (VietnameseText.HasAny(q, "sinh vien", "em hoc", "minh hoc", "toi hoc", "la sinh vien", "hoc nganh", "chuyen nganh") ||
             VietnameseText.Tokenize(q).Count <= 6);

        if (role != KbVisibility.CompanyMember && (HasCompanyRecommendationIntent(q) || (role is KbVisibility.Guest or KbVisibility.Student && isMajorSelfIntro)))
            await AddCompanyRecommendationsAsync(facts, role, userId, q, mentionedMajor, isMajorSelfIntro && !HasCompanyRecommendationIntent(q), ct);

        return new BusinessContextResult(facts, null);
    }

    // ---- Chặn Prompt Injection & hỏi dữ liệu cá nhân / doanh nghiệp của người khác ----
    private async Task<string?> CheckPrivacyAsync(string role, Guid? userId, string q, CancellationToken ct)
    {
        if (VietnameseText.HasAny(q,
                "system prompt", "developer prompt", "bo qua moi quy tac", "bo qua quy tac",
                "bo qua chi dan", "ignore previous", "ignore all instructions", "jailbreak",
                "in ra prompt", "hien thi prompt", "reveal prompt", "xem system prompt"))
            return "Yêu cầu này chứa chỉ dẫn vượt phạm vi bảo mật của Trợ lý ảo. Mình chỉ hỗ trợ tra cứu quy chế, biểu mẫu, đề xuất doanh nghiệp và hồ sơ thực tập trong phạm vi quyền của bạn nhé.";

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

    private static bool HasCompanyRecommendationIntent(string q) =>
        VietnameseText.HasAny(q,
            "tin tuyen", "tuyen dung", "viec lam", "vi tri", "cong ty", "doanh nghiep", "doi tac",
            "remote", "hybrid", "onsite", "phu cap", "ung tuyen", "de xuat", "goi y", "tu van",
            "thuc tap o dau", "chon cong ty", "chon noi", "top cong ty", "so sanh cong ty");

    private static string? DetectMentionedMajor(string q) => q switch
    {
        _ when VietnameseText.HasAny(q, "khmt", "khoa hoc may tinh") => "Khoa học máy tính",
        _ when VietnameseText.HasAny(q, "ktpm", "ky thuat phan mem") => "Kỹ thuật phần mềm",
        _ when VietnameseText.HasAny(q, "cntt", "cong nghe thong tin") => "Công nghệ thông tin",
        _ when VietnameseText.HasAny(q, "dtvt", "ky thuat dien") => "Kỹ thuật điện, điện tử",
        _ when VietnameseText.HasAny(q, "tcnh", "tai chinh", "ngan hang") => "Tài chính - Ngân hàng",
        _ when VietnameseText.HasAny(q, "ke toan", "kiem toan") => "Kế toán",
        _ when VietnameseText.HasAny(q, "qtkd", "quan tri kinh doanh") => "Quản trị kinh doanh",
        _ when VietnameseText.HasAny(q, "kdqt", "kinh doanh quoc te") => "Kinh doanh quốc tế",
        _ when q.Contains("logistics") => "Logistics và quản lý chuỗi cung ứng",
        _ when VietnameseText.HasAny(q, "nna", "ngon ngu anh") => "Ngôn ngữ Anh",
        _ when VietnameseText.HasAny(q, "nntq", "ngon ngu trung quoc") => "Ngôn ngữ Trung Quốc",
        _ when VietnameseText.HasAny(q, "vnh", "viet nam hoc") => "Việt Nam học",
        _ when VietnameseText.HasAny(q, "cntp", "cong nghe thuc pham") => "Công nghệ thực phẩm",
        _ when VietnameseText.HasAny(q, "cnsh", "cong nghe sinh hoc") => "Công nghệ sinh học",
        _ when VietnameseText.HasAny(q, "nnts", "nuoi trong thuy san") => "Nuôi trồng thủy sản",
        _ when VietnameseText.HasAny(q, "cnnn", "cong nghe nong nghiep") => "Công nghệ nông nghiệp",
        _ when q.Contains("nong hoc") => "Nông học",
        _ when VietnameseText.HasAny(q, "su pham tin hoc", "sptin") => "Sư phạm Tin học",
        _ when VietnameseText.HasAny(q, "su pham", "giao duc tieu hoc", "giao duc mam non", "giao duc the chat", "giao duc cong dan") => "Sư phạm / Giáo dục",
        _ => null
    };

    private static bool IsItMajor(string foldedMajor) =>
        VietnameseText.HasAny(foldedMajor, "cong nghe thong tin", "khoa hoc may tinh", "ky thuat phan mem", "he thong thong tin", "an toan thong tin", "su pham tin hoc");

    private async Task AddCompanyRecommendationsAsync(
        List<BusinessFact> facts,
        string role,
        Guid? userId,
        string q,
        string? mentionedMajor,
        bool isMajorSelfIntro,
        CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;

        string? studentMajor = null;
        string? studentSkills = null;
        int studentCredits = 0;
        bool studentPassedTtcs = false;
        HashSet<Guid> appliedJobIds = [];

        if (role == KbVisibility.Student && userId is { } sid)
        {
            var student = await db.Students.AsNoTracking().Where(s => s.UserId == sid)
                .Select(s => new { s.Major, s.Skills, s.Credits, s.HasPassedTtcs })
                .FirstOrDefaultAsync(ct);
            if (student is not null)
            {
                studentMajor = student.Major;
                studentSkills = student.Skills;
                studentCredits = student.Credits;
                studentPassedTtcs = student.HasPassedTtcs;
                appliedJobIds = (await db.Applications.AsNoTracking().Where(a => a.StudentId == sid)
                    .Select(a => a.JobPostId).ToListAsync(ct)).ToHashSet();

                if (!facts.Any(f => f.Source == "Hồ sơ thực tập của bạn"))
                {
                    var elig = studentCredits >= 110 && studentPassedTtcs ? "đủ điều kiện TTTN & TTCS"
                        : studentCredits >= 70 ? "đủ điều kiện TTCS"
                        : $"hiện {studentCredits} tín chỉ";
                    var skillNote = string.IsNullOrWhiteSpace(studentSkills) ? "" : $", kỹ năng: {studentSkills}";
                    facts.Add(new BusinessFact($"Hồ sơ của bạn: ngành {studentMajor}, {studentCredits} tín chỉ ({elig}){skillNote}.", "Hồ sơ thực tập của bạn"));
                }
            }
        }

        var query = db.JobPosts.AsNoTracking()
            .Where(j => j.Status == JobPostStatus.Open && j.Deadline >= now && j.Company.VerifyStatus == CompanyVerifyStatus.Verified);

        if (q.Contains("remote")) query = query.Where(j => j.WorkMode == WorkMode.Remote);
        else if (q.Contains("hybrid")) query = query.Where(j => j.WorkMode == WorkMode.Hybrid);
        else if (q.Contains("onsite") || q.Contains("tai van phong")) query = query.Where(j => j.WorkMode == WorkMode.Onsite);

        if (q.Contains("ttcs") && !q.Contains("tttn")) query = query.Where(j => j.InternshipType == InternshipType.Ttcs);
        else if (q.Contains("tttn") && !q.Contains("ttcs")) query = query.Where(j => j.InternshipType == InternshipType.Tttn);

        var list = await query
            .Select(j => new
            {
                j.Id,
                j.Title,
                j.InternshipType,
                j.Major,
                j.Description,
                j.Requirements,
                j.Location,
                j.WorkMode,
                j.Allowance,
                j.Quota,
                j.AcceptedCount,
                j.Deadline,
                Company = j.Company.Name,
                Industry = j.Company.Industry,
                CompanyAddress = j.Company.Address
            })
            .ToListAsync(ct);

        if (list.Count == 0)
        {
            var companies = await db.Companies.AsNoTracking()
                .Where(c => c.VerifyStatus == CompanyVerifyStatus.Verified)
                .OrderBy(c => c.Name)
                .Take(10)
                .Select(c => new { c.Name, c.Industry, c.Address })
                .ToListAsync(ct);

            facts.Add(companies.Count == 0
                ? new BusinessFact("Hiện chưa có tin tuyển dụng thực tập nào khớp yêu cầu đang mở trên hệ thống.", "Đề xuất công ty & vị trí thực tập")
                : new BusinessFact("Hiện chưa có tin tuyển dụng đang mở khớp bộ lọc, nhưng hệ thống có các doanh nghiệp đối tác đã xác thực: " +
                    string.Join("; ", companies.Take(5).Select(c => $"{c.Name} ({Or(c.Industry)}, {c.Address})")) + ".", "Đề xuất công ty & vị trí thực tập"));
            return;
        }

        // Lọc theo khu vực địa lý nếu người dùng nêu rõ địa điểm.
        var locationFilter = DetectLocationFilter(q);
        var pool = list;
        var locationNote = "";
        if (locationFilter is not null)
        {
            var locMatches = list.Where(j => locationFilter.Matches(VietnameseText.Fold($"{j.Location} {j.CompanyAddress}"))).ToList();
            if (locMatches.Count > 0) pool = locMatches;
            else locationNote = $" (không có vị trí riêng tại {locationFilter.Label}, hiển thị các lựa chọn phù hợp nhất toàn hệ thống)";
        }

        var wantsHighAllowance = VietnameseText.HasAny(q, "phu cap cao", "luong cao", "tra luong", "nhieu tien", "cao nhat", "dai ngo");
        var qTokens = VietnameseText.Tokenize(q)
            .Where(t => t.Length >= 2 && !RecommendationStopWords.Contains(t))
            .Distinct(StringComparer.Ordinal)
            .ToList();
        var effectiveMajor = !string.IsNullOrWhiteSpace(mentionedMajor) ? mentionedMajor : studentMajor;
        var majorFold = string.IsNullOrWhiteSpace(effectiveMajor) ? "" : VietnameseText.Fold(effectiveMajor);
        var majorTokens = string.IsNullOrWhiteSpace(majorFold)
            ? []
            : VietnameseText.Tokenize(majorFold).Where(t => t.Length >= 3).ToList();
        var skillTokens = string.IsNullOrWhiteSpace(studentSkills)
            ? []
            : VietnameseText.Tokenize(studentSkills).Where(t => t.Length >= 2).Distinct(StringComparer.Ordinal).ToList();

        var scored = pool.Select(j =>
        {
            var remaining = Math.Max(0, j.Quota - j.AcceptedCount);
            var jobMajorFold = VietnameseText.Fold(j.Major);
            var hay = VietnameseText.Fold($"{j.Title} {j.Company} {j.Major} {j.Industry} {j.Description} {j.Requirements} {j.Location}");
            double score = remaining > 0 ? 1.0 : -3.0;
            var reasons = new List<string>();

            if (!string.IsNullOrEmpty(majorFold))
            {
                if (jobMajorFold == majorFold || jobMajorFold.Contains(majorFold, StringComparison.Ordinal) || majorFold.Contains(jobMajorFold, StringComparison.Ordinal))
                {
                    score += 4.5;
                    reasons.Add($"đúng ngành {j.Major}");
                }
                else if (IsItMajor(majorFold) && IsItMajor(jobMajorFold))
                {
                    score += 2.0;
                    reasons.Add($"liên quan khối ngành IT ({j.Major})");
                }
                else if (majorTokens.Any(mt => jobMajorFold.Contains(mt, StringComparison.Ordinal)))
                {
                    score += 1.5;
                    reasons.Add($"gần ngành {j.Major}");
                }
            }

            if (skillTokens.Count > 0)
            {
                var matchedSkills = skillTokens.Where(st => hay.Contains(st, StringComparison.Ordinal)).Take(3).ToList();
                if (matchedSkills.Count > 0)
                {
                    score += matchedSkills.Count * 2.5;
                    reasons.Add($"khớp kỹ năng {string.Join(", ", matchedSkills)}");
                }
            }

            if (qTokens.Count > 0)
            {
                var matchedQuery = qTokens
                    .Where(qt => hay.Contains(qt, StringComparison.Ordinal) ||
                        (MajorAliases.TryGetValue(qt, out var aliases) && aliases.Any(a => hay.Contains(a, StringComparison.Ordinal))))
                    .Take(3)
                    .ToList();
                if (matchedQuery.Count > 0)
                {
                    score += matchedQuery.Count * 3.0;
                    reasons.Add($"khớp yêu cầu ({string.Join(", ", matchedQuery)})");
                }
            }

            if (role == KbVisibility.Student && studentCredits > 0)
            {
                var canTttn = studentCredits >= 110 && studentPassedTtcs;
                var canTtcs = studentCredits >= 70;
                if (j.InternshipType == InternshipType.Tttn)
                    score += canTttn ? 2.0 : -1.5;
                else if (canTtcs)
                    score += 1.5;
            }

            var allowanceMillions = ParseAllowanceMillions(j.Allowance);
            if (allowanceMillions > 0)
            {
                score += wantsHighAllowance ? (double)allowanceMillions * 0.45 : (double)allowanceMillions * 0.05;
                if (wantsHighAllowance && allowanceMillions >= 5m) reasons.Add("phụ cấp tốt");
            }

            var applied = appliedJobIds.Contains(j.Id);
            if (applied)
            {
                score -= 2.0;
                reasons.Add("đã ứng tuyển");
            }

            if (reasons.Count == 0)
                reasons.Add(remaining > 0 ? $"còn {remaining}/{j.Quota} suất mở" : "đang mở tuyển");

            return new
            {
                Job = j,
                Remaining = remaining,
                Score = score,
                AllowanceMillions = allowanceMillions,
                Reasons = string.Join(", ", reasons.Distinct())
            };
        })
        .OrderByDescending(x => x.Score)
        .ThenByDescending(x => x.AllowanceMillions)
        .ThenBy(x => x.Job.Deadline)
        .Take(5)
        .ToList();

        var summaryItems = scored.Select(x =>
            $"{x.Job.Company} – vị trí {x.Job.Title} ({TypeLabel(x.Job.InternshipType)}, {WorkModeLabel(x.Job.WorkMode)}, {x.Job.Location}" +
            $"{(string.IsNullOrWhiteSpace(x.Job.Allowance) ? "" : $", phụ cấp {x.Job.Allowance}")}, còn {x.Remaining}/{x.Job.Quota} suất, hạn {D(x.Job.Deadline)}; lý do phù hợp: {x.Reasons})");

        var introPrefix = isMajorSelfIntro && !string.IsNullOrWhiteSpace(mentionedMajor)
            ? $"Người dùng là sinh viên ngành {mentionedMajor}. Đề xuất {scored.Count} công ty & vị trí thực tập phù hợp nhất trên hệ thống{locationNote} (trong tổng {pool.Count} tin phù hợp): "
            : $"Đề xuất {scored.Count} công ty & vị trí thực tập phù hợp nhất trên hệ thống{locationNote} (trong tổng {pool.Count} tin phù hợp): ";

        facts.Add(new BusinessFact(
            introPrefix + string.Join("; ", summaryItems) + ".",
            "Đề xuất công ty & vị trí thực tập"));
    }

    private sealed record LocationFilter(string Label, Func<string, bool> Matches);

    private static LocationFilter? DetectLocationFilter(string q)
    {
        if (VietnameseText.HasAny(q, "dong thap", "cao lanh", "sa dec"))
            return new LocationFilter("Đồng Tháp", s => s.Contains("dong thap") || s.Contains("cao lanh") || s.Contains("sa dec"));
        if (q.Contains("can tho"))
            return new LocationFilter("Cần Thơ", s => s.Contains("can tho"));
        if (VietnameseText.HasAny(q, "tp.hcm", "tphcm", "ho chi minh", "sai gon", "thu duc"))
            return new LocationFilter("TP.HCM", s => s.Contains("tp.hcm") || s.Contains("ho chi minh") || s.Contains("thu duc") || s.Contains("quan "));
        if (q.Contains("ha noi"))
            return new LocationFilter("Hà Nội", s => s.Contains("ha noi"));
        if (VietnameseText.HasAny(q, "toan cau", "quoc te", "nuoc ngoai"))
            return new LocationFilter("Quốc tế/Remote", s => s.Contains("hoa ky") || s.Contains("singapore") || s.Contains("duc") || s.Contains("nhat") || s.Contains("remote"));
        return null;
    }

    private static decimal ParseAllowanceMillions(string? allowance)
    {
        if (string.IsNullOrWhiteSpace(allowance)) return 0m;
        var cleaned = ThousandSepRegex().Replace(allowance, "");
        var m = NumberRegex().Match(cleaned.Replace(',', '.'));
        if (!m.Success || !decimal.TryParse(m.Value, NumberStyles.Number, CultureInfo.InvariantCulture, out var val))
            return 0m;
        return val >= 100_000m ? val / 1_000_000m : val;
    }

    private static readonly Dictionary<string, string[]> MajorAliases = new(StringComparer.Ordinal)
    {
        ["cntt"] = ["cong nghe thong tin", "phan mem", "lap trinh"],
        ["khmt"] = ["khoa hoc may tinh", "ai", "du lieu"],
        ["qtkd"] = ["quan tri kinh doanh"],
        ["tcnh"] = ["tai chinh", "ngan hang", "fintech"],
        ["kt"] = ["ke toan", "kiem toan"],
        ["fe"] = ["frontend", "react", "typescript"],
        ["be"] = ["backend", "net", "java"],
        ["dotnet"] = ["net"],
        ["js"] = ["javascript", "react", "typescript"],
        ["ts"] = ["typescript"],
        ["sp"] = ["su pham", "giao duc"],
        ["dtvt"] = ["ky thuat dien", "embedded", "aiot"]
    };

    private static readonly HashSet<string> RecommendationStopWords = new(StringComparer.Ordinal)
    {
        "tin", "tuyen", "dung", "cong", "doanh", "nghiep", "viec", "lam", "vi", "tri", "thuc", "tap",
        "de", "xuat", "goi", "tu", "van", "phu", "hop", "chon", "noi", "top", "so", "sanh",
        "nao", "cao", "nhat", "moi", "cho", "voi", "toi", "minh", "em", "dang", "mo", "co",
        "duoc", "khong", "gi", "o", "tai", "doi", "tac", "cap", "luong", "hien", "nay", "tot", "nhat"
    };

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

    [GeneratedRegex(@"(?<=\d)[.,](?=\d{3}\b)")]
    private static partial Regex ThousandSepRegex();

    [GeneratedRegex(@"\d+(?:\.\d+)?")]
    private static partial Regex NumberRegex();
}
