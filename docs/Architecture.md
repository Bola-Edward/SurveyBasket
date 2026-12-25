# SurveyBasket architecture

[Project overview](../README.md) · [Database model and constraints](ERD.md)

SurveyBasket is an ASP.NET Core 10 survey API. Administrators publish polls and review results. Members retrieve current questions and submit votes. The API runs as a **single-assembly modular monolith**. Its modules share a process, dependency injection container and application database. The [unit tests](../SurveyBasket.UnitTests/) run separately from the API.

This guide describes the source at `e95bcbe`. The [recorded deployment](../README.md#recorded-production-deployment) used IIS on the MonsterASP.NET Free Plan. The hosting boundary below reflects that deployment history. The connections show dependencies configured in code.

## Application dependencies and hosting

```mermaid
flowchart TB
    Client["HTTP client"] --> IIS["IIS"]
    subgraph API["SurveyBasket.API"]
        Web["ASP.NET Core controllers"] --> CQ["MediatR handlers"]
        Web --> Svc["Application services"]
        CQ --> Db["ApplicationDbContext"]
        Svc --> Db
        Svc --> Identity["Identity managers"]
        Identity --> Db
        CQ --> Cache["HybridCache"]
        CQ --> ClientJobs["Hangfire client"]
        Svc --> ClientJobs
        Worker["Hangfire server"] --> Jobs["Job methods"]
        Jobs --> Db
        Jobs --> Identity
        Jobs --> Mail["EmailService"]
    end
    IIS --> Web
    Db --> AppSQL[("Application SQL Server database")]
    Cache --> Redis[("Redis")]
    ClientJobs -->|Persist| JobSQL[("Hangfire SQL Server storage")]
    Worker -->|Fetch| JobSQL
    Mail --> SMTP["SMTP"]
```

Arrows summarize dependencies across each group. Individual handlers and jobs use different subsets. The Hangfire server runs inside the API process.

| Source boundary | Responsibility |
| --- | --- |
| [Controllers](../SurveyBasket.API/Controllers/) and [Contracts](../SurveyBasket.API/Contracts/) | HTTP routing, access rules, request binding, validation and response contracts |
| [Features](../SurveyBasket.API/Features/) | Poll, question and voting commands and queries |
| [Services](../SurveyBasket.API/Services/Implementations/) | Accounts, authentication, users, roles, reporting, notifications and email |
| [Authentication](../SurveyBasket.API/Authentication/) | JWT handling and permission policies |
| [Entities](../SurveyBasket.API/Entities/) and [Persistence](../SurveyBasket.API/Persistence/) | Domain state, Identity, mapping, audit fields, migrations and seeding |

[ApplicationDbContext](../SurveyBasket.API/Persistence/ApplicationDbContext.cs) extends `IdentityDbContext<ApplicationUser, ApplicationRole, string>`. Handlers and services query EF Core directly where needed. Identity managers use stores backed by the same context. Most write operations use EF Core change tracking and `SaveChangesAsync`, while selected user and role operations use direct bulk operations such as `ExecuteUpdateAsync` and `ExecuteDeleteAsync`. There is no custom repository or unit-of-work layer. Commands and queries share the same database.

## Startup

[Program.cs](../SurveyBasket.API/Program.cs) composes the application through [DependencyInjection.AddServices](../SurveyBasket.API/DependencyInjection.cs). The diagram groups startup operations in source order.

```mermaid
flowchart TB
    A["Create builder and register services"] --> B{"Production?"}
    B -->|Yes| C["Configure private key storage and resolve log path"]
    B -->|No| D["Configure Serilog and build app"]
    C --> D
    D --> E["Run Admin seeder"]
    E --> F["Map documentation routes when enabled"]
    F --> G["Configure request logging, HTTPS and dashboard"]
    G --> H["Register or update daily notification job"]
    H --> I["Configure remaining middleware and map endpoints"]
    I --> J["Run host with in-process Hangfire server"]
```

- Registration requires application SQL, Hangfire SQL and Redis connection settings. Hangfire uses its own configured SQL storage. The recorded deployment used two separate databases.
- [DatabaseSeeder.SeedAsync](../SurveyBasket.API/Persistence/Seeding/DatabaseSeeder.cs) requires the Admin role to exist, finds or creates the configured user and ensures role membership. Application migrations are a [separate preparation step](../README.md#3-apply-the-existing-migrations).
- Development or an enabled `OpenApi:Enabled` setting maps OpenAPI documents, Scalar and the root redirect. Registration of the daily job occurs during startup, outside the HTTP request path.

## HTTP request lifecycle

This diagram follows a controller request that continues through the pipeline. Redirects, authentication challenges, authorization failures, throttling and validation failures can end the request earlier.

```mermaid
flowchart TB
    A["Endpoint routing"] --> B["Framework authentication with JWT bearer defaults"]
    B --> C["Serilog request logging and HTTPS redirection"]
    C --> D["CORS and explicit authorization"]
    D --> E["Exception handler wraps downstream processing"]
    E --> F["Endpoint rate limiting"]
    F --> G["MVC binding and FluentValidation"]
    G --> H["Controller action"]
    H -->|ISender| I["MediatR handler"]
    H -->|Service interface| J["Application service"]
    I --> K["Controller maps result to HTTP response"]
    J --> K
```

**Authentication and authorization.** `AddAuthConfiguration` registers Identity and selects JWT Bearer for authentication and challenges. ASP.NET Core 10's `WebApplicationBuilder` inserts authentication middleware when the authentication scheme provider is registered and middleware has not already been added. This explains why the application authenticates requests without an explicit `UseAuthentication()` call. The application explicitly places `UseAuthorization()` after CORS.

Endpoint attributes determine access. Where both role and permission requirements apply, the caller must satisfy both. The [policy provider](../SurveyBasket.API/Authentication/Filters/PermissionAuthorizationPolicyProvider.cs) builds policies for recognized permissions. The [handler](../SurveyBasket.API/Authentication/Filters/PermissionAuthorizationHandler.cs) checks the authenticated principal's permission claim. The Hangfire dashboard branches earlier and uses its own Basic authentication filter.

**Validation and responses.** Automatic FluentValidation runs in MVC. Mapster supports DTO mapping and EF projections. Controllers can translate expected failures through [ResultExtensions.ToProblem](../SurveyBasket.API/Abstractions/ResultExtensions.cs). The [global exception handler](../SurveyBasket.API/ExceptionHandling/GlobalExceptionHandler.cs) returns HTTP 500 ProblemDetails for unhandled exceptions reaching it from downstream.

## Selective CQRS

`AddCqrs` scans the API assembly for MediatR handlers. The [messaging abstractions](../SurveyBasket.API/Abstractions/Messaging/) separate command and query contracts. The 15 handlers divide into eight commands and seven queries.

| Feature | Commands | Queries |
| --- | --- | --- |
| [Polls](../SurveyBasket.API/Features/Polls/) | Create, update, soft-delete, toggle publication | List, get by ID, current V1, current V2 |
| [Questions](../SurveyBasket.API/Features/Questions/) | Create, update, toggle status | List, get by ID, get available questions |
| [Votes](../SurveyBasket.API/Features/Votes/) | Submit vote | Starting a vote reuses the Questions query |

[VotesController](../SurveyBasket.API/Controllers/VotesController.cs) sends `GetAvailableQuestionsQuery` for GET and `SubmitVoteCommand` for POST. Submission checks the database independently of the cached question list. See [voting rules](ERD.md#application-enforced-rules).

Other controllers call scoped services directly. Auth uses `IAuthService`, Account and Users share `IUserService`, Roles uses `IRoleService` and Results uses `IResultService`. Background work also uses conventional service methods.

## Available-question caching

[GetAvailableQuestionsQueryHandler](../SurveyBasket.API/Features/Questions/Queries/GetAvailableQuestions/GetAvailableQuestionsQueryHandler.cs) checks the poll in SQL before consulting HybridCache. [CurrentOn](../SurveyBasket.API/Features/Polls/CurrentPolls.cs) requires publication and an inclusive start/end range for the current UTC date. The poll query also applies the soft-deletion filter.

```mermaid
flowchart TB
    A["Start vote"] --> B{"Current poll in SQL?"}
    B -->|No| C["Poll not found"]
    B -->|Yes| D["HybridCache GetOrCreateAsync"]
    D -->|Hit| E["Return questions and answers"]
    D -->|Miss| F["Project active questions and answers from SQL"]
    F --> G["Populate cache entry"]
    G --> E
    H["Relevant poll or question change"] --> I["Save changes to SQL"]
    I --> J["RemoveAsync for the same poll key"]
```

The key is `polls:{pollId}:available-questions`. [AddCachingConfiguration](../SurveyBasket.API/DependencyInjection.cs) configures a five-minute local expiration and a ten-minute overall expiration with Redis as the distributed store.

| Mutation path | Explicit removal after saving |
| --- | --- |
| [Poll commands](../SurveyBasket.API/Features/Polls/Commands/) | Update, delete and toggle publication |
| [Question commands](../SurveyBasket.API/Features/Questions/Commands/) | Create, update and toggle status |
| Poll creation and vote submission | No explicit removal |

SQL persistence and cache removal are separate operations. A removal failure can occur after data has changed. The configured lifetimes alone establish neither actual cache hits nor recovery during a Redis outage.

## Background jobs and email

```mermaid
flowchart TB
    P["Publish a poll starting today"] --> C["Hangfire client APIs"]
    A["Confirmation or password reset"] --> C
    C -->|Enqueue| S[("Hangfire SQL storage")]
    R["Daily registration at startup"] -->|Store recurring definition| S
    W["In-process Hangfire server"] -->|Read schedules and fetch jobs| S
    W --> N["Poll notification"]
    W --> F["Confirmation"]
    W --> T["Reset email with supplied user"]
    N -->|Poll lookup| DB["ApplicationDbContext"]
    N -->|Member lookup| U["UserManager"]
    F -->|User lookup| U
    N --> M["EmailService via MailKit"]
    F --> M
    T --> M
    M --> SMTP["Authenticated SMTP with STARTTLS"]
```

| Path | Submission and execution |
| --- | --- |
| [Immediate publication](../SurveyBasket.API/Features/Polls/Commands/TogglePollPublishStatus/TogglePollPublishStatusCommandHandler.cs) | After saving and invalidating the cache, the handler enqueues a poll ID only when switching to published with today's UTC start date. The job selects that published ID. |
| [Daily registration](../SurveyBasket.API/Program.cs) | `RecurringJob.AddOrUpdate` registers `SendNewPollsNotification(null)` with `Cron.Daily`. With no ID, the job selects published polls starting on the UTC date at execution. |
| [Confirmation](../SurveyBasket.API/Services/Implementations/EmailConfirmationService.cs) | The job receives a user ID and confirmation code. It reloads the user through Identity. |
| [Password reset](../SurveyBasket.API/Services/Implementations/AuthService.cs) | `SendResetPasswordCodeAsync` queues work with the user and code. `SendResetPasswordEmail` uses the supplied user without a fresh database lookup. |

Both poll paths use [NotificationService](../SurveyBasket.API/Services/Implementations/NotificationService.cs). When matching polls exist, the service gets users in the Member role and sends each recipient a message for each selected poll. Future dating alone does not prevent notifications. [EmailService](../SurveyBasket.API/Services/Implementations/EmailService.cs) handles SMTP delivery without database access. Job arguments can contain sensitive information and must stay private.

## Operational boundaries

| Endpoint | Scope |
| --- | --- |
| `/health/live` | Liveness with no dependency checks |
| `/health/ready` | Application database only |
| `/health` | Application database, Redis, Hangfire and email diagnostics. Requires Admin outside Development. |

[Historical checks](../README.md#recorded-verification-and-limitations) recorded Redis connectivity, available-question retrieval, workers and a manually triggered notification delivery. They do not establish distributed hits, automatic scheduling, retries or recovery. Free Plan inactivity can interrupt the API and its workers. A stored job may run late, and successful submission alone does not establish delivery.

Production configuration uses private filesystem storage for Data Protection keys and file logs. Key reuse, log continuity across restart or redeployment, current availability and the deployed revision remain unverified. This source review did not exercise a running deployment.
