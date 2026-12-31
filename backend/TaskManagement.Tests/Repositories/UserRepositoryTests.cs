using Microsoft.EntityFrameworkCore;
using TaskManagement.API.Data;
using TaskManagement.API.Models;
using TaskManagement.API.Models.Enums;
using TaskManagement.API.Repositories;

namespace TaskManagement.Tests.Repositories;

public sealed class UserRepositoryTests
{
    private static AppDbContext CreateInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }

    [Fact]
    public async Task AddAndLookupByEmailAndId_PersistsAndRetrievesUser()
    {
        await using var context = CreateInMemoryContext();
        var repository = new UserRepository(context);

        var user = new User
        {
            FullName = "Tariq Ali",
            Email = "tariq@example.com",
            PasswordHash = "hash",
            Role = UserRole.User
        };

        await repository.AddAsync(user, CancellationToken.None);
        await repository.SaveChangesAsync(CancellationToken.None);

        var exists = await repository.ExistsByEmailAsync("tariq@example.com", CancellationToken.None);
        var byEmail = await repository.GetByEmailAsync("tariq@example.com", CancellationToken.None);
        var byId = await repository.GetByIdAsync(user.Id, CancellationToken.None);

        Assert.True(exists);
        Assert.NotNull(byEmail);
        Assert.NotNull(byId);
        Assert.Equal("Tariq Ali", byId.FullName);
    }

    [Fact]
    public async Task GetAllAndCountByRole_ReturnsOrderedUsersAndAccurateRoleCounts()
    {
        await using var context = CreateInMemoryContext();
        var repository = new UserRepository(context);

        await repository.AddAsync(new User { FullName = "Zain", Email = "zain@example.com", PasswordHash = "h", Role = UserRole.User });
        await repository.AddAsync(new User { FullName = "Ayesha", Email = "ayesha@example.com", PasswordHash = "h", Role = UserRole.Admin });
        await repository.SaveChangesAsync(CancellationToken.None);

        var users = await repository.GetAllAsync(CancellationToken.None);
        var adminCount = await repository.CountByRoleAsync(UserRole.Admin, CancellationToken.None);

        Assert.Equal(2, users.Count);
        Assert.Equal("Ayesha", users[0].FullName);
        Assert.Equal("Zain", users[1].FullName);
        Assert.Equal(1, adminCount);
    }

    [Fact]
    public async Task UpdateRoleAtomicAsync_ConcurrentDemotionsOfTwoAdmins_LeavesAtLeastOneAdmin()
    {
        var dbName = Guid.NewGuid().ToString();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;

        int admin1Id;
        int admin2Id;
        Guid admin1OriginalStamp;
        Guid admin2OriginalStamp;

        await using (var seedContext = new AppDbContext(options))
        {
            var admin1 = new User { FullName = "Admin One", Email = "a1@example.com", PasswordHash = "h", Role = UserRole.Admin };
            var admin2 = new User { FullName = "Admin Two", Email = "a2@example.com", PasswordHash = "h", Role = UserRole.Admin };
            seedContext.Users.AddRange(admin1, admin2);
            await seedContext.SaveChangesAsync(CancellationToken.None);
            admin1Id = admin1.Id;
            admin2Id = admin2.Id;
            admin1OriginalStamp = admin1.SecurityStamp;
            admin2OriginalStamp = admin2.SecurityStamp;
        }

        var task1 = Task.Run(async () =>
        {
            await using var ctx = new AppDbContext(options);
            var repo = new UserRepository(ctx);
            return await repo.UpdateRoleAtomicAsync(admin1Id, UserRole.User, DateTime.UtcNow, CancellationToken.None);
        });

        var task2 = Task.Run(async () =>
        {
            await using var ctx = new AppDbContext(options);
            var repo = new UserRepository(ctx);
            return await repo.UpdateRoleAtomicAsync(admin2Id, UserRole.User, DateTime.UtcNow, CancellationToken.None);
        });

        var results = await Task.WhenAll(task1, task2);

        Assert.Equal(1, results.Count(r => r.Changed));
        Assert.Equal(1, results.Count(r => r.LastAdminBlocked));

        await using var verifyContext = new AppDbContext(options);
        var remainingAdmins = await verifyContext.Users.CountAsync(u => u.Role == UserRole.Admin, CancellationToken.None);
        Assert.Equal(1, remainingAdmins);

        var demotedUser = await verifyContext.Users.FirstAsync(u => u.Role == UserRole.User, CancellationToken.None);
        var originalStamp = demotedUser.Id == admin1Id ? admin1OriginalStamp : admin2OriginalStamp;
        Assert.NotEqual(originalStamp, demotedUser.SecurityStamp);
    }
}
