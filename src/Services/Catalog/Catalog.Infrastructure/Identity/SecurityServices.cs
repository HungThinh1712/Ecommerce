using Catalog.Application.Abstractions;

namespace Catalog.Infrastructure.Identity;

public sealed class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}
