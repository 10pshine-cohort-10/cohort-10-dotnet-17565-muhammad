using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TaskManagement.API.Data;
using TaskManagement.API.Models;
using TaskManagement.API.Models.Enums;
using TaskManagement.API.Repositories.Interfaces;

namespace TaskManagement.API.Repositories;

public sealed class UserRepository : IUserRepository
{
    private const int MaxDeadlockRetries = 3;
    private static readonly SemaphoreSlim NonRelationalRoleLock = new(1, 1);

    private readonly AppDbContext _dbContext;

    public UserRepository(AppDbContext dbContext)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        _dbContext = dbContext;
    }

    public Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return _dbContext.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
    }

    public Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(normalizedEmail);
        return _dbContext.Users.FirstOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);
    }

    public Task<bool> ExistsByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(normalizedEmail);
        return _dbContext.Users.AnyAsync(u => u.Email == normalizedEmail, cancellationToken);
    }

    public async Task<IReadOnlyList<User>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Users
            .AsNoTracking()
            .OrderBy(u => u.FullName)
            .ThenBy(u => u.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<int> CountByRoleAsync(UserRole role, CancellationToken cancellationToken = default)
    {
        return _dbContext.Users.CountAsync(u => u.Role == role, cancellationToken);
    }

    public Task<RoleUpdateResult> UpdateRoleAtomicAsync(
        int targetUserId,
        UserRole newRole,
        DateTime updatedAt,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Database.IsRelational()
            ? UpdateRoleRelationalAsync(targetUserId, newRole, updatedAt, cancellationToken)
            : UpdateRoleNonRelationalAsync(targetUserId, newRole, updatedAt, cancellationToken);
    }

    public Task AddAsync(User user, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);
        return AddInternalAsync(user, cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task AddInternalAsync(User user, CancellationToken cancellationToken)
    {
        await _dbContext.Users.AddAsync(user, cancellationToken);
    }

    private async Task<RoleUpdateResult> UpdateRoleRelationalAsync(
        int targetUserId,
        UserRole newRole,
        DateTime updatedAt,
        CancellationToken cancellationToken)
    {
        for (var attempt = 1; attempt <= MaxDeadlockRetries; attempt++)
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

            try
            {
                var result = await ApplyRoleChangeCoreAsync(targetUserId, newRole, updatedAt, cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return result;
            }
            catch (SqlException ex) when (IsTransientSerializationError(ex) && attempt < MaxDeadlockRetries)
            {
                await transaction.RollbackAsync(cancellationToken);
                _dbContext.ChangeTracker.Clear();
                await Task.Delay(TimeSpan.FromMilliseconds(25 * attempt), cancellationToken);
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException sqlEx && IsTransientSerializationError(sqlEx) && attempt < MaxDeadlockRetries)
            {
                await transaction.RollbackAsync(cancellationToken);
                _dbContext.ChangeTracker.Clear();
                await Task.Delay(TimeSpan.FromMilliseconds(25 * attempt), cancellationToken);
            }
        }

        throw new InvalidOperationException("Unable to complete role update due to concurrent database contention.");
    }

    private async Task<RoleUpdateResult> UpdateRoleNonRelationalAsync(
        int targetUserId,
        UserRole newRole,
        DateTime updatedAt,
        CancellationToken cancellationToken)
    {
        await NonRelationalRoleLock.WaitAsync(cancellationToken);
        try
        {
            return await ApplyRoleChangeCoreAsync(targetUserId, newRole, updatedAt, cancellationToken);
        }
        finally
        {
            NonRelationalRoleLock.Release();
        }
    }

    private async Task<RoleUpdateResult> ApplyRoleChangeCoreAsync(
        int targetUserId,
        UserRole newRole,
        DateTime updatedAt,
        CancellationToken cancellationToken)
    {
        var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.Id == targetUserId, cancellationToken);
        if (user is null)
        {
            return new RoleUpdateResult(null, UserRole.User, false, false);
        }

        var previousRole = user.Role;
        if (previousRole == newRole)
        {
            return new RoleUpdateResult(user, previousRole, false, false);
        }

        if (previousRole == UserRole.Admin && newRole != UserRole.Admin)
        {
            var adminCount = await _dbContext.Users.CountAsync(u => u.Role == UserRole.Admin, cancellationToken);
            if (adminCount <= 1)
            {
                return new RoleUpdateResult(user, previousRole, false, true);
            }
        }

        user.Role = newRole;
        user.SecurityStamp = Guid.NewGuid();
        user.UpdatedAt = updatedAt;

        await _dbContext.SaveChangesAsync(cancellationToken);
        return new RoleUpdateResult(user, previousRole, true, false);
    }

    private static bool IsTransientSerializationError(SqlException exception) =>
        exception.Number is 1205 or 3960;
}
