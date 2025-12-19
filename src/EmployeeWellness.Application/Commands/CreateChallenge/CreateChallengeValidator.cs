using FluentValidation;

namespace EmployeeWellness.Application.Commands.CreateChallenge;

public class CreateChallengeValidator : AbstractValidator<CreateChallengeCommand>
{
    public CreateChallengeValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Challenge name is required.")
            .MaximumLength(200).WithMessage("Challenge name cannot exceed 200 characters.");

        RuleFor(x => x.Goal)
            .NotEmpty().WithMessage("Challenge goal is required.")
            .MaximumLength(500).WithMessage("Challenge goal cannot exceed 500 characters.");

        RuleFor(x => x.StartDate)
            .NotEmpty().WithMessage("Start date is required.")
            .GreaterThanOrEqualTo(DateTime.UtcNow.Date)
            .WithMessage("Start date cannot be in the past.");

        RuleFor(x => x.EndDate)
            .NotEmpty().WithMessage("End date is required.")
            .GreaterThan(x => x.StartDate)
            .WithMessage("End date must be after start date.");

        RuleFor(x => x)
            .Must(x => (x.EndDate - x.StartDate).TotalDays >= 1)
            .WithMessage("Challenge must be at least 1 day long.");

        RuleFor(x => x)
            .Must(x => (x.EndDate - x.StartDate).TotalDays <= 365)
            .WithMessage("Challenge cannot be longer than 365 days.");
    }
}
