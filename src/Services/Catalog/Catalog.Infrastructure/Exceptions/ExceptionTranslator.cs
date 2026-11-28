using Catalog.Application.Abstractions;
using Catalog.Application.Common;
using Catalog.Domain.Common;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MySqlConnector;
using Catalog.Domain.Constants;

namespace Catalog.Infrastructure.Exceptions;

public sealed class ExceptionTranslator : IExceptionTranslator
{
    private readonly ILogger<ExceptionTranslator> _logger;

    public ExceptionTranslator(ILogger<ExceptionTranslator> logger) => _logger = logger;

    public TranslatedException? Translate(Exception exception)
    {
        if (exception is Catalog.Application.Common.CommitAndThrowException commit)
            return Translate(commit.Failure);

        switch (exception)
        {
            case AppException app:
                return new TranslatedException(app.StatusCode, app.Message, app.Code, app.Errors);
            case ValidationException validation:
                var errors = validation.Errors
                    .GroupBy(error => error.PropertyName)
                    .ToDictionary(group => group.Key, group => group.Select(error => error.ErrorMessage).Distinct().ToArray());
                return new TranslatedException(400, "One or more validation errors occurred.", CatalogErrors.Validation, errors);
            case DbUpdateConcurrencyException:
                return new TranslatedException(412, "The resource was updated by someone else. Reload it and retry.", CatalogErrors.PreconditionFailed, null);
            case DbUpdateException db when db.InnerException is MySqlException { Number: 1062 }:
                return new TranslatedException(409, "A unique value is already in use.", CatalogErrors.Conflict, null);
            default:
                _logger.LogError(exception, "Unhandled exception");
                return null;
        }
    }
}
