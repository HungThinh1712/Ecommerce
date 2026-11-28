using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;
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
        BsonSerializer.TryRegisterSerializer(new GuidSerializer(GuidRepresentation.Standard));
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
