using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using TaskManagement.API.Controllers;
using TaskManagement.API.Data;

namespace TaskManagement.Tests.Controllers;

public sealed class HealthControllerTests
{
    [Fact]
    public async Task GetHealthAsync_WhenDatabaseConnects_Returns200Healthy()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var dbContext = new AppDbContext(options);
        var loggerMock = new Mock<ILogger<HealthController>>();
        var controller = new HealthController(dbContext, loggerMock.Object);

        var result = await controller.GetHealthAsync(CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.NotNull(ok.Value);
        var statusProp = ok.Value.GetType().GetProperty("Status")?.GetValue(ok.Value)?.ToString();
        var dbProp = ok.Value.GetType().GetProperty("Database")?.GetValue(ok.Value)?.ToString();
        Assert.Equal("Healthy", statusProp);
        Assert.Equal("Connected", dbProp);
    }
}
