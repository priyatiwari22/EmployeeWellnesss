using FluentValidation;

namespace EmployeeWellness.Application.Queries.GetActiveChallenges;

public class GetActiveChallengesValidator : AbstractValidator<GetActiveChallengesQuery>
{
    public GetActiveChallengesValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("User ID is required.");
    }
}
