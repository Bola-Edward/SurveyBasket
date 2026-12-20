namespace SurveyBasket.API.Contracts.Polls.Requests;

public record PollRequest(
    string Title,
    string Summary,
    DateOnly StartsAt,
    DateOnly EndsAt
);
