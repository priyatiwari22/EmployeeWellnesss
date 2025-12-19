using FluentValidation;

namespace EmployeeWellness.Application.Commands.CreateChallengeWithAccess;

public class CreateChallengeWithAccessValidator : AbstractValidator<CreateChallengeWithAccessCommand>
{
    public CreateChallengeWithAccessValidator()
    {
        RuleFor(x => x.RequestingUserId)
            .NotEmpty().WithMessage("User ID is required.");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Challenge name is required.")
            .MaximumLength(200).WithMessage("Challenge name cannot exceed 200 characters.");

        RuleFor(x => x.Goal)
            .NotEmpty().WithMessage("Challenge goal is required.")
            .MaximumLength(500).WithMessage("Challenge goal cannot exceed 500 characters.");

        RuleFor(x => x.StartDate)
            .NotEmpty().WithMessage("Start date is required.");

        RuleFor(x => x.EndDate)
            .NotEmpty().WithMessage("End date is required.")
            .GreaterThan(x => x.StartDate)
            .WithMessage("End date must be after start date.");
    }
}
