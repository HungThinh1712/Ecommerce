namespace Catalog.Application.Common;

public static class Versions
{
    public static void EnsureMatch(long current, long expected)
    {
        if (current != expected)
            throw AppException.PreconditionFailed("The resource was updated by someone else. Reload it and retry.");
    }
}
