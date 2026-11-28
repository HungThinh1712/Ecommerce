using FluentValidation;
using MediatR;
using Reporting.Application.Abstractions;
using Reporting.Domain.Projections;

namespace Reporting.Application.Reports;

public sealed record GetInventoryReportQuery : IQuery<IReadOnlyList<InventoryRow>>;
