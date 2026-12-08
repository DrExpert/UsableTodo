# UsableTodo

UsableTodo is a lightweight household task manager built around one idea: everyday planning should feel simple. People can manage private tasks, share work with configurable groups, break tasks into subtasks, schedule recurring tasks, and attach images.

The application includes a browser UI and a JSON API. The API is documented separately so another client can be built without depending on the included UI.

## Contents

- [Features](#features)
- [How data moves through the system](#how-data-moves-through-the-system)
- [How tasks behave](#how-tasks-behave)
- [Technology](#technology)
- [Security and architecture decisions](#security-and-architecture-decisions)
- [API reference](#api-reference)
- [Run locally](#run-locally)
- [Configuration](#configuration)
- [Tests](#tests)
- [Current limitations](#current-limitations)
- [License](#license)

## Features

- Private tasks and tasks shared with household or project groups.
- Configurable groups with owners and members.
- Subtasks, optional descriptions, and image attachments.
- Daily, weekly, monthly, every-N-days, and day-of-month recurrence.
- Recurrence anchored to the schedule or to task completion.
- Task history, yearly statistics, and monthly aggregation of older history.
- A browser UI served by the API and a documented JSON API for other clients.
- Invite-only account creation with an optional SMTP delivery path.

## How data moves through the system

### A typical task request

The browser and API share an origin. The browser sends the session cookie automatically and includes an antiforgery token in the header for state-changing requests. The API authenticates the session, checks the user's access to the task, and passes the operation to an application service. EF Core reads or writes SQLite. Attachment content is stored separately in a private local directory; SQLite stores its metadata.

```mermaid
flowchart LR
    Browser[Browser UI]
    API[ASP.NET Core API]
    Session[JWT cookie and CSRF validation]
    Access[User and group access checks]
    Services[Application services]
    EF[Entity Framework Core]
    DB[(SQLite database)]
    Files[(Private image storage)]

    Browser -->|Same-origin request| API
    API --> Session --> Access --> Services --> EF --> DB
    Services -->|Authorized image read or write| Files
    Services --> EF
    API -->|JSON or image response| Browser
```

### Invitation and account creation

The first administrator is created from local configuration when the database has no users. The administrator can then create a single-use invitation. The database stores only a hash of the invitation token. The UI displays the link once; the administrator can share it manually, or the API can send it through SMTP when SMTP is configured.

```mermaid
sequenceDiagram
    participant Admin as Administrator
    participant Invitee
    participant UI as Browser UI
    participant API as TodoApi
    participant DB as SQLite
    participant Queue as In-memory mail queue
    participant Worker as Email worker
    participant SMTP as Optional SMTP server

    Admin->>UI: Create invitation
    UI->>API: POST /admin/invitations
    API->>DB: Save token hash, expiry and optional email
    API-->>UI: Return one-time token (no-store)
    opt SMTP is configured and an email was specified
        API->>Queue: Enqueue invitation link
        Queue->>Worker: Read queued invitation
        Worker->>SMTP: Send invitation email
    end
    UI-->>Admin: Display link to copy and share
    Admin-->>Invitee: Share link out of band or by email
    Invitee->>UI: Open link
    UI->>UI: Read token from URL fragment and clear browser history
    Invitee->>UI: Submit username, email and password
    UI->>API: POST /auth/invitations/accept with CSRF token
    API->>DB: Verify invitation and create the member account
    API-->>Invitee: Account created. Sign in to start a session.
```

### Recurring tasks and history

Creating a recurring task stores a series rule and its first occurrence. Completing an occurrence records its outcome and can create the next occurrence. A background worker also runs at startup and around local midnight in the configured time zone: it records missed deadlines, advances past schedule slots missed while the service was offline, and compacts old history into monthly statistics.

```mermaid
flowchart TD
    Create[Create recurring task] --> Series[(Series and occurrence in SQLite)]
    Complete[Complete an occurrence] --> Outcome[Record completion outcome]
    Outcome --> Anchor{Schedule or completion anchor?}
    Anchor -->|FromSchedule| Next[Use next scheduled slot]
    Anchor -->|FromCompletion| NextAfter[Calculate next slot from completion date]
    Next --> NewOccurrence[Create next pending occurrence]
    NextAfter --> NewOccurrence
    Worker[Daily worker: startup and local midnight] --> Deadlines[Record missed deadlines and skipped slots]
    Worker --> Retention[Aggregate expired detail into monthly statistics]
    Deadlines --> Series
    Retention --> Stats[(Monthly statistics in SQLite)]
```

## How tasks behave

### Tasks and subtasks

A task can have a description, start date, due date, group, recurrence rule, and ordered subtasks. When a task has subtasks, completing every subtask completes the parent task. A parent with incomplete subtasks cannot be marked complete directly. Adding a subtask to a completed task reopens the parent.

### Groups

Tasks can be private or shared with a group. A group owner can add existing users to the group and archive group tasks; members can work with the group's tasks. Group ownership is separate from the application's administrator role. Access checks are applied to task, subtask, history, and attachment operations.

### Recurrence examples

- **Daily — feed the cat:** use a daily schedule for a routine that should appear every day.
- **Weekly — clean the apartment:** use a weekly schedule for a household chore.
- **Every 15 days — feed the snake:** use an interval of 15 days and anchor the next occurrence to completion. The next feeding date is then calculated from the day the current task is completed, rather than from a fixed calendar cadence.

For example, the API representation for that recurrence uses `recurrenceType: 4` (`Interval`), `recurrenceInterval: 15`, and `recurrenceAnchorMode: 1` (`FromCompletion`). See [`API.md`](API.md#enums) for the enum values.

Recurrence can also use a fixed schedule anchor. `Sticky` holds back a new occurrence while an earlier occurrence is still overdue; `AutoSpawn` allows the schedule to create the next occurrence anyway. An optional end date stops the series. A due date for a recurring occurrence must fall on or after its scheduled date and before the next recurrence slot.

### Archive and history

Deleting a task from the UI archives it; it does not hard-delete the task. An unfinished task records a cancellation outcome when archived. An archived unfinished task must be restored before it can be completed. Task history records completion, missed deadlines, skipped schedule slots, and cancellations. Detailed history is retained for 90 days by default, then aggregated monthly; the retention period is configurable.

## Technology

| Area | Implementation |
|---|---|
| Runtime and API | .NET 10, ASP.NET Core Minimal APIs |
| UI | HTML, CSS, and vanilla JavaScript served by the API |
| Persistence | Entity Framework Core with SQLite |
| Authentication | Signed JWT in a secure cookie, with antiforgery protection |
| Email | Optional SMTP delivery through MailKit |
| Attachments | Local private file storage; metadata in SQLite |
| API description | Manual endpoint and DTO reference in [`API.md`](API.md) |

## Security and architecture decisions

These are concise architecture decision records kept in the README so the rationale is visible alongside the project overview.

Implemented controls include 15–128 character passwords hashed with ASP.NET Core Identity's password hasher and a separately configured pepper; a signed JWT in an `HttpOnly`, `Secure`, `SameSite=Strict` cookie; antiforgery validation for state-changing requests; token-version checks for logout and password-change revocation; generic login failures; rate limiting; and security response headers (CSP, HSTS outside Development, `nosniff`, referrer policy, and permissions policy). Invitation tokens are random, single-use, time-limited, and stored as hashes. Image uploads are size-limited, signature-checked, stored outside `wwwroot`, and served through authorized endpoints.

These are OWASP-informed controls, not a claim of full OWASP or ASVS compliance.

### Household-first product scope

**Context:** Many task tools expose more planning machinery than a household needs. **Decision:** Keep the core workflow focused on tasks, subtasks, groups, recurrence, and history. **Trade-off:** The project does not aim to be a general-purpose project-management suite.

### Cookie-based JWT sessions

**Context:** A browser needs a session without exposing a bearer token to JavaScript storage. **Decision:** Store the signed JWT in an `HttpOnly`, `Secure`, `SameSite=Strict`, `__Host-` cookie; use antiforgery tokens for state-changing requests and a database-backed token version for revocation. **Trade-off:** Browser clients must follow the CSRF flow, and authentication checks read the current token version from SQLite.

### Invite-only onboarding and optional SMTP

**Context:** A home installation should not need an email server just to start, and public registration should not expose account existence. **Decision:** Bootstrap the first administrator from secrets only when there are no users; create later accounts through single-use, expiring invitations. SMTP is an optional delivery channel for those links. **Trade-off:** Without SMTP, an administrator shares the link manually; there is no self-service password-reset email flow.

### Explicit recurrence processing and durable history

**Context:** Reading a task list should not silently create task instances, and recurring behavior must be explainable after the fact. **Decision:** Keep list reads non-mutating; process recurrence and missed outcomes in a background worker and on completion; store detailed outcomes and compact older events into monthly aggregates. **Trade-off:** The service needs a running worker and a configured time zone, and downtime catch-up records skipped slots instead of generating a backlog of overdue tasks.

### User-scoped group access

**Context:** Shared tasks need clear boundaries between private and group data. **Decision:** Scope queries to the owner or group membership and use group roles for group-specific actions. **Trade-off:** A group owner must add an account before another user can see that group's tasks.

### Private local attachment storage

**Context:** Images should follow the same access rules as their parent task. **Decision:** Store file bytes outside `wwwroot` under random storage keys and keep attachment metadata in SQLite. **Trade-off:** Backups must include both the SQLite database and the configured attachments directory.

## API reference

The full route list, request and response DTOs, query parameters, status codes, and examples are in [`API.md`](API.md). It is intended to be sufficient for building a separate frontend.

## Run locally

### Prerequisites

- .NET 10 SDK.
- `dotnet-ef` for database migrations.
- SQLite is provided through the application package; a separate database server is not required.

### Configure required secrets

The application requires a JWT signing key and a password pepper. Generate independent random values and keep them in .NET User Secrets locally or environment variables in a hosted service. Do not put secret values in `appsettings.json` or commit them.

```powershell
$jwtKey = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(48))
$pepper = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(48))

dotnet user-secrets set "Jwt:Key" $jwtKey --project TodoApi/TodoApi.csproj
dotnet user-secrets set "Security:PasswordPepper" $pepper --project TodoApi/TodoApi.csproj
```

### Create the database and first administrator

Apply the migrations, then configure the first administrator before starting an empty database. The bootstrap password must be 15–128 characters. Bootstrap values are ignored once at least one user exists; remove them from local secrets after the first successful startup if you do not want them retained.

```powershell
dotnet ef database update --project TodoApi/TodoApi.csproj

dotnet user-secrets set "BootstrapAdmin:Username" "admin" --project TodoApi/TodoApi.csproj
dotnet user-secrets set "BootstrapAdmin:Email" "you@example.com" --project TodoApi/TodoApi.csproj
dotnet user-secrets set "BootstrapAdmin:Password" "<your-unique-15-character-or-longer-password>" --project TodoApi/TodoApi.csproj

dotnet run --project TodoApi/TodoApi.csproj
```

The default SQLite connection string is `Data Source=todos.db`. The application does not apply migrations automatically. Once the administrator signs in, they can create invitation links. If a link is bound to an email address, the person accepting it must use that address.

### Run without SMTP

Leave the `Email` section unset. The service starts normally and administrators can create invitation links to copy and share out of band. Invitation expiry can be set from 1 to 168 hours; it defaults to 72 hours.

### Enable SMTP delivery (optional)

Configure the `Email` settings in the [configuration table](#configuration). SMTP settings must either be omitted or supplied as a valid complete set. If an invitation includes a recipient email, the service queues that invitation for delivery and still displays the link to the administrator.

## Configuration

| Setting | Required | Default / constraints | Purpose |
|---|---:|---|---|
| `ConnectionStrings:DefaultConnection` | No | `Data Source=todos.db` | SQLite connection string. |
| `Jwt:Key` | Yes | At least 32 UTF-8 bytes | Signs session JWTs. |
| `Jwt:Issuer` | No | `TodoApi` | JWT issuer. |
| `Jwt:Audience` | No | `TodoApiUsers` | JWT audience. |
| `Jwt:ExpiryMinutes` | No | 60 | Maximum JWT lifetime in minutes. |
| `Security:PasswordPepper` | Yes | At least 32 UTF-8 bytes | Additional secret used when hashing and verifying passwords. |
| `BootstrapAdmin:Username` | Only for an empty user table | Up to 50 characters | First administrator username. Configure together with email and password. |
| `BootstrapAdmin:Email` | Only for an empty user table | Valid email, up to 254 characters | First administrator email. |
| `BootstrapAdmin:Password` | Only for an empty user table | 15–128 characters | First administrator password. |
| `Scheduling:TimeZoneId` | Yes | `Europe/Warsaw` in `appsettings.json` | Local time zone used by the recurring-task worker. |
| `Statistics:DetailRetentionDays` | No | 90; clamped to 1–3650 | Age at which detailed outcome events are aggregated. |
| `Attachments:StoragePath` | No | `App_Data/attachments` | Private directory for image content. Relative paths are resolved from the API content root. |
| `Email:Host` | No | SMTP disabled when the whole section is omitted | SMTP server host. |
| `Email:Port` | With SMTP | 587 by default | SMTP server port. |
| `Email:Username` / `Email:Password` | With SMTP | Both set or both omitted | SMTP authentication credentials. |
| `Email:FromAddress` | With SMTP | Valid email address | Sender address. |
| `Email:FromName` | No | `TodoApi` | Sender display name. |
| `Email:PublicBaseUrl` | With SMTP | HTTPS origin with `/` path | Public HTTPS origin used to build invitation links in messages. |
| `Email:TlsMode` | No | `StartTls` | `StartTls`, `ImplicitTls`, or `None`. Authenticated SMTP cannot use `None`. |
| `AllowedHosts` | No | `*` in the checked-in settings | ASP.NET Core host filtering. Restrict this to the service's host name when deploying. |

For production, provide secrets through the hosting environment's secret mechanism. ASP.NET Core environment variable names use double underscores, for example `Jwt__Key`, `Security__PasswordPepper`, and `BootstrapAdmin__Password`.

## Tests

`TodoApi.Tests` contains regression-oriented tests for recurrence behavior and authentication. The authentication tests still describe the earlier email-verification flow and need to be updated for invitation-based onboarding before the full suite can be treated as current. This suite is intended to help maintainers change existing behavior; it is not a security certification or end-to-end deployment check.

## Current limitations

- There is no MFA or self-service password-reset flow. Without SMTP, administrators share invitations manually.
- SMTP delivery uses an in-memory queue; a process restart can discard a queued message. The invitation link remains available to the administrator when it is created.
- Authentication rate limiting is process-local and keyed by client IP. A multi-instance deployment needs shared rate limiting and correctly configured trusted proxies.
- The checked-in `AllowedHosts` value is `*`; set an explicit host allowlist for a deployed instance.
- Image validation checks the size and file signature; it does not decode and re-encode image contents.
- The project has not undergone a formal OWASP ASVS assessment or penetration test. The security section documents implemented controls and known gaps rather than claiming certification.

## License

This project is licensed under the [MIT License](LICENSE). Third-party packages, fonts, and other assets remain subject to their own licenses.
