using System.Text.Json;
using CampusPortal.Api.DataAccess;
using CampusPortal.Api.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace CampusPortal.Api.Middleware;

/// <summary>
/// Converts exceptions into consistent JSON ProblemDetails responses so the AngularJS client
/// can always show a friendly message. Unexpected errors are logged and returned as 500.
/// </summary>
public class ExceptionHandlingMiddleware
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
        catch (Exception ex)
        {
            var (status, title, detail) = ex switch
            {
                AppException app => (app.StatusCode, ReasonFor(app.StatusCode), app.Message),
                ArgumentException arg => (StatusCodes.Status400BadRequest, "Bad Request", arg.Message),
                DataAccessException => (StatusCodes.Status503ServiceUnavailable, "Service Unavailable",
                      "The database is not available right now. Please try again shortly."),
                _ => (StatusCodes.Status500InternalServerError, "Server Error",
                      "An unexpected error occurred. Please try again later.")
            };

            if (status >= StatusCodes.Status500InternalServerError)
                _logger.LogError(ex, "Unhandled exception for {Method} {Path}", context.Request.Method, context.Request.Path);

            var problem = new ProblemDetails { Status = status, Title = title, Detail = detail, Instance = context.Request.Path };
            context.Response.Clear();
            context.Response.StatusCode = status;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsync(JsonSerializer.Serialize(problem, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        }
    }

    private static string ReasonFor(int status) => status switch
    {
        400 => "Bad Request",
        401 => "Unauthorized",
        403 => "Forbidden",
        404 => "Not Found",
        409 => "Conflict",
        _ => "Error"
    };
}
