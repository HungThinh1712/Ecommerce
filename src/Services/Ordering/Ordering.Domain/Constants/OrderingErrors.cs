namespace Ordering.Domain.Constants;

public static class OrderingErrors
{
    public const int Service = 3_000_000;
    public const int Validation = Service + 400;
    public const int Unauthorized = Service + 401;
    public const int NotFound = Service + 404;
    public const int Conflict = Service + 409;
    public const int Unprocessable = Service + 422;
    public const int Unexpected = Service + 500;
    public const int BadGateway = Service + 502;

    public const int Customer = Service + 1_001;
    public const int Lines = Service + 1_002;
    public const int DuplicateVariant = Service + 1_003;
    public const int Line = Service + 1_004;
    public const int CurrencyMix = Service + 1_005;
    public const int PriceMissing = Service + 1_006;
    public const int State = Service + 1_007;
    public const int Cancel = Service + 1_008;
    public const int Variant = Service + 1_009;
    public const int Quantity = Service + 1_010;
    public const int Reservation = Service + 1_011;
    public const int Snapshot = Service + 1_012;
    public const int Sku = Service + 1_013;
    public const int Price = Service + 1_014;
    public const int Currency = Service + 1_015;
}
