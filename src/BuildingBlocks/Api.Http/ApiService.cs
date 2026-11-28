namespace Ecommerce.Http;

public sealed class ApiService
{
    public const int Validation = 400;
    public const int Unexpected = 500;

    public string Name { get; }
    public int BaseCode { get; }

    public ApiService(string name, int baseCode)
    {
        Name = name;
        BaseCode = baseCode;
    }

    public int Code(int detail) => BaseCode + detail;
}
