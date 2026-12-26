using TaskManagement.API.Models;

namespace TaskManagement.API.Services.Interfaces;

public interface IJwtTokenGenerator
{
    (string Token, DateTime ExpiresAtUtc) GenerateToken(User user);
}
