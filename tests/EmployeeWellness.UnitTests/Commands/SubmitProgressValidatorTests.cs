using EmployeeWellness.Application.Commands.SubmitProgress;
using FluentValidation.TestHelper;
using Xunit;

namespace EmployeeWellness.UnitTests.Commands;

public class SubmitProgressValidatorTests
{
    private readonly SubmitProgressValidator _validator;

    public SubmitProgressValidatorTests()
    {
        _validator = new SubmitProgressValidator();
    }

    [Fact]
    public void Validate_ValidCommand_PassesValidation()
    {
        // Arrange
        var command = new SubmitProgressCommand(
            Guid.NewGuid(),
            Guid.NewGuid(),
            100.0,
            DateTime.UtcNow);

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_EmptyChallengeId_FailsValidation()
    {
        // Arrange
        var command = new SubmitProgressCommand(
            Guid.Empty,
            Guid.NewGuid(),
            100.0,
            DateTime.UtcNow);

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.ChallengeId);
    }

    [Fact]
    public void Validate_EmptyUserId_FailsValidation()
    {
        // Arrange
        var command = new SubmitProgressCommand(
            Guid.NewGuid(),
            Guid.Empty,
            100.0,
            DateTime.UtcNow);

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.UserId);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-100)]
    public void Validate_ValueNotGreaterThanZero_FailsValidation(double value)
    {
        // Arrange
        var command = new SubmitProgressCommand(
            Guid.NewGuid(),
            Guid.NewGuid(),
            value,
            DateTime.UtcNow);

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Value);
    }

    [Fact]
    public void Validate_ValueExceedsMaximum_FailsValidation()
    {
        // Arrange
        var command = new SubmitProgressCommand(
            Guid.NewGuid(),
            Guid.NewGuid(),
            1_000_001, // Exceeds 1,000,000 max
            DateTime.UtcNow);

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Value);
    }

    [Fact]
    public void Validate_ValueAtMaximum_PassesValidation()
    {
        // Arrange
        var command = new SubmitProgressCommand(
            Guid.NewGuid(),
            Guid.NewGuid(),
            1_000_000, // Exactly at max
            DateTime.UtcNow);

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldNotHaveValidationErrorFor(x => x.Value);
    }

    [Fact]
    public void Validate_TimestampTooFarInFuture_FailsValidation()
    {
        // Arrange
        var command = new SubmitProgressCommand(
            Guid.NewGuid(),
            Guid.NewGuid(),
            100.0,
            DateTime.UtcNow.AddMinutes(10)); // More than 5 minutes in future

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Timestamp);
    }

    [Fact]
    public void Validate_TimestampSlightlyInFuture_PassesValidation()
    {
        // Arrange
        var command = new SubmitProgressCommand(
            Guid.NewGuid(),
            Guid.NewGuid(),
            100.0,
            DateTime.UtcNow.AddMinutes(2)); // Less than 5 minutes in future

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldNotHaveValidationErrorFor(x => x.Timestamp);
    }

    [Fact]
    public void Validate_TimestampInPast_PassesValidation()
    {
        // Arrange
        var command = new SubmitProgressCommand(
            Guid.NewGuid(),
            Guid.NewGuid(),
            100.0,
            DateTime.UtcNow.AddHours(-1)); // In the past

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldNotHaveValidationErrorFor(x => x.Timestamp);
    }

    [Fact]
    public void Validate_MultipleErrors_ReturnsAllErrors()
    {
        // Arrange
        var command = new SubmitProgressCommand(
            Guid.Empty,
            Guid.Empty,
            -1,
            DateTime.UtcNow.AddMinutes(10));

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.ChallengeId);
        result.ShouldHaveValidationErrorFor(x => x.UserId);
        result.ShouldHaveValidationErrorFor(x => x.Value);
        result.ShouldHaveValidationErrorFor(x => x.Timestamp);
    }
}
