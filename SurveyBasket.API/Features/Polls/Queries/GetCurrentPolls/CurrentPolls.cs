namespace SurveyBasket.API.Features.Polls.Queries.GetCurrentPolls;

internal static class CurrentPolls
{
    internal static IQueryable<Poll> CurrentOn(this IQueryable<Poll> polls, DateOnly day) =>
        polls.Where(p => p.IsPublished && p.StartsAt <= day && p.EndsAt >= day);
}
