using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using StudentLedger.Api.Services;

namespace StudentLedger.Api.Middleware;

public sealed class ApiExceptionMiddleware(
    RequestDelegate next,
    ILogger<ApiExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (ApiException exception)
        {
            await WriteErrorAsync(context, exception.StatusCode, exception.Message);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException postgresException
                                                   && postgresException.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            logger.LogWarning(exception, "A database uniqueness constraint rejected the request.");
            await WriteErrorAsync(context, StatusCodes.Status409Conflict,
                "This record conflicts with an existing record. Refresh the page and try again.");
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "An unexpected API error occurred.");
            await WriteErrorAsync(context, StatusCodes.Status500InternalServerError,
                "Something went wrong while processing the request. Please try again.");
        }
    }

    private static async Task WriteErrorAsync(HttpContext context, int statusCode, string message)
    {
        if (context.Response.HasStarted)
        {
            return;
        }

        context.Response.Clear();
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsync(JsonSerializer.Serialize(new
        {
            status = statusCode,
            message
        }));
    }
}
