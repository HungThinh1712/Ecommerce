namespace Catalog.Application.Common;

public sealed class AppException : Exception
{
    public int StatusCode { get; }
    public string Code { get; }
    public IReadOnlyDictionary<string, string[]>? Errors { get; }

    public AppException(int statusCode, string code, string message, IReadOnlyDictionary<string, string[]>? errors = null)
        : base(message)
    {
        StatusCode = statusCode;
        Code = code;
        Errors = errors;
    }

    public static AppException NotFound(string message) => new(404, "not_found", message);
    public static AppException Conflict(string code, string message) => new(409, code, message);
    public static AppException Unauthorized(string message) => new(401, "unauthorized", message);
    public static AppException Forbidden(string message) => new(403, "forbidden", message);
    public static AppException PreconditionFailed(string message) => new(412, "concurrency", message);
    public static AppException PreconditionRequired(string message) => new(428, "precondition_required", message);
    public static AppException Validation(string code, string message) => new(400, code, message);
}
