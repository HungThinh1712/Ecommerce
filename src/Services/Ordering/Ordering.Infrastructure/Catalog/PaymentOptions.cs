using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Ordering.Application.Abstractions;

namespace Ordering.Infrastructure.Catalog;

public sealed class PaymentOptions
{
    public const string Section = "Payment";
    public string BaseUrl { get; set; } = "http://localhost:8084";
}
