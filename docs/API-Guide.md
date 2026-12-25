# SurveyBasket API guide

[Local setup](../README.md#run-locally) · [Architecture](Architecture.md) · [Database rules](ERD.md) · [Postman collection](postman/SurveyBasket.postman_collection.json)

This guide covers the 40 controller actions in source revision `3fc4872`. The collection has 44 requests because it includes a second Roles list variant and three health checks. The tables describe expected behavior from source. They do not certify a running deployment.

## Start with an isolated environment

1. Follow the local setup instructions, including separate Development databases, Redis and a controlled SMTP recipient or sandbox. Use synthetic data and dedicated test accounts.
2. Import the collection and the blank [Development environment](postman/SurveyBasket.Development.postman_environment.json). Select a private copy. Set `host` to the origin printed by your local instance, including scheme and port, without a path or trailing slash. Use HTTPS. The pre-request check permits HTTP only for localhost or IPv4 loopback.
3. Set only the inputs for the selected request. Review the resolved destination, identity, body and side effects before sending. The collection checks for missing inputs and malformed JSON using `pm.execution.skipRequest()`. Use a client that supports it. This guard cannot determine whether a destination or recipient is safe.
4. For a first read, choose **Health & Monitoring → Liveness**. For protected requests, use **Authentication → [Manual] Sign in** with a confirmed local account. Check the selected account with **Account → Read → My profile**.

**Send one request at a time.** Never run the entire collection. Mixed folders separate reads from manual operations. All writes and session operations carry a `[Manual]` label. A label does not prevent execution. Do not schedule runs or automatically retry writes.

The blank [Production template](postman/SurveyBasket.Production.postman_environment.json) is **manual only**. Every live operation requires separate approval, including diagnostics. Do not target existing verification records, use real accounts for experiments, publish polls to real recipients or submit demonstration votes. Dashboard operations are excluded.

### Environment inputs

Keep values local. Do not share a populated environment, console output, authorization headers, job arguments or saved personal responses. Clear session values before changing hosts or accounts. Separate private Admin and Member environments reduce accidental session reuse.

| Variables | How to use them |
| --- | --- |
| `host`, `apiVersion` | Origin only. Enter `1` or `2` without the letter v for versioned Poll operations. Current Polls uses two fixed version paths. |
| `email`, `password`, `firstName`, `lastName` | Identity inputs for the selected request. Check the target email before registration, recovery or administration. |
| `token`, `refreshToken` | Login and refresh scripts store the pair after a successful response and schema check. Enter the raw JWT without a Bearer prefix if setting it manually. |
| `confirmationUserId`, `confirmationCode`, `resetCode` | Copy privately from the matching controlled email. Confirmation and reset codes serve different purposes. |
| `currentPassword`, `newPassword` | Only for the appropriate password workflow. |
| `pollId`, `questionId`, `answerId` | Set positive integer IDs from your isolated data. The first two are path inputs. The last is a scratch value for manually assembling a vote. |
| `title`, `summary`, `startsAt`, `endsAt` | Poll text and ISO dates in `YYYY-MM-DD` format. |
| `content`, `answers` | Question text and a JSON array of strings, for example `["Morning","Afternoon"]`. |
| `voteAnswers` | Complete JSON array of manually selected question/answer pairs. No script chooses answers. |
| `pageNumber`, `pageSize`, `searchValue`, `sortColumn`, `sortDirection` | Set the first two for List questions. Enable optional query parameters individually. |
| `roleId`, `userId` | Target administrative IDs, separate from the confirmation user and current session. Use the string IDs returned by the corresponding API. |
| `roleName`, `permissions`, `roles`, `isDisabled` | Role name, JSON arrays of permission strings and role names, and a JSON boolean. Check all assignments before sending. |
| `includeDisabled` | Reserved for custom queries. The two supplied Roles list requests pin opposite values explicitly. |

Enter arrays and booleans as raw JSON without surrounding quotes. Text variables appear inside JSON strings. Escape embedded quotes and backslashes for JSON and inspect the resolved body. No script copies resource IDs, confirmation codes or answers from a response.

## Access and response conventions

[Controllers](../SurveyBasket.API/Controllers/) declare access rules. Protected requests use Bearer authentication. Where a role and permission are listed, **both** are required. Permission-only endpoints require an authenticated principal with the named claim. See [permission policies](../SurveyBasket.API/Authentication/Filters/) and [seeded role claims](../SurveyBasket.API/Persistence/Configurations/RoleClaimConfiguration.cs).

All paths are relative to `host`. Braces in the tables indicate route parameters. Poll, Question and Answer IDs are integers. User and role IDs are strings. Send JSON for request bodies. A success code without a response type indicates an empty body. See [request and response contracts](../SurveyBasket.API/Contracts/) for exact DTOs.

### Rate limits and errors

[Rate limiting](../SurveyBasket.API/DependencyInjection.cs) uses two fixed-window policies. Authentication actions share two requests per remote IP per 20 seconds. Polls and Votes share two per authenticated user per 20 seconds. Neither policy queues requests. On **429**, wait for the next window. Even registration, confirmation and login can exceed the IP window.

| Status | Interpretation |
| --- | --- |
| 400 | Binding, validation or business-rule failure, including invalid vote selections |
| 401 | Missing or invalid authentication, rejected credentials, token errors or certain reset failures |
| 403 | Authenticated caller lacks the required role or permission |
| 404 | Missing or unavailable resource |
| 409 | Conflict such as a duplicate title, vote or email, or an already confirmed account |
| 500 | Unexpected failure or a reported persistence error. Check state before considering another write. |

[Business failures](../SurveyBasket.API/Abstractions/ResultExtensions.cs) can return ProblemDetails with `errors[]` containing `code` and `description`. MVC validation may return a field-keyed object. Middleware may return no JSON. Collection tests expect the normal success path. An error can be correctly structured and still fail the success assertion.

## Authentication and account recovery

All eight [Auth actions](../SurveyBasket.API/Controllers/AuthController.cs) use **No Auth**. Refresh and revoke take the pair in the JSON body. The recovery requests are under Account in Postman.

| Method | Route | Inputs | Success and effect |
| --- | --- | --- | --- |
| POST | `/api/auth/register` | firstName, lastName, email, password | 200. Creates a Member and queues confirmation email |
| POST | `/api/auth/confirm-email` | userId, code | 200. Confirms the account |
| POST | `/api/auth/resend-confirmation-email` | email | 204. Queues another confirmation for an eligible account |
| POST | `/api/auth` | email, password | 200 AuthResponse. Issues a session and persists a refresh token |
| POST | `/api/auth/refresh` | token, refreshToken | 200 AuthResponse. Rotates the pair |
| PUT | `/api/auth/revoke-refresh-token` | token, refreshToken | 204. Revokes the selected refresh token |
| POST | `/api/auth/forget-password` | email | 200. May queue a reset email |
| POST | `/api/auth/reset-password` | email, code, newPassword | 200. Changes the password |

Use nonempty names, a valid email and a nonempty login password. Registration and new passwords require at least eight characters including uppercase, lowercase, a digit and a [supported special character](../SurveyBasket.API/Abstractions/Constants/RegexPatterns.cs). Supply nonempty IDs, codes and token pairs where required.

**Registration and recovery.** Confirm using the matching user ID and code before login. Check only a controlled mailbox. Failed sign-in attempts can count toward lockout. Disabled or locked accounts can be rejected. Forget-password can return 200 for an unknown email without sending anything. An unconfirmed account can receive 401. Successful queue submission does not guarantee delivery.

**Session lifecycle.** [AuthService](../SurveyBasket.API/Services/Implementations/AuthService.cs) returns `id`, `email`, `firstName`, `lastName`, `token`, `expiresIn` (seconds), `refreshToken` and `refreshTokenExpiration`. The refresh lifetime in this revision is 14 days. Refresh permits an expired access JWT through its separate validation path and requires an active matching refresh token. Discard the old pair after rotation.

Revoke requires a still-valid access JWT and the matching active refresh token. It does not immediately invalidate an issued JWT. Clear both environment values manually after revocation. Password changes and resets do not automatically revoke every refresh session.

**Switching accounts in Postman?** A failed sign-in leaves the previous access and refresh tokens in place. Manually clear `token` and `refreshToken` before signing in with another account. Even a successful revoke leaves both local variables unchanged.

## Polls and API versions

[Polls](../SurveyBasket.API/Controllers/PollsController.cs) declares V1 and V2. Only Current Polls has different version-specific actions and DTOs. The remaining Poll actions use the same contracts across both versions. Do not add a version segment to Questions, Votes or Results.

| Method | Route | Access | Success |
| --- | --- | --- | --- |
| GET | `/api/v{version}/polls` | Admin + `polls:read` | 200 PollResponse array including unpublished polls |
| GET | `/api/v{version}/polls/{id}` | Admin + `polls:read` | 200 PollResponse |
| POST | `/api/v{version}/polls` | Admin + `polls:create` | 201 PollResponse |
| PUT | `/api/v{version}/polls/{id}` | Admin + `polls:update` | 204 |
| DELETE | `/api/v{version}/polls/{id}` | Admin + `polls:delete` | 204. Soft deletion |
| PUT | `/api/v{version}/polls/{id}/toggle-publish` | Admin + `polls:update` | 204. Reverses publication |
| GET | `/api/v1/polls/current` | Member + `polls:read-current` | 200 PollResponse array |
| GET | `/api/v2/polls/current` | Member + `polls:read-current` | 200 PollResponseV2 array |

Create and update use `title` (3–100 characters), `summary` (3–1,000), `startsAt` (today UTC or later) and `endsAt` (on or after the start). Use a unique title. Soft deletion retains the row and its unique title. Copy the created ID to `pollId` manually.

**Publication can notify real people.** Check current state before toggling. Publishing a poll starting today UTC can immediately enqueue notifications to all users returned by the Member lookup. The daily job also selects published polls starting on its UTC execution date. Future dates do not prevent delivery. Use isolated accounts and controlled SMTP only. Updates, deletion and publication changes invalidate available questions after the database save.

### Compare Current Polls

Both [query handlers](../SurveyBasket.API/Features/Polls/Queries/GetCurrentPolls/) select published, non-deleted polls within inclusive UTC dates. Both arrays contain `id`, `title`, `summary`, `startsAt` and `endsAt`. **V1 includes a boolean `isPublished`. V2 omits the field.** Compare by ID rather than array position. An empty array is a valid API response, but the version comparison test requires at least one current poll to establish the field difference.

## Questions and answers

| Method | Route | Access | Success |
| --- | --- | --- | --- |
| GET | `/api/polls/{pollId}/questions` | Admin or Member, plus `questions:read` | 200 PaginatedList of QuestionResponse |
| GET | `/api/polls/{pollId}/questions/{id}` | Admin or Member, plus `questions:read` | 200 QuestionResponse |
| POST | `/api/polls/{pollId}/questions` | Admin + `questions:create` | 201 QuestionResponse |
| PUT | `/api/polls/{pollId}/questions/{id}` | Admin + `questions:update` | 204 |
| PUT | `/api/polls/{pollId}/questions/{id}/toggle-status` | Admin + `questions:update` | 204. Reverses availability |

Create and update accept nonempty `content` up to 500 characters and `answers` with at least two case-insensitively distinct nonempty strings of up to 1,000 characters each. The response includes `id`, `content`, `isActive` and `answers` with the same three fields per choice. Copy the desired ID to `questionId`. Updates can deactivate or reactivate choices. All three mutations invalidate the available-question cache.

### Pagination

[Question listing](../SurveyBasket.API/Features/Questions/Queries/GetQuestions/GetQuestionsQueryHandler.cs) accepts `pageNumber` ≥ 1 and `pageSize` from 1 to 100. Server defaults are 1 and 10 when omitted. The collection supplies both explicitly. Optional `searchValue` filters content after trimming (maximum 100 characters). Use `id` or `content` for `sortColumn` (maximum 50) and `ASC` or `DESC` for `sortDirection`. Unknown columns fall back to ascending ID.

The [envelope](../SurveyBasket.API/Abstractions/PaginatedList.cs) contains `pageItems`, `pageNumber`, `pageSize`, `totalPages`, `hasPreviousPage` and `hasNextPage`. It has no `totalCount`.

## Voting

The seeded Member lacks `questions:read`. Use **Start vote** for the Member workflow. [VotesController](../SurveyBasket.API/Controllers/VotesController.cs) requires Member without a separate votes permission attribute.

| Method | Route | Access | Success |
| --- | --- | --- | --- |
| GET | `/api/polls/{pollId}/votes` | Member | 200 QuestionResponse array. Can populate the cache |
| POST | `/api/polls/{pollId}/votes` | Member | 201, empty. Persists the vote and selections |

**There is no undo endpoint.** Choose an isolated current poll. Read the active questions and manually prepare `voteAnswers` as a JSON array of objects. Each object needs a positive integer `questionId` and a positive integer `answerId` belonging to that question. Use every active question exactly once. Do not send an empty array or submit automatically.

[Submission](../SurveyBasket.API/Features/Votes/Commands/SubmitVote/SubmitVoteCommandHandler.cs) rechecks availability and the selections against the database. A second vote by the same member on the same poll returns 409. See the [database constraints](ERD.md#application-enforced-rules).

## Results and analytics

All four [Results actions](../SurveyBasket.API/Controllers/ResultsController.cs) require Admin without a separate results permission attribute.

| Method | Route | Success |
| --- | --- | --- |
| GET | `/api/polls/{pollId}/results` | 200 PollResultResponse with questions, answer counts and percentages |
| GET | `/api/results/overview` | 200 OverviewResponse with totals and per-poll counts |
| GET | `/api/results/votes-per-day` | 200 VotePerDayResponse array grouped by submission date |
| GET | `/api/results/top-polls` | 200 TopPollResponse array, up to five by descending vote count |

[Poll results](../SurveyBasket.API/Services/Implementations/ResultService.cs) can include inactive questions and answers for historical reporting.

## My account

These [Account actions](../SurveyBasket.API/Controllers/AccountController.cs) require an authenticated user and affect the signed-in account.

| Method | Route | Inputs and success |
| --- | --- | --- |
| GET | `/me` | 200 UserProfileResponse with email, username and names |
| PUT | `/me/info` | firstName and lastName, each 3–100 characters. 204 |
| PUT | `/me/change-password` | Nonempty currentPassword and a different compliant newPassword. 204 |

Keep profile results private. Password recovery appears in this Postman folder but uses the anonymous Auth routes above.

## Role and user administration

These controllers require the specified [permission claims](../SurveyBasket.API/Abstractions/Constants/DefaultPermissions.cs) without an additional fixed Admin role requirement. Use only disposable identities in isolated Development. Never save personal responses as shared examples.

| Method | Route | Permission | Success |
| --- | --- | --- | --- |
| GET | `/api/roles` | `roles:read` | 200 RoleResponse array |
| GET | `/api/roles/{id}` | `roles:read` | 200 RoleDetailsResponse including permissions |
| POST | `/api/roles` | `roles:create` | 201 RoleDetailsResponse |
| PUT | `/api/roles/{id}` | `roles:update` | 204 |
| PUT | `/api/roles/{id}/toggle-status` | `roles:update` | 204. Reverses role deletion flag |
| GET | `/api/users` | `users:read` | 200 UserResponse array |
| GET | `/api/users/{id}` | `users:read` | 200 UserResponse |
| POST | `/api/users` | `users:create` | 201 UserResponse |
| PUT | `/api/users/{id}` | `users:update` | 204 |
| PUT | `/api/users/{id}/toggle-status` | `users:update` | 204. Reverses disabled state |

**Roles.** [RoleService](../SurveyBasket.API/Services/Implementations/RoleService.cs) excludes default roles from both list variants. `includeDisabled=false` is the default. Setting it to true also returns disabled non-default roles. Supply a nonempty `name` up to 256 characters and a nonempty array of distinct recognized `permissions`. Updating a default role through the edit action is rejected.

**Users.** [UserService](../SurveyBasket.API/Services/Implementations/UserService.cs) accepts nonempty first and last names up to 100 characters each, a valid email and optional distinct, available role names. Creation requires a compliant password, defaults to Member when no effective roles are supplied and queues confirmation email.

**Update replaces assignments.** Supply the full intended role list and explicit `isDisabled` boolean. Omitting roles or sending an empty list removes existing assignments. Update limits email to 256 characters. Changing email resets confirmation and queues a new confirmation message. Verify the target ID before any edit or toggle.

## Health and public documentation

| Method | Route | Access and behavior |
| --- | --- | --- |
| GET | `/health/live` | Public. No dependency checks |
| GET | `/health/ready` | Public. Application database only |
| GET | `/health` | Admin outside Development. Checks application SQL, Redis, Hangfire and SMTP. The collection always uses Bearer here |

Health tests expect 200 for the healthy path. An unhealthy dependency can produce 503. [SMTP diagnostics](../SurveyBasket.API/Health/EmailHealthCheck.cs) connect and authenticate without sending a message. Keep detailed results private.

When [documentation is enabled](../SurveyBasket.API/Program.cs) in Development or through `OpenApi:Enabled`, GET `/` redirects to `/scalar/`. The public reference uses `/openapi/v1.json` and `/openapi/v2.json`. These documentation routes are outside the 44 requests.

## Verification boundary

The collection contains expected-status and response checks, including pagination and version differences. These scripts make no secondary requests. Offline inspection does not verify live responses, database state, email delivery, cache hits or automatic job execution. See [recorded verification and limitations](../README.md#recorded-verification-and-limitations) for the scope of historical checks.
