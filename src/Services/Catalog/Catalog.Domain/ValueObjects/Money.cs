using System.Text.RegularExpressions;
using Catalog.Domain.Common;
using Catalog.Domain.Constants;

namespace Catalog.Domain.ValueObjects;

public readonly record struct Money
{
    public decimal Amount { get; }
    public string Currency { get; }

    public Money(decimal amount, string currency)
    {
        if (amount <= 0)
            throw new DomainException(CatalogErrors.PriceAmount, "Price must be greater than zero.");

        if (amount != decimal.Round(amount, 2, MidpointRounding.ToEven))
            throw new DomainException(CatalogErrors.PriceScale, "Price supports at most two decimal places.");

        if (string.IsNullOrWhiteSpace(currency) || !Regex.IsMatch(currency.Trim(), "^[A-Za-z]{3}$"))
            throw new DomainException(CatalogErrors.PriceCurrency, "Currency must be a 3-letter ISO code.");

        Amount = amount;
        Currency = currency.Trim().ToUpperInvariant();
    }
}
