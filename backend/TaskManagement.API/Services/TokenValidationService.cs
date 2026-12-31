using System.Security.Claims;
using TaskManagement.API.Repositories.Interfaces;
using TaskManagement.API.Services.Interfaces;

namespace TaskManagement.API.Services;

public sealed class TokenValidationService : ITokenValidationService
{
    private readonly IUserRepository _userRepository;
    private readonly ILogger<TokenValidationService> _logger;

    public TokenValidationService(
        IUserRepository userRepository,
        ILogger<TokenValidationService> logger)
    {
        ArgumentNullException.ThrowIfNull(userRepository);
        ArgumentNullException.ThrowIfNull(logger);

        _userRepository = userRepository;
        _logger = logger;
    }

    public async Task<bool> ValidateAndSyncPrincipalAsync(
        ClaimsPrincipal? principal,
        CancellationToken cancellationToken = default)
    {
        if (principal?.Identity is not ClaimsIdentity identity || !identity.IsAuthenticated)
        {
            return false;
        }

        var rawUserId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        var rawStamp = principal.FindFirstValue(JwtTokenGenerator.SecurityStampClaimType);

        if (!int.TryParse(rawUserId, out var userId) ||
            userId <= 0 ||
            !Guid.TryParse(rawStamp, out var tokenStamp) ||
            tokenStamp == Guid.Empty)
        {
            _logger.LogWarning("Rejected JWT with missing or malformed identity or security stamp claims.");
            return false;
        }

        var user = await _userRepository.GetByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            _logger.LogWarning("Rejected JWT for non-existent user {UserId}.", userId);
            return false;
        }

        if (user.SecurityStamp != tokenStamp)
        {
            _logger.LogWarning("Rejected revoked/stale JWT for user {UserId}.", userId);
            return false;
        }

        var currentRole = user.Role.ToString();
        var existingRoleClaims = identity.FindAll(ClaimTypes.Role).ToList();
        foreach (var claim in existingRoleClaims)
        {
            identity.RemoveClaim(claim);
        }

        identity.AddClaim(new Claim(ClaimTypes.Role, currentRole));
        return true;
    }
}
