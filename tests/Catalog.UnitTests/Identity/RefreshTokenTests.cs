using Catalog.Application.Abstractions;
using Catalog.Application.Common;
using Catalog.Application.Identity;
using Catalog.Domain.Enums;
using Catalog.Domain.Identity;
using Catalog.Domain.ValueObjects;
using Moq;

namespace Catalog.UnitTests.Identity;

public class RefreshTokenTests
{
    private static readonly DateTime Now = new(2026, 11, 28, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Hash_does_not_store_the_raw_token()
    {
        var raw = RefreshToken.GenerateRawToken();
        var hash = RefreshToken.Hash(raw);

        Assert.NotEqual(raw, hash);
        Assert.Equal(64, hash.Length);
        Assert.Equal(hash, RefreshToken.Hash(raw));
    }

    [Fact]
    public void Rotated_token_is_detected_as_reuse()
    {
        var token = RefreshToken.Issue(Guid.CreateVersion7(), RefreshToken.Hash("raw"), Guid.CreateVersion7(), Now, Now.AddDays(7), "203.0.113.8");
        token.Revoke(Now, "203.0.113.8", "rotated", RefreshToken.Hash("replacement"));

        Assert.True(token.WasRotated);
        Assert.False(token.IsActive(Now));
    }

    [Fact]
    public async Task Refresh_rotates_the_token_and_revokes_the_presented_one()
    {
        var user = User.Register(new EmailAddress("buyer@jewelry.local"), "hash", "Buyer", UserRole.Customer, Now);
        var current = RefreshToken.Issue(user.Id, RefreshToken.Hash("current-raw"), Guid.CreateVersion7(), Now, Now.AddDays(7), "203.0.113.8");
        RefreshToken? stored = null;
        var handler = CreateHandler(user, current, storedToken => stored = storedToken);

        var response = await handler.Handle(new RefreshTokenCommand("current-raw"), CancellationToken.None);

        Assert.NotEqual("current-raw", response.RefreshToken);
        Assert.Equal("rotated", current.RevocationReason);
        Assert.Equal(RefreshToken.Hash(response.RefreshToken), current.ReplacedByTokenHash);
        Assert.NotNull(stored);
        Assert.Equal(current.FamilyId, stored!.FamilyId);
        Assert.Equal("access-token", response.AccessToken);
    }

    [Fact]
    public async Task Reuse_of_a_rotated_token_revokes_the_family()
    {
        var user = User.Register(new EmailAddress("buyer@jewelry.local"), "hash", "Buyer", UserRole.Customer, Now);
        var familyId = Guid.CreateVersion7();
        var stolen = RefreshToken.Issue(user.Id, RefreshToken.Hash("stolen"), familyId, Now, Now.AddDays(7), "203.0.113.8");
        stolen.Revoke(Now, "203.0.113.8", "rotated", "replacement-hash");
        var replacement = RefreshToken.Issue(user.Id, "replacement-hash", familyId, Now, Now.AddDays(7), "203.0.113.8");
        var handler = CreateHandler(user, stolen, _ => { }, [stolen, replacement]);

        var exception = await Assert.ThrowsAsync<CommitAndThrowException>(() => handler.Handle(new RefreshTokenCommand("stolen"), CancellationToken.None));

        var failure = Assert.IsType<AppException>(exception.Failure);
        Assert.Equal(401, failure.StatusCode);
        Assert.Equal("reuse_detected", replacement.RevocationReason);
        Assert.NotNull(replacement.RevokedAt);
    }

    [Fact]
    public async Task Refresh_rejects_a_locked_account()
    {
        var user = User.Register(new EmailAddress("buyer@jewelry.local"), "hash", "Buyer", UserRole.Customer, Now);
        for (var attempt = 0; attempt < User.LockoutThreshold; attempt++)
            user.RecordFailedAccess(Now);

        var current = RefreshToken.Issue(user.Id, RefreshToken.Hash("current-raw"), Guid.CreateVersion7(), Now, Now.AddDays(7), null);
        var handler = CreateHandler(user, current, _ => { });

        var exception = await Assert.ThrowsAsync<AppException>(() => handler.Handle(new RefreshTokenCommand("current-raw"), CancellationToken.None));

        Assert.Equal(401, exception.StatusCode);
    }

    private static RefreshTokenCommandHandler CreateHandler(
        User user,
        RefreshToken current,
        Action<RefreshToken> onStore,
        IReadOnlyList<RefreshToken>? family = null)
    {
        var tokens = new Mock<IRefreshTokenRepository>();
        tokens.Setup(repository => repository.LockByHashAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(current);
        tokens.Setup(repository => repository.LockFamilyAsync(current.FamilyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(family ?? []);
        tokens.Setup(repository => repository.AddAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()))
            .Callback<RefreshToken, CancellationToken>((token, _) => onStore(token))
            .Returns(Task.CompletedTask);

        var users = new Mock<IUserRepository>();
        users.Setup(repository => repository.GetByIdAsync(user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(user);

        var jwt = new Mock<IJwtTokenFactory>();
        jwt.Setup(factory => factory.Create(user)).Returns(new AccessToken("access-token", Now.AddMinutes(15)));

        var settings = new Mock<IAuthSettings>();
        settings.SetupGet(item => item.RefreshTokenDays).Returns(7);
        var client = new Mock<IClientInfo>();
        client.SetupGet(item => item.IpAddress).Returns("203.0.113.10");
        var clock = new Mock<IClock>();
        clock.SetupGet(item => item.UtcNow).Returns(Now);

        return new RefreshTokenCommandHandler(tokens.Object, users.Object, jwt.Object, settings.Object, client.Object, clock.Object);
    }
}
