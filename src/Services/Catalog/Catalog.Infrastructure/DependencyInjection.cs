using Catalog.Application.Abstractions;
using Catalog.Infrastructure.Caching;
using Catalog.Infrastructure.Exceptions;
using Catalog.Infrastructure.Identity;
using Catalog.Infrastructure.Messaging;
using Catalog.Infrastructure.Persistence;
using Catalog.Infrastructure.Persistence.Repositories;
using Microting.EntityFrameworkCore.MySql.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace Catalog.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddCatalogInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("CatalogDb")
            ?? throw new InvalidOperationException("ConnectionStrings:CatalogDb is required.");

        services.AddScoped<OutboxInterceptor>();
        services.AddDbContext<CatalogDbContext>((provider, options) =>
        {
            options.UseMySql(connectionString, new MySqlServerVersion(new Version(8, 4, 0)), mysql =>
            {
                mysql.EnableRetryOnFailure(5, TimeSpan.FromSeconds(3), null);
                mysql.MigrationsAssembly(typeof(CatalogDbContext).Assembly.FullName);
            });
            options.AddInterceptors(provider.GetRequiredService<OutboxInterceptor>());
        });

        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<ProductReadStore>();
        services.AddScoped<IProductReadStore, CachingProductReadStore>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<IAttributeDefinitionRepository, AttributeDefinitionRepository>();
        services.AddScoped<IStockReservationRepository, StockReservationRepository>();
        services.AddScoped<IInventoryStore, InventoryStore>();
        services.AddScoped<ITransactionRunner, EfTransactionRunner>();
        services.AddScoped<IOutboxWriter, OutboxWriter>();
        services.AddSingleton<IIntegrationEventMapper, IntegrationEventMapper>();
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IExceptionTranslator, ExceptionTranslator>();

        var redis = configuration.GetConnectionString("Redis") ?? "localhost:6379,abortConnect=false";
        if (!redis.Contains("abortConnect", StringComparison.OrdinalIgnoreCase))
            redis += ",abortConnect=false";

        services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(redis));
        services.AddSingleton<ICacheService, RedisCacheService>();
        services.AddScoped<ICacheInvalidator, CacheInvalidator>();

        services.Configure<RabbitOptions>(configuration.GetSection(RabbitOptions.Section));
        services.AddSingleton<IEventBus, RabbitMqEventBus>();
        services.AddHostedService<OutboxProcessor>();
        return services;
    }
}
