using Asp.Versioning;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.OpenApi;
using SurveyBasket.API.Authentication.Filters;
using SurveyBasket.API.Contracts.Question.Responses;
using SurveyBasket.API.Features.Polls.Commands.CreatePoll;
using SurveyBasket.API.Features.Polls.Commands.DeletePoll;
using SurveyBasket.API.Features.Polls.Commands.TogglePublish;
using SurveyBasket.API.Features.Polls.Commands.UpdatePoll;
using SurveyBasket.API.Features.Polls.Queries.GetCurrentPolls;
using SurveyBasket.API.Features.Polls.Queries.GetPollById;
using SurveyBasket.API.Features.Polls.Queries.GetPolls;
using SurveyBasket.API.Features.Questions.Commands.CreateQuestion;
using SurveyBasket.API.Features.Questions.Commands.ToggleQuestionStatus;
using SurveyBasket.API.Features.Questions.Commands.UpdateQuestion;
using SurveyBasket.API.Features.Questions.Queries.GetAvailableQuestions;
using SurveyBasket.API.Features.Questions.Queries.GetQuestionById;
using SurveyBasket.API.Features.Questions.Queries.GetQuestions;
using SurveyBasket.API.Features.Votes.Commands.SubmitVote;
using SurveyBasket.API.Health;
using System.Threading.RateLimiting;

namespace SurveyBasket.API;

public static class DependencyInjection
{
    public static IServiceCollection AddServices(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection") ??
            throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

        services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(connectionString));
        services.AddControllers();

        services.AddCors(options => options.AddDefaultPolicy(builder => builder
                .AllowAnyMethod()
                .AllowAnyHeader()
                .WithOrigins(configuration.GetSection("AllowedOrigins").Get<string[]>()!))
        );

        services.AddMapasterConfiguration();
        services.AddFluentValidationConfiguration();
        services.AddAuthConfiguration(configuration);
        services.AddCachingConfiguration(configuration);

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IResultService, ResultService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IRoleService, RoleService>();
        services.AddScoped<IEmailConfirmationService, EmailConfirmationService>();

        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddProblemDetails();

        services.Configure<EmailSettings>(configuration.GetSection(nameof(EmailSettings)));
        services.AddScoped<IEmailService, EmailService>();
        services.AddBackgroundJobsConfiguration(configuration);

        services.AddHealthChecks()
            .AddDbContextCheck<ApplicationDbContext>(tags: ["ready"])
            .AddRedis(configuration.GetConnectionString("Redis")!, name: "redis", tags: ["optional"])
            .AddHangfire(options =>
            {
                options.MinimumAvailableServers = 1;
            }, name: "hangfire", tags: ["background"])
            .AddCheck<EmailHealthCheck>("email", tags: ["external"]);

        services.AddRateLimitingServices();
        services.AddApiVersioningAndOpenApiConfiguration();
        services.AddCqrs();

