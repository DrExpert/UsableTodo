# UsableTodo API Reference

This document describes the HTTP API exposed by the application, including the DTOs needed to build another client. Routes are relative to the application origin and use JSON unless noted otherwise.

## Conventions

- JSON property names are camelCase. C# enum values are serialized as integers.
- Dates use ISO 8601 date strings (`YYYY-MM-DD`). Timestamps use ISO 8601 date-time strings.
- Authenticated requests use the session cookie set by `/auth/login`. Browser clients should use `credentials: "same-origin"`.
- Call `GET /auth/csrf` first. Every state-changing request must send its `requestToken` in the `X-CSRF-TOKEN` header; the antiforgery cookie is set by the same response.
- `/auth/*` requests and administrator invitation routes are limited to 10 requests per minute per client IP. Rejected requests return `429 Too Many Requests`.
- Responses vary by operation: successful reads return `200`, creates return `201`, successful updates/deletes commonly return `204`. Invalid input returns `400`, unauthenticated calls `401`, forbidden actions `403`, and inaccessible or missing resources `404`.
- In Development only, ASP.NET Core OpenAPI is available at `/openapi/v1.json`.

## Authentication and onboarding

| Method | Route | Access | Success response | Other outcomes |
|---|---|---|---|---|
| `GET` | `/auth/csrf` | Public | `200` · `CsrfTokenResponse` | — |
| `POST` | `/auth/login` | Public + CSRF | `200` · `AuthResponse`; sets session cookie | generic `401` |
| `GET` | `/auth/session` | Session | `200` · `AuthResponse` | `401` |
| `POST` | `/auth/logout` | Session optional + CSRF | `204` · no body | Always clears the cookie |
| `POST` | `/auth/password` | Session + CSRF | `204` · no body | `400`, `401` |
| `POST` | `/auth/password-reset/request` | Public + CSRF | `204` · no body | `400` when SMTP is not configured |
| `POST` | `/auth/password-reset/confirm` | Reset token + CSRF | `204` · no body | `400` |
| `POST` | `/auth/invitations/accept` | Invitation token + CSRF | `204` · no body | generic `400` |
| `GET` | `/admin/invitations` | Administrator | `200` · `InvitationResponse[]` | — |
| `POST` | `/admin/invitations` | Administrator + CSRF | `201` · `InvitationCreatedResponse` | `400` |
| `DELETE` | `/admin/invitations/{id}` | Administrator + CSRF | `204` · no body | `404` |
| `POST` | `/admin/password-resets` | Administrator + CSRF | `201` · `PasswordResetCreatedResponse` | `400` |

### Authentication DTOs

#### `LoginRequest`

```json
{
  "email": "person@example.com",
  "password": "a-long-passphrase-of-at-least-15-chars"
}
```

Passwords are limited to 15–128 characters. Login failure does not distinguish an unknown address, incorrect password, or an unverified legacy account.

#### `AuthResponse`

```json
{
  "userId": 12,
  "username": "Alex",
  "email": "person@example.com",
  "isAdmin": false
}
```

#### `CsrfTokenResponse`

```json
{
  "requestToken": "<antiforgery-request-token>",
  "passwordResetEmailEnabled": false
}
```

`passwordResetEmailEnabled` indicates whether SMTP is configured for self-service password reset emails.

#### `ChangePasswordRequest`

```json
{
  "currentPassword": "current-passphrase-here",
  "newPassword": "a-different-passphrase-at-least-15"
}
```

The new password must be 15–128 characters and differ from the current password. Success revokes the existing session; sign in again to continue.

#### `RequestPasswordResetRequest`

```json
{
  "email": "person@example.com"
}
```

Available only when SMTP is configured (`passwordResetEmailEnabled: true`). Always returns `204` regardless of whether the email exists, queuing a 30-minute single-use reset link if a verified account matches.

#### `ConfirmPasswordResetRequest`

```json
{
  "token": "<one-time-hex-token>",
  "newPassword": "a-new-passphrase-of-at-least-15-chars"
}
```

Consumes the reset token atomically, updates the password (15–128 characters), and increments the user's `TokenVersion` to revoke all active sessions.

#### `AdminCreatePasswordResetRequest`

```json
{
  "email": "person@example.com",
  "expiresInHours": 24
}
```

`expiresInHours` is optional, defaults to 24, and must be between 1 and 24.

#### `PasswordResetCreatedResponse`

```json
{
  "id": 7,
  "token": "<one-time-hex-token>",
  "email": "person@example.com",
  "expiresAtUtc": "2026-12-10T12:00:00+00:00"
}
```

The raw token is returned once when created (with `Cache-Control: no-store`); the database stores only its SHA-256 hash.

### Invitation DTOs

#### `CreateInvitationRequest`

```json
{
  "email": "invitee@example.com",
  "expiresInHours": 72
}
```

