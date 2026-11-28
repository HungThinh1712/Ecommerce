using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Reporting.Application.Abstractions;
using Reporting.Infrastructure.Messaging;
using Reporting.Infrastructure.Persistence;

namespace Reporting.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddReportingInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("ReportingDb")
            ?? throw new InvalidOperationException("ConnectionStrings:ReportingDb is required.");
        services.AddDbContext<ReportingDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IEventProjection, ReportingProjection>();
        services.AddScoped<IReportReader, ReportReader>();
        services.Configure<RabbitOptions>(configuration.GetSection(RabbitOptions.Section));
        services.AddHostedService<ReportingEventConsumer>();
        return services;
    }
}
