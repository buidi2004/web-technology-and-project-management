namespace Internship.Application.Common.Options;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "internship-api";
    public string Audience { get; set; } = "internship-clients";
    public string Key { get; set; } = string.Empty;
    public int ExpiryDays { get; set; } = 7;
}
