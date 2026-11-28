using Identity.Domain.Identity;

namespace Identity.Application.Abstractions;

public interface IJwtTokenFactory
{
    AccessToken Create(User user);
}
