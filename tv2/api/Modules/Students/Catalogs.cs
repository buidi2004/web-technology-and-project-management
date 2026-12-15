using System.Text.Json;
using Internship.SharedContracts;

namespace Internship.Modules.Students;

public sealed record CatalogItem(string Code, string Label);
public sealed record CityCatalogItem(string Code, string Label, string ProvinceCode);
public sealed class ModuleError(int status, string code, string message, object? details = null) : Exception(message)
{
    public int Status { get; } = status;
    public string Code { get; } = code;
    public object? Details { get; } = details;
    public static ModuleError Invalid(string message) => new(400, "VALIDATION_ERROR", message);
    public static ModuleError Missing() => new(404, "NOT_FOUND", "Không tìm thấy dữ liệu.");
    public static ModuleError Version() => new(409, "VERSION_CONFLICT", "Dữ liệu đã thay đổi. Hãy tải lại trước khi tiếp tục.");
}
public sealed class Catalogs
{
    public IReadOnlyDictionary<string, CatalogItem[]> All { get; }
    public CityCatalogItem[] Cities { get; }
    public Catalogs()
    {
        All = new[] { "majors", "skills", "provinces" }.ToDictionary(x => x,
            x => JsonSerializer.Deserialize<CatalogItem[]>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "catalogs", x + ".json")),
                new JsonSerializerOptions(JsonSerializerDefaults.Web))!);
        Cities = JsonSerializer.Deserialize<CityCatalogItem[]>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "catalogs", "cities.json")),
            new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
    }
    public bool Has(string group, string code) => All[group].Any(x => x.Code == code);
    // Validation is owned by StudentProfileValidator; normalize only after it succeeds.
    public static StudentProfileInput Normalize(StudentProfileInput input)
    {
        var skills = input.SkillCodes.Distinct().Order().ToArray();
        var provinces = input.PreferredProvinceCodes.Distinct().Order().ToArray();
        var modes = input.PreferredWorkModes.Distinct().Order().ToArray();
        return input with { FullName = input.FullName.Trim(), Bio = input.Bio.Trim(), SkillCodes = skills, PreferredProvinceCodes = provinces, PreferredWorkModes = modes,
            YearOfStudyOther = input.YearOfStudy == 0 && !string.IsNullOrWhiteSpace(input.YearOfStudyOther) ? input.YearOfStudyOther.Trim() : null,
            PreferredLocations = input.PreferredLocations?.GroupBy(x => x.ProvinceCode).OrderBy(x => x.Key)
                .Select(group => new PreferredLocationInput(group.Key, group.SelectMany(x => x.CityCodes).Distinct().Order().ToArray())).ToArray() };
    }
}
