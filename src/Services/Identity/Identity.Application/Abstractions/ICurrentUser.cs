using Identity.Domain.Identity;

namespace Identity.Application.Abstractions;

public interface ICurrentUser
{
    Guid? UserId { get; }
}
