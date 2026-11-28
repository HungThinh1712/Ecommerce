using System.Diagnostics;
using Catalog.Infrastructure.Exceptions;
using Microsoft.AspNetCore.Mvc;
using Serilog.Context;

namespace Catalog.Api.Middleware;

public sealed class CorrelationIdMiddleware
{
    public const string HeaderName = "X-Correlation-ID";
    private readonly RequestDelegate _next;

    public CorrelationIdMiddleware(RequestDelegate next) => _next = next;

    public async Task Invoke(HttpContext context)
    {
        var correlationId = context.Request.Headers[HeaderName].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(correlationId))
            correlationId = Activity.Current?.Id ?? Guid.NewGuid().ToString("N");

        context.Items[HeaderName] = correlationId;
        context.Response.Headers[HeaderName] = correlationId;
        using (LogContext.PushProperty("CorrelationId", correlationId))
            await _next(context);
    }
}

public sealed class ProblemDetailsMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IExceptionTranslator _translator;
    private readonly ILogger<ProblemDetailsMiddleware> _logger;

    public ProblemDetailsMiddleware(RequestDelegate next, IExceptionTranslator translator, ILogger<ProblemDetailsMiddleware> logger)
    {
        _next = next;
        _translator = translator;
        _logger = logger;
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

            var translated = _translator.Translate(ex);
            if (translated is null)
            {
                _logger.LogError(ex, "Unhandled request failure");
                translated = new TranslatedException(StatusCodes.Status500InternalServerError, "An unexpected error occurred.", "server_error", null);
            }

            var problem = new ProblemDetails
            {
                Status = translated.Status,
                Title = translated.Title,
                Type = $"https://httpstatuses.com/{translated.Status}",
                Detail = translated.Status >= 500 ? "An unexpected error occurred." : translated.Title
            };
            problem.Extensions["code"] = translated.Code;
            problem.Extensions["correlationId"] = context.Items[CorrelationIdMiddleware.HeaderName]?.ToString();
            if (translated.Errors is not null)
                problem.Extensions["errors"] = translated.Errors;

            context.Response.StatusCode = translated.Status;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsJsonAsync(problem);
        }
    }
}
