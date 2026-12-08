namespace StudentManagementAPI.Exceptions;

/// <summary>
/// Represents a data-integrity conflict such as a foreign-key or unique-constraint violation.
/// </summary>
public sealed class ConflictException : Exception
{
    public ConflictException(string message) : base(message)
    {
    }

    public ConflictException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
