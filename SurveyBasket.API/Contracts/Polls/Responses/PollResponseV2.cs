namespace SurveyBasket.API.Contracts.Polls.Responses;

public record PollResponseV2(
    int Id,
    string Title,
    string Summary,
    DateOnly StartsAt,
    DateOnly EndsAt
);
