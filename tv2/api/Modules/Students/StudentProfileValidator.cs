using FluentValidation;
using Internship.SharedContracts;

namespace Internship.Modules.Students;

public sealed class StudentProfileValidator : AbstractValidator<StudentProfileInput>
{
    public StudentProfileValidator(Catalogs catalogs)
    {
        RuleLevelCascadeMode = CascadeMode.Stop;
        RuleFor(x => x.FullName).NotNull().WithMessage("Vui lòng nhập họ tên.")
            .Must(value => value.Trim().Length is >= 1 and <= 100).WithMessage("Họ tên phải có từ 1 đến 100 ký tự.");
        RuleFor(x => x.MajorCode).NotNull().Must(code => catalogs.Has("majors", code)).WithMessage("Chuyên ngành không hợp lệ.");
        RuleFor(x => x.YearOfStudy).InclusiveBetween(0, 8).WithMessage("Chọn năm học hoặc Khác.");
        RuleFor(x => x.YearOfStudyOther).MaximumLength(100).WithMessage("Thông tin năm học khác không được vượt quá 100 ký tự.");
        RuleFor(x => x.Bio).NotNull().MaximumLength(2000).WithMessage("Giới thiệu không được vượt quá 2000 ký tự.");
        RuleFor(x => x.ExpectedVersion).GreaterThanOrEqualTo(0).WithMessage("Phiên bản hồ sơ không hợp lệ.");
        RuleFor(x => x.PreferredDurationWeeks).Must(weeks => weeks is null or >= 1 and <= 52).WithMessage("Thời lượng phải từ 1 đến 52 tuần.");
        RuleFor(x => x.SkillCodes).NotNull()
            .Must(codes => codes.Distinct().Count() <= 50 && codes.All(code => catalogs.Has("skills", code)))
            .WithMessage("Danh mục không hợp lệ hoặc vượt quá 50 kỹ năng.");
        RuleFor(x => x.PreferredProvinceCodes).NotNull()
            .Must(codes => codes.Length <= 100 && codes.All(code => catalogs.Has("provinces", code))).WithMessage("Địa điểm ưu tiên không hợp lệ.");
        RuleFor(x => x.PreferredLocations).Must((input, locations) => locations is null ||
            (locations.Length <= 34 && input.PreferredProvinceCodes is not null &&
             locations.All(location => location is not null && location.CityCodes is not null && location.CityCodes.Length <= 50 &&
                 catalogs.Has("provinces", location.ProvinceCode) && location.CityCodes.All(code =>
                     catalogs.Cities.Any(city => city.Code == code && city.ProvinceCode == location.ProvinceCode))) &&
             locations.Select(location => location.ProvinceCode).ToHashSet().SetEquals(input.PreferredProvinceCodes)))
            .WithMessage("Thành phố/khu vực phải thuộc tỉnh đã chọn và khớp danh sách địa điểm ưu tiên.");
        RuleFor(x => x.PreferredWorkModes).NotNull()
            .Must(modes => modes.All(mode => Enum.IsDefined(mode))).WithMessage("Hình thức làm việc không hợp lệ.");
    }
}
