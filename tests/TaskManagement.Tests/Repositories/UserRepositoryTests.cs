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
}
