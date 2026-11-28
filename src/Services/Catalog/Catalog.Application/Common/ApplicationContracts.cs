namespace Catalog.Application.Common;

public sealed class CommitAndThrowException : Exception
{
    public Exception Failure { get; }

    public CommitAndThrowException(Exception failure) : base(failure.Message, failure) => Failure = failure;
}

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

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);

public sealed record WriteResult(Guid Id, long Version);

public static class ETags
{
    public static string Format(long version) => $"\"{version}\"";

    public static bool TryParse(string? header, out long version)
    {
        version = 0;
        if (string.IsNullOrWhiteSpace(header))
            return false;

        var value = header.Trim();
        if (value.StartsWith("W/", StringComparison.OrdinalIgnoreCase) || value.Contains(','))
            return false;

        value = value.Trim('"');
        return long.TryParse(value, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out version)
            && version > 0;
    }
}

public static class Versions
{
    public static void EnsureMatch(long current, long expected)
    {
        if (current != expected)
            throw AppException.PreconditionFailed("The resource was updated by someone else. Reload it and retry.");
    }
}
