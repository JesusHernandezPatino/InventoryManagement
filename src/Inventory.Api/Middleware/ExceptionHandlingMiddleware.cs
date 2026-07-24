using System.Net;
using System.Text.Json;
using FluentValidation;
using Inventory.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Api.Middleware;

public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;
    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception exception)
        {
            await HandleExceptionAsync(context, exception);
        }
    }
    private Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (statusCode, title, detail) = MapException(exception);
        if (statusCode == (int)HttpStatusCode.InternalServerError)
            _logger.LogError(exception, "Unhandled exception while processing {Method} {Path}", context.Request.Method, context.Request.Path);
        context.Response.ContentType = "application/problem+json";
        context.Response.StatusCode = statusCode;
        var problem = new ProblemDetails
        {
            Title = title,
            Status = statusCode,
            Detail = detail,
            Instance = context.Request.Path,
        };

        return context.Response.WriteAsync(JsonSerializer.Serialize(problem));
    }
    private static (int StatusCode, string Title, string Detail) MapException(Exception exception)
    {
        return exception switch
        {
            NotFoundException notFoundException => ((int)HttpStatusCode.NotFound, "Resource not found", notFoundException.Message),
            ConcurrencyConflictException concurrencyException => ((int)HttpStatusCode.Conflict, "Concurrency conflict", concurrencyException.Message),
            ValidationException validationException => ((int)HttpStatusCode.BadRequest, "Validation failed", string.Join(" ", validationException.Errors.Select(error => error.ErrorMessage))),
            DomainException domainException => ((int)HttpStatusCode.BadRequest, "Business rule violation", domainException.Message),
            _ => ((int)HttpStatusCode.InternalServerError, "Unexpected error", "An unexpected error occurred.")
        };
    }
}
