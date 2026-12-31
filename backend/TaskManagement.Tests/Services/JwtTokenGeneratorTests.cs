using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.Extensions.Options;
using TaskManagement.API.Models;
using TaskManagement.API.Models.Enums;
using TaskManagement.API.Options;
using TaskManagement.API.Services;

namespace TaskManagement.Tests.Services;

public sealed class JwtTokenGeneratorTests
{
    private const string TestSecretKey = "UnitTestSigningKey_AtLeast32CharactersLong_2026!";

    [Fact]
    public void GenerateToken_WithValidUser_ReturnsSignedTokenWithExpectedClaims()
    {
        var options = Microsoft.Extensions.Options.Options.Create(new JwtSettings
        {
            SecretKey = TestSecretKey,
            Issuer = "TaskManagement.API",
            Audience = "TaskManagement.Client",
            ExpiryMinutes = 60
        });

        var generator = new JwtTokenGenerator(options);
        var stamp = Guid.NewGuid();
        var user = new User
        {
            Id = 42,
            FullName = "Jane Doe",
            Email = "jane@example.com",
            Role = UserRole.Admin,
            SecurityStamp = stamp
        };

        var (token, expiresAtUtc) = generator.GenerateToken(user);

        Assert.False(string.IsNullOrWhiteSpace(token));
        Assert.True(expiresAtUtc > DateTime.UtcNow.AddMinutes(55));

        var parsed = new JwtSecurityTokenHandler().ReadJwtToken(token);
        Assert.Equal("TaskManagement.API", parsed.Issuer);
        Assert.Contains("TaskManagement.Client", parsed.Audiences);
        Assert.Equal("42", parsed.Claims.First(c => c.Type == ClaimTypes.NameIdentifier).Value);
        Assert.Equal("jane@example.com", parsed.Claims.First(c => c.Type == ClaimTypes.Email).Value);
        Assert.Equal("Jane Doe", parsed.Claims.First(c => c.Type == ClaimTypes.Name).Value);
        Assert.Equal("Admin", parsed.Claims.First(c => c.Type == ClaimTypes.Role).Value);
        Assert.Equal(stamp.ToString("D"), parsed.Claims.First(c => c.Type == JwtTokenGenerator.SecurityStampClaimType).Value);
    }

    [Fact]
    public void Constructor_WithShortSecretKey_ThrowsInvalidOperationException()
    {
        var options = Microsoft.Extensions.Options.Options.Create(new JwtSettings
        {
            SecretKey = "too-short",
            Issuer = "TaskManagement.API",
            Audience = "TaskManagement.Client",
            ExpiryMinutes = 60
        });

        Assert.Throws<InvalidOperationException>(() => new JwtTokenGenerator(options));
    }
}
