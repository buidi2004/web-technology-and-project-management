using Internship.Domain.Entities;
using Internship.Domain.Enums;
using Internship.Domain.Services;

namespace Internship.Domain.UnitTests;

/// <summary>Unit Test cho ScoringCalculator thuộc TV5: tính điểm Rubric, điểm tổng kết TTCS/TTTN, điểm liệt 0 (BR-14) và làm tròn half-up (BR-27).</summary>
public class ScoringCalculatorEvaluationTests
{
    [Fact]
    public void CalculateRubricScore_supports_percent_and_unit_weights_and_keeps_two_decimals_BR27()
    {
        var percentCriteria = new List<RubricCriterionScore>
        {
            new("Chuyên cần", 20m, 8.5m),
            new("Thái độ", 20m, 9.0m),
            new("Chuyên môn", 30m, 7.75m),
            new("Kết quả", 20m, 8.25m),
            new("Giao tiếp", 10m, 9.5m)
        };
        // 8.5*0.2 + 9.0*0.2 + 7.75*0.3 + 8.25*0.2 + 9.5*0.1 = 1.7 + 1.8 + 2.325 + 1.65 + 0.95 = 8.425 -> 8.43 (half-up 2 chữ số)
        Assert.Equal(8.43m, ScoringCalculator.CalculateRubricScore(percentCriteria));

        var unitCriteria = new List<RubricCriterionScore>
        {
            new("Tiêu chí A", 0.4m, 8.0m),
            new("Tiêu chí B", 0.6m, 9.0m)
        };
        Assert.Equal(8.60m, ScoringCalculator.CalculateRubricScore(unitCriteria));
    }

    [Fact]
    public void CalculateRubricScore_rejects_empty_invalid_weights_negative_weights_and_out_of_range_scores()
    {
        Assert.Throws<ArgumentException>(() => ScoringCalculator.CalculateRubricScore([]));

        Assert.Throws<ArgumentException>(() => ScoringCalculator.CalculateRubricScore(
        [
            new("A", 40m, 8m),
            new("B", 40m, 8m)
        ]));

        Assert.Throws<ArgumentException>(() => ScoringCalculator.CalculateRubricScore(
        [
            new("A", 120m, 8m),
            new("B", -20m, 8m)
        ]));

        Assert.Throws<ArgumentException>(() => ScoringCalculator.CalculateRubricScore(
        [
            new("A", 100m, -0.5m)
        ]));

        Assert.Throws<ArgumentException>(() => ScoringCalculator.CalculateRubricScore(
        [
            new("A", 100m, 10.5m)
        ]));
    }

    [Theory]
    [InlineData(4.95, 5.0)]
    [InlineData(4.94, 4.9)]
    [InlineData(8.45, 8.5)]
    [InlineData(7.25, 7.3)]
    [InlineData(6.05, 6.1)]
    [InlineData(6.04, 6.0)]
    public void RoundOneDecimal_applies_half_up_away_from_zero_BR27(double input, double expected)
    {
        Assert.Equal((decimal)expected, ScoringCalculator.RoundOneDecimal((decimal)input));
    }

    [Fact]
    public void CalculateFinalScore_TTCS_default_weights_40_20_40_passes_and_rounds_half_up_BR27()
    {
        var cfg = PeriodConfig.DefaultFor(InternshipType.Ttcs);
        // 0.4*8.0 + 0.2*7.5 + 0.4*9.0 = 3.2 + 1.5 + 3.6 = 8.3
        var passed = ScoringCalculator.CalculateFinalScore(InternshipType.Ttcs, cfg, 8.0m, 7.5m, 9.0m, null);
        Assert.True(passed.Passed);
        Assert.Equal(8.3m, passed.FinalScore);
        Assert.Null(passed.FailReason);

        // Biên 4.95 -> làm tròn 5.0 -> Đạt (BR-27)
        // 0.4*5.0 + 0.2*4.75 + 0.4*5.0 = 2.0 + 0.95 + 2.0 = 4.95 -> 5.0
        var boundaryPass = ScoringCalculator.CalculateFinalScore(InternshipType.Ttcs, cfg, 5.0m, 4.75m, 5.0m, null);
        Assert.True(boundaryPass.Passed);
        Assert.Equal(5.0m, boundaryPass.FinalScore);

        // Biên 4.94 -> làm tròn 4.9 -> Không đạt
        // 0.4*5.0 + 0.2*4.7 + 0.4*5.0 = 2.0 + 0.94 + 2.0 = 4.94 -> 4.9
        var boundaryFail = ScoringCalculator.CalculateFinalScore(InternshipType.Ttcs, cfg, 5.0m, 4.7m, 5.0m, null);
        Assert.False(boundaryFail.Passed);
        Assert.Equal(4.9m, boundaryFail.FinalScore);
        Assert.NotNull(boundaryFail.FailReason);
    }

    [Fact]
    public void CalculateFinalScore_TTTN_default_weights_30_30_40_fails_when_any_required_component_is_zero_BR14()
    {
        var cfg = PeriodConfig.DefaultFor(InternshipType.Tttn);
        // 0.3*9.0 + 0.3*8.5 + 0.4*8.0 = 8.45 -> 8.5 (Đạt)
        var ok = ScoringCalculator.CalculateFinalScore(InternshipType.Tttn, cfg, 9.0m, null, 8.5m, 8.0m);
        Assert.True(ok.Passed);
        Assert.Equal(8.5m, ok.FinalScore);

        // Điểm trung bình = 0.3*9.0 + 0.3*9.0 + 0.4*0.0 = 5.4 >= 5.0 nhưng Điểm phản biện = 0 -> KHÔNG ĐẠT (BR-14)
        var zeroReviewer = ScoringCalculator.CalculateFinalScore(InternshipType.Tttn, cfg, 9.0m, null, 9.0m, 0m);
        Assert.False(zeroReviewer.Passed);
        Assert.Equal(5.4m, zeroReviewer.FinalScore);
        Assert.Contains("Điểm phản biện", zeroReviewer.FailReason);

        // Điểm doanh nghiệp = 0 -> KHÔNG ĐẠT (BR-14)
        var zeroCompany = ScoringCalculator.CalculateFinalScore(InternshipType.Tttn, cfg, 0m, null, 9.0m, 9.0m);
        Assert.False(zeroCompany.Passed);
        Assert.Contains("Điểm doanh nghiệp", zeroCompany.FailReason);
    }

    [Fact]
    public void CalculateFinalScore_throws_when_required_component_missing_or_out_of_range_or_invalid_config()
    {
        var ttcs = PeriodConfig.DefaultFor(InternshipType.Ttcs);
        var ex = Assert.Throws<InvalidOperationException>(() =>
            ScoringCalculator.CalculateFinalScore(InternshipType.Ttcs, ttcs, 8.0m, null, 8.0m, null));
        Assert.Contains("Điểm quá trình", ex.Message);

        Assert.Throws<InvalidOperationException>(() =>
            ScoringCalculator.CalculateFinalScore(InternshipType.Ttcs, ttcs, 11m, 8m, 8m, null));

        var emptyCfg = new PeriodConfig { CompanyWeight = 0, ProcessWeight = 0, ReportWeight = 0, ReviewerWeight = 0 };
        Assert.Throws<InvalidOperationException>(() =>
            ScoringCalculator.CalculateFinalScore(InternshipType.Ttcs, emptyCfg, 8m, 8m, 8m, 8m));
    }
}
