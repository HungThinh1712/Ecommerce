using FluentValidation;
using MediatR;
using Reporting.Application.Abstractions;
using Reporting.Domain.Projections;

namespace Reporting.Application.Reports;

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
