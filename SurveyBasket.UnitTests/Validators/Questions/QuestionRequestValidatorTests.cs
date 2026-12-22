using FluentValidation.TestHelper;
using SurveyBasket.API.Contracts.Questions.Requests;
using SurveyBasket.API.Contracts.Questions.Validators;

namespace SurveyBasket.UnitTests.Validators.Questions;

public class QuestionRequestValidatorTests
{
    private readonly QuestionRequestValidator _validator = new();
    private readonly QuestionRequest _validRequest = new("Do you agree?", ["Yes", "No"]);

    [Fact]
    public void Validate_WithTwoDistinctAnswersAndMaximumLengths_ShouldNotHaveValidationErrors()
    {
        var request = new QuestionRequest(new string('Q', 500), ["Yes", new string('A', 1000)]);

        var result = _validator.TestValidate(request);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(' ', 3)]
    [InlineData('Q', 501)]
    public void Validate_WithInvalidContent_ShouldHaveContentError(char character, int length)
    {
        var request = _validRequest with { Content = new string(character, length) };

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Content);
    }

    [Theory]
    [InlineData(' ', 3)]
    [InlineData('A', 1001)]
    public void Validate_WithInvalidSecondAnswer_ShouldIdentifySecondAnswer(char character, int length)
    {
        var request = _validRequest with { Answers = ["Yes", new string(character, length)] };

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor("Answers[1]");
    }

    [Fact]
    public void Validate_WithNullAnswers_ShouldHaveAnswersError()
    {
        var request = _validRequest with { Answers = null! };

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Answers);
    }

    [Fact]
    public void Validate_WithEmptyAnswers_ShouldHaveAnswersError()
    {
        var request = _validRequest with { Answers = [] };

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Answers);
    }

    [Fact]
    public void Validate_WithOneAnswer_ShouldRequireAtLeastTwoAnswers()
    {
        var request = _validRequest with { Answers = ["Yes"] };

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Answers)
            .WithErrorMessage("A question must have at least two answers.");
    }

    [Fact]
    public void Validate_WithAnswersDifferingOnlyByCase_ShouldRejectDuplicates()
    {
        var request = _validRequest with { Answers = ["Yes", "YES"] };

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.Answers)
            .WithErrorMessage("Duplicate answers are not allowed.");
    }
}
