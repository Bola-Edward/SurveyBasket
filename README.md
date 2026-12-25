# SurveyBasket

[![ASP.NET Core 10](https://img.shields.io/badge/ASP.NET_Core-10-512BD4)](SurveyBasket.API/SurveyBasket.API.csproj)
[![EF Core 10](https://img.shields.io/badge/EF_Core-10-0078D4)](SurveyBasket.API/Persistence/ApplicationDbContext.cs)
[![SQL Server](https://img.shields.io/badge/SQL_Server-CC2927)](SurveyBasket.API/Persistence/Migrations/)
[![Redis](https://img.shields.io/badge/Redis-A41E11)](SurveyBasket.API/DependencyInjection.cs)
[![Hangfire](https://img.shields.io/badge/Hangfire-246B55)](SurveyBasket.API/Program.cs)

SurveyBasket is an ASP.NET Core 10 API for creating surveys, collecting votes and reporting results. Administrators publish polls with a start and end date. Members answer each active question once per submission, and a database constraint limits each member to one vote per poll.

**[Explore the API in Scalar](https://surveybasket-app.runasp.net/scalar/)**

### Table of contents

- [Public API](#public-api) · [Features](#what-the-api-implements) · [Architecture and stack](#architecture-and-stack)
- [Run locally](#run-locally) · [Try a workflow](#try-a-workflow) · [Unit tests](#unit-tests)
- [Deployment](#deployment) · [Recorded verification and limitations](#recorded-verification-and-limitations)

## Public API

| Resource | Address |
| --- | --- |
| Production API base | [https://surveybasket-app.runasp.net](https://surveybasket-app.runasp.net) |
| Scalar API reference | [https://surveybasket-app.runasp.net/scalar/](https://surveybasket-app.runasp.net/scalar/) |
| OpenAPI documents | [V1 JSON](https://surveybasket-app.runasp.net/openapi/v1.json) · [V2 JSON](https://surveybasket-app.runasp.net/openapi/v2.json) |

The root redirects to Scalar when API documentation is enabled. You can browse the schemas publicly. Protected operations require an authorized account. Use a local instance for experiments that create accounts, send email or change data.

**Versioning applies to Polls.** For example, `GET /api/v1/polls/current` includes `isPublished`, while `GET /api/v2/polls/current` omits it. The nested Questions, Votes and Results routes use `/api/polls/{pollId}/...` without a version segment.

## What the API implements

- **Accounts and authorization** — registration, email confirmation, login, rotating refresh tokens, password recovery, profile updates, and user and role administration. Access rules combine roles and permission claims according to the endpoint.
- **Survey management** — create, update, publish and soft-delete polls. Manage answer choices within questions, toggle question availability, and search, sort and paginate questions.
- **Voting** — check publication and inclusive UTC date boundaries, require one valid answer for every active question, and reject duplicate votes.
- **Reporting** — retrieve poll results with answer counts and percentages, an overview, daily vote counts and the five polls with the most votes.
- **Background processing and caching** — queue email delivery through Hangfire and cache available questions through HybridCache with local and Redis storage.

## Architecture and stack

The [solution](SurveyBasket.slnx) contains a **single-project ASP.NET Core modular monolith** and a separate [unit test project](SurveyBasket.UnitTests/). The [API project](SurveyBasket.API/SurveyBasket.API.csproj) contains the HTTP endpoints, application logic, entities and infrastructure.

[Controllers](SurveyBasket.API/Controllers/) dispatch Polls, Questions and Votes through MediatR to [CQRS commands and queries](SurveyBasket.API/Features/). Authentication, user management, roles, results and notifications use [conventional services](SurveyBasket.API/Services/Implementations/). Both approaches use the same SQL Server application database through [ApplicationDbContext](SurveyBasket.API/Persistence/ApplicationDbContext.cs).

```mermaid
flowchart TB
    subgraph api["SurveyBasket.API · Single-project modular monolith"]
        controllers["ASP.NET Core controllers"]
        controllers -->|MediatR| handlers["CQRS handlers<br/>Polls, Questions, Votes"]
        controllers --> services["Services<br/>Auth, Accounts, Users, Roles, Results"]
        handlers --> db["EF Core · ApplicationDbContext"]
        services --> db
        handlers -->|Polls and Questions| cache["HybridCache"]
        handlers -->|Poll publication| client["Hangfire client APIs"]
        services -->|Account emails| client
        worker["Hangfire server"] -->|Executes| notify["Poll notifications"]
        worker -->|Executes| confirm["Email confirmation"]
        worker -->|Executes| reset["Password reset email<br/>User supplied in job arguments"]
        notify -->|Polls| db
        notify -->|Members| identity["Identity · UserManager"]
        confirm -->|User by ID| identity
        identity --> db
        notify --> mail["EmailService · MailKit"]
        confirm --> mail
        reset --> mail
    end
    cache --> redis[("Redis")]
    db --> appSql[("SQL Server<br/>Application database")]
    client -->|Persists jobs| jobSql[("SQL Server<br/>Hangfire storage")]
    worker -->|Fetches jobs| jobSql
    mail --> smtp["SMTP server"]
```

| Area | Technologies |
| --- | --- |
| API | C#, ASP.NET Core 10, ASP.NET API Versioning, OpenAPI, Scalar |
| Persistence and identity | EF Core 10, SQL Server, ASP.NET Core Identity, JWT Bearer |
| Request handling | MediatR, FluentValidation, Mapster, [Result pattern](SurveyBasket.API/Abstractions/Result.cs) |
| Infrastructure | Redis, HybridCache, Hangfire with SQL Server storage, MailKit, Serilog |
| Testing | xUnit, NSubstitute, Coverlet |

See [Program.cs](SurveyBasket.API/Program.cs) for startup and middleware, and [DependencyInjection.cs](SurveyBasket.API/DependencyInjection.cs) for service registration and configuration checks.

## Run locally

### 1. Prepare development resources

Install the .NET 10 SDK and compatible EF Core 10 CLI tooling (`dotnet-ef`). Prepare two separate SQL Server databases, a Redis service and an authenticated SMTP service that supports STARTTLS. Use a controlled development mailbox or mail sandbox.

From the repository root, restore the solution.

```powershell
dotnet restore SurveyBasket.slnx
```

### 2. Configure the API

The API project already has a User Secrets ID. Use .NET User Secrets for local sensitive settings or supply environment variables. Keep real values out of tracked files, screenshots and exported requests.

The following is a **configuration template** for the API project's local User Secrets. In Visual Studio, right-click the `SurveyBasket.API` project and select **Manage User Secrets**. Replace every angle-bracket placeholder with an isolated Development value and merge the configuration into the project's User Secrets file, preserving existing local secrets. Check the effective settings in [base configuration](SurveyBasket.API/appsettings.json) and [Development configuration](SurveyBasket.API/appsettings.Development.json) as well.

```json
{
  "ConnectionStrings:DefaultConnection": "<development application SQL Server connection string>",
  "ConnectionStrings:HangfireConnection": "<development Hangfire SQL Server connection string>",
  "ConnectionStrings:Redis": "<development Redis connection string>",
  "DefaultAdmin:Email": "<dedicated development admin email>",
  "DefaultAdmin:Password": "<development admin password>",
  "Jwt:Key": "<private development signing key>",
  "EmailSettings:Host": "<SMTP host>",
  "EmailSettings:Port": "<SMTP port number>",
  "EmailSettings:Username": "<SMTP account email>",
  "EmailSettings:Password": "<SMTP password>",
  "HangfireSettings:Username": "<local dashboard username>",
  "HangfireSettings:Password": "<local dashboard password>",
  "FrontendUrl": ""
}
```

For environment variables, replace each `:` with `__`, for example `ConnectionStrings__DefaultConnection`. The following settings affect startup and local workflows.

| Settings | Purpose and constraints |
| --- | --- |
| `ConnectionStrings:DefaultConnection`, `ConnectionStrings:HangfireConnection`, `ConnectionStrings:Redis` | All three must be nonblank. Redis requires a StackExchangeRedis-compatible connection, not a REST URL. |
| `DefaultAdmin:Email`, `DefaultAdmin:Password` | Required on every startup. Use a dedicated address because the seeder ensures Admin membership for the matching account. |
| `Jwt:Issuer`, `Jwt:Audience`, `Jwt:ExpiresInMinutes`, `Jwt:Key` | The base settings supply issuer, audience and lifetime. [JWT options](SurveyBasket.API/Authentication/JwtOptions.cs) require a lifetime of 1–1,440 minutes and a signing key of at least 32 characters. Use a strong, randomly generated key unique to this environment. |
| `EmailSettings:Host`, `Port`, `Username`, `Password`, `DisplayName` | Under `EmailSettings`, supply a host, port from 1–65,535, email-form username and password. The display name is optional. |
| `HangfireSettings:Username`, `HangfireSettings:Password` | Protect the dashboard separately from API bearer authentication. |
| `FrontendUrl` | Development supplies a frontend address. The empty override above selects API-only emails containing instructions and codes instead of frontend links. |
| `AllowedOrigins` | Browser CORS allowlist. Use indexed environment keys such as `AllowedOrigins__0` for approved HTTP or HTTPS origins without paths. |
| `OpenApi:Enabled` | Enables Scalar and OpenAPI outside Development. Development exposes them automatically. |

### 3. Apply the existing migrations

**Check the environment and database targets first.** Check for conflicting environment variables or external configuration overrides. Before applying migrations, confirm that the effective database targets are isolated Development resources. The [11 existing migrations](SurveyBasket.API/Persistence/Migrations/) prepare the application schema, Identity roles and permission claims.

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet ef database update --project SurveyBasket.API --startup-project SurveyBasket.API
```

Hangfire initializes its own schema in the separate Hangfire database. Its database identity needs permission to initialize that storage.

### 4. Start the API

Startup runs the [Admin seeder](SurveyBasket.API/Persistence/Seeding/DatabaseSeeder.cs), starts Hangfire workers and registers a daily poll notification job. Workers can process jobs already queued in the configured storage.

```powershell
dotnet run --project SurveyBasket.API --launch-profile https
```

Use the HTTPS address printed by the application and open `/scalar/`. The [launch profile](SurveyBasket.API/Properties/launchSettings.json) selects Development. Use a trusted local HTTPS development certificate.

| Endpoint | What it checks |
| --- | --- |
| `GET /health/live` | Application liveness without dependency checks |
| `GET /health/ready` | Application database readiness only |
| `GET /health` | Database, Redis, Hangfire and SMTP diagnostics. Requires Admin outside Development. |

## Try a workflow

Use Postman or Scalar against your local instance. Send JSON request bodies and select Bearer authentication for protected requests. Keep credentials, tokens and email codes in private local variables.

**Rate limits:** Authentication operations share a limit of two requests per IP per 20 seconds. Polls and Votes share a separate limit of two requests per authenticated user per 20 seconds. There is no queue. If you receive HTTP 429, wait for the next window.

### Register and sign in without a frontend

1. Send `POST /api/auth/register` with `firstName`, `lastName`, `email` and `password`. Use at least eight characters with uppercase, lowercase, a digit and a supported special character.
2. Wait for the background confirmation email. Send its `userId` and `code` to `POST /api/auth/confirm-email`. To request another email, send `email` to `POST /api/auth/resend-confirmation-email`.
3. Send `email` and `password` to `POST /api/auth`. Use the returned `token` as the bearer token. Check the signed-in profile with `GET /me`.
4. To refresh, send `token` and `refreshToken` to `POST /api/auth/refresh`. Replace both saved values with the new pair. Rotation revokes the previous refresh token.
5. To revoke a refresh token, send the pair to `PUT /api/auth/revoke-refresh-token` while the access token is still valid. Revocation does not immediately invalidate an issued access JWT.

For password recovery, send `email` to `POST /api/auth/forget-password`. Retrieve the emailed code and send `email`, `code` and `newPassword` to `POST /api/auth/reset-password`. Email delivery is asynchronous. An accepted request alone does not confirm delivery.

### Prepare a poll as a local Admin

1. Sign in with the seeded Development Admin account or another authorized Admin account with the required Poll and Question permissions. Send `POST /api/v1/polls` with `title`, `summary`, `startsAt` and `endsAt`. Use a unique title and ISO dates. For immediate availability, choose today's UTC date as the start and an end date on or after it.
2. Use the returned poll ID in `POST /api/polls/{pollId}/questions`. Supply `content` and an `answers` array with at least two distinct strings. Repeat for each question.
3. Review the questions with `GET /api/polls/{pollId}/questions?pageNumber=1&pageSize=10&sortColumn=content&sortDirection=ASC`.
4. Check the current publication state before calling `PUT /api/v1/polls/{id}/toggle-publish`. This operation reverses the current state. **Publishing a poll that starts today (UTC) can enqueue notifications to all Members returned by the configured Member-role lookup.** The daily recurring job also selects published polls starting that day. For experiments, use only isolated Development accounts and controlled SMTP recipients.

### Vote as a Member and review results

1. Sign in as the confirmed Member. Use `GET /api/v2/polls/current` to select an available poll.
2. Call `GET /api/polls/{pollId}/votes` to obtain active questions and answer IDs. The administrative Questions list requires an additional permission absent from the default Member role.
3. Send `POST /api/polls/{pollId}/votes` with a `voteAnswers` array. Each entry needs a `questionId` and an `answerId` belonging to that question. Include every active question exactly once. Success returns HTTP 201 and persists the vote. A duplicate submission returns HTTP 409.
4. Switch back to the Admin account and call `GET /api/polls/{pollId}/results` for counts and percentages.

See the [request contracts](SurveyBasket.API/Contracts/) and [controllers](SurveyBasket.API/Controllers/) for field definitions and access requirements.

## Unit tests

Run the suite from the repository root.

```powershell
dotnet test SurveyBasket.slnx --configuration Release
```

The recorded .NET 10 Release run on **December 24, 2026**, at commit `4d193b7` reported **100 passed, 0 failed and 0 skipped**. The build recorded API versioning warning `AV0013`.

The [suite](SurveyBasket.UnitTests/) covers Result and Error behavior, pagination, refresh-token state, request validation and selected authentication and email workflows. The count includes individual xUnit theory rows. It is a test-case count, not a coverage percentage. Integration testing and GitHub Actions CI remain deferred.

## Deployment

### Recorded Production deployment

SurveyBasket was deployed to MonsterASP.NET Free Plan on IIS using Visual Studio Web Deploy. The recorded process used these steps.

1. The deployment used separate SQL Server databases for application data and Hangfire, external Redis and authenticated SMTP. The host configuration supplied sensitive settings.
2. The 11 existing application migrations were applied through Visual Studio Package Manager Console. Hangfire initialized its own storage separately.
3. The framework-dependent .NET 10 Release publish used a portable runtime with single-file publishing and trimming disabled. The folder-publish rehearsal included an inspection of the generated IIS `web.config`, [Production settings](SurveyBasket.API/appsettings.Production.json) and [email templates](SurveyBasket.API/Templates/).
4. The application was deployed through Visual Studio Web Deploy. The host provided HTTPS and redirection. The application retained HTTPS redirection middleware. Production used API-only emails and enabled public Scalar and OpenAPI documentation.

### Guidance for an independent deployment

- Confirm the target supports .NET 10 and IIS hosting. Select the Production environment, provide environment-specific configuration and keep publishing profiles private.
- Review the target database and migration history before applying schema changes. Keep schema deployment separate from application publishing.
- Provide private writable filesystem storage outside the public application directory for Data Protection keys and rolling logs. Preserve those directories during publishing. Review `Serilog:WriteTo:RollingFile:Args:path` for the target host.
- Configure only approved browser origins. Use HTTPS and restrict access to operational dashboards. Check liveness, readiness and authorized diagnostics separately.

These are recommendations for another deployment. The recorded deployment does not establish that every operational safeguard or recovery procedure was exercised.

## Recorded verification and limitations

The following results describe prior Production checks. They do not establish current availability or an exact match between the live deployment and the latest repository commit.

| Area | Recorded checks | Remaining limits |
| --- | --- | --- |
| Authentication and email | Admin and Member login, confirmation, password reset, refresh rotation and rejection of a reused pair | Explicit refresh revocation and additional account-state scenarios remain unverified in Production. Password changes and resets do not automatically revoke all refresh sessions. |
| Survey workflow | Current Polls V1/V2, single-page question pagination, valid and invalid votes, duplicate rejection and poll results | These checks did not cover every administrative change or multi-page navigation. |
| Health and access | Healthy dependency report, anonymous and Member denial from detailed health, missing and invalid JWT rejection | Readiness covers the application database only. |
| Redis and HybridCache | Hosted Redis connectivity and available-question retrieval | Distributed hits, expiration, invalidation and outage behavior require separate evidence. |
| Hangfire | Dashboard access checks, worker availability and successful manual notification execution | Automatic daily execution, retries and recovery after inactivity remain unverified. |
| Filesystem and HTTPS | Private filesystem storage for Data Protection keys and logs, HTTPS and provider redirection | Key continuity across restarts or redeployments, log rotation and retention, and certificate renewal remain unverified. |

**Hosting limits:** Free Plan inactivity can stop the application and its in-process Hangfire workers. The next request may experience a cold start. Persisted jobs may run later, so scheduled email delivery is not guaranteed.

This is a portfolio deployment. Use controlled development data for exploration and keep private account information, recovery codes, dashboard contents and credentials out of public examples.
