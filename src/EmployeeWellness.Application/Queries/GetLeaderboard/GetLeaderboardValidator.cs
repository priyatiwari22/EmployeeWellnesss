using FluentValidation;

namespace EmployeeWellness.Application.Queries.GetLeaderboard;

public class GetLeaderboardValidator : AbstractValidator<GetLeaderboardQuery>
{
    public GetLeaderboardValidator()
    {
        RuleFor(x => x.ChallengeId)
            .NotEmpty().WithMessage("Challenge ID is required.");

        RuleFor(x => x.Count)
            .InclusiveBetween(1, 100).WithMessage("Count must be between 1 and 100.");
    }
}
