using System.Text;
using System.Text.Json;
using EventBus.Messages.Events;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ordering.Application.Abstractions;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Ordering.Infrastructure.Messaging;

public sealed class RabbitOptions
{
    public const string Section = "RabbitMq";
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string User { get; set; } = "guest";
    public string Password { get; set; } = "guest";
    public string CatalogExchange { get; set; } = "ecommerce.catalog";
    public string OrderingExchange { get; set; } = "ecommerce.ordering";
    public string DeadLetterExchange { get; set; } = "ecommerce.ordering.dlx";
}
