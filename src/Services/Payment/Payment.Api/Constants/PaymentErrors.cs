namespace Payment.Api.Constants;

public static class PaymentErrors
{
    public const int Service = 5_000_000;
    public const int Validation = Service + 400;
    public const int NotFound = Service + 404;
    public const int Unexpected = Service + 500;
}
