using Internship.Applications;
using static Internship.Applications.ApplicationStatus;

namespace TV4.Tests;

public class PolicyTests
{
    [Theory]
    [InlineData(true, SUBMITTED, VIEWED, REJECTED)]
    [InlineData(true, VIEWED, SHORTLISTED, INTERVIEW, ACCEPTED, REJECTED)]
    [InlineData(true, SHORTLISTED, INTERVIEW, ACCEPTED, REJECTED)]
    [InlineData(true, INTERVIEW, ACCEPTED, REJECTED)]
    [InlineData(true, ACCEPTED, REJECTED)]
    [InlineData(true, CONFIRMED)]
    [InlineData(false, SUBMITTED, WITHDRAWN)]
    [InlineData(false, VIEWED, WITHDRAWN)]
    [InlineData(false, SHORTLISTED, WITHDRAWN)]
    [InlineData(false, INTERVIEW, WITHDRAWN)]
    [InlineData(false, ACCEPTED, CONFIRMED, DECLINED)]
    [InlineData(false, CONFIRMED, CANCELLED)]
    public void ExactEdges(bool employer, ApplicationStatus from, params ApplicationStatus[] allowed)
    {
        foreach (var target in Enum.GetValues<ApplicationStatus>())
            Assert.Equal(allowed.Contains(target), ApplicationPolicy.CanMove(employer, from, target));
    }

    [Theory]
    [InlineData(REJECTED)]
    [InlineData(DECLINED)]
    [InlineData(CANCELLED)]
    [InlineData(WITHDRAWN)]
    public void TerminalCannotTransitionOrReleaseCv(ApplicationStatus from)
    {
        Assert.False(ApplicationPolicy.EmployerCanDownload(from));
        foreach (var target in Enum.GetValues<ApplicationStatus>())
            foreach (var employer in new[] { true, false })
                Assert.False(ApplicationPolicy.CanMove(employer, from, target));
    }
}
