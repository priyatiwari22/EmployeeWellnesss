using EmployeeWellness.Domain.Common;
using EmployeeWellness.Domain.DTOs.Responses;
using MediatR;

namespace EmployeeWellness.Application.Queries.GetActiveChallenges;

public record GetActiveChallengesQuery(
    Guid UserId
) : IRequest<Result<List<ActiveChallengeDto>>>;
