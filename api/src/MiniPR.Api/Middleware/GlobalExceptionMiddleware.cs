using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using MiniPR.Application.Exceptions;

namespace MiniPR.Api.Middleware;

/// <summary>
/// وسيط مركزي لتحويل استثناءات التطبيق إلى استجابات ProblemDetails موحدة (400 / 404 / 409 / 500).
/// </summary>
public sealed class GlobalExceptionMiddleware
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;
    private readonly IHostEnvironment _environment;

    public GlobalExceptionMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionMiddleware> logger,
        IHostEnvironment environment)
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
        if (context.Response.HasStarted)
        {
            _logger.LogWarning(exception, "Response already started; unable to write ProblemDetails.");
            throw exception;
        }

        ProblemDetails problemDetails = exception switch
        {
            ValidationException appValidationEx => CreateValidationProblemDetails(
                context,
                appValidationEx.Errors),

            FluentValidation.ValidationException fluentValidationEx => CreateValidationProblemDetails(
                context,
                fluentValidationEx.Errors
                    .GroupBy(e => e.PropertyName, e => e.ErrorMessage)
                    .ToDictionary(g => g.Key, g => g.Distinct().ToArray())),

            NotFoundException notFoundEx => new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Resource Not Found",
                Detail = notFoundEx.Message,
                Instance = context.Request.Path
            },

            BusinessRuleException businessRuleEx => new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Business Rule Conflict",
                Detail = businessRuleEx.Message,
                Instance = context.Request.Path
            },

            _ => HandleUnexpectedException(context, exception)
        };

        context.Response.Clear();
        context.Response.StatusCode = problemDetails.Status ?? StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "application/problem+json";

        var payload = problemDetails is ValidationProblemDetails validationDetails
            ? JsonSerializer.Serialize(validationDetails, JsonOptions)
            : JsonSerializer.Serialize(problemDetails, JsonOptions);

        await context.Response.WriteAsync(payload);
    }

    private static ValidationProblemDetails CreateValidationProblemDetails(
        HttpContext context,
        IReadOnlyDictionary<string, string[]> errors)
    {
        return new ValidationProblemDetails(errors.ToDictionary(kvp => kvp.Key, kvp => kvp.Value))
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Validation Failed",
            Detail = "One or more validation errors occurred.",
            Instance = context.Request.Path
        };
    }

    /// <summary>
    /// تسجيل الأخطاء غير المتوقعة وإخفاء تفاصيلها الداخلية خارج بيئة التطوير حفاظاً على الأمان.
    /// </summary>
    private ProblemDetails HandleUnexpectedException(HttpContext context, Exception exception)
    {
        _logger.LogError(exception, "An unhandled exception occurred while processing {Method} {Path}.",
            context.Request.Method,
            context.Request.Path);

        return new ProblemDetails
        {
            Status = StatusCodes.Status500InternalServerError,
            Title = "Internal Server Error",
            Detail = _environment.IsDevelopment()
                ? exception.Message
                : "An unexpected error occurred while processing your request.",
            Instance = context.Request.Path
        };
    }
}