`email` is optional. When supplied, the accepting user must use that email address. `expiresInHours` is optional, defaults to 72, and must be between 1 and 168.

#### `InvitationCreatedResponse`

```json
{
  "id": 4,
  "token": "<one-time-hex-token>",
  "email": "invitee@example.com",
  "expiresAtUtc": "2026-12-11T12:00:00+00:00"
}
```

The token is returned only when the invitation is created. The database stores its SHA-256 hash. If SMTP is configured and an email was supplied, the invitation is also queued for delivery. The endpoint response is marked `Cache-Control: no-store`.

#### `AcceptInvitationRequest`

```json
{
  "token": "<one-time-hex-token>",
  "username": "Alex",
  "email": "invitee@example.com",
  "password": "a-long-passphrase-of-at-least-15-chars"
}
```

The invitation is consumed atomically with account creation. The new user receives the `Member` role. Invalid, expired, revoked, already-used, email-mismatched, or otherwise unusable invitations return the same `400` message.

#### `InvitationResponse`

The list endpoint returns invitation metadata, never the raw token:

```json
{
  "id": 4,
  "email": "invitee@example.com",
  "createdAtUtc": "2026-12-08T12:00:00+00:00",
  "expiresAtUtc": "2026-12-11T12:00:00+00:00",
  "usedAtUtc": null,
  "revokedAtUtc": null
}
```

## Tasks

| Method | Route | Query parameters | Success response | Other outcomes |
|---|---|---|---|---|
| `GET` | `/todoitems?afterId={id}&limit={n}` | `afterId` optional; `limit` optional | `200` · `TodoPageDTO`; active and scheduled, non-archived tasks | `400` for invalid pagination |
| `GET` | `/todoitems/active` | `afterId`, `limit` | `200` · `TodoPageDTO`; started, non-overdue tasks | `400` for invalid pagination |
| `GET` | `/todoitems/overdue` | `afterId`, `limit` | `200` · `TodoPageDTO`; overdue tasks | `400` for invalid pagination |
| `GET` | `/todoitems/complete` | `afterId`, `limit` | `200` · `TodoPageDTO`; completed tasks | `400` for invalid pagination |
| `GET` | `/todoitems/archived` | `afterId`, `limit` | `200` · `TodoPageDTO`; archived tasks | `400` for invalid pagination |
| `GET` | `/todoitems/scheduled-occurrences` | — | `200` · `ScheduledOccurrencePreviewDTO[]`; upcoming dates for schedule-anchored recurring series | — |
| `GET` | `/todoitems/{id}` | — | `200` · `TodoItemDTO` | `404` |
| `GET` | `/todoitems/{id}/history` | — | `200` · `TaskOutcomeHistoryDTO[]` | `404` |
| `POST` | `/todoitems` | — | `201` · `TodoItemDTO` | `400` |
| `PUT` | `/todoitems/{id}` | — | `204` · no body | `400`, `404` |
| `PATCH` | `/todoitems/{id}` | — | `204` · no body | `400`, `404` |
| `DELETE` | `/todoitems/{id}` | — | `204` · no body; archives the task | `403`, `404` |
| `POST` | `/todoitems/{id}/restore` | — | `204` · no body | `403`, `404` |

All task routes require a valid session and are scoped to tasks owned by the user or accessible through group membership. List pagination uses an exclusive ID cursor: the next request should pass `nextAfterId` as `afterId`. The default page size is 100; values above 500 are capped at 500. A negative `afterId` or `limit` below 1 returns `400`.

### `TodoItemDTO`

```json
{
  "id": 31,
  "name": "Feed the cat",
  "isComplete": false,
  "todoGroupId": null,
  "startDate": "2026-12-08",
  "dueDate": "2026-12-08",
  "completedSubtasksCount": 0,
  "subtasksCount": 0,
  "recurrenceType": 1,
  "recurrenceAnchorMode": 0,
  "overdueBehavior": 0,
  "recurrenceInterval": null,
  "recurrenceDayOfMonth": null,
  "recurrenceEndDate": null,
  "description": "Use the dry food in the marked container.",
  "scheduledDate": "2026-12-08"
}
```

`scheduledDate` is the schedule date for a concrete recurring occurrence, or `null` for a non-recurring task. Clients can use it to display an occurrence whose `startDate` is unset.

### `ScheduledOccurrencePreviewDTO`

`GET /todoitems/scheduled-occurrences` returns a list (not a paginated task page) of read-only previews for active, non-archived recurring series whose anchor is `FromSchedule` and whose next scheduled date is in the future. A preview is omitted when a pending occurrence for that date already exists. Completion-anchored series are excluded from this endpoint; when their next occurrence has been created, it appears as a normal `TodoItemDTO` with `scheduledDate`.

