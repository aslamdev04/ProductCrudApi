using System.Net;
using System.Text.Json;
using FluentValidation;
using ProductApi.Application.DTOs;
using ProductApi.Domain.Exceptions;

namespace ProductApi.API.Middleware;

/// <summary>
/// Catches unhandled exceptions anywhere downstream and converts them into a
/// consistent <see cref="ApiErrorResponse"/> JSON body, so callers never see
/// a raw stack trace or an inconsistent shape between error types.
/// </summary>
public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;
    private readonly IHostEnvironment _environment;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger, IHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (statusCode, title, errors) = MapException(exception);

        if (statusCode == HttpStatusCode.InternalServerError)
        {
            _logger.LogError(exception, "Unhandled exception processing {Method} {Path}", context.Request.Method, context.Request.Path);
        }
        else
        {
            _logger.LogWarning("Handled exception ({StatusCode}) processing {Method} {Path}: {Message}",
                (int)statusCode, context.Request.Method, context.Request.Path, exception.Message);
        }

        var response = new ApiErrorResponse
        {
            Title = title,
            Status = (int)statusCode,
            Detail = _environment.IsDevelopment() ? exception.Message : null,
            TraceId = context.TraceIdentifier,
            Errors = errors
        };

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)statusCode;

        await context.Response.WriteAsync(JsonSerializer.Serialize(response, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        }));
    }

    private static (HttpStatusCode StatusCode, string Title, IDictionary<string, string[]>? Errors) MapException(Exception exception)
    {
        return exception switch
        {
            NotFoundException => (HttpStatusCode.NotFound, "Resource not found.", null),
            BusinessRuleException businessEx => (HttpStatusCode.BadRequest, "Request could not be completed.", new Dictionary<string, string[]>
            {
                ["request"] = new[] { businessEx.Message }
            }),
            ValidationException validationEx => (HttpStatusCode.BadRequest, "One or more validation errors occurred.",
                validationEx.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray())),
            UnauthorizedAccessException => (HttpStatusCode.Unauthorized, "Unauthorized.", null),
            _ => (HttpStatusCode.InternalServerError, "An unexpected error occurred.", null)
        };
    }
}

public static class ExceptionHandlingMiddlewareExtensions
{
    public static IApplicationBuilder UseGlobalExceptionHandling(this IApplicationBuilder app)
    {
        return app.UseMiddleware<ExceptionHandlingMiddleware>();
    }
}
