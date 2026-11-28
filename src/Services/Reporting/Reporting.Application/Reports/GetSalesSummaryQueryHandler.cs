using FluentValidation;
using MediatR;
using Reporting.Application.Abstractions;
using Reporting.Domain.Projections;

namespace Reporting.Application.Reports;

public sealed class GetSalesSummaryQueryHandler : IRequestHandler<GetSalesSummaryQuery, IReadOnlyList<SalesCurrencyTotal>>
{
    private readonly IReportReader _reader;

    public GetSalesSummaryQueryHandler(IReportReader reader) => _reader = reader;

    public Task<IReadOnlyList<SalesCurrencyTotal>> Handle(GetSalesSummaryQuery query, CancellationToken cancellationToken) =>
        _reader.SalesAsync(query.FromUtc, query.ToUtc, cancellationToken);
}
