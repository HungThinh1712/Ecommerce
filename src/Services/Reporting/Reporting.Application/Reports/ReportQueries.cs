using FluentValidation;
using MediatR;
using Reporting.Application.Abstractions;
using Reporting.Domain.Projections;

namespace Reporting.Application.Reports;

public interface IQuery<out TResponse> : IRequest<TResponse>;

public sealed record GetSalesSummaryQuery(DateTime FromUtc, DateTime ToUtc) : IQuery<IReadOnlyList<SalesCurrencyTotal>>;

public sealed class GetSalesSummaryQueryValidator : AbstractValidator<GetSalesSummaryQuery>
{
    public GetSalesSummaryQueryValidator()
    {
        RuleFor(query => query.ToUtc).GreaterThan(query => query.FromUtc);
        RuleFor(query => query).Must(query => query.ToUtc - query.FromUtc <= TimeSpan.FromDays(366))
            .WithMessage("The sales window cannot exceed 366 days.");
    }
}

public sealed class GetSalesSummaryQueryHandler : IRequestHandler<GetSalesSummaryQuery, IReadOnlyList<SalesCurrencyTotal>>
{
    private readonly IReportReader _reader;

    public GetSalesSummaryQueryHandler(IReportReader reader) => _reader = reader;

    public Task<IReadOnlyList<SalesCurrencyTotal>> Handle(GetSalesSummaryQuery query, CancellationToken cancellationToken) =>
        _reader.SalesAsync(query.FromUtc, query.ToUtc, cancellationToken);
}

public sealed record GetInventoryReportQuery : IQuery<IReadOnlyList<InventoryRow>>;

public sealed class GetInventoryReportQueryHandler : IRequestHandler<GetInventoryReportQuery, IReadOnlyList<InventoryRow>>
{
    private readonly IReportReader _reader;

    public GetInventoryReportQueryHandler(IReportReader reader) => _reader = reader;

    public Task<IReadOnlyList<InventoryRow>> Handle(GetInventoryReportQuery query, CancellationToken cancellationToken) =>
        _reader.InventoryAsync(cancellationToken);
}

public sealed record GetOrderReportQuery(DateTime? FromUtc, DateTime? ToUtc, string? Status) : IQuery<IReadOnlyList<OrderRow>>;

public sealed class GetOrderReportQueryValidator : AbstractValidator<GetOrderReportQuery>
{
    private static readonly string[] Statuses = ["Placed", "Confirmed", "Cancelled"];

    public GetOrderReportQueryValidator()
    {
        RuleFor(query => query.Status).Must(status => status is null || Statuses.Contains(status))
            .WithMessage("Status must be Placed, Confirmed, or Cancelled.");
        RuleFor(query => query).Must(query => query.FromUtc is null || query.ToUtc is null || query.FromUtc < query.ToUtc)
            .WithMessage("The order window must start before it ends.");
    }
}

public sealed class GetOrderReportQueryHandler : IRequestHandler<GetOrderReportQuery, IReadOnlyList<OrderRow>>
{
    private readonly IReportReader _reader;

    public GetOrderReportQueryHandler(IReportReader reader) => _reader = reader;

    public Task<IReadOnlyList<OrderRow>> Handle(GetOrderReportQuery query, CancellationToken cancellationToken) =>
        _reader.OrdersAsync(query.FromUtc, query.ToUtc, query.Status, cancellationToken);
}
