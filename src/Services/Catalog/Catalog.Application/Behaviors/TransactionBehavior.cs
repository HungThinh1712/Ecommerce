using Catalog.Application.Abstractions;
using Catalog.Application.Common;
using Catalog.Domain.Catalog;
using Catalog.Domain.Common;
using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Catalog.Application.Behaviors;

public sealed class TransactionBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly ITransactionRunner _runner;
    private readonly ICacheInvalidator _invalidator;
    private readonly CacheInvalidationBuffer _buffer;

    public TransactionBehavior(ITransactionRunner runner, ICacheInvalidator invalidator, CacheInvalidationBuffer buffer)
    {
        _runner = runner;
        _invalidator = invalidator;
        _buffer = buffer;
    }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        if (request is not ICommand<TResponse>)
            return await next();

        var response = await _runner.ExecuteAsync(_ => next(), cancellationToken);
        await _invalidator.FlushAsync(_buffer, cancellationToken);
        return response;
    }
}
