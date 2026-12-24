using System.Globalization;
using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using Internship.Application.Abstractions;
using Internship.Domain.Enums;
using Internship.Domain.Exceptions;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Internship.Api.Services;

public sealed record ForgotPasswordRequest(string Identifier);
public sealed record ResetPasswordRequest(string Token, string NewPassword);

public sealed class PasswordResetOptions
{
    public string Host { get; set; } = "";
    public int Port { get; set; } = 587;
    public bool EnableTls { get; set; } = true;
    public string Sender { get; set; } = "";
    public string? Username { get; set; }
    public string? Password { get; set; }
    public string FrontendOrigin { get; set; } = "";
}

public sealed class PasswordResetService(
    IAppDbContext db,
    IPasswordHasher hasher,
    IDataProtectionProvider protection,
    IOptions<PasswordResetOptions> configured,
    TimeProvider clock,
    ILogger<PasswordResetService> logger)
{
    private static readonly TimeSpan TokenLifetime = TimeSpan.FromMinutes(20);
    private readonly ITimeLimitedDataProtector protector =
        protection.CreateProtector("Internship.PasswordReset.v1").ToTimeLimitedDataProtector();
    private readonly PasswordResetOptions options = configured.Value;

    public bool CanSend => !string.IsNullOrWhiteSpace(options.Host) && options.Port is > 0 and <= 65535 &&
        MailAddress.TryCreate(options.Sender, out _) && Uri.TryCreate(options.FrontendOrigin, UriKind.Absolute, out var origin) &&
        (origin.Scheme == Uri.UriSchemeHttps || (origin.Scheme == Uri.UriSchemeHttp && origin.IsLoopback)) &&
        origin.AbsolutePath == "/" && string.IsNullOrEmpty(origin.UserInfo + origin.Query + origin.Fragment);

    public async Task RequestAsync(ForgotPasswordRequest request, CancellationToken ct)
    {
        var identifier = request.Identifier?.Trim().ToLowerInvariant();
        if (identifier is not { Length: > 0 and <= 200 })
            throw new BadRequestException("Nhập tài khoản hoặc email hợp lệ");
        var user = await db.Users.AsNoTracking().Where(u => u.Status == UserStatus.Active &&
            (u.Email == identifier || u.Username == identifier))
            .Select(u => new { u.Id, u.Email, u.UpdatedAt }).FirstOrDefaultAsync(ct);
        if (user is null || !MailAddress.TryCreate(user.Email, out var recipient)) return;

        var revision = user.UpdatedAt?.Ticks ?? 0;
        var token = protector.Protect(FormattableString.Invariant($"{user.Id:D}:{revision}"), TokenLifetime);
        var url = options.FrontendOrigin.TrimEnd('/') + "/dat-lai-mat-khau?token=" + Uri.EscapeDataString(token);
        using var message = new MailMessage(new MailAddress(options.Sender), recipient)
        {
            Subject = "Đặt lại mật khẩu Thực tập số",
            Body = $"Mở liên kết sau để đặt lại mật khẩu trong 20 phút:\n{url}\n\nNếu bạn không yêu cầu, hãy bỏ qua thư này."
        };
        using var client = new SmtpClient(options.Host, options.Port) { EnableSsl = options.EnableTls };
        if (!string.IsNullOrWhiteSpace(options.Username))
            client.Credentials = new NetworkCredential(options.Username, options.Password);
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(TimeSpan.FromSeconds(10));
        try
        {
            await client.SendMailAsync(message, deadline.Token);
        }
        catch (Exception error) when (!ct.IsCancellationRequested && error is SmtpException or OperationCanceledException)
        {
            logger.LogWarning("Không gửi được thư đặt lại mật khẩu qua SMTP ({ErrorType})", error.GetType().Name);
        }
    }

    public async Task ResetAsync(ResetPasswordRequest request, CancellationToken ct)
    {
        if (request.NewPassword is not { Length: >= 8 and <= 128 })
            throw new BadRequestException("Mật khẩu mới phải có từ 8 đến 128 ký tự");
        if (request.Token is not { Length: > 0 and <= 2048 })
            throw InvalidLink();

        string[] claims;
        try { claims = protector.Unprotect(request.Token).Split(':'); }
        catch (CryptographicException) { throw InvalidLink(); }

        if (claims.Length != 2 || !Guid.TryParseExact(claims[0], "D", out var id) ||
            !long.TryParse(claims[1], NumberStyles.None, CultureInfo.InvariantCulture, out var revision))
            throw InvalidLink();

        var user = await db.Users.SingleOrDefaultAsync(u => u.Id == id && u.Status == UserStatus.Active, ct);
        if (user is null || (user.UpdatedAt?.Ticks ?? 0) != revision) throw InvalidLink();

        user.PasswordHash = hasher.Hash(request.NewPassword);
        user.FailedLoginCount = 0;
        user.LockoutEndUtc = null;
        user.MarkCredentialsChanged(clock.GetUtcNow().UtcDateTime);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { throw InvalidLink(); }
    }

    private static BadRequestException InvalidLink() => new("Liên kết đặt lại mật khẩu không hợp lệ hoặc đã hết hạn");
}
