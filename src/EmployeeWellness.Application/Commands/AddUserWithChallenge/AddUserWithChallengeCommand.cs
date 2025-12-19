using EmployeeWellness.Domain.Common;
using EmployeeWellness.Domain.DTOs.Responses;
using MediatR;

namespace EmployeeWellness.Application.Commands.AddUserWithChallenge;

public record AddUserWithChallengeCommand(
    Guid UserId,
    Guid ChallengeId
) : IRequest<Result<UserResponse>>;