```json
[
  {
    "recurringSeriesId": 8,
    "name": "Water the plants",
    "description": "",
    "todoGroupId": null,
    "scheduledDate": "2026-12-15",
    "dueDate": "2026-12-15",
    "recurrenceType": 1
  }
]
```

| Property | Type | Notes |
|---|---|---|
| `recurringSeriesId` | integer | Identifies the recurring series; the preview is not an editable task instance. |
| `name` | string | Name copied from the series' task template. |
| `description` | string or `null` | Template description. |
| `todoGroupId` | integer or `null` | Group containing the task, if any. |
| `scheduledDate` | `YYYY-MM-DD` | Next known occurrence date. |
| `dueDate` | `YYYY-MM-DD` or `null` | Projected due date, when the template has one. |
| `recurrenceType` | integer | See [recurrence enums](#enums). |

### `CreateTodoRequest`

| Property | Type | Notes |
|---|---|---|
| `name` | string | Required after trimming; 1–200 characters. |
| `isComplete` | boolean | Optional; defaults to `false`. A recurring task must be created incomplete. |
| `todoGroupId` | integer or `null` | Optional; the caller must be a member of the group. |
| `startDate`, `dueDate` | `YYYY-MM-DD` or `null` | Optional; if both are set, start must not be after due. |
| `recurrenceType` | integer | See [recurrence enums](#enums). Defaults to `0` (`None`). |
| `recurrenceAnchorMode` | integer or `null` | `0` schedule-anchored, `1` completion-anchored. |
| `overdueBehavior` | integer or `null` | `0` `Sticky`, `1` `AutoSpawn`. |
| `recurrenceInterval` | integer or `null` | Required for `Interval`; positive day count. |
| `recurrenceDayOfMonth` | integer or `null` | Required for `DayOfMonth`; 1–31. |
| `recurrenceEndDate` | `YYYY-MM-DD` or `null` | Optional final schedule date. |
| `description` | string or `null` | Optional; up to 4,000 characters. |

Example: a snake-feeding task scheduled every 15 days after the previous feeding is completed:

```json
{
  "name": "Feed the snake",
  "isComplete": false,
  "recurrenceType": 4,
  "recurrenceAnchorMode": 1,
  "overdueBehavior": 0,
  "recurrenceInterval": 15,
  "description": "Check the feeding notes before preparing food."
}
```

### `ReplaceTodoRequest`

`PUT` takes a complete replacement object: `name`, `isComplete`, and the same optional group, date, recurrence, and description properties as `CreateTodoRequest`. Omitted optional values use their DTO defaults; send the full intended state when using `PUT`.

### `TodoPatchDTO`

All values are optional. Send only fields to change. To clear nullable values, use the explicit flags below rather than relying on JSON `null`:

| Property | Effect |
|---|---|
| `name`, `isComplete`, `todoGroupId`, `startDate`, `dueDate`, `recurrenceType`, `recurrenceAnchorMode`, `overdueBehavior`, `recurrenceInterval`, `recurrenceDayOfMonth`, `recurrenceEndDate`, `description` | Update the corresponding value when supplied. |
| `clearDates` | Clear both start and due dates. |
| `clearRecurrence` | Remove the recurrence series. |
| `clearRecurrenceEndDate` | Remove the series end date. |
| `clearTodoGroup` | Make the task private. |
| `clearDescription` | Remove the description. |

An archived unfinished task cannot be completed until restored. A task with incomplete subtasks cannot be marked complete.

### `TodoPageDTO`

```json
{
  "items": [ { "id": 31, "name": "Feed the cat", "isComplete": false } ],
  "nextAfterId": 31
}
```

`nextAfterId` is `null` when there is no next page. The example item is shortened; the full item shape is `TodoItemDTO`.

## Subtasks

| Method | Route | Success response | Other outcomes |
|---|---|---|---|
| `GET` | `/todoitems/{todoId}/subtasks` | `200` · `TodoSubtaskDTO[]`, ordered by `sortOrder` then ID | `404` |
| `POST` | `/todoitems/{todoId}/subtasks` | `201` · `TodoSubtaskDTO` | `400`, `404` |
| `PATCH` | `/todoitems/{todoId}/subtasks/{subtaskId}` | `204` · no body | `400`, `404` |
| `DELETE` | `/todoitems/{todoId}/subtasks/{subtaskId}` | `204` · no body | `400`, `404` |

All routes require a session. Subtask titles are 1–150 characters. Descriptions are optional and limited to 4,000 characters.

### Subtask DTOs

```json
{ "id": 7, "title": "Measure the food", "isCompleted": false, "sortOrder": 0, "description": null }
```

- `CreateSubtaskRequest`: `title`, optional `sortOrder`, optional `description`.
- `UpdateSubtaskRequest`: optional `title`, `isCompleted`, `sortOrder`, `description`, and `clearDescription`.

When all subtasks are complete, the parent task becomes complete. If an archived unfinished task would become complete through a subtask operation, the API rejects that operation until the parent is restored.

## Groups

| Method | Route | Success response | Other outcomes |
|---|---|---|---|
| `GET` | `/todogroups` | `200` · `TodoGroupSummaryDTO[]` | — |
| `GET` | `/todogroups/{id}` | `200` · `TodoGroupDetailsDTO` | `404` |
| `POST` | `/todogroups` | `201` · `TodoGroupSummaryDTO` | `400` |
| `POST` | `/todogroups/{id}/members` | `204` · no body; owner only | `403`, `404`, `409` |

All routes require a session. Group names are 1–100 characters. Only the group owner can add members. Group roles are numeric: `0` = `Member`, `1` = `Owner`.

### Group DTOs

- `CreateTodoGroupRequest`: `{ "name": "Household" }`.
- `AddGroupMemberRequest`: `{ "email": "person@example.com" }`.
- `TodoGroupSummaryDTO`: `id`, `name`, `yourRole`, `memberCount`.
- `TodoGroupDetailsDTO`: `id`, `name`, `members`.
- Each `GroupMemberDTO` contains `userId`, `userName`, `email`, and `role`.

## Attachments

| Method | Route | Success response | Other outcomes |
|---|---|---|---|
| `GET` | `/todoitems/{todoId}/attachments` | `200` · `TodoAttachmentDTO[]` | `404` |
| `POST` | `/todoitems/{todoId}/attachments` | `201` · `TodoAttachmentDTO`; multipart field `file` | `400`, `404` |
| `GET` | `/todoitems/{todoId}/attachments/{attachmentId}` | `200` · image bytes | `404` |
| `DELETE` | `/todoitems/{todoId}/attachments/{attachmentId}` | `204` · no body | `404` |
| `GET` | `/todoitems/{todoId}/subtasks/{subtaskId}/attachments` | `200` · `TodoAttachmentDTO[]` | `404` |
| `POST` | `/todoitems/{todoId}/subtasks/{subtaskId}/attachments` | `201` · `TodoAttachmentDTO`; multipart field `file` | `400`, `404` |
| `GET` | `/todoitems/{todoId}/subtasks/{subtaskId}/attachments/{attachmentId}` | `200` · image bytes | `404` |
| `DELETE` | `/todoitems/{todoId}/subtasks/{subtaskId}/attachments/{attachmentId}` | `204` · no body | `404` |

All attachment routes require a session and check access to the parent task. Uploads are limited to 10 MiB and accepted PNG, JPEG, or WebP signatures. Multipart uploads still require the `X-CSRF-TOKEN` header.

`TodoAttachmentDTO` contains `id`, `fileName`, `contentType`, `sizeBytes`, and `createdAtUtc`.

## History and statistics

| Method | Route | Query parameters | Success response | Other outcomes |
|---|---|---|---|---|
| `GET` | `/todoitems/{id}/history` | — | `200` · `TaskOutcomeHistoryDTO[]` | `404` |
| `GET` | `/taskstats/yearly?year={year}&todoGroupId={id}` | Required `year`; optional `todoGroupId` | `200` · `TaskMonthlyStatsDTO[]` | `400` |

`TaskOutcomeHistoryDTO` contains `taskInstanceKey`, `taskName`, `outcome`, `eventDate`, `dueDate`, `recordedAtUtc`, `completedAtUtc`, and `daysLate`.

`TaskMonthlyStatsDTO` contains `year`, `month`, `taskDefinitionKey`, `taskName`, `todoGroupId`, `todoGroupName`, `outcome`, `count`, and `totalDaysLate`. Statistics combine recent detailed events with persisted monthly aggregates.

## Enums

The API serializes enums as integers.

| Enum | Values |
|---|---|
| `RecurrenceType` | `0` None, `1` Daily, `2` Weekly, `3` Monthly, `4` Interval, `5` DayOfMonth |
| `RecurrenceAnchorMode` | `0` FromSchedule, `1` FromCompletion |
| `OverdueBehavior` | `0` Sticky, `1` AutoSpawn |
| `GroupRole` | `0` Member, `1` Owner |
| `TaskOutcomeEventType` | `0` Completed, `1` CompletedOnTime, `2` CompletedLate, `3` Missed, `4` SkippedByScheduler, `5` SkippedByPolicy, `6` Cancelled |

## Error behavior

All error responses (`4xx` and `5xx`) use RFC 9457 Problem Details (`application/problem+json`) with standard fields (`type`, `title`, `status`, `detail`, `instance`, and `traceId`). Clients can rely on the HTTP status code together with this consistent JSON shape across all endpoints and infrastructure failures (including validation, authentication/authorization, CSRF, rate limiting, and unhandled exceptions).
