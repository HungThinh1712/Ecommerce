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

public static class IdentitySeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var configuration = services.GetRequiredService<IConfiguration>();
        if (!configuration.GetValue("Seed:Enabled", false))
            return;

        var emailValue = configuration["Seed:AdminEmail"] ?? "admin@jewelry.local";
        var password = configuration["Seed:AdminPassword"];
        if (string.IsNullOrWhiteSpace(password))
            return;

        var db = services.GetRequiredService<IdentityDbContext>();
        var email = new EmailAddress(emailValue);
        if (await db.Users.AnyAsync(user => user.Email == email, cancellationToken))
            return;

        var hasher = services.GetRequiredService<IPasswordHasher>();
        var admin = User.Register(email, hasher.Hash(password), "Platform Admin", UserRole.Admin, DateTime.UtcNow);
        db.Users.Add(admin);
        await db.SaveChangesAsync(cancellationToken);
    }
}
