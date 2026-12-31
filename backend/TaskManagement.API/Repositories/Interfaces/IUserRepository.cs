using TaskManagement.API.Models;
using TaskManagement.API.Models.Enums;

namespace TaskManagement.API.Repositories.Interfaces;

public sealed record RoleUpdateResult(User? User, UserRole PreviousRole, bool Changed, bool LastAdminBlocked);

public interface IUserRepository
{
    Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default);
    Task<bool> ExistsByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<User>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<int> CountByRoleAsync(UserRole role, CancellationToken cancellationToken = default);
    Task<RoleUpdateResult> UpdateRoleAtomicAsync(int targetUserId, UserRole newRole, DateTime updatedAt, CancellationToken cancellationToken = default);
    Task AddAsync(User user, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
