using Internship.Domain.Entities;

namespace Internship.Application.Abstractions;

public sealed record JwtToken(string AccessToken, DateTime ExpiresAt);

public interface IJwtService
{
    JwtToken Create(User user);
}
