namespace CleanArchitecture.Domain.Exceptions;

public sealed class DbConnectionException : Exception
{
    public DbConnectionException()
        : base("Unable to connect to the database. The service is temporarily unavailable.") { }

    public DbConnectionException(string message)
        : base(message) { }

    public DbConnectionException(string message, Exception innerException)
        : base(message, innerException) { }

    public DbConnectionException(Exception innerException)
        : base("Unable to connect to the database. The service is temporarily unavailable.", innerException) { }
}
