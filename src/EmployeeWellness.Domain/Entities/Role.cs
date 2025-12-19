namespace EmployeeWellness.Domain.Entities;

public class Role
{
    public Guid Id { get; set; }
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }

    // Navigation properties
    public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();

    // Predefined role names
    public static class Names
    {
        public const string Admin = "Admin";
        public const string User = "User";
    }
}
