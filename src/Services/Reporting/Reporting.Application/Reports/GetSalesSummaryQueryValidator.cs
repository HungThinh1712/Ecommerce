using FluentValidation;
using MediatR;
using Reporting.Application.Abstractions;
using Reporting.Domain.Projections;

namespace Reporting.Application.Reports;

public sealed class GetSalesSummaryQueryValidator : AbstractValidator<GetSalesSummaryQuery>
{
    public GetSalesSummaryQueryValidator()
    {
        RuleFor(query => query.ToUtc).GreaterThan(query => query.FromUtc)
            .WithMessage("The sales window must start before it ends.");
        RuleFor(query => query).Must(query => query.ToUtc - query.FromUtc <= TimeSpan.FromDays(366))
            .WithMessage("The sales window cannot exceed 366 days.");
    }
}
