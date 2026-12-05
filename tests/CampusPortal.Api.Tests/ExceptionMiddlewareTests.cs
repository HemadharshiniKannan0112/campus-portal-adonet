using System.Text.Json;
using CampusPortal.Api.DataAccess;
using CampusPortal.Api.Exceptions;
using CampusPortal.Api.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;

namespace CampusPortal.Api.Tests;

/// <summary>Verifies that exceptions become the correct HTTP status codes and JSON bodies.</summary>
public class ExceptionMiddlewareTests
{
    private static async Task<(int Status, JsonElement Body)> Run(Exception toThrow)
    {
        var middleware = new ExceptionHandlingMiddleware(_ => throw toThrow, NullLogger<ExceptionHandlingMiddleware>.Instance);
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(context);

        context.Response.Body.Position = 0;
        var json = await JsonDocument.ParseAsync(context.Response.Body);
        return (context.Response.StatusCode, json.RootElement.Clone());
    }

    [Theory]
    [InlineData(typeof(NotFoundException), 404)]
    [InlineData(typeof(ConflictException), 409)]
    [InlineData(typeof(BadRequestException), 400)]
    [InlineData(typeof(UnauthorizedException), 401)]
    public async Task KnownExceptions_MapToStatusCodes(Type exceptionType, int expected)
    {
        var ex = (Exception)Activator.CreateInstance(exceptionType, "friendly message")!;

        var (status, body) = await Run(ex);

        Assert.Equal(expected, status);
        Assert.Equal("friendly message", body.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task UnexpectedException_Returns500_WithoutLeakingDetails()
    {
        var (status, body) = await Run(new InvalidOperationException("SqlException: login failed for sa"));

        Assert.Equal(500, status);
        Assert.DoesNotContain("SqlException", body.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task DataAccessException_Returns503_WithFriendlyMessage()
    {
        // SqlException scenario: SQL Server is down or timed out (error -2).
        var (status, body) = await Run(new DataAccessException("Database error while trying to read courses.", DataAccessException.Timeout));

        Assert.Equal(503, status);
        Assert.Equal("The database is not available right now. Please try again shortly.", body.GetProperty("detail").GetString());
    }
}
