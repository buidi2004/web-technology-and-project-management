using FluentValidation;
using Internship.SharedContracts;

namespace Internship.Modules.Students;
public sealed class CvMetadataValidator : AbstractValidator<CvMetadataInput>
{
    public CvMetadataValidator()
    {
        RuleFor(x => x.DisplayName).MaximumLength(100).WithMessage("Tên hiển thị tối đa 100 ký tự.");
        RuleFor(x => x.PrivateNote).MaximumLength(1000).WithMessage("Ghi chú riêng tối đa 1000 ký tự.");
        RuleFor(x => x.ExpectedVersion).GreaterThan(0).WithMessage("Phiên bản hồ sơ không hợp lệ.");
    }
}
