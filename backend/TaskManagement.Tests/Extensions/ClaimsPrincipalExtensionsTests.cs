using System.Security.Claims;
using TaskManagement.API.Exceptions;
using TaskManagement.API.Extensions;

namespace TaskManagement.Tests.Extensions;

public sealed class ClaimsPrincipalExtensionsTests
{
    [Fact]
    public void GetRequiredUserId_WithValidPositiveClaim_ReturnsParsedId()
    {
        var principal = new ClaimsPrincipal(
            new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "27")], "Bearer"));

        Assert.Equal(27, principal.GetRequiredUserId());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("0")]
    [InlineData("-5")]
    public void GetRequiredUserId_WithMissingOrInvalidClaim_ThrowsUnauthorizedException(string? claimValue)
    {
        var claims = claimValue is null
            ? Array.Empty<Claim>()
            : [new Claim(ClaimTypes.NameIdentifier, claimValue)];
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "Bearer"));

        Assert.Throws<UnauthorizedException>(() => principal.GetRequiredUserId());
    }
}
