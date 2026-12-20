namespace SurveyBasket.API.Contracts.Questions.Responses;

public record QuestionResponse(
    int Id,
    string Content,
    bool IsActive,
    List<AnswerResponse> Answers
);
