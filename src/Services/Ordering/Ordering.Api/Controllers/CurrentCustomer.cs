using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ordering.Application.Orders;

namespace Ordering.Api.Controllers;

public static class CurrentCustomer
{
    public static Guid Require(ClaimsPrincipal user)
    {
        var value = user.FindFirst("sub")?.Value;
        if (!Guid.TryParse(value, out var customerId) || customerId == Guid.Empty)
            throw new UnauthorizedAccessException("A customer identity is required.");
        return customerId;
    }

    public static bool CanRead(ClaimsPrincipal user, Guid customerId) =>
        user.IsInRole("Admin") || user.IsInRole("InventoryManager") || user.IsInRole("ProductManager") || Require(user) == customerId;
}
