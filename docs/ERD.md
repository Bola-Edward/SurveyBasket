# SurveyBasket database model

[Project overview](../README.md) · [Application architecture](Architecture.md)

At `e95bcbe`, [ApplicationDbContext](../SurveyBasket.API/Persistence/ApplicationDbContext.cs) maps **13 tables and 18 foreign keys**. Five survey tables share a SQL Server database with seven ASP.NET Core Identity tables and the application's refresh tokens. Hangfire owns a separate storage model. Neither Hangfire tables nor EF migration bookkeeping appear here.

## Evidence and notation

The diagrams use table names from the [EF Core snapshot](../SurveyBasket.API/Persistence/Migrations/ApplicationDbContextModelSnapshot.cs), CLR types from the [entities](../SurveyBasket.API/Entities/) and selected Identity columns. The [configurations](../SurveyBasket.API/Persistence/Configurations/) describe model behavior. The [migration history](#migration-reconciliation) describes the intended schema changes. No live database was inspected.

- Each edge runs from principal to dependent and names the dependent FK. `||` means exactly one principal, `|o` means zero or one, and `o{` means zero or more dependents.
- A solid line identifies a relationship whose FK participates in the dependent primary key. A dashed line means the FK is outside that key. Line style does not indicate deletion behavior.
- Repeated `PK` labels form one composite key in the order shown. `PK, FK` marks both roles. The tables below specify optionality and EF delete behavior. All FKs here reference the principal's `Id`.

## Core domain and audit

A poll owns a question list and receives votes. Each vote selection points separately to its vote, question and answer. The shared `AspNetUsers` table appears in both diagrams.

```mermaid
erDiagram
    AspNetUsers ||..o{ polls : CreatedById
    AspNetUsers |o..o{ polls : UpdatedById
    AspNetUsers ||..o{ Questions : CreatedById
    AspNetUsers |o..o{ Questions : UpdatedById
    polls ||..o{ Questions : PollId
    Questions ||..o{ Answers : QuestionId
    polls ||..o{ Votes : PollId
    AspNetUsers ||..o{ Votes : UserId
    Votes ||..o{ VoteAnswers : VoteId
    Questions ||..o{ VoteAnswers : QuestionId
    Answers ||..o{ VoteAnswers : AnswerId

    AspNetUsers {
        string Id PK
    }
    polls {
        int Id PK
        string Title
        string Summary
        DateOnly StartsAt
        DateOnly EndsAt
        bool IsPublished
        bool IsDeleted
        DateTime DeletedOnUtc "nullable"
        string CreatedById FK
        DateTime CreatedOn
        string UpdatedById FK "nullable"
        DateTime UpdatedOn "nullable"
    }
    Questions {
        int Id PK
        int PollId FK
        string Content
        bool IsActive
        string CreatedById FK
        DateTime CreatedOn
        string UpdatedById FK "nullable"
        DateTime UpdatedOn "nullable"
    }
    Answers {
        int Id PK
        int QuestionId FK
        string Content
        bool IsActive
    }
    Votes {
        int Id PK
        int PollId FK
        string UserId FK
        DateTime SubmittedOn
    }
    VoteAnswers {
        int Id PK
        int VoteId FK
        int QuestionId FK
        int AnswerId FK
    }
```

| Dependent | Foreign key | Principal | Required | EF delete behavior |
| --- | --- | --- | --- | --- |
| polls | CreatedById | AspNetUsers | Yes | Restrict |
| polls | UpdatedById | AspNetUsers | No | Restrict |
| Questions | CreatedById | AspNetUsers | Yes | Restrict |
| Questions | UpdatedById | AspNetUsers | No | Restrict |
| Questions | PollId | polls | Yes | Restrict |
| Answers | QuestionId | Questions | Yes | Restrict |
| Votes | PollId | polls | Yes | NoAction |
| Votes | UserId | AspNetUsers | Yes | NoAction |
| VoteAnswers | VoteId | Votes | Yes | NoAction |
| VoteAnswers | QuestionId | Questions | Yes | NoAction |
| VoteAnswers | AnswerId | Answers | Yes | NoAction |

Both `Restrict` and `NoAction` here describe non-cascading relationships. The migration for voting omits an explicit delete action. The snapshot labels those five relationships `NoAction`. These labels describe EF metadata, without asserting the exact wording of a deployed SQL constraint.

### Auditing and row visibility

- [AuditableEntity](../SurveyBasket.API/Entities/AuditableEntity.cs) contributes columns to polls and Questions. On insert, `SaveChangesAsync` assigns the current user's ID and the UTC creation time. On modification it sets the updater and UTC update time. The creator is required. Both update fields are nullable. These assignments happen in application code.
- [Poll deletion](../SurveyBasket.API/Features/Polls/Commands/DeletePoll/DeletePollCommandHandler.cs) sets `IsDeleted` and `DeletedOnUtc`. The [poll query filter](../SurveyBasket.API/Persistence/Configurations/PollConfiguration.cs) excludes deleted rows. Publication is a separate state. A soft delete updates the row without invoking FK delete actions.
- [Questions](../SurveyBasket.API/Persistence/Configurations/QuestionConfiguration.cs) and [Answers](../SurveyBasket.API/Persistence/Configurations/AnswerConfiguration.cs) default to active. Each has its own active-only EF query filter. [Question editing](../SurveyBasket.API/Features/Questions/Commands/UpdateQuestion/UpdateQuestionCommandHandler.cs) loads inactive choices too and can deactivate or reactivate them.
- [GetPollResultsAsync](../SurveyBasket.API/Services/Implementations/ResultService.cs) first looks up the poll with its normal filter. It then uses `IgnoreQueryFilters()` for questions and answers, so inactive content can appear in historical results.

## Identity and refresh tokens

`AspNetUserRoles` joins users to roles. User claims and role claims have distinct parents. [Role claim configuration](../SurveyBasket.API/Persistence/Configurations/RoleClaimConfiguration.cs) seeds permissions as claims. There is no separate permissions table.

```mermaid
erDiagram
    AspNetUsers ||--o{ AspNetUserRoles : UserId
    AspNetRoles ||--o{ AspNetUserRoles : RoleId
    AspNetUsers ||..o{ AspNetUserClaims : UserId
    AspNetRoles ||..o{ AspNetRoleClaims : RoleId
    AspNetUsers ||..o{ AspNetUserLogins : UserId
    AspNetUsers ||--o{ AspNetUserTokens : UserId
    AspNetUsers ||..o{ RefreshTokens : UserId

    AspNetUsers {
        string Id PK
        string FirstName
        string LastName
        string NormalizedUserName "nullable"
        string NormalizedEmail "nullable"
        bool IsDisabled
    }
    AspNetRoles {
        string Id PK
        string NormalizedName "nullable"
        bool IsDefault
        bool IsDeleted
    }
    AspNetUserRoles {
        string UserId PK, FK
        string RoleId PK, FK
    }
    AspNetUserClaims {
        int Id PK
        string UserId FK
        string ClaimType "nullable"
        string ClaimValue "nullable"
    }
    AspNetRoleClaims {
        int Id PK
        string RoleId FK
        string ClaimType "nullable"
        string ClaimValue "nullable"
    }
    AspNetUserLogins {
        string LoginProvider PK
        string ProviderKey PK
        string UserId FK
    }
    AspNetUserTokens {
        string UserId PK, FK
        string LoginProvider PK
        string Name PK
    }
    RefreshTokens {
        int Id PK
        string UserId FK
        string Token
        DateTime CreatedOn
        DateTime ExpiresOn
        DateTime RevokedOn "nullable"
    }
```

| Dependent | Foreign key | Principal | Required | EF delete behavior |
| --- | --- | --- | --- | --- |
| AspNetUserRoles | UserId | AspNetUsers | Yes | Cascade |
| AspNetUserRoles | RoleId | AspNetRoles | Yes | Cascade |
| AspNetUserClaims | UserId | AspNetUsers | Yes | Cascade |
| AspNetRoleClaims | RoleId | AspNetRoles | Yes | Cascade |
| AspNetUserLogins | UserId | AspNetUsers | Yes | Cascade |
| AspNetUserTokens | UserId | AspNetUsers | Yes | Cascade |
| RefreshTokens | UserId | AspNetUsers | Yes | Cascade |

The cascade rules concern physical deletion. Updating `ApplicationUser.IsDisabled` or `ApplicationRole.IsDeleted` leaves the row in place. [AuthService](../SurveyBasket.API/Services/Implementations/AuthService.cs) checks disabled users during login and refresh. [RoleService](../SurveyBasket.API/Services/Implementations/RoleService.cs) handles role state in its queries. Neither flag has a global EF query filter.

[RefreshTokenConfiguration](../SurveyBasket.API/Persistence/Configurations/RefreshTokenConfiguration.cs) maps a required user with many refresh tokens. The snapshot and migration specify cascade deletion. These application records are distinct from Identity's `AspNetUserTokens`. In [RefreshToken.cs](../SurveyBasket.API/Entities/RefreshToken.cs), `IsExpired` compares UTC time with `ExpiresOn`. `IsActive` requires an unexpired token and a null `RevokedOn`. Both are computed C# properties and have no columns.

## Indexes and uniqueness

The following are the seven unique secondary indexes in the snapshot. Column order matters for the composite indexes.

| Table | Columns in index order | Filter |
| --- | --- | --- |
| polls | Title | None |
| Questions | PollId, Content | `[IsActive] = 1` |
| Answers | QuestionId, Content | `[IsActive] = 1` |
| Votes | PollId, UserId | None |
| VoteAnswers | VoteId, QuestionId | None |
| AspNetUsers | NormalizedUserName | `[NormalizedUserName] IS NOT NULL` |
| AspNetRoles | NormalizedName | `[NormalizedName] IS NOT NULL` |

A deleted poll still occupies its unique title. Inactive questions and answers fall outside their respective filtered indexes. Each active value must be unique within its parent, subject to database string comparison rules. The Identity indexes are named `UserNameIndex` and `RoleNameIndex`.

[Identity configuration](../SurveyBasket.API/DependencyInjection.cs) sets `RequireUniqueEmail`. The database model defines a **non-unique** `EmailIndex` on `NormalizedEmail`. There is also no unique index on `RefreshTokens.Token`.

Each column below has its own non-unique index.

| Table | Individually indexed columns |
| --- | --- |
| polls | CreatedById, UpdatedById |
| Questions | CreatedById, UpdatedById |
| Votes | UserId |
| VoteAnswers | AnswerId, QuestionId |
| AspNetUsers | NormalizedEmail |
| AspNetUserRoles | RoleId |
| AspNetRoleClaims | RoleId |
| AspNetUserClaims | UserId |
| AspNetUserLogins | UserId |
| RefreshTokens | UserId |

## Application-enforced rules

[QuestionRequestValidator](../SurveyBasket.API/Contracts/Questions/Validators/QuestionRequestValidator.cs) requires at least two choices and checks their distinctness using an ordinal, case-insensitive comparison. The question-to-answer FK alone allows zero children.

[SubmitVoteCommandHandler](../SurveyBasket.API/Features/Votes/Commands/SubmitVote/SubmitVoteCommandHandler.cs) checks the following before saving a vote and its selections.

| Rule | Database contribution | Application responsibility |
| --- | --- | --- |
| One vote per user per poll | Unique pair on Votes | Check for an existing vote and translate the recognized duplicate-index race into an already-voted result |
| Poll availability | Stored date and state fields | Check the filtered poll using [CurrentOn](../SurveyBasket.API/Features/Polls/CurrentPolls.cs) and the inclusive UTC date range |
| Complete submission | Unique vote/question pair allows at most one selection per question | Require a nonempty, duplicate-free question set equal to the poll's active questions |
| Valid choice | Separate FKs require existing vote, question and answer rows | Match each submitted question/answer pair against active choices belonging to the selected poll |

## Migration reconciliation

The [11 migrations](../SurveyBasket.API/Persistence/Migrations/) below are listed in application order. The final model depends on later changes to earlier constraints.

| Migration | Schema or seed effect |
| --- | --- |
| `20261011171842_InitialCreate` | Creates polls and its unique title index |
| `20261011172636_AddPollSoftDelete` | Adds IsDeleted and nullable DeletedOnUtc |
| `20261012125324_AddIdentityTables` | Creates the seven Identity tables, keys and indexes |
| `20261016095829_AddRefreshTokenTable` | Adds refresh tokens and their user FK |
| `20261019173915_AddAuditColumnsToPollsTable` | Adds audit columns and initial creator/updater FKs |
| `20261101104326_AddQuestionsAndAnswersTables` | Replaces both poll audit FKs and creates questions, answers and filtered indexes |
| `20261103121218_AddVotesAndVoteAnswersTables` | Adds votes, selections and both unique pairs |
| `20261205144546_UpdateRolesTable` | Adds IsDefault and IsDeleted |
| `20261205193131_AddRolesAndPermissions` | Seeds roles and permission claims |
| `20261205215412_AddUsersAndRolesPermissions` | Adds permission seed data |
| `20261208082212_AddIsDisabledColumnToUsersTable` | Adds IsDisabled to users |

**Poll audit correction.** The [original audit migration](../SurveyBasket.API/Persistence/Migrations/20261019173915_AddAuditColumnsToPollsTable.cs) specified cascade for the creator and omitted an explicit delete action for the updater. The [next migration](../SurveyBasket.API/Persistence/Migrations/20261101104326_AddQuestionsAndAnswersTables.cs) drops both FKs and recreates both with `Restrict`. This is the final behavior in the configuration and snapshot.

The model-building section of the [last migration's target model](../SurveyBasket.API/Persistence/Migrations/20261208082212_AddIsDisabledColumnToUsersTable.Designer.cs) matches the snapshot at the reviewed commit. The [deployment record](../README.md#recorded-production-deployment) reports that all 11 migrations were applied at the time. The current migration ledger, physical constraints, indexes and any subsequent database changes remain unverified.
