using FluentValidation;

namespace EmployeeWellness.Application.Commands.SubmitProgress;

public class SubmitProgressValidator : AbstractValidator<SubmitProgressCommand>
{
    public SubmitProgressValidator()
    {
        RuleFor(x => x.ChallengeId)
            .NotEmpty().WithMessage("Challenge ID is required.");

        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("User ID is required.");

        RuleFor(x => x.Value)
            .GreaterThan(0).WithMessage("Progress value must be greater than 0.")
            .LessThanOrEqualTo(1000000).WithMessage("Progress value cannot exceed 1,000,000.");

        RuleFor(x => x.Timestamp)
            .NotEmpty().WithMessage("Timestamp is required.")
            .LessThanOrEqualTo(DateTime.UtcNow.AddMinutes(5))
            .WithMessage("Timestamp cannot be in the future.");
    }
}
