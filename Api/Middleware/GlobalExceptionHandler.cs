using ErpMinero.Domain.Common;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace ErpMinero.Api.Middleware;

public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is ValidationException validationException)
        {
            var errors = validationException.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(e => e.ErrorMessage).Distinct().ToArray());

            var validationProblem = new ValidationProblemDetails(errors)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Validation Failed",
                Detail = "One or more validation errors occurred.",
                Instance = httpContext.Request.Path
            };
            validationProblem.Extensions["code"] = "validation.failed";

            httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
            await httpContext.Response.WriteAsJsonAsync(validationProblem, cancellationToken);
            return true;
        }

        if (exception is DomainException domainException)
        {
            var (statusCode, title) = domainException.ErrorType switch
            {
                DomainErrorType.Validation => (StatusCodes.Status400BadRequest, "Domain Validation Error"),
                DomainErrorType.Unauthorized => (StatusCodes.Status401Unauthorized, "Unauthorized"),
                DomainErrorType.Forbidden => (StatusCodes.Status403Forbidden, "Forbidden"),
                DomainErrorType.NotFound => (StatusCodes.Status404NotFound, "Resource Not Found"),
                DomainErrorType.Conflict => (StatusCodes.Status409Conflict, "Conflict"),
                _ => (StatusCodes.Status400BadRequest, "Domain Error")
            };

            var problem = new ProblemDetails
            {
                Status = statusCode,
                Title = title,
                Detail = domainException.Message,
                Instance = httpContext.Request.Path
            };
            problem.Extensions["code"] = domainException.Code;

            httpContext.Response.StatusCode = statusCode;
            await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
            return true;
        }

        logger.LogError(exception, "Unhandled exception while processing {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);

        var unexpectedProblem = new ProblemDetails
        {
            Status = StatusCodes.Status500InternalServerError,
            Title = "Internal Server Error",
            Detail = "An unexpected error occurred while processing the request.",
            Instance = httpContext.Request.Path
        };
        unexpectedProblem.Extensions["code"] = "internal.error";

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await httpContext.Response.WriteAsJsonAsync(unexpectedProblem, cancellationToken);
        return true;
    }
}
