namespace Identity.Domain.Constants;

public static class IdentityErrors
{
    public const int Service = 2_000_000;
    public const int Validation = Service + 400;
    public const int Unauthorized = Service + 401;
    public const int Forbidden = Service + 403;
    public const int Conflict = Service + 409;
    public const int Unprocessable = Service + 422;
    public const int Locked = Service + 423;
    public const int Unexpected = Service + 500;

    public const int EmailTaken = Service + 1_001;
    public const int UserPassword = Service + 1_002;
    public const int UserDisabled = Service + 1_003;
    public const int UserLocked = Service + 1_004;
    public const int UserDisplayName = Service + 1_005;
    public const int UserDisplayNameLength = Service + 1_006;
    public const int RefreshUser = Service + 1_007;
    public const int RefreshHash = Service + 1_008;
    public const int RefreshExpiry = Service + 1_009;
    public const int RefreshRaw = Service + 1_010;
    public const int EmailRequired = Service + 1_011;
    public const int EmailLength = Service + 1_012;
    public const int EmailFormat = Service + 1_013;
}
