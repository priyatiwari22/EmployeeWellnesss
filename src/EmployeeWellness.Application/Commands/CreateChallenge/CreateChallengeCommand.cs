using EmployeeWellness.Domain.Common;
using EmployeeWellness.Domain.DTOs.Responses;
using MediatR;

namespace EmployeeWellness.Application.Commands.CreateChallenge;

public record CreateChallengeCommand(
    string Name,
    string Goal,
    DateTime StartDate,
    DateTime EndDate
) : IRequest<Result<ChallengeResponse>>;
