using FluentValidation;
using MediatR;
using Reporting.Application.Abstractions;
using Reporting.Domain.Projections;

namespace Reporting.Application.Reports;

public sealed class GetInventoryReportQueryHandler : IRequestHandler<GetInventoryReportQuery, IReadOnlyList<InventoryRow>>
{
    private readonly IReportReader _reader;

    public GetInventoryReportQueryHandler(IReportReader reader) => _reader = reader;

    public Task<IReadOnlyList<InventoryRow>> Handle(GetInventoryReportQuery query, CancellationToken cancellationToken) =>
        _reader.InventoryAsync(cancellationToken);
}
