using System.Security.Claims;
using Internship.Application.Abstractions;
using Internship.Domain.Enums;
using Microsoft.AspNetCore.Http;

namespace Internship.Infrastructure.Services;

public sealed class CurrentUserService(IHttpContextAccessor accessor) : ICurrentUserService
{
    private ClaimsPrincipal? Principal => accessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public Guid? UserId =>
        Guid.TryParse(Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : null;

    public string? Email => Principal?.FindFirst(ClaimTypes.Email)?.Value;

    public Role? Role =>
        Enum.TryParse<Role>(Principal?.FindFirst(ClaimTypes.Role)?.Value, out var r) ? r : null;

    public Guid GetRequiredUserId() =>
        UserId ?? throw new UnauthorizedAccessException("Bạn cần đăng nhập để thực hiện thao tác này");
}
