using System.Text.Json;
using TaskManagement.API.Common;
using TaskManagement.API.Exceptions;

namespace TaskManagement.API.Middleware;

public sealed class GlobalExceptionHandlingMiddleware : IMiddleware
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly ILogger<GlobalExceptionHandlingMiddleware> _logger;
    private readonly IHostEnvironment _environment;

    public GlobalExceptionHandlingMiddleware(
        ILogger<GlobalExceptionHandlingMiddleware> logger,
        IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(environment);

        _logger = logger;
        _environment = environment;
    }

    public Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        return InvokeInternalAsync(context, next);
    }

    private async Task InvokeInternalAsync(HttpContext context, RequestDelegate next)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException ex) when (context.RequestAborted.IsCancellationRequested)
        {
            _logger.LogInformation(
                ex,
                "Request {Method} {Path} was cancelled by the client. TraceId: {TraceId}",
                context.Request.Method,
                context.Request.Path,
                context.TraceIdentifier);

            if (!context.Response.HasStarted)
            {
                context.Response.StatusCode = StatusCodes.Status499ClientClosedRequest;
            }
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (statusCode, message, errors) = exception switch
        {
            AppException appEx => (appEx.StatusCode, appEx.Message, appEx.Errors),
            UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "Unauthorized access.", null),
            KeyNotFoundException => (StatusCodes.Status404NotFound, "The requested resource was not found.", null),
            ArgumentException argEx => (StatusCodes.Status400BadRequest, argEx.Message, null),
            _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred. Please try again later.", null)
        };

        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(
                exception,
                "Unhandled exception for {Method} {Path}. StatusCode: {StatusCode}, TraceId: {TraceId}",
                context.Request.Method,
                context.Request.Path,
                statusCode,
                context.TraceIdentifier);
        }
        else
        {
            _logger.LogWarning(
                exception,
                "Handled application error for {Method} {Path}. StatusCode: {StatusCode}, Message: {Message}, TraceId: {TraceId}",
                context.Request.Method,
                context.Request.Path,
                statusCode,
                message,
                context.TraceIdentifier);
        }

        if (context.Response.HasStarted)
        {
            _logger.LogWarning(
                "Response has already started for {Method} {Path}; unable to write error payload. TraceId: {TraceId}",
                context.Request.Method,
                context.Request.Path,
                context.TraceIdentifier);
            return;
        }

        var response = new ApiErrorResponse
        {
            StatusCode = statusCode,
            Message = message,
            TraceId = context.TraceIdentifier,
            Timestamp = DateTime.UtcNow,
            Details = _environment.IsDevelopment() ? exception.ToString() : null,
            Errors = errors
        };

        context.Response.Clear();
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";

        await context.Response.WriteAsJsonAsync(response, JsonOptions, context.RequestAborted);
    }
}
