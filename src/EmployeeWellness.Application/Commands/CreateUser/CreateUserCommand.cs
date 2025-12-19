using EmployeeWellness.Domain.Common;
using EmployeeWellness.Domain.DTOs.Responses;
using MediatR;

namespace EmployeeWellness.Application.Commands.CreateUser;

public record CreateUserCommand(
    string Username,
    string Email,
    string Password,
    string FirstName,
    string LastName,
    string RoleName
) : IRequest<Result<UserResponse>>;
