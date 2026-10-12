using BusinessManagement.SharedKernel.Domain;
using FluentAssertions;
using Xunit;

namespace BusinessManagement.UnitTests.SharedKernel;

public class ResultTests
{
    [Fact]
    public void Success_WhenCalled_ShouldHaveIsSuccessTrue()
    {
        // Act
        var result = Result.Success();

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.IsFailure.Should().BeFalse();
        result.Error.Should().Be(Error.None);
    }

    [Fact]
    public void Failure_WhenCalled_ShouldHaveIsFailureTrueAndContainError()
    {
        // Arrange
        var error = Error.Validation("Email", "Email is required");

        // Act
        var result = Result.Failure(error);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(error);
        result.Error.Code.Should().Be("VALIDATION_EMAIL");
    }

    [Fact]
    public void SuccessGeneric_WhenValueProvided_ShouldReturnGivenValue()
    {
        // Act
        var result = Result.Success(42);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(42);
    }

    [Fact]
    public void FailureGeneric_WhenAccessingValue_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var error = Error.NotFound("Product", "PROD-001");
        var result = Result.Failure<string>(error);

        // Act
        var act = () => result.Value;

        // Assert
        act.Should().Throw<InvalidOperationException>();
    }
}
