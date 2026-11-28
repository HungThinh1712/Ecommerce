using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Ordering.Application.Abstractions;

namespace Ordering.Infrastructure.Catalog;

public sealed class CatalogOptions
{
    public const string Section = "Catalog";
    public string BaseUrl { get; set; } = "http://localhost:8080";
    public string IdentityBaseUrl { get; set; } = "http://localhost:8083";
    public string ServiceEmail { get; set; } = "";
    public string ServicePassword { get; set; } = "";
}
