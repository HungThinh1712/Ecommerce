using MongoDB.Driver;
using Ordering.Application.Abstractions;
using Ordering.Infrastructure.Catalog;
using Ordering.Infrastructure.Messaging;
using Ordering.Infrastructure.Payment;
using Ordering.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Ordering.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddOrderingInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("OrderingDb")
            ?? throw new InvalidOperationException("ConnectionStrings:OrderingDb is required.");
        var databaseName = configuration["Mongo:Database"] ?? "ordering";
        services.AddSingleton<IMongoClient>(_ => new MongoClient(connectionString));
        services.AddSingleton(provider => provider.GetRequiredService<IMongoClient>().GetDatabase(databaseName));
        services.AddScoped<IOrderRepository, MongoOrderRepository>();
        services.AddScoped<ICatalogProjection, MongoCatalogProjection>();
        services.AddScoped<IInbox, MongoInbox>();

        services.Configure<CatalogOptions>(configuration.GetSection(CatalogOptions.Section));
        services.AddHttpClient<ICatalogCheckout, CatalogCheckoutClient>();
        services.Configure<PaymentOptions>(configuration.GetSection(PaymentOptions.Section));
        services.AddHttpClient<IPaymentClient, PaymentClient>();

        services.Configure<RabbitOptions>(configuration.GetSection(RabbitOptions.Section));
        services.AddSingleton<IOrderEventPublisher, RabbitOrderEventPublisher>();
        services.AddHostedService<OrderEventDispatcher>();
        services.AddHostedService<CatalogEventConsumer>();
        services.AddHostedService<MongoIndexInitializer>();
        return services;
    }
}

public sealed class MongoIndexInitializer : BackgroundService
{
    private readonly IMongoDatabase _database;
    private readonly ILogger<MongoIndexInitializer> _logger;

    public MongoIndexInitializer(IMongoDatabase database, ILogger<MongoIndexInitializer> logger)
    {
        _database = database;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var inbox = _database.GetCollection<InboxDocument>("inbox");
                await inbox.Indexes.CreateOneAsync(
                    new CreateIndexModel<InboxDocument>(Builders<InboxDocument>.IndexKeys.Ascending(document => document.Id), new CreateIndexOptions { Unique = true }),
                    cancellationToken: stoppingToken);
                var products = _database.GetCollection<ProductProjectionDocument>("catalogProducts");
                await products.Indexes.CreateOneAsync(
                    new CreateIndexModel<ProductProjectionDocument>(Builders<ProductProjectionDocument>.IndexKeys.Ascending("Variants.VariantId")),
                    cancellationToken: stoppingToken);
                return;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ordering index setup failed. Retrying.");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }
}
