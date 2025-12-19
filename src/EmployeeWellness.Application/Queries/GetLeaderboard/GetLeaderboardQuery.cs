using EmployeeWellness.Domain.Common;
using EmployeeWellness.Domain.DTOs.Responses;
using MediatR;

namespace EmployeeWellness.Application.Queries.GetLeaderboard;

public record GetLeaderboardQuery(
    Guid ChallengeId,
    int Count = 10
) : IRequest<Result<LeaderboardResponse>>;
