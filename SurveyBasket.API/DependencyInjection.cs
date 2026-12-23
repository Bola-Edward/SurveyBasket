using Asp.Versioning;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.OpenApi;
using SurveyBasket.API.Authentication.Filters;
using SurveyBasket.API.ExceptionHandling;
using SurveyBasket.API.Health;
using System.Threading.RateLimiting;

namespace SurveyBasket.API;

public static class DependencyInjection
{
    public static IServiceCollection AddServices(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = GetRequiredConnectionString(configuration, "DefaultConnection");
        var redisConnection = GetRequiredConnectionString(configuration, "Redis");
        GetRequiredConnectionString(configuration, "HangfireConnection");
        var allowedOrigins = GetAllowedOrigins(configuration);

        services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(connectionString));
        services.AddControllers();

        services.AddCors(options => options.AddDefaultPolicy(builder => builder
                .AllowAnyMethod()
                .AllowAnyHeader()
                .WithOrigins(allowedOrigins))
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

        services.AddOptions<EmailSettings>()
            .Bind(configuration.GetSection(nameof(EmailSettings)))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddScoped<IEmailService, EmailService>();
        services.AddBackgroundJobsConfiguration(configuration);

        services.AddHealthChecks()
            .AddDbContextCheck<ApplicationDbContext>(tags: ["ready"])
            .AddRedis(redisConnection, name: "redis", tags: ["optional"])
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

    private static string GetRequiredConnectionString(IConfiguration configuration, string name)
    {
        var value = configuration.GetConnectionString(name);
        if (string.IsNullOrWhiteSpace(value))
            throw new InvalidOperationException($"Configuration 'ConnectionStrings:{name}' is required and cannot be blank.");

        return value;
    }

    private static string[] GetAllowedOrigins(IConfiguration configuration)
    {
        var section = configuration.GetSection("AllowedOrigins");
        // The JSON configuration provider can represent an empty array as an empty string.
        if (!string.IsNullOrEmpty(section.Value))
            throw new InvalidOperationException("Configuration 'AllowedOrigins' must be an array of HTTP or HTTPS origins.");

        var origins = new List<string>();
        foreach (var entry in section.GetChildren())
        {
            if (!int.TryParse(entry.Key, out var index) || index < 0)
                throw new InvalidOperationException("Configuration 'AllowedOrigins' requires numeric array indices.");

            var value = entry.Value;
            if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) ||
                uri.Scheme is not ("http" or "https") ||
                !uri.IsWellFormedOriginalString() ||
                uri.HostNameType is UriHostNameType.Unknown or UriHostNameType.Basic ||
                value.EndsWith(':') ||
                // Check the raw authority so URI normalization cannot hide paths such as /a/..
                value.AsSpan(uri.Scheme.Length + "://".Length).ContainsAny("/\\?#@*"))
            {
                throw new InvalidOperationException(
                    $"Configuration 'AllowedOrigins[{index}]' must be an absolute HTTP or HTTPS origin (scheme, host and optional port only).");
            }

            origins.Add(uri.GetLeftPart(UriPartial.Authority));
        }

        return origins.ToArray();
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
        services.AddMediatR(config => config.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly));

        return services;
    }

}
