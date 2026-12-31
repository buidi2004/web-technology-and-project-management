using Internship.Application.Services.Extraction;

namespace Internship.Application.UnitTests.Extraction;

public sealed class ExtractionValidatorTests
{
    [Fact]
    public void TaxCode_Locks10And13Digits_Flags12DigitHouseholdId()
    {
        Assert.Equal("0312345678", ExtractionValidator.NormalizeTaxCode("0312-345-678"));
        Assert.True(ExtractionValidator.IsValidEnterpriseTaxCode("0312345678"));
        Assert.True(ExtractionValidator.IsValidEnterpriseTaxCode("0312345678001"));
        Assert.False(ExtractionValidator.IsValidEnterpriseTaxCode("087204001234"));
        Assert.True(ExtractionValidator.IsHousehold12DigitId("087204001234"));
    }

    [Fact]
    public void PhoneAndDate_NormalizeVietnameseFormats()
    {
        Assert.Equal("0901234567", ExtractionValidator.NormalizePhone("+84 901 234 567"));
        Assert.Equal("2027-02-15", ExtractionValidator.NormalizeDateString("15/02/2027"));
        Assert.Equal("mentor@company.vn", ExtractionValidator.NormalizeEmail("  Mentor@Company.VN "));
    }

    [Fact]
    public void ValidateAcceptance_FlagsStudentMismatchAndPre2025Address()
    {
        var ai = new AcceptanceLetterFields(
            CompanyName: "Công ty TNHH ABC",
            CompanyTaxCode: "087204001234",
            WorkAddress: "123 Lê Lợi, Quận 1, TP.HCM",
            MentorName: "Trần Văn A",
            MentorEmail: "a@abc.vn",
            StartDate: "2027-02-01",
            EndDate: "2027-04-01",
            StudentCode: "0023999999",
            StudentName: "Nguyễn Khác");

        var (flags, rows) = ExtractionValidator.ValidateAcceptance(
            ai,
            rawText: "Công ty TNHH ABC MST 087204001234 email a@abc.vn MSSV 0023999999",
            declared: new Dictionary<string, string?> { ["companyName"] = "Công ty TNHH ABC" },
            expectedStudentCode: "0023414259",
            expectedStudentName: "Lê Minh",
            periodStart: new DateTime(2027, 1, 15),
            periodEnd: new DateTime(2027, 5, 1),
            taxExistsInVerifiedCompanies: false);

        Assert.Contains(flags, f => f.Severity == "red" && f.Code == "STUDENT_CODE_MISMATCH");
        Assert.Contains(flags, f => f.Severity == "yellow" && f.Code == "MST_12_UNSUPPORTED");
        Assert.Contains(flags, f => f.Severity == "yellow" && f.Code == "OLD_ADMIN_ADDRESS");
        Assert.Contains(rows, r => r.Field == "studentCode" && r.Status == "mismatch");
    }

    [Fact]
    public void ValidateBusinessLicense_FlagsDuplicateMstAndUngroundedName()
    {
        var ai = new BusinessLicenseFields(
            TaxCode: "0312345678",
            Name: "Công ty Hoàn Toàn Bịa Đặt",
            Address: "Phường 1, Cao Lãnh, Đồng Tháp",
            RepresentativeName: "Nguyễn Văn A");

        var (flags, _) = ExtractionValidator.ValidateBusinessLicense(
            ai,
            rawText: "Giấy ĐKKD MST 0312345678 Công ty TNHH Giải Pháp Số Nguyễn Văn A",
            declared: new Dictionary<string, string?> { ["taxCode"] = "0312345678", ["name"] = "Công ty TNHH Giải Pháp Số" },
            duplicateTaxExists: true);

        Assert.Contains(flags, f => f.Severity == "red" && f.Code == "DUPLICATE_MST");
        Assert.Contains(flags, f => f.Severity == "yellow" && f.Code == "NOT_GROUNDED_IN_TEXT");
    }

    [Fact]
    public void ComputeFieldAccuracies_ComparesAiJsonAndFinalJson()
    {
        var acc = ExtractionValidator.ComputeFieldAccuracies([
            ("""{"companyTaxCode":"0312345678","companyName":"Cty TNHH ABC"}""", """{"companyTaxCode":"0312345678","companyName":"Công ty TNHH ABC"}"""),
            ("""{"companyTaxCode":"0101111111","companyName":"Sai"}""", """{"companyTaxCode":"0101222222","companyName":"Đúng"}"""),
        ]);

        var mst = Assert.Single(acc, x => x.Field == "companyTaxCode");
        Assert.Equal(50.0, mst.AccuracyPercent);
    }
}
