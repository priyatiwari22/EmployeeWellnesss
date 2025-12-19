namespace EmployeeWellness.Domain.Exceptions;

public class ValidationException : DomainException
{
    public List<string> Errors { get; }

    public ValidationException(string error)
        : base("One or more validation errors occurred.")
    {
        Errors = new List<string> { error };
    }

    public ValidationException(List<string> errors)
        : base("One or more validation errors occurred.")
    {
        Errors = errors;
    }

    public ValidationException(IEnumerable<string> errors)
        : base("One or more validation errors occurred.")
    {
        Errors = errors.ToList();
    }
}
