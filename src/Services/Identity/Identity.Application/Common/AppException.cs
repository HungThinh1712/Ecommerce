using Identity.Domain.Common;
using Identity.Domain.Constants;

namespace Identity.Application.Common;

public sealed class AppException : Exception
{
    public int StatusCode { get; }
    public int Code { get; }

    public AppException(int statusCode, int code, string message) : base(message)
    {
        StatusCode = statusCode;
        Code = code;
    }

    public static AppException Conflict(int code, string message) => new(409, code, message);
    public static AppException Unauthorized(string message) => new(401, IdentityErrors.Unauthorized, message);
    public static AppException Forbidden(string message) => new(403, IdentityErrors.Forbidden, message);
}
