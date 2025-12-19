using FluentValidation;

namespace EmployeeWellness.Application.Commands.AddUserWithChallenge;

public class AddUserWithChallengeValidator : AbstractValidator<AddUserWithChallengeCommand>
{
    public AddUserWithChallengeValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("User ID is required.");

        RuleFor(x => x.ChallengeId)
            .NotEmpty().WithMessage("Challenge ID is required.");
    }
}
