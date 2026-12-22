using FluentValidation.TestHelper;
using SurveyBasket.API.Contracts.Votes.Requests;
using SurveyBasket.API.Contracts.Votes.Validators;

namespace SurveyBasket.UnitTests.Validators.Votes;

public class VoteRequestValidatorTests
{
    private readonly VoteRequestValidator _validator = new();

    [Fact]
    public void Validate_WithOneAnswerPerQuestion_ShouldNotHaveValidationErrors()
    {
        var request = new VoteRequest([new(1, 10), new(2, 20)]);

        var result = _validator.TestValidate(request);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_WithNullVoteAnswers_ShouldHaveVoteAnswersError()
    {
        var request = new VoteRequest(null!);

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.VoteAnswers);
    }

    [Fact]
    public void Validate_WithEmptyVoteAnswers_ShouldHaveVoteAnswersError()
    {
        var request = new VoteRequest([]);

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.VoteAnswers);
    }

    [Theory]
    [InlineData(0, 20, "VoteAnswers[1].QuestionId")]
    [InlineData(2, 0, "VoteAnswers[1].AnswerId")]
    public void Validate_WithInvalidIdInSecondAnswer_ShouldIdentifyInvalidField(
        int questionId, int answerId, string expectedProperty)
    {
        var request = new VoteRequest([new(1, 10), new(questionId, answerId)]);

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(expectedProperty);
    }

    [Fact]
    public void Validate_WithTwoAnswersForSameQuestion_ShouldRejectDuplicateQuestion()
    {
        var request = new VoteRequest([new(1, 10), new(1, 11)]);

        var result = _validator.TestValidate(request);

        result.ShouldHaveValidationErrorFor(x => x.VoteAnswers)
            .WithErrorMessage("Each question must have only one selected answer.");
    }
}
