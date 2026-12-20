namespace SurveyBasket.API.Contracts.Answers.Responses;

public record AnswerResponse(
    int Id,
    string Content,
    bool IsActive
);