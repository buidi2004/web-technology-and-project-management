using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Internship.Application.Services.Rag;

namespace Internship.Application.Services.Extraction;

/// <summary>
/// Chuẩn hóa, chống ảo giác (kiểm tra giá trị có xuất hiện trong RawText), sinh cờ cảnh báo
/// và bảng đối chiếu 3 cột (Trường | Khai báo | OCR) cho P1.1 & P1.2.
/// Khóa cứng MST doanh nghiệp 10 hoặc 13 chữ số (không nhận 12 số hộ kinh doanh ở giai đoạn này).
/// </summary>
public static partial class ExtractionValidator
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly Regex Tax10Or13 = Tax10Or13Regex();
    private static readonly Regex Tax12 = Tax12Regex();
    private static readonly Regex EmailRegex = EmailPattern();
    private static readonly Regex DigitsOnly = DigitsRegex();

    private static readonly string[] DateFormats =
    [
        "dd/MM/yyyy", "d/M/yyyy", "dd-MM-yyyy", "d-M-yyyy", "yyyy-MM-dd", "dd.MM.yyyy"
    ];

    public static string? NormalizeTaxCode(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var digits = DigitsOnly.Replace(raw.Trim(), "");
        return digits.Length == 0 ? null : digits;
    }

    public static bool IsValidEnterpriseTaxCode(string? taxCode) =>
        !string.IsNullOrEmpty(taxCode) && Tax10Or13.IsMatch(taxCode);

    public static bool IsHousehold12DigitId(string? taxCode) =>
        !string.IsNullOrEmpty(taxCode) && Tax12.IsMatch(taxCode);

    public static string? NormalizePhone(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var digits = DigitsOnly.Replace(raw, "");
        if (digits.StartsWith("84", StringComparison.Ordinal) && digits.Length is 11 or 12)
            digits = "0" + digits[2..];
        return digits.Length is >= 9 and <= 11 ? digits : raw.Trim();
    }

    public static string? NormalizeEmail(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var email = raw.Trim().ToLowerInvariant();
        return EmailRegex.IsMatch(email) ? email : raw.Trim();
    }

    public static DateTime? ParseVnDate(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var cleaned = raw.Trim();
        if (DateTime.TryParseExact(cleaned, DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
            return dt.Date;
        return null;
    }

    public static string? NormalizeDateString(string? raw) =>
        ParseVnDate(raw)?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? (string.IsNullOrWhiteSpace(raw) ? null : raw.Trim());

    public static string NormalizeCompanyText(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
        var folded = VietnameseText.Fold(raw);
        folded = folded
            .Replace("cong ty", "cty")
            .Replace("trach nhiem huu han", "tnhh")
            .Replace("mot thanh vien", "mtv")
            .Replace("co phan", "cp")
            .Replace("thuong mai", "tm")
            .Replace("dich vu", "dv");
        return MultiSpaceRegex().Replace(PunctRegex().Replace(folded, " "), " ").Trim();
    }

    public static double FuzzySimilarity(string? a, string? b)
    {
        var na = NormalizeCompanyText(a);
        var nb = NormalizeCompanyText(b);
        if (na.Length == 0 && nb.Length == 0) return 1.0;
        if (na.Length == 0 || nb.Length == 0) return 0.0;
        if (na == nb) return 1.0;

        var ta = na.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.Ordinal);
        var tb = nb.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.Ordinal);
        var intersect = ta.Intersect(tb).Count();
        var union = ta.Union(tb).Count();
        return union == 0 ? 0.0 : (double)intersect / union;
    }

    /// <summary>Kiểm tra chống ảo giác: giá trị bóc tách có thật sự nằm trong RawText của tài liệu không.</summary>
    public static bool IsGroundedInRawText(string? value, string? rawText, bool digitsMode = false)
    {
        if (string.IsNullOrWhiteSpace(value) || string.IsNullOrWhiteSpace(rawText)) return true;
        if (digitsMode)
        {
            var vd = DigitsOnly.Replace(value, "");
            var rd = DigitsOnly.Replace(rawText, "");
            return vd.Length == 0 || rd.Contains(vd, StringComparison.Ordinal);
        }

        var foldedVal = MultiSpaceRegex().Replace(PunctRegex().Replace(VietnameseText.Fold(value), " "), " ").Trim();
        var foldedRaw = MultiSpaceRegex().Replace(PunctRegex().Replace(VietnameseText.Fold(rawText), " "), " ").Trim();
        if (foldedVal.Length == 0) return true;
        if (foldedRaw.Contains(foldedVal, StringComparison.Ordinal)) return true;

        var tokens = foldedVal.Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(t => t.Length >= 2).ToList();
        if (tokens.Count == 0) return true;
        var found = tokens.Count(t => foldedRaw.Contains(t, StringComparison.Ordinal));
        return (double)found / tokens.Count >= 0.7;
    }

    public static bool HasPre2025DistrictAddress(string? address)
    {
        if (string.IsNullOrWhiteSpace(address)) return false;
        var folded = VietnameseText.Fold(address);
        return VietnameseText.HasAny(folded, "quan ", "huyen ", "thi xa ", "q.", "h.", "tx.");
    }

    public static AcceptanceLetterFields NormalizeAcceptance(AcceptanceLetterFields f) => f with
    {
        CompanyName = f.CompanyName?.Trim(),
        CompanyTaxCode = NormalizeTaxCode(f.CompanyTaxCode),
        WorkAddress = f.WorkAddress?.Trim(),
        PositionTitle = f.PositionTitle?.Trim(),
        SignerName = f.SignerName?.Trim(),
        MentorName = f.MentorName?.Trim(),
        MentorEmail = NormalizeEmail(f.MentorEmail),
        MentorPhone = NormalizePhone(f.MentorPhone),
        StartDate = NormalizeDateString(f.StartDate),
        EndDate = NormalizeDateString(f.EndDate),
        StudentCode = f.StudentCode?.Trim().ToUpperInvariant(),
        StudentName = f.StudentName?.Trim()
    };

    public static BusinessLicenseFields NormalizeBusinessLicense(BusinessLicenseFields f) => f with
    {
        TaxCode = NormalizeTaxCode(f.TaxCode),
        Name = f.Name?.Trim(),
        Address = f.Address?.Trim(),
        RepresentativeName = f.RepresentativeName?.Trim(),
        IssueDate = NormalizeDateString(f.IssueDate),
        BusinessType = f.BusinessType?.Trim()
    };

    public static (IReadOnlyList<ExtractionFlag> Flags, IReadOnlyList<ExtractionComparisonRow> Comparison)
        ValidateAcceptance(
            AcceptanceLetterFields ai,
            string? rawText,
            IReadOnlyDictionary<string, string?>? declared,
            string? expectedStudentCode,
            string? expectedStudentName,
            DateTime? periodStart,
            DateTime? periodEnd,
            bool taxExistsInVerifiedCompanies)
    {
        var flags = new List<ExtractionFlag>();
        var rows = new List<ExtractionComparisonRow>();

        if (string.IsNullOrWhiteSpace(ai.CompanyName))
            flags.Add(new("companyName", "red", "MISSING_COMPANY", "Không đọc được tên doanh nghiệp trên giấy tiếp nhận."));
        if (string.IsNullOrWhiteSpace(ai.StartDate) || string.IsNullOrWhiteSpace(ai.EndDate))
            flags.Add(new("startDate", "red", "MISSING_DATE", "Thiếu thời gian bắt đầu hoặc kết thúc thực tập trên giấy."));

        if (!string.IsNullOrWhiteSpace(ai.CompanyTaxCode))
        {
            if (IsHousehold12DigitId(ai.CompanyTaxCode))
                flags.Add(new("companyTaxCode", "yellow", "MST_12_UNSUPPORTED", "MST 12 số (hộ kinh doanh) chưa được hỗ trợ ở giai đoạn này; chỉ nhận MST 10 hoặc 13 chữ số."));
            else if (!IsValidEnterpriseTaxCode(ai.CompanyTaxCode))
                flags.Add(new("companyTaxCode", "yellow", "MST_INVALID", "Mã số thuế đọc được không đúng định dạng 10 hoặc 13 chữ số."));
            else if (!taxExistsInVerifiedCompanies)
                flags.Add(new("companyTaxCode", "yellow", "MST_UNVERIFIED", "MST chưa có trong danh sách doanh nghiệp đã xác thực — cần Giáo vụ đối chiếu."));
        }

        var start = ParseVnDate(ai.StartDate);
        var end = ParseVnDate(ai.EndDate);
        if (start.HasValue && end.HasValue)
        {
            if (end <= start)
                flags.Add(new("endDate", "red", "INVALID_DATE_RANGE", "Ngày kết thúc phải sau ngày bắt đầu."));
            else if (periodStart.HasValue && periodEnd.HasValue && (start < periodStart.Value.Date || end > periodEnd.Value.Date.AddDays(1)))
                flags.Add(new("startDate", "red", "OUTSIDE_PERIOD", "Thời gian trên giấy nằm ngoài khung thời gian đợt thực tập."));
        }

        if (!string.IsNullOrWhiteSpace(ai.MentorEmail) && !EmailRegex.IsMatch(ai.MentorEmail))
            flags.Add(new("mentorEmail", "yellow", "EMAIL_INVALID", "Email người hướng dẫn đọc được có vẻ chưa đúng định dạng."));

        if (!string.IsNullOrWhiteSpace(expectedStudentCode) && !string.IsNullOrWhiteSpace(ai.StudentCode) &&
            !string.Equals(expectedStudentCode.Trim(), ai.StudentCode.Trim(), StringComparison.OrdinalIgnoreCase))
            flags.Add(new("studentCode", "red", "STUDENT_CODE_MISMATCH", $"MSSV trên giấy ({ai.StudentCode}) không khớp tài khoản đang nộp ({expectedStudentCode})."));

        if (!string.IsNullOrWhiteSpace(expectedStudentName) && !string.IsNullOrWhiteSpace(ai.StudentName) &&
            FuzzySimilarity(expectedStudentName, ai.StudentName) < 0.75)
            flags.Add(new("studentName", "red", "STUDENT_NAME_MISMATCH", "Họ tên sinh viên trên giấy khác với tài khoản đang nộp."));

        // Anti-hallucination: kiểm tra giá trị AI có trong văn bản thô không
        CheckGrounded(flags, "companyName", "Tên doanh nghiệp", ai.CompanyName, rawText, false);
        CheckGrounded(flags, "companyTaxCode", "Mã số thuế", ai.CompanyTaxCode, rawText, true);
        CheckGrounded(flags, "mentorEmail", "Email mentor", ai.MentorEmail, rawText, false);
        CheckGrounded(flags, "studentCode", "MSSV", ai.StudentCode, rawText, true);

        AddRow(rows, flags, "companyName", "Tên doanh nghiệp", Get(declared, "companyName"), ai.CompanyName, fuzzy: true);
        AddRow(rows, flags, "companyTaxCode", "Mã số thuế", Get(declared, "companyTaxCode"), ai.CompanyTaxCode, digits: true);
        AddRow(rows, flags, "workAddress", "Địa chỉ làm việc", Get(declared, "workAddress"), ai.WorkAddress, fuzzy: true);
        AddRow(rows, flags, "positionTitle", "Vị trí thực tập", Get(declared, "positionTitle"), ai.PositionTitle, fuzzy: true);
        AddRow(rows, flags, "mentorName", "Người hướng dẫn", Get(declared, "mentorName"), ai.MentorName ?? ai.SignerName, fuzzy: true);
        AddRow(rows, flags, "mentorEmail", "Email mentor", Get(declared, "mentorEmail"), ai.MentorEmail);
        AddRow(rows, flags, "mentorPhone", "SĐT mentor", NormalizePhone(Get(declared, "mentorPhone")), ai.MentorPhone, digits: true);
        AddRow(rows, flags, "startDate", "Ngày bắt đầu", NormalizeDateString(Get(declared, "startDate")), ai.StartDate);
        AddRow(rows, flags, "endDate", "Ngày kết thúc", NormalizeDateString(Get(declared, "endDate")), ai.EndDate);
        if (!string.IsNullOrWhiteSpace(expectedStudentCode) || !string.IsNullOrWhiteSpace(ai.StudentCode))
            rows.Add(new("studentCode", "MSSV trên giấy", expectedStudentCode, ai.StudentCode,
                string.IsNullOrWhiteSpace(ai.StudentCode) ? "missing"
                : string.Equals(expectedStudentCode, ai.StudentCode, StringComparison.OrdinalIgnoreCase) ? "match" : "mismatch"));
        if (!string.IsNullOrWhiteSpace(expectedStudentName) || !string.IsNullOrWhiteSpace(ai.StudentName))
            rows.Add(new("studentName", "Họ tên SV trên giấy", expectedStudentName, ai.StudentName,
                string.IsNullOrWhiteSpace(ai.StudentName) ? "missing"
                : FuzzySimilarity(expectedStudentName, ai.StudentName) >= 0.75 ? "match" : "mismatch"));

        if (HasPre2025DistrictAddress(ai.WorkAddress))
            flags.Add(new("workAddress", "yellow", "OLD_ADMIN_ADDRESS", "Địa chỉ có cấp quận/huyện/thị xã cũ (trước 01/7/2025) — chỉ đối chiếu theo tỉnh/thành và phường/xã."));

        if (flags.Count == 0)
            flags.Add(new("overall", "green", "CONSISTENT", "Thông tin trên giấy tiếp nhận nhất quán và đúng định dạng."));

        return (flags, rows);
    }

    public static (IReadOnlyList<ExtractionFlag> Flags, IReadOnlyList<ExtractionComparisonRow> Comparison)
        ValidateBusinessLicense(
            BusinessLicenseFields ai,
            string? rawText,
            IReadOnlyDictionary<string, string?>? declared,
            bool duplicateTaxExists)
    {
        var flags = new List<ExtractionFlag>();
        var rows = new List<ExtractionComparisonRow>();

        if (duplicateTaxExists)
            flags.Add(new("taxCode", "red", "DUPLICATE_MST", "Mã số thuế đã tồn tại trong hệ thống (trùng lặp doanh nghiệp)."));

        if (string.IsNullOrWhiteSpace(ai.TaxCode))
            flags.Add(new("taxCode", "red", "MISSING_MST", "Không đọc được mã số doanh nghiệp / MST trên giấy phép."));
        else if (IsHousehold12DigitId(ai.TaxCode))
            flags.Add(new("taxCode", "yellow", "MST_12_UNSUPPORTED", "MST 12 số (hộ kinh doanh / định danh cá nhân) chưa được hỗ trợ ở giai đoạn này."));
        else if (!IsValidEnterpriseTaxCode(ai.TaxCode))
            flags.Add(new("taxCode", "yellow", "MST_INVALID", "Mã số thuế đọc được không đúng định dạng 10 hoặc 13 chữ số."));

        if (string.IsNullOrWhiteSpace(ai.Name))
            flags.Add(new("name", "red", "MISSING_NAME", "Không đọc được tên pháp lý doanh nghiệp."));
        if (HasPre2025DistrictAddress(ai.Address) || HasPre2025DistrictAddress(Get(declared, "address")))
            flags.Add(new("address", "yellow", "OLD_ADMIN_ADDRESS", "Địa chỉ ghi theo đơn vị hành chính cũ (trước 01/7/2025) — đối chiếu theo tỉnh/thành và phường/xã."));

        CheckGrounded(flags, "taxCode", "Mã số thuế", ai.TaxCode, rawText, true);
        CheckGrounded(flags, "name", "Tên pháp lý", ai.Name, rawText, false);
        CheckGrounded(flags, "representativeName", "Người đại diện", ai.RepresentativeName, rawText, false);

        AddRow(rows, flags, "taxCode", "Mã số thuế", Get(declared, "taxCode"), ai.TaxCode, digits: true);
        AddRow(rows, flags, "name", "Tên pháp lý DN", Get(declared, "name"), ai.Name, fuzzy: true);
        AddRow(rows, flags, "address", "Địa chỉ trụ sở", Get(declared, "address"), ai.Address, fuzzy: true);
        AddRow(rows, flags, "representativeName", "Người đại diện PL", Get(declared, "representativeName"), ai.RepresentativeName, fuzzy: true);

        if (flags.Count == 0)
            flags.Add(new("overall", "green", "CONSISTENT", "Thông tin Giấy phép ĐKKD khớp với khai báo."));

        return (flags, rows);
    }

    public static IReadOnlyList<ExtractionFieldAccuracyDto> ComputeFieldAccuracies(
        IEnumerable<(string? AiJson, string? FinalJson)> samples)
    {
        var stats = new Dictionary<string, (int Compared, int Matched)>(StringComparer.OrdinalIgnoreCase);

        foreach (var (aiJson, finalJson) in samples)
        {
            if (string.IsNullOrWhiteSpace(aiJson) || string.IsNullOrWhiteSpace(finalJson)) continue;
            var aiDict = ParseFlatDict(aiJson);
            var finalDict = ParseFlatDict(finalJson);
            foreach (var (key, finalVal) in finalDict)
            {
                if (string.IsNullOrWhiteSpace(finalVal)) continue;
                aiDict.TryGetValue(key, out var aiVal);
                var matched = FuzzySimilarity(aiVal, finalVal) >= 0.9 ||
                              string.Equals(DigitsOnly.Replace(aiVal ?? "", ""), DigitsOnly.Replace(finalVal, ""), StringComparison.Ordinal) &&
                              DigitsOnly.Replace(finalVal, "").Length >= 6;
                var current = stats.GetValueOrDefault(key);
                stats[key] = (current.Compared + 1, current.Matched + (matched ? 1 : 0));
            }
        }

        return stats
            .OrderBy(kv => kv.Key)
            .Select(kv => new ExtractionFieldAccuracyDto(
                kv.Key,
                kv.Value.Compared,
                kv.Value.Matched,
                kv.Value.Compared == 0 ? 0 : Math.Round(kv.Value.Matched * 100.0 / kv.Value.Compared, 1)))
            .ToList();
    }

    public static Dictionary<string, string?> ParseFlatDict(string? json)
    {
        var result = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(json)) return result;
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return result;
            foreach (var prop in doc.RootElement.EnumerateObject())
            {
                result[prop.Name] = prop.Value.ValueKind switch
                {
                    JsonValueKind.String => prop.Value.GetString(),
                    JsonValueKind.Null => null,
                    _ => prop.Value.ToString()
                };
            }
        }
        catch (JsonException) { }
        return result;
    }

    public static string Serialize<T>(T value) => JsonSerializer.Serialize(value, Json);

    private static string? Get(IReadOnlyDictionary<string, string?>? d, string key) =>
        d is not null && d.TryGetValue(key, out var v) ? v : null;

    private static void CheckGrounded(List<ExtractionFlag> flags, string field, string label, string? value, string? rawText, bool digitsMode)
    {
        if (string.IsNullOrWhiteSpace(value) || string.IsNullOrWhiteSpace(rawText)) return;
        if (!IsGroundedInRawText(value, rawText, digitsMode))
            flags.Add(new(field, "yellow", "NOT_GROUNDED_IN_TEXT", $"{label} do AI trích xuất không tìm thấy nguyên văn trong nội dung trang — cần kiểm tra kỹ."));
    }

    private static void AddRow(
        List<ExtractionComparisonRow> rows,
        List<ExtractionFlag> flags,
        string field,
        string label,
        string? declaredVal,
        string? extractedVal,
        bool fuzzy = false,
        bool digits = false)
    {
        string status;
        string? note = null;
        if (string.IsNullOrWhiteSpace(extractedVal))
        {
            status = "missing";
        }
        else if (string.IsNullOrWhiteSpace(declaredVal))
        {
            status = "extracted";
        }
        else if (digits)
        {
            var da = DigitsOnly.Replace(declaredVal, "");
            var db = DigitsOnly.Replace(extractedVal, "");
            status = da == db ? "match" : "mismatch";
        }
        else if (fuzzy)
        {
            var sim = FuzzySimilarity(declaredVal, extractedVal);
            status = sim >= 0.85 ? "match" : sim >= 0.55 ? "warning" : "mismatch";
            if (status == "warning") note = $"Khớp tương đối ({Math.Round(sim * 100)}%)";
        }
        else
        {
            status = string.Equals(declaredVal.Trim(), extractedVal.Trim(), StringComparison.OrdinalIgnoreCase) ? "match" : "mismatch";
        }

        if (status == "mismatch")
            flags.Add(new(field, "yellow", "DECLARED_OCR_MISMATCH", $"{label} khai báo khác với nội dung OCR từ giấy."));

        rows.Add(new(field, label, declaredVal, extractedVal, status, note));
    }

    [GeneratedRegex(@"^\d{10}(\d{3})?$")]
    private static partial Regex Tax10Or13Regex();

    [GeneratedRegex(@"^\d{12}$")]
    private static partial Regex Tax12Regex();

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EmailPattern();

    [GeneratedRegex(@"\D+")]
    private static partial Regex DigitsRegex();

    [GeneratedRegex(@"[^a-z0-9\s]")]
    private static partial Regex PunctRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex MultiSpaceRegex();
}
