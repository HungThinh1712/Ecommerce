namespace Ecommerce.Http;

public sealed class ApiException : Exception
{
    public int StatusCode { get; }
    public int Code { get; }
    public IReadOnlyDictionary<string, string[]>? Errors { get; }

    public ApiException(int statusCode, int code, string message, IReadOnlyDictionary<string, string[]>? errors = null)
        : base(message)
    {
        StatusCode = statusCode;
        Code = code;
        Errors = errors;
    }

    public static ApiException NotFound(int code, string message) => new(404, code, message);
}
