using Internship.Domain.Enums;

namespace Internship.Application.Abstractions;

public interface ICurrentUserService
{
    Guid? UserId { get; }
    string? Email { get; }
    Role? Role { get; }
    bool IsAuthenticated { get; }
    Guid GetRequiredUserId();
}
