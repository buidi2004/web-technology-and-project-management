using FluentValidation;
using static Internship.Applications.ApplicationStatus;

namespace Internship.Applications;

public static class ApplicationPolicy
{
    public static bool Available(PostEligibility? post) =>
        post is { OwnerStatus: "ACTIVE", EmployerStatus: "VERIFIED", PostStatus: "APPROVED" or "CLOSED" };

    public static bool EmployerCanDownload(ApplicationStatus status) =>
        status is SUBMITTED or VIEWED or SHORTLISTED or INTERVIEW or ACCEPTED or CONFIRMED;

    public static bool CanMove(bool employer, ApplicationStatus from, ApplicationStatus to) =>
        (employer, from, to) switch
        {
            (true, SUBMITTED, VIEWED) => true,
            (true, VIEWED, SHORTLISTED or INTERVIEW or ACCEPTED) => true,
            (true, SHORTLISTED, INTERVIEW or ACCEPTED) => true,
            (true, INTERVIEW, ACCEPTED) => true,
            (true, SUBMITTED or VIEWED or SHORTLISTED or INTERVIEW or ACCEPTED, REJECTED) => true,
            (false, SUBMITTED or VIEWED or SHORTLISTED or INTERVIEW, WITHDRAWN) => true,
            (false, ACCEPTED, CONFIRMED or DECLINED) => true,
            (false, CONFIRMED, CANCELLED) => true,
            _ => false
        };

    internal static ApplicationStatus Parse(string status) =>
        Enum.TryParse<ApplicationStatus>(status, out var value) && Enum.IsDefined(value) && value.ToString() == status
            ? value : throw Fault.Invalid();
}

internal sealed class ApplyValidator : AbstractValidator<ApplyRequest>
{
    public ApplyValidator()
    {
        RuleFor(x => x.CvId).NotEmpty();
        RuleFor(x => x.PostId).NotEmpty();
        RuleFor(x => x.Note).MaximumLength(2000);
    }
}
internal sealed class ChangeValidator : AbstractValidator<StudentRequest>
{
    public ChangeValidator(ApplicationStatus target)
    {
        RuleFor(x => x.ExpectedVersion).GreaterThan(0);
        RuleFor(x => x.Reason).MaximumLength(1000);
        if (target is REJECTED or CANCELLED) RuleFor(x => x.Reason).NotEmpty();
    }
}
internal sealed class Fault(int status, string code) : Exception(code)
{
    public int Status => status;
    public static Fault Invalid() => new(400, "VALIDATION_ERROR");
    public static Fault Missing() => new(404, "NOT_FOUND");
    public static Fault CvMissing() => new(404, "CV_NOT_FOUND");
    public static Fault Conflict(string code) => new(409, code);
    public static Fault Forbidden() => new(403, "FORBIDDEN");
    public static Fault Unauthorized() => new(401, "UNAUTHENTICATED");
}
internal record Actor(Guid Id, bool Employer);
