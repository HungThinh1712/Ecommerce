using Identity.Domain.Identity;

namespace Identity.Application.Abstractions;

public sealed record AccessToken(string Token, DateTime ExpiresAt);
