namespace MiniPR.Application.Exceptions;

/// <summary>
/// Thrown when an operation violates a domain workflow rule or encounters a concurrency conflict (maps to HTTP 409).
/// </summary>
public sealed class BusinessRuleException : Exception
{
    public BusinessRuleException(string message)
        : base(message)
    {
    }
}
