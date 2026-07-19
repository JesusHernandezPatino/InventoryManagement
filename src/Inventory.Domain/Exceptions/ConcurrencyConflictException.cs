namespace Inventory.Domain.Exceptions;

public sealed class ConcurrencyConflictException : DomainException
{
    public ConcurrencyConflictException(string entityName, object key)
        : base($"{entityName} with key '{key}' was modified by another process. Please retry.")
    {
    }
}
