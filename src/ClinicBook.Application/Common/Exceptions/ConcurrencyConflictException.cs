namespace ClinicBook.Application.Common.Exceptions;

/// <summary>
/// Signals that a write could not be committed because another request won a race
/// or violated a database uniqueness constraint.
/// </summary>
public sealed class ConcurrencyConflictException : Exception
{
    /// <summary>Initializes the exception.</summary>
    public ConcurrencyConflictException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
