using Identity.Application.Abstractions;
using Identity.Domain.Enums;
using Identity.Domain.Identity;
using Identity.Domain.ValueObjects;
using Identity.Infrastructure.Identity;
using Identity.Infrastructure.Persistence;
using Microting.EntityFrameworkCore.MySql.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Identity.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddIdentityInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("IdentityDb")
            ?? throw new InvalidOperationException("ConnectionStrings:IdentityDb is required.");

        services.AddDbContext<IdentityDbContext>(options =>
        {
            options.UseMySql(connectionString, new MySqlServerVersion(new Version(8, 4, 0)), mysql =>
            {
                mysql.EnableRetryOnFailure(5, TimeSpan.FromSeconds(3), null);
                mysql.MigrationsAssembly(typeof(IdentityDbContext).Assembly.FullName);
            });
        });

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<ITransactionRunner, EfTransactionRunner>();
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IPasswordHasher, IdentityPasswordHasher>();
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.Section));
        services.AddSingleton<IAuthSettings>(provider => provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<JwtOptions>>().Value);
        return services;
    }
}
