namespace Internship.Application.Abstractions;

public interface INotificationEmailSender
{
    Task SendAsync(string recipientEmail, string subject, string body, CancellationToken ct = default);
}
