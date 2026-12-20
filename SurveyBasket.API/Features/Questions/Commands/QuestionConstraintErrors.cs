using Microsoft.Data.SqlClient;

namespace SurveyBasket.API.Features.Questions.Commands;

internal static class QuestionConstraintErrors
{
    public static bool IsDuplicateContent(DbUpdateException exception) =>
        exception.InnerException is SqlException { Number: 2601 } sql &&
        sql.Message.Contains("IX_Questions_PollId_Content", StringComparison.Ordinal);
}