        return services;
    }

    public static IServiceCollection AddMapasterConfiguration(this IServiceCollection services)
    {
        TypeAdapterConfig.GlobalSettings.Scan(typeof(MappingConfiguration).Assembly);
        return services;
    }

    public static IServiceCollection AddFluentValidationConfiguration(this IServiceCollection services)
    {
        // To Add Any Other Validators
        services
            .AddFluentValidationAutoValidation()
            .AddValidatorsFromAssemblyContaining<PollRequestValidator>();
        return services;
    }

    public static IServiceCollection AddAuthConfiguration(this IServiceCollection services, IConfiguration configuration)
    {

        services.AddIdentity<ApplicationUser, ApplicationRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

        services.AddTransient<IAuthorizationHandler, PermissionAuthorizationHandler>();
        services.AddTransient<IAuthorizationPolicyProvider, PermissionAuthorizationPolicyProvider>();

        services.AddSingleton<IJwtProvider, JwtProvider>();

        //services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        var jwtSettings = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>();

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;

        }).AddJwtBearer(o =>
        {
            o.SaveToken = true;
            o.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings?.Key!)),
                ValidIssuer = jwtSettings?.Issuer,
                ValidAudience = jwtSettings?.Audience
            };
        });

        services.Configure<IdentityOptions>(option =>
        {
            option.Password.RequiredLength = 8;
            option.User.RequireUniqueEmail = true;
            option.SignIn.RequireConfirmedEmail = true;
        });

        return services;
    }

    public static IServiceCollection AddCachingConfiguration(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = configuration.GetConnectionString("Redis");
        });

        services.AddHybridCache(options =>
        {
            options.DefaultEntryOptions = new HybridCacheEntryOptions
            {
                Expiration = TimeSpan.FromMinutes(10),
                LocalCacheExpiration = TimeSpan.FromMinutes(5)
            };
        });

        return services;
    }

    public static IServiceCollection AddBackgroundJobsConfiguration(this IServiceCollection services, IConfiguration configuration)
    {
        // Add Hangfire services.
        services.AddHangfire(config => config
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UseSqlServerStorage(configuration.GetConnectionString("HangfireConnection")));

        // Add the processing server as IHostedService
        services.AddHangfireServer();

        services.Configure<HangfireSettings>(configuration.GetSection("HangfireSettings"));

        return services;
    }

    public static IServiceCollection AddRateLimitingServices(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.AddPolicy("ipLimit", httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 2,
                        Window = TimeSpan.FromSeconds(20),
                        QueueLimit = 0,
                        AutoReplenishment = true
                    }
                )
            );

            options.AddPolicy("userLimit", httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: httpContext.User.GetUserId(),
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 2,
                        Window = TimeSpan.FromSeconds(20),
                        QueueLimit = 0,
                        AutoReplenishment = true
                    }
                )
            );

        });

        return services;
    }

    public static IServiceCollection AddApiVersioningAndOpenApiConfiguration(this IServiceCollection services)
    {
        services.AddApiVersioning(options =>
        {
            options.DefaultApiVersion = new ApiVersion(1, 0);
            options.AssumeDefaultVersionWhenUnspecified = true;
            options.ReportApiVersions = true;
        })
        .AddApiExplorer(options =>
        {
            options.GroupNameFormat = "'v'VVV";
            options.SubstituteApiVersionInUrl = true;
        })
        .AddOpenApi(options =>
        {
            options.Document.AddDocumentTransformer(
                (document, context, cancellationToken) =>
                {
                    document.Components ??= new OpenApiComponents();

                    document.Components.SecuritySchemes ??=
                        new Dictionary<string, IOpenApiSecurityScheme>();

                    document.Components.SecuritySchemes["Bearer"] =
                        new OpenApiSecurityScheme
                        {
                            Type = SecuritySchemeType.Http,
                            Scheme = "bearer",
                            BearerFormat = "JWT",
                            Description = "Enter JWT Bearer token"
                        };

                    return Task.CompletedTask;
                });
        });

        return services;
    }


    public static IServiceCollection AddCqrs(this IServiceCollection services)
    {
        services.AddScoped<ICommandHandler<CreatePollCommand, Result<PollResponse>>, CreatePollCommandHandler>();
        services.AddScoped<ICommandHandler<DeletePollCommand, Result>, DeletePollCommandHandler>();
        services.AddScoped<ICommandHandler<TogglePublishCommand, Result>, TogglePublishCommandHandler>();
        services.AddScoped<ICommandHandler<UpdatePollCommand, Result>, UpdatePollCommandHandler>();
        services.AddScoped<IQueryHandler<GetPollsQuery, IEnumerable<PollResponse>>, GetPollsQueryHandler>();
        services.AddScoped<IQueryHandler<GetCurrentPollsV1Query, IEnumerable<PollResponse>>, GetCurrentPollsV1QueryHandler>();
        services.AddScoped<IQueryHandler<GetCurrentPollsV2Query, IEnumerable<PollResponseV2>>, GetCurrentPollsV2QueryHandler>();
        services.AddScoped<IQueryHandler<GetPollByIdQuery, Result<PollResponse>>, GetPollByIdQueryHandler>();
        services.AddScoped<ICommandHandler<CreateQuestionCommand, Result<QuestionResponse>>, CreateQuestionCommandHandler>();
        services.AddScoped<ICommandHandler<UpdateQuestionCommand, Result>, UpdateQuestionCommandHandler>();
        services.AddScoped<ICommandHandler<ToggleQuestionStatusCommand, Result>, ToggleQuestionStatusCommandHandler>();
        services.AddScoped<IQueryHandler<GetQuestionsQuery, Result<PaginatedList<QuestionResponse>>>, GetQuestionsQueryHandler>();
        services.AddScoped<IQueryHandler<GetQuestionByIdQuery, Result<QuestionResponse>>, GetQuestionByIdQueryHandler>();
        services.AddScoped<IQueryHandler<GetAvailableQuestionsQuery, Result<IEnumerable<QuestionResponse>>>, GetAvailableQuestionsQueryHandler>();
        services.AddScoped<ICommandHandler<SubmitVoteCommand, Result>, SubmitVoteCommandHandler>();
        return services;
    }

}
