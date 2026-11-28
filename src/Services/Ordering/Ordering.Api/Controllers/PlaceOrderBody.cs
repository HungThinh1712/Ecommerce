using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ordering.Application.Orders;

namespace Ordering.Api.Controllers;

public sealed record PlaceOrderBody(IReadOnlyList<OrderLineRequest> Lines);
