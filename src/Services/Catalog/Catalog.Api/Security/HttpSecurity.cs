using Catalog.Application.Abstractions;

namespace Catalog.Api.Security;

public sealed class HttpCurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _accessor;

    public HttpCurrentUser(IHttpContextAccessor accessor) => _accessor = accessor;

    public Guid? UserId
    {
        get
        {
            var value = _accessor.HttpContext?.User.FindFirst("sub")?.Value;
            return Guid.TryParse(value, out var id) ? id : null;
        }
    }

    public bool CanViewUnpublished =>
        _accessor.HttpContext?.User.Claims.Any(claim =>
            claim.Type == "role" && claim.Value is "Admin" or "ProductManager" or "InventoryManager" or "Viewer") == true;

    public bool HasPermission(string permission) =>
        _accessor.HttpContext?.User.HasClaim("permission", permission) == true;
}
