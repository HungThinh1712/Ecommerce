using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Ordering.Application.Abstractions;
using Ordering.Infrastructure.Catalog;

namespace Ordering.Infrastructure.Payment;

public sealed class PaymentClient : IPaymentClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly HttpClient _http;
    private readonly CatalogOptions _catalog;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private string? _token;
    private DateTime _tokenExpiresAt;

    public PaymentClient(HttpClient http, IOptions<PaymentOptions> payment, IOptions<CatalogOptions> catalog)
    {
        _http = http;
        _catalog = catalog.Value;
        if (_http.BaseAddress is null && Uri.TryCreate(payment.Value.BaseUrl, UriKind.Absolute, out var baseAddress))
            _http.BaseAddress = baseAddress;
    }

    public async Task<AcceptedPayment> ChargeAsync(Guid orderId, decimal amount, string currency, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/v1/payments")
        {
            Content = JsonContent.Create(new { orderId, amount, currency }, options: JsonOptions)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await GetTokenAsync(cancellationToken));
        using var response = await _http.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new CatalogRejectedException((int)response.StatusCode, "Payment was rejected.");

        var receipt = await response.Content.ReadFromJsonAsync<PaymentReceiptBody>(JsonOptions, cancellationToken)
            ?? throw new CatalogRejectedException(502, "Payment returned an empty receipt.");
        return new AcceptedPayment(receipt.PaymentId, receipt.Status);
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

            using var response = await _http.PostAsJsonAsync(
                new Uri(new Uri(_catalog.IdentityBaseUrl.TrimEnd('/') + "/"), "api/v1/auth/login"),
                new { email = _catalog.ServiceEmail, password = _catalog.ServicePassword },
                JsonOptions,
                cancellationToken);
            if (!response.IsSuccessStatusCode)
                throw new CatalogRejectedException((int)response.StatusCode, "Catalog service login failed.");

            var token = await response.Content.ReadFromJsonAsync<TokenBody>(JsonOptions, cancellationToken)
                ?? throw new CatalogRejectedException(502, "Catalog login response was empty.");
            _token = token.AccessToken;
            _tokenExpiresAt = token.AccessTokenExpiresAt;
            return _token;
        }
        finally
        {
            _gate.Release();
        }
    }

    private sealed record PaymentReceiptBody(Guid PaymentId, Guid OrderId, decimal Amount, string Currency, string Status);
    private sealed record TokenBody(string AccessToken, DateTime AccessTokenExpiresAt, string RefreshToken, DateTime RefreshTokenExpiresAt);
}