namespace EmployeeWellness.Domain.Exceptions;

public class ConcurrencyException : DomainException
{
    public string EntityName { get; }
    public object Key { get; }

    public ConcurrencyException(string entityName, object key)
        : base($"A concurrency conflict occurred while updating {entityName} with key '{key}'. The entity has been modified by another process.")
    {
        EntityName = entityName;
        Key = key;
    }
}
