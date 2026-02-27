using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using System.Net.Sockets;

namespace CleanArchitecture.WebApi.Middlewares.Exceptions;
internal sealed class DatabaseExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<DatabaseExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var npgsqlException = FindInnerException<NpgsqlException>(exception);
        if (npgsqlException is null)
            return false;

        logger.LogError(exception, "Database (Npgsql) exception occurred.");

        var postgresException = FindInnerException<PostgresException>(exception);
        var (statusCode, title, detail) = MapDatabaseError(postgresException, npgsqlException);

        httpContext.Response.StatusCode = statusCode;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Type = "DatabaseException",
                Title = title,
                Detail = detail,
                Status = httpContext.Response.StatusCode
            }
        });
    }

    private static bool IsConnectionFailure(NpgsqlException npgsqlException)
    {
        return npgsqlException.InnerException is SocketException
               || npgsqlException.Message.Contains("Failed to connect", StringComparison.OrdinalIgnoreCase)
               || npgsqlException.Message.Contains("timeout", StringComparison.OrdinalIgnoreCase);
    }

    private static (int StatusCode, string Title, string Detail) MapDatabaseError(
        PostgresException? postgresException,
        NpgsqlException npgsqlException)
    {
        if (postgresException is not null)
        {
            return postgresException.SqlState switch
            {
                PostgresErrorCodes.UniqueViolation => (
                    StatusCodes.Status409Conflict,
                    "Unique constraint violation.",
                    "The request conflicts with an existing record.")
                ,
                PostgresErrorCodes.ForeignKeyViolation => (
                    StatusCodes.Status409Conflict,
                    "Foreign key violation.",
                    "The request references data that does not exist or is still in use.")
                ,
                PostgresErrorCodes.NotNullViolation => (
                    StatusCodes.Status400BadRequest,
                    "Not-null constraint violation.",
                    "A required field is missing.")
                ,
                PostgresErrorCodes.CheckViolation => (
                    StatusCodes.Status400BadRequest,
                    "Check constraint violation.",
                    "The request violates a database validation rule.")
                ,
                PostgresErrorCodes.StringDataRightTruncation => (
                    StatusCodes.Status400BadRequest,
                    "Invalid data length.",
                    "One or more values exceed the allowed length.")
                ,
                PostgresErrorCodes.DeadlockDetected => (
                    StatusCodes.Status409Conflict,
                    "Database deadlock detected.",
                    "The operation conflicted with another transaction. Please retry.")
                ,
                _ => (
                    StatusCodes.Status500InternalServerError,
                    "Database operation failed.",
                    $"Database error with SQLSTATE '{postgresException.SqlState}'.")
            };
        }

        if (IsConnectionFailure(npgsqlException))
        {
            return (
                StatusCodes.Status503ServiceUnavailable,
                "Database unavailable.",
                "Cannot connect to the database right now. Please try again later.");
        }

        return (
            StatusCodes.Status500InternalServerError,
            "Database operation failed.",
            "A database error occurred while processing your request.");
    }

    private static TException? FindInnerException<TException>(Exception exception)
        where TException : Exception
    {
        Exception? current = exception;

        while (current is not null)
        {
            if (current is TException match)
                return match;

            current = current.InnerException;
        }

        return null;
    }
}
