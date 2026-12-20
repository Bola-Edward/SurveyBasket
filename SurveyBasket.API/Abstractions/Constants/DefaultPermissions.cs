namespace SurveyBasket.API.Abstractions.Constants;

public static class DefaultPermissions
{
    public const string Type = "Permission";

    // Polls
    public const string PollsRead = "polls:read";
    public const string PollsReadCurrent = "polls:read-current";
    public const string PollsCreate = "polls:create";
    public const string PollsUpdate = "polls:update";
    public const string PollsDelete = "polls:delete";

    // Questions
    public const string QuestionsRead = "questions:read";
    public const string QuestionsCreate = "questions:create";
    public const string QuestionsUpdate = "questions:update";

    // Votes
    public const string VotesRead = "votes:read";
    public const string VotesCreate = "votes:create";

    // Results
    public const string ResultsRead = "results:read";

    // Users
    public const string UsersRead = "users:read";
    public const string UsersCreate = "users:create";
    public const string UsersUpdate = "users:update";

    // Roles
    public const string RolesRead = "roles:read";
    public const string RolesCreate = "roles:create";
    public const string RolesUpdate = "roles:update";

    // Return All Permissions
    public static IList<string> GetAllPermissions()
    {
        return typeof(DefaultPermissions)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(x => x.IsLiteral && !x.IsInitOnly && x.Name != nameof(Type))
            .Select(x => x.GetRawConstantValue() as string)
            .ToList()!;
    }
}
