using Identity.Domain.Identity;

namespace Identity.Application.Abstractions;

public interface IClock
{
    DateTime UtcNow { get; }
}
