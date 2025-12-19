namespace EmployeeWellness.Domain.DTOs.Requests;

public class CreateUserWithAdminRequest
{
    public Guid AdminUserId { get; set; }
    public string Username { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string Password { get; set; } = null!;
    public string FirstName { get; set; } = null!;
    public string LastName { get; set; } = null!;
    public string RoleName { get; set; } = "User";
}
