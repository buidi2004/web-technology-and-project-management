namespace Internship.Infrastructure.Email;

public sealed class GmailSmtpOptions
{
    public const string SectionName = "Gmail";

    public string Address { get; set; } = string.Empty;
    public string AppPassword { get; set; } = string.Empty;
    public string FromName { get; set; } = "Hệ thống Quản lý Thực tập";

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(Address) && !string.IsNullOrWhiteSpace(AppPassword);
}
