using System.Net;
using System.Text.Json;
using EventManagement.Application.DTOs.Common;
using EventManagement.Application.Exceptions;
using FluentValidation;

namespace EventManagement.API.Middleware;

public class GlobalExceptionMiddleware(
    RequestDelegate next,
    ILogger<GlobalExceptionMiddleware> logger,
    IHostEnvironment environment)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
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
            ValidationException validationEx => (
                HttpStatusCode.BadRequest,
                "Validation failed.",
                validationEx.Errors.Select(e => e.ErrorMessage).Distinct().ToList()),
            BadRequestException badReqEx => (
                HttpStatusCode.BadRequest,
                badReqEx.Message,
                badReqEx.Errors.ToList()),
            UnauthorizedException unauthEx => (
                HttpStatusCode.Unauthorized,
                unauthEx.Message,
                null),
            ForbiddenException forbidEx => (
                HttpStatusCode.Forbidden,
                forbidEx.Message,
                null),
            NotFoundException notFoundEx => (
                HttpStatusCode.NotFound,
                notFoundEx.Message,
                null),
            ConflictException conflictEx => (
                HttpStatusCode.Conflict,
                conflictEx.Message,
                null),
            _ => (
                HttpStatusCode.InternalServerError,
                environment.IsDevelopment()
                    ? exception.Message
                    : "An unexpected error occurred. Please try again later.",
                null)
        };

        if (statusCode == HttpStatusCode.InternalServerError)
        {
            logger.LogError(exception, "Unhandled exception for {Method} {Path}",
                context.Request.Method, context.Request.Path);
        }
        else
        {
            logger.LogWarning("Handled {ExceptionType} ({StatusCode}): {Message}",
                exception.GetType().Name, (int)statusCode, message);
        }

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)statusCode;

        var payload = ApiResponse<object>.Fail(message, errors);
        var json = JsonSerializer.Serialize(payload, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        await context.Response.WriteAsync(json);
    }
}
