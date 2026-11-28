using Ecommerce.Http;
using Ordering.Application.Abstractions;
using Ordering.Application.Orders;
using Ordering.Domain.Orders;

namespace Ordering.Api.Orders;

public sealed class OrderingProblemTranslator : IApiProblemTranslator
{
    public ApiProblem? Translate(Exception exception) => exception switch
    {
        UnauthorizedAccessException => new ApiProblem(StatusCodes.Status401Unauthorized, exception.Message, "unauthorized", null),
        OrderNotFoundException => new ApiProblem(StatusCodes.Status404NotFound, exception.Message, "not_found", null),
        OrderRejectedException => new ApiProblem(StatusCodes.Status409Conflict, exception.Message, "conflict", null),
        OrderRuleException rule => new ApiProblem(StatusCodes.Status422UnprocessableEntity, rule.Message, rule.Code, null),
        CatalogRejectedException rejected => TranslateCatalog(rejected),
        _ => null
    };

    private static ApiProblem TranslateCatalog(CatalogRejectedException rejected)
    {
        var status = rejected.StatusCode is StatusCodes.Status404NotFound or StatusCodes.Status409Conflict
            ? rejected.StatusCode
            : StatusCodes.Status502BadGateway;
        var code = status switch
        {
            StatusCodes.Status404NotFound => "not_found",
            StatusCodes.Status409Conflict => "conflict",
            _ => "bad_gateway"
        };
        return new ApiProblem(status, rejected.Message, code, null);
    }
}
