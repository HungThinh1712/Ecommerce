using System.Diagnostics;
using FluentValidation;
using Serilog.Context;

namespace Ecommerce.Http;

public sealed class ApiProblemMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ApiProblemMiddleware> _logger;
    private readonly IApiProblemTranslator _translator;
    private readonly ApiService _service;

    public ApiProblemMiddleware(RequestDelegate next, ILogger<ApiProblemMiddleware> logger, IApiProblemTranslator translator, ApiService service)
    {
        _next = next;
        _logger = logger;
        _translator = translator;
        _service = service;
    }

    public async Task Invoke(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            if (context.Response.HasStarted)
                throw;

            var problem = ApiProblemCatalog.From(ex, _translator, _service);
            if (problem.Code == _service.Code(ApiService.Unexpected))
                _logger.LogError(ex, "Unhandled request failure");

            var extensions = new Dictionary<string, object?>
            {
                ["service"] = _service.Name,
                ["code"] = problem.Code,
                ["correlationId"] = context.Items[CorrelationIdMiddleware.HeaderName]?.ToString()
            };
            if (problem.Errors is not null)
                extensions["errors"] = problem.Errors;

            context.Response.StatusCode = problem.Status;
            await Results.Problem(
                title: problem.Title,
                statusCode: problem.Status,
                detail: problem.Code == _service.Code(ApiService.Unexpected) ? "An unexpected error occurred." : problem.Title,
                extensions: extensions).ExecuteAsync(context);
        }
    }
}
