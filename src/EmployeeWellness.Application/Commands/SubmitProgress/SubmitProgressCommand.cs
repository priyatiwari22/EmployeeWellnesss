using EmployeeWellness.Domain.Common;
using EmployeeWellness.Domain.DTOs.Responses;
using MediatR;

namespace EmployeeWellness.Application.Commands.SubmitProgress;

public record SubmitProgressCommand(
    Guid ChallengeId,
    Guid UserId,
    double Value,
    DateTime Timestamp
) : IRequest<Result<ProgressResponse>>;
