namespace Identity.Application.Common;

public sealed class CommitAndThrowException : Exception
{
    public Exception Failure { get; }

    public CommitAndThrowException(Exception failure) : base(failure.Message, failure) => Failure = failure;
}

public sealed class AppException : Exception
{
    public int StatusCode { get; }
    public string Code { get; }

    public AppException(int statusCode, string code, string message) : base(message)
    {
        StatusCode = statusCode;
        Code = code;
    }

    public static AppException Conflict(string code, string message) => new(409, code, message);
    public static AppException Unauthorized(string message) => new(401, "unauthorized", message);
    public static AppException Forbidden(string message) => new(403, "forbidden", message);
}
