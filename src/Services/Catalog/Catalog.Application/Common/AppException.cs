using Catalog.Domain.Common;
using Catalog.Domain.Constants;

namespace Catalog.Application.Common;

public sealed class AppException : Exception
{
    public int StatusCode { get; }
    public int Code { get; }
    public IReadOnlyDictionary<string, string[]>? Errors { get; }

    public AppException(int statusCode, int code, string message, IReadOnlyDictionary<string, string[]>? errors = null)
        : base(message)
    {
        StatusCode = statusCode;
        Code = code;
        Errors = errors;
    }

    public static AppException NotFound(string message) => new(404, CatalogErrors.NotFound, message);
    public static AppException Conflict(int code, string message) => new(409, code, message);
    public static AppException Unauthorized(string message) => new(401, CatalogErrors.Unauthorized, message);
    public static AppException Forbidden(string message) => new(403, CatalogErrors.Forbidden, message);
    public static AppException PreconditionFailed(string message) => new(412, CatalogErrors.PreconditionFailed, message);
    public static AppException PreconditionRequired(string message) => new(428, CatalogErrors.PreconditionRequired, message);
    public static AppException Validation(int code, string message) => new(400, code, message);
}
