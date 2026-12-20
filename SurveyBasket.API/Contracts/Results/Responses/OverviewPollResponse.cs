namespace SurveyBasket.API.Contracts.Results.Responses;

public record OverviewPollResponse(
    int Id,
    string Title,
    int TotalVotes
);
