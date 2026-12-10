using Microsoft.Extensions.Caching.Hybrid;
using SurveyBasket.API.Contracts.Common.Requests;
using SurveyBasket.API.Contracts.Question.Responses;

namespace SurveyBasket.API.Services.Implementations;

public class QuestionService(ApplicationDbContext context, HybridCache hybridCache) : IQuestionService
{
    private readonly ApplicationDbContext _context = context;
    private readonly HybridCache _hybridCache = hybridCache;

    public async Task<Result<PaginatedList<QuestionResponse>>> GetAllAsync(int pollId, RequestFilters filters, CancellationToken cancellationToken)
    {
        var pollIsExist = await _context.polls.AnyAsync(p => p.Id == pollId, cancellationToken);

        if (!pollIsExist)
            return Result<PaginatedList<QuestionResponse>>.Failure(QuestionErrors.PollNotFound);

        // 2. Search
        var searchValue = filters.SearchValue?.Trim();

        var questionsQuery = _context.Questions
            .Where(q => q.PollId == pollId && (string.IsNullOrEmpty(filters.SearchValue) || q.Content.Contains(filters.SearchValue)))
            .AsNoTracking();

        // 3. Sorting
        questionsQuery = filters.SortColumn?.ToLower() switch
        {
            "content" => filters.SortDirection?.ToUpper() == "DESC"
                ? questionsQuery.OrderByDescending(q => q.Content).ThenBy(q => q.Id)
                : questionsQuery.OrderBy(q => q.Content).ThenBy(q => q.Id),

            "id" => filters.SortDirection?.ToUpper() == "DESC"
                ? questionsQuery.OrderByDescending(q => q.Id)
                : questionsQuery.OrderBy(q => q.Id),

            _ => questionsQuery.OrderBy(q => q.Id)
        };

        // 4. Projection + Pagination
        var response = await PaginatedList<QuestionResponse>.CreateAsync(questionsQuery.ProjectToType<QuestionResponse>(), filters.PageNumber, filters.PageSize, cancellationToken);

        return Result<PaginatedList<QuestionResponse>>.Success(response);
    }

    public async Task<Result<IEnumerable<QuestionResponse>>> GetAvailableAsync(int pollId, CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var poll = await _context.polls
            .SingleOrDefaultAsync(
                x => x.Id == pollId &&
                     x.IsPublished &&
                     x.StartsAt <= today &&
                     x.EndsAt >= today,
                cancellationToken);

        if (poll is null)
            return Result<IEnumerable<QuestionResponse>>.Failure(PollErrors.NotFound);

        var cacheKey = $"polls:{pollId}:available-questions";

        var response = await _hybridCache.GetOrCreateAsync(cacheKey,
            async token =>
            {
                var questions = await _context.Questions
                    .Where(x => x.PollId == pollId)
                    .Include(x => x.Answers)
                    .AsNoTracking()
                    .ToListAsync(token);

                return questions.Adapt<List<QuestionResponse>>();
            },
            cancellationToken: cancellationToken
        );

        return Result<IEnumerable<QuestionResponse>>.Success(response);
    }

    public async Task<Result<QuestionResponse>> AddAsync(int pollId, QuestionRequest request, CancellationToken cancellationToken)
    {
        var pollIsExist = await _context.polls.AnyAsync(p => p.Id == pollId, cancellationToken);

        if (!pollIsExist)
            return Result<QuestionResponse>.Failure(QuestionErrors.PollNotFound);

        var questionIsExist = await _context.Questions.AnyAsync(q => q.Content == request.Content && q.PollId == pollId && q.IsActive, cancellationToken);

        if (questionIsExist)
            return Result<QuestionResponse>.Failure(QuestionErrors.DuplicateContent);

        var question = request.Adapt<Question>();
        question.PollId = pollId;

        question.Answers = request.Answers.Select(answer => new Answer { Content = answer }).ToList();

        await _context.Questions.AddAsync(question, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        await InvalidateAvailableQuestionsCacheAsync(pollId, cancellationToken);

        return Result<QuestionResponse>.Success(question.Adapt<QuestionResponse>());
    }


    public async Task<Result<QuestionResponse>> GetByIdAsync(int pollId, int questionId, CancellationToken cancellationToken = default)
    {
        var question = await _context.Questions
        .Where(q => q.PollId == pollId && q.Id == questionId && q.IsActive)
        .Include(q => q.Answers.Where(a => a.IsActive))
        .FirstOrDefaultAsync(cancellationToken);

        if (question is null)
            return Result<QuestionResponse>.Failure(QuestionErrors.NotFound);

        return Result<QuestionResponse>.Success(question.Adapt<QuestionResponse>());
    }

    public async Task<Result> UpdateAsync(int pollId, int questionId, QuestionRequest request, CancellationToken cancellationToken)
    {
        var question = await _context.Questions
            .IgnoreQueryFilters()
            .Include(x => x.Answers)
            .SingleOrDefaultAsync(x => x.PollId == pollId && x.Id == questionId, cancellationToken);

        if (question is null)
            return Result.Failure(QuestionErrors.NotFound);

        var questionIsExists = await _context.Questions
            .AnyAsync(x =>
                x.PollId == pollId &&
                x.Id != questionId &&
                x.Content == request.Content, cancellationToken);

        if (questionIsExists)
            return Result.Failure(QuestionErrors.DuplicateContent);

        question.Content = request.Content;

        // Get current answers
        var currentAnswers = question.Answers.Select(x => x.Content).ToList();

        // Find new answers
        var newAnswers = request.Answers.Except(currentAnswers, StringComparer.OrdinalIgnoreCase).ToList();

        // Add new answers
        newAnswers.ForEach(answer =>
        {
            question.Answers.Add(new Answer { Content = answer });
        });

        // Activate or deactivate answers
        question.Answers.ToList().ForEach(answer =>
        {
            answer.IsActive = request.Answers.Contains(answer.Content, StringComparer.OrdinalIgnoreCase);
        });

        await _context.SaveChangesAsync(cancellationToken);

        await InvalidateAvailableQuestionsCacheAsync(pollId, cancellationToken);

        return Result.Success();
    }


    public async Task<Result> ToggleStatusAsync(int pollId, int questionId, CancellationToken cancellationToken)
    {
        var question = await _context.Questions
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(x => x.PollId == pollId && x.Id == questionId, cancellationToken);

        if (question is null)
            return Result.Failure(QuestionErrors.NotFound);

        question.IsActive = !question.IsActive;

        await _context.SaveChangesAsync(cancellationToken);

        await InvalidateAvailableQuestionsCacheAsync(pollId, cancellationToken);

        return Result.Success();
    }

    private async Task InvalidateAvailableQuestionsCacheAsync(int pollId, CancellationToken cancellationToken)
    {
        var cacheKey = $"polls:{pollId}:available-questions";

        await _hybridCache.RemoveAsync(cacheKey, cancellationToken);
    }
}
