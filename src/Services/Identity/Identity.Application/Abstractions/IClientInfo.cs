using Identity.Domain.Identity;

namespace Identity.Application.Abstractions;

public interface IClientInfo
{
    string? IpAddress { get; }
}
