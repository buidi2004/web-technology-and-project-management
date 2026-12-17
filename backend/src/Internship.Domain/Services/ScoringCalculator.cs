using Internship.Domain.Entities;
using Internship.Domain.Enums;

namespace Internship.Domain.Services;

public sealed record RubricCriterionScore(string Name, decimal Weight, decimal Score);

public sealed record FinalScoreResult(
    decimal FinalScore,
    bool Passed,
    string? FailReason);

/// <summary>Logic tính điểm rubric, điểm tổng kết (BR-14) và kiểm tra hạn nhật ký (BR-11, BR-12).</summary>
public static class ScoringCalculator
{
    public static decimal CalculateRubricScore(IReadOnlyList<RubricCriterionScore> criteria)
    {
        if (criteria.Count == 0)
            throw new ArgumentException("Rubric phải có ít nhất một tiêu chí.", nameof(criteria));

        var totalWeight = criteria.Sum(c => c.Weight);
        if (Math.Abs(totalWeight - 100m) > 0.01m && Math.Abs(totalWeight - 1m) > 0.001m)
            throw new ArgumentException("Tổng trọng số các tiêu chí phải bằng 100% (hoặc 1.0).");

        var divisor = totalWeight > 1.5m ? 100m : 1m;
        decimal sum = 0m;
        foreach (var item in criteria)
        {
            if (item.Weight < 0m)
                throw new ArgumentException($"Trọng số tiêu chí '{item.Name}' không được âm.");
            if (item.Score < 0m || item.Score > 10m)
                throw new ArgumentException($"Điểm tiêu chí '{item.Name}' phải nằm trong khoảng 0 đến 10.");

            sum += item.Score * (item.Weight / divisor);
        }

        // BR-27: Điểm thành phần và rubric giữ 2 chữ số thập phân ở khâu tổng hợp.
        return RoundTwoDecimals(sum);
    }

    public static FinalScoreResult CalculateFinalScore(
        InternshipType type,
        PeriodConfig config,
        decimal? companyScore,
        decimal? processScore,
        decimal? reportScore,
        decimal? reviewerScore)
    {
        var components = new List<(string Name, decimal Weight, decimal? Score)>();

        if (config.CompanyWeight > 0)
            components.Add(("Điểm doanh nghiệp", config.CompanyWeight, companyScore));
        if (config.ProcessWeight > 0)
            components.Add(("Điểm quá trình", config.ProcessWeight, processScore));
        if (config.ReportWeight > 0)
            components.Add(("Điểm báo cáo / GVHD", config.ReportWeight, reportScore));
        if (config.ReviewerWeight > 0)
            components.Add(("Điểm phản biện", config.ReviewerWeight, reviewerScore));

        if (components.Count == 0)
            throw new InvalidOperationException("Cấu hình công thức điểm của đợt không hợp lệ.");

        var missing = components.Where(c => !c.Score.HasValue).Select(c => c.Name).ToList();
        if (missing.Count > 0)
            throw new InvalidOperationException($"Thiếu điểm thành phần bắt buộc: {string.Join(", ", missing)}.");

        foreach (var c in components)
        {
            if (c.Score!.Value < 0m || c.Score.Value > 10m)
                throw new InvalidOperationException($"Điểm thành phần '{c.Name}' phải nằm trong khoảng 0 đến 10.");
        }

        var weightedSum = components.Sum(c => c.Score!.Value * c.Weight);
        var totalWeight = components.Sum(c => c.Weight);
        var normalized = totalWeight > 0 ? weightedSum / totalWeight : 0m;
        var finalScore = RoundOneDecimal(normalized);

        // BR-14: Điểm đạt khi tổng >= 5.0 và không thành phần bắt buộc nào bằng 0.
        var zeroComponent = components.FirstOrDefault(c => c.Score!.Value <= 0m);
        if (zeroComponent.Name is not null)
        {
            return new FinalScoreResult(finalScore, false, $"{zeroComponent.Name} bằng 0");
        }

        if (finalScore < config.PassScore)
        {
            return new FinalScoreResult(finalScore, false, $"Điểm tổng kết {finalScore:0.0} thấp hơn mức đạt {config.PassScore:0.0}");
        }

        return new FinalScoreResult(finalScore, true, null);
    }

    /// <summary>BR-11: Hạn nộp nhật ký tuần là 23:59:59 Chủ nhật của tuần thực tập đó (UTC+7).</summary>
    public static DateTime GetWeeklyLogDeadlineUtc(DateTime internshipStartDateUtc, int weekNo)
    {
        var vnOffset = TimeSpan.FromHours(7);
        var startLocal = internshipStartDateUtc.Date;
        var weekStart = startLocal.AddDays((weekNo - 1) * 7);
        var daysUntilSunday = ((int)DayOfWeek.Sunday - (int)weekStart.DayOfWeek + 7) % 7;
        var sundayEndLocal = weekStart.AddDays(daysUntilSunday).AddHours(23).AddMinutes(59).AddSeconds(59);
        return DateTime.SpecifyKind(sundayEndLocal - vnOffset, DateTimeKind.Utc);
    }

    /// <summary>BR-12: Kiểm tra tỷ lệ nộp nhật ký tối thiểu (mặc định >= 80%).</summary>
    public static bool MeetsMinimumLogPercentage(int submittedDistinctWeeks, int totalWeeks, int minLogPercent)
    {
        if (totalWeeks <= 0) return true;
        var pct = (double)submittedDistinctWeeks / totalWeeks * 100.0;
        return pct + 1e-9 >= minLogPercent;
    }

    public static decimal RoundTwoDecimals(decimal value) =>
        Math.Round(value, 2, MidpointRounding.AwayFromZero);

    public static decimal RoundOneDecimal(decimal value) =>
        Math.Round(value, 1, MidpointRounding.AwayFromZero);
}
