using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Moq;
using TaskManagement.API.Common;
using TaskManagement.API.Exceptions;
using TaskManagement.API.Middleware;

namespace TaskManagement.Tests.Middleware;

public sealed class GlobalExceptionHandlingMiddlewareTests
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly Mock<ILogger<GlobalExceptionHandlingMiddleware>> _loggerMock = new();
    private readonly Mock<IHostEnvironment> _environmentMock = new();

    public GlobalExceptionHandlingMiddlewareTests()
    {
        _environmentMock.Setup(e => e.EnvironmentName).Returns(Environments.Production);
    }

    [Fact]
    public async Task InvokeAsync_WhenNoExceptionThrown_CallsNextMiddleware()
    {
        var middleware = new GlobalExceptionHandlingMiddleware(_loggerMock.Object, _environmentMock.Object);
        var context = CreateHttpContext();
        var nextCalled = false;

        await middleware.InvokeAsync(context, _ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        Assert.True(nextCalled);
        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
    }

    [Fact]
    public async Task InvokeAsync_WhenNotFoundExceptionThrown_Returns404WithMessage()
    {
        var middleware = new GlobalExceptionHandlingMiddleware(_loggerMock.Object, _environmentMock.Object);
        var context = CreateHttpContext();

        await middleware.InvokeAsync(context, _ => throw new NotFoundException("Task was not found."));

        Assert.Equal(StatusCodes.Status404NotFound, context.Response.StatusCode);
        var payload = await ReadErrorResponseAsync(context);
        Assert.NotNull(payload);
        Assert.Equal(StatusCodes.Status404NotFound, payload.StatusCode);
        Assert.Equal("Task was not found.", payload.Message);
        Assert.Null(payload.Details);
    }

    [Fact]
    public async Task InvokeAsync_WhenUnhandledExceptionInProduction_Returns500WithoutStackTrace()
    {
        var middleware = new GlobalExceptionHandlingMiddleware(_loggerMock.Object, _environmentMock.Object);
        var context = CreateHttpContext();

        await middleware.InvokeAsync(context, _ => throw new InvalidOperationException("Sensitive DB details"));

        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
        var payload = await ReadErrorResponseAsync(context);
        Assert.NotNull(payload);
        Assert.Equal(StatusCodes.Status500InternalServerError, payload.StatusCode);
        Assert.Equal("An unexpected error occurred. Please try again later.", payload.Message);
        Assert.Null(payload.Details);
    }

    [Fact]
    public async Task InvokeAsync_WhenUnhandledExceptionInDevelopment_IncludesDetails()
    {
        _environmentMock.Setup(e => e.EnvironmentName).Returns(Environments.Development);
        var middleware = new GlobalExceptionHandlingMiddleware(_loggerMock.Object, _environmentMock.Object);
        var context = CreateHttpContext();

        await middleware.InvokeAsync(context, _ => throw new InvalidOperationException("Detailed error"));

        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
        var payload = await ReadErrorResponseAsync(context);
        Assert.NotNull(payload);
        Assert.NotNull(payload.Details);
        Assert.Contains("Detailed error", payload.Details);
    }

    [Fact]
    public async Task InvokeAsync_WhenBadRequestExceptionWithErrors_Returns400WithErrors()
    {
        var middleware = new GlobalExceptionHandlingMiddleware(_loggerMock.Object, _environmentMock.Object);
        var context = CreateHttpContext();
        var errors = new Dictionary<string, string[]>
        {
            ["Title"] = ["Title is required."]
        };

        await middleware.InvokeAsync(context, _ => throw new BadRequestException("Validation failed.", errors));

        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);
        var payload = await ReadErrorResponseAsync(context);
        Assert.NotNull(payload);
        Assert.Equal("Validation failed.", payload.Message);
        Assert.NotNull(payload.Errors);
        Assert.True(payload.Errors.ContainsKey("Title"));
    }

    [Fact]
    public async Task InvokeAsync_WhenArgumentExceptionThrown_Returns400WithGenericMessage()
    {
        var middleware = new GlobalExceptionHandlingMiddleware(_loggerMock.Object, _environmentMock.Object);
        var context = CreateHttpContext();

        await middleware.InvokeAsync(context, _ => throw new ArgumentException("Internal connection parameter invalid"));

        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);
        var payload = await ReadErrorResponseAsync(context);
        Assert.NotNull(payload);
        Assert.Equal("One or more request parameters are invalid.", payload.Message);
        Assert.Null(payload.Details);
    }

    [Fact]
    public async Task InvokeAsync_WhenResponseHasStarted_RethrowsOriginalException()
    {
        var middleware = new GlobalExceptionHandlingMiddleware(_loggerMock.Object, _environmentMock.Object);
        var context = CreateHttpContext();
        var responseFeature = new Mock<IHttpResponseFeature>();
        responseFeature.SetupGet(f => f.HasStarted).Returns(true);
        responseFeature.SetupGet(f => f.Headers).Returns(new HeaderDictionary());
        context.Features.Set(responseFeature.Object);

        var expectedException = new InvalidOperationException("Failure after response started");

        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(
            () => middleware.InvokeAsync(context, _ => throw expectedException));

        Assert.Same(expectedException, thrown);
    }

    private static DefaultHttpContext CreateHttpContext()
    {
        var context = new DefaultHttpContext();
        context.Request.Method = HttpMethods.Get;
        context.Request.Path = "/api/test";
        context.Response.Body = new MemoryStream();
        return context;
    }

    private static async Task<ApiErrorResponse?> ReadErrorResponseAsync(HttpContext context)
    {
        context.Response.Body.Seek(0, SeekOrigin.Begin);
        return await JsonSerializer.DeserializeAsync<ApiErrorResponse>(
            context.Response.Body,
            JsonOptions,
            context.RequestAborted);
    }
}
