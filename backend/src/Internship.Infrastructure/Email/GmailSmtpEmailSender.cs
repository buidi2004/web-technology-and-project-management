using System.Net;
using System.Net.Mail;
using Internship.Application.Abstractions;
using Microsoft.Extensions.Options;

namespace Internship.Infrastructure.Email;

public sealed class GmailSmtpEmailSender(IOptions<GmailSmtpOptions> options) : INotificationEmailSender
{
    public async Task SendAsync(string recipientEmail, string subject, string body, CancellationToken ct = default)
    {
        var gmail = options.Value;
        if (!gmail.IsConfigured)
            throw new InvalidOperationException("Gmail SMTP requires Gmail:Address and Gmail:AppPassword.");

        using var message = new MailMessage
        {
            From = new MailAddress(gmail.Address, gmail.FromName),
            Subject = subject,
            Body = body,
            IsBodyHtml = false
        };
        message.To.Add(new MailAddress(recipientEmail));

        using var client = new SmtpClient("smtp.gmail.com", 587)
        {
            EnableSsl = true,
            UseDefaultCredentials = false,
            Credentials = new NetworkCredential(gmail.Address, gmail.AppPassword.Replace(" ", string.Empty)),
            DeliveryMethod = SmtpDeliveryMethod.Network,
            Timeout = 15000
        };

        await client.SendMailAsync(message, ct);
    }
}
