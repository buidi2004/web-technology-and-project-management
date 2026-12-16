using Internship.Domain.Services;

namespace Internship.Domain.UnitTests;

/// <summary>TDD kiểm thử helper nghiệp vụ của TV4: hạn nhật ký tuần (BR-11) và tỷ lệ nhật ký tối thiểu (BR-12, BR-23).</summary>
public class ScoringCalculatorTrackingTests
{
    [Fact]
    public void GetWeeklyLogDeadlineUtc_is_sunday_235959_vn_time_for_monday_start()
    {
        // Thứ Hai 07/12/2026 -> Chủ nhật 13/12/2026 23:59:59 UTC+7 = 16:59:59 UTC
        var start = new DateTime(2026, 12, 7, 0, 0, 0, DateTimeKind.Utc);

        var week1 = ScoringCalculator.GetWeeklyLogDeadlineUtc(start, 1);
        var week2 = ScoringCalculator.GetWeeklyLogDeadlineUtc(start, 2);

        Assert.Equal(new DateTime(2026, 12, 13, 16, 59, 59, DateTimeKind.Utc), week1);
        Assert.Equal(new DateTime(2026, 12, 20, 16, 59, 59, DateTimeKind.Utc), week2);
    }

    [Fact]
    public void GetWeeklyLogDeadlineUtc_handles_wednesday_and_sunday_starts()
    {
        // Thứ Tư 09/12/2026 -> Chủ nhật cùng tuần là 13/12/2026
        var wedStart = new DateTime(2026, 12, 9, 0, 0, 0, DateTimeKind.Utc);
        Assert.Equal(new DateTime(2026, 12, 13, 16, 59, 59, DateTimeKind.Utc),
            ScoringCalculator.GetWeeklyLogDeadlineUtc(wedStart, 1));

        // Chủ nhật 06/12/2026 -> Chủ nhật cùng ngày 06/12/2026
        var sunStart = new DateTime(2026, 12, 6, 0, 0, 0, DateTimeKind.Utc);
        Assert.Equal(new DateTime(2026, 12, 6, 16, 59, 59, DateTimeKind.Utc),
            ScoringCalculator.GetWeeklyLogDeadlineUtc(sunStart, 1));
    }

    [Theory]
    [InlineData(6, 8, 80, false)]
    [InlineData(7, 8, 80, true)]
    [InlineData(8, 10, 80, true)]
    [InlineData(7, 10, 80, false)]
    [InlineData(9, 12, 80, false)]
    [InlineData(10, 12, 80, true)]
    [InlineData(0, 0, 80, true)]
    public void MeetsMinimumLogPercentage_checks_80_percent_threshold_BR12_BR23(int submitted, int total, int minPct, bool expected)
    {
        Assert.Equal(expected, ScoringCalculator.MeetsMinimumLogPercentage(submitted, total, minPct));
    }
}
