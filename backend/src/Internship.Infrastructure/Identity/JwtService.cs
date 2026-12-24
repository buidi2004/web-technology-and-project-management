using System.Security.Claims;
using System.Text;
using Internship.Application.Abstractions;
using Internship.Application.Common.Options;
using Internship.Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Internship.Infrastructure.Identity;

public sealed class JwtService : IJwtService
{
    public const string SessionRevisionClaim = "session_revision";

    public static string SessionRevision(DateTime? updatedAt) =>
        (updatedAt?.Ticks ?? 0).ToString(System.Globalization.CultureInfo.InvariantCulture);
    private static readonly JsonWebTokenHandler Handler = new();

    private readonly JwtOptions _settings;
    private readonly SigningCredentials _credentials;
    private readonly TimeProvider _timeProvider;

    public JwtService(IOptions<JwtOptions> options, TimeProvider timeProvider)
    {
        _settings = options.Value;
        _timeProvider = timeProvider;

        // Kiểm tra một lần lúc khởi động thay vì mỗi lần đăng nhập.
        if (string.IsNullOrWhiteSpace(_settings.Key) || Encoding.UTF8.GetByteCount(_settings.Key) < 32)
        {
            throw new InvalidOperationException(
                "Cấu hình Jwt:Key phải có ít nhất 32 byte (256-bit) để ký HMAC-SHA256.");
        }

        _credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.Key)),
            SecurityAlgorithms.HmacSha256);
    }

    public JwtToken Create(User user)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var expiresAt = now.AddDays(_settings.ExpiryDays);

        var token = Handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = _settings.Issuer,
            Audience = _settings.Audience,
            NotBefore = now,
            Expires = expiresAt,
            Subject = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role.ToString()),
                new Claim("fullName", user.FullName),
                new Claim(SessionRevisionClaim, SessionRevision(user.UpdatedAt))
            ]),
            SigningCredentials = _credentials
        });

        return new JwtToken(token, expiresAt);
    }
}
