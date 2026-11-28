using FluentValidation;
using MediatR;
using Reporting.Application.Abstractions;
using Reporting.Domain.Projections;

namespace Reporting.Application.Reports;

public sealed class GetOrderReportQueryHandler : IRequestHandler<GetOrderReportQuery, IReadOnlyList<OrderRow>>
{
    private readonly IReportReader _reader;

    public GetOrderReportQueryHandler(IReportReader reader) => _reader = reader;

    public Task<IReadOnlyList<OrderRow>> Handle(GetOrderReportQuery query, CancellationToken cancellationToken) =>
        _reader.OrdersAsync(query.FromUtc, query.ToUtc, query.Status, cancellationToken);
}
