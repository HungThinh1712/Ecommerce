using Identity.Domain.Common;
using Identity.Domain.Enums;
using Identity.Domain.Constants;
using Identity.Domain.ValueObjects;

namespace Identity.Domain.Identity;

public sealed class AssignedRole
{
    private AssignedRole()
    {
    }

    public AssignedRole(UserRole role) => Role = role;

    public UserRole Role { get; private set; }
}
