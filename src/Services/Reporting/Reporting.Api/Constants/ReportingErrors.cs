namespace Reporting.Api.Constants;

public static class ReportingErrors
{
    public const int Service = 4_000_000;
    public const int Validation = Service + 400;
    public const int Unexpected = Service + 500;
}
