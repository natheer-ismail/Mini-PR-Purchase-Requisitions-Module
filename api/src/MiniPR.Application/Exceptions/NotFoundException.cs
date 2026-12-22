namespace MiniPR.Application.Exceptions;

/// <summary>
/// Thrown when a requested entity does not exist (maps to HTTP 404).
/// </summary>
public sealed class NotFoundException : Exception
{
    public NotFoundException(string message)
        : base(message)
    {
    }

    public NotFoundException(string entityName, object key)
        : base($"{entityName} with ID '{key}' was not found.")
    {
    }
}
