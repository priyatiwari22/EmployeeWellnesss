using EmployeeWellness.Domain.Common;
using EmployeeWellness.Domain.DTOs.Responses;
using MediatR;

namespace EmployeeWellness.Application.Commands.CreateChallengeWithAccess;

public record CreateChallengeWithAccessCommand(
    Guid RequestingUserId,
    string Name,
    string Goal,
    DateTime StartDate,
    DateTime EndDate
) : IRequest<Result<ChallengeResponse>>;
