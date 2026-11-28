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

public sealed class PaymentOptions
{
    public const string Section = "Payment";
    public string BaseUrl { get; set; } = "http://localhost:8084";
}

public sealed class CatalogCheckoutClient : ICatalogCheckout
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly HttpClient _http;
    private readonly CatalogOptions _options;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private string? _token;
    private DateTime _tokenExpiresAt;

    public CatalogCheckoutClient(HttpClient http, IOptions<CatalogOptions> options)
    {
        _http = http;
        _options = options.Value;
        if (_http.BaseAddress is null && Uri.TryCreate(_options.BaseUrl, UriKind.Absolute, out var baseAddress))
            _http.BaseAddress = baseAddress;
    }

    public async Task<ReservedLine> ReserveAsync(Guid reservationId, Guid variantId, int quantity, CancellationToken cancellationToken)
    {
        using var response = await SendAsync(HttpMethod.Post, "api/v1/inventory/reservations", new { reservationId, variantId, quantity }, cancellationToken);
        var body = await response.Content.ReadFromJsonAsync<ReservationBody>(JsonOptions, cancellationToken)
            ?? throw new CatalogRejectedException(500, "Catalog returned an empty reservation.");
        return new ReservedLine(body.ReservationId, body.VariantId, body.Sku, body.UnitPrice, body.Currency, body.Quantity);
    }

    public async Task ReleaseAsync(Guid reservationId, CancellationToken cancellationToken)
    {
        using var response = await SendAsync(HttpMethod.Post, $"api/v1/inventory/reservations/{reservationId}/release", null, cancellationToken);
    }

    public async Task CommitAsync(Guid reservationId, CancellationToken cancellationToken)
    {
        using var response = await SendAsync(HttpMethod.Post, $"api/v1/inventory/reservations/{reservationId}/commit", null, cancellationToken);
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, object? body, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, path);
        if (body is not null)
            request.Content = JsonContent.Create(body, options: JsonOptions);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await GetTokenAsync(cancellationToken));
        var response = await _http.SendAsync(request, cancellationToken);
        if (response.IsSuccessStatusCode)
            return response;

        using (response)
        {
            var detail = await ReadProblemAsync(response, cancellationToken);
            throw new CatalogRejectedException((int)response.StatusCode, detail);
        }
    }

    private async Task<string> GetTokenAsync(CancellationToken cancellationToken)
    {
        if (_token is not null && _tokenExpiresAt > DateTime.UtcNow.AddMinutes(1))
            return _token;

        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (_token is not null && _tokenExpiresAt > DateTime.UtcNow.AddMinutes(1))
                return _token;

            using var response = await _http.PostAsJsonAsync(new Uri(new Uri(_options.IdentityBaseUrl.TrimEnd('/') + "/"), "api/v1/auth/login"), new { email = _options.ServiceEmail, password = _options.ServicePassword }, JsonOptions, cancellationToken);
            if (!response.IsSuccessStatusCode)
                throw new CatalogRejectedException((int)response.StatusCode, "Catalog service login failed.");

            var token = await response.Content.ReadFromJsonAsync<TokenBody>(JsonOptions, cancellationToken)
                ?? throw new CatalogRejectedException((int)HttpStatusCode.BadGateway, "Catalog login response was empty.");
            _token = token.AccessToken;
            _tokenExpiresAt = token.AccessTokenExpiresAt;
            return _token;
        }
        finally
        {
            _gate.Release();
        }
    }

    private static async Task<string> ReadProblemAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var text = await response.Content.ReadAsStringAsync(cancellationToken);
        try
        {
            using var document = JsonDocument.Parse(text);
            if (document.RootElement.TryGetProperty("title", out var title))
                return title.GetString() ?? response.ReasonPhrase ?? "Catalog rejected the request.";
        }
        catch (JsonException)
        {
        }

        return string.IsNullOrWhiteSpace(text) ? response.ReasonPhrase ?? "Catalog rejected the request." : text;
    }

    private sealed record ReservationBody(Guid ReservationId, Guid VariantId, string Sku, decimal UnitPrice, string Currency, int Quantity, string Status);
    private sealed record TokenBody(string AccessToken, DateTime AccessTokenExpiresAt, string RefreshToken, DateTime RefreshTokenExpiresAt);
}
