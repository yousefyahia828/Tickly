# Tickly: Requirements Specification

Version 1.0 (draft) · October 24, 2026 · Stack: .NET 10 Web API, React, PostgreSQL, Docker Compose

## 1. Purpose and scope

Tickly is a multi-user to-do application. Each user manages a private list of tasks with a priority and a due date. As a task approaches its due date, Tickly sends a reminder as an in-app notification and, optionally, an email.

This document defines what the system must do (functional requirements) and the qualities it must have (non-functional requirements). It covers the Todo module, the reminder and notification pipeline, the React client, and the Docker Compose deployment. The Users module (registration, login, tokens, email verification, profile) is already built and is treated as an existing dependency.

## 2. Definitions

| Term | Meaning |
| --- | --- |
| Task | A to-do item owned by exactly one user (`TodoItem`). |
| Due date | The moment a task should be finished (`DueOnUtc`), stored in UTC. |
| Reminder threshold | The fraction of the time between creation and due date after which a reminder fires. Default 0.8 (80%). |
| Reminder time | `ReminderOnUtc = CreatedOnUtc + threshold × (DueOnUtc − CreatedOnUtc)`. |
| In-app notification | A record shown inside the application (bell icon and list), not sent by email. |
| Outbox | Existing mechanism that stores domain events in the database and processes them reliably in the background. |

## 3. System context

| Component | Technology | Notes |
| --- | --- | --- |
| API | ASP.NET Core Minimal API, .NET 10 | Vertical slices per feature, CQRS handlers, FluentValidation, ProblemDetails errors. |
| Database | PostgreSQL | EF Core with Npgsql and snake\_case naming, migrations applied on startup. |
| Background work | Quartz.NET, Outbox | Quartz job for reminder detection, outbox job for event processing. |
| Real-time | SignalR | Pushes in-app notifications to the connected client. |
| Email | FluentEmail (SMTP) | Mailpit as the local SMTP sink. |
| Client | React (Vite, TypeScript) served by nginx | nginx reverse-proxies `/api` and `/hubs` to the API. |
| Observability | OpenTelemetry (OTLP) | Aspire Dashboard as the local backend. |
| Auth | JWT bearer plus refresh tokens | Provided by the Users module. |

Docker Compose services: `db`, `api`, `web`, `mailpit`, `aspire-dashboard`.

## 4. Functional requirements

Priority key: **M** = must have, **S** = should have, **C** = could have.

### 4.1 Task management

| ID | Requirement | Priority |
| --- | --- | --- |
| FR-T1 | An authenticated user can create a task with a title, optional description, priority, and due date. | M |
| FR-T2 | Title is required, trimmed, and at most 200 characters. Description is at most 2,000 characters. | M |
| FR-T3 | Priority is an enum with the values Low, Medium, High. The default is Medium. It is sent and returned as a string. | M |
| FR-T4 | The due date must be in the future when a task is created or rescheduled. | M |
| FR-T5 | A user can edit a task's title, description, and priority. | M |
| FR-T6 | A user can change a task's due date. This recalculates the reminder time and clears any earlier "reminder sent" marker. | M |
| FR-T7 | A user can mark a task complete and reopen it. | M |
| FR-T8 | A user can delete a task. A pending reminder for that task is discarded. | M |
| FR-T9 | Each task records its owner and creation time (UTC), set by the server and not changeable by the client. | M |

### 4.2 Listing, filtering, and sorting

| ID | Requirement | Priority |
| --- | --- | --- |
| FR-L1 | A user can list only their own tasks. Requests for another user's task return 404. | M |
| FR-L2 | The list supports status filters: All, Active, Completed, Overdue (active tasks whose due date has passed). | M |
| FR-L3 | The list supports a priority filter. | S |
| FR-L4 | The list can be sorted by due date, priority, or creation time, ascending or descending. The default is due date ascending. | M |
| FR-L5 | The list is paginated (page and page size, with a maximum page size). | M |
| FR-L6 | A user can fetch a single task by id. | M |

### 4.3 Reminders

| ID | Requirement | Priority |
| --- | --- | --- |
| FR-R1 | When a task is created or rescheduled, the system computes `ReminderOnUtc` using the reminder threshold. | M |
| FR-R2 | A recurring Quartz job finds tasks where `ReminderOnUtc <= now`, the task is not completed, and no reminder has been sent. | M |
| FR-R3 | For each such task the system raises a reminder event, creates the notification(s), and marks the reminder as sent, so each task triggers at most one reminder per due date. | M |
| FR-R4 | The reminder threshold is configurable (`Reminders:ThresholdPercent`, default 80) and is not hard-coded. | M |
| FR-R5 | Completed or deleted tasks never trigger a reminder. A task reopened before its reminder fires, with its due date still in the future, keeps its reminder. | M |
| FR-R6 | If the reminder time has already passed when a task is created or rescheduled (very short deadlines), the reminder fires at the next job run. | S |
| FR-R7 | The reminder job runs safely when more than one API instance is running (no duplicate reminders). | M |

### 4.4 In-app notifications

| ID | Requirement | Priority |
| --- | --- | --- |
| FR-N1 | A reminder creates a notification record for the task owner with type, message, task id, creation time, and read time. | M |
| FR-N2 | The API lists the current user's notifications (newest first, paginated, optional unread-only filter). | M |
| FR-N3 | The API returns the unread notification count. | M |
| FR-N4 | A user can mark one notification, or all notifications, as read. | M |
| FR-N5 | A user can only read and modify their own notifications. | M |
| FR-N6 | When a notification is created and the user is connected, it is pushed to the client over SignalR immediately. | M |
| FR-N7 | If the user is offline, the notification is shown on next load (the stored record is the source of truth). | M |
| FR-N8 | Opening a notification navigates to the related task. | S |

### 4.5 Email notifications

| ID | Requirement | Priority |
| --- | --- | --- |
| FR-E1 | In addition to the in-app notification, a reminder email is sent to the task owner's verified email address. | M |
| FR-E2 | The email contains the task title, due date (in the user's locale and time zone where known), priority, and a link to the task. | M |
| FR-E3 | Email sending is processed through the outbox, so a failure is retried and never blocks creation of the in-app notification. | M |
| FR-E4 | Reminder emails are sent only to users with a verified email address. | M |
| FR-E5 | A user can opt out of reminder emails while still receiving in-app notifications. | S |
| FR-E6 | Delivery uses the existing `IEmailSender`. Local development routes email to Mailpit. | M |

### 4.6 Identity integration

| ID | Requirement | Priority |
| --- | --- | --- |
| FR-I1 | Every Todo and Notification endpoint requires authentication. | M |
| FR-I2 | The current user id is read through the existing `IUserContext`, never from request bodies or query strings. | M |
| FR-I3 | The Todo module references users by `UserId` and uses the existing `User` relationship only as the database foreign key. | M |

### 4.7 React client

| ID | Requirement | Priority |
| --- | --- | --- |
| FR-C1 | Users can sign in and out. The access token is attached to API calls and refreshed on expiry. | M |
| FR-C2 | The task screen shows the list with title, priority badge, due date, and completion state, with controls for filter and sort. | M |
| FR-C3 | Users can create, edit, complete or reopen, and delete tasks. Validation errors from the API are shown next to the relevant field. | M |
| FR-C4 | Overdue tasks are visually distinct. | S |
| FR-C5 | A bell icon in the header shows the unread count and opens a list of notifications. New notifications appear live without a page refresh. | M |
| FR-C6 | The UI has empty, loading, and error states for each list. | M |
| FR-C7 | The UI works on desktop and mobile widths. | S |

## 5. Non-functional requirements

### 5.1 Performance

| ID | Requirement |
| --- | --- |
| NFR-P1 | Task list and notification list requests respond in under 200 ms at the 95th percentile with up to 1,000 tasks per user on the reference Compose setup. |
| NFR-P2 | The reminder query uses an index on the reminder time (partial index on unsent, uncompleted tasks) so the job cost does not grow with total task count. |
| NFR-P3 | A reminder is created within 60 seconds of its `ReminderOnUtc`. |
| NFR-P4 | A SignalR push reaches a connected client within 2 seconds of the notification being created. |

### 5.2 Security

| ID | Requirement |
| --- | --- |
| NFR-S1 | All data access is scoped by the authenticated user. Cross-user access returns 404 and is covered by automated tests. |
| NFR-S2 | SignalR connections are authenticated, and a user can only join their own notification group. |
| NFR-S3 | Secrets (database password, JWT signing key, SMTP credentials) come from environment variables or secret stores, never from source control. `.env.example` contains placeholders only. |
| NFR-S4 | Input is validated on the server (FluentValidation). The client never relies on its own validation. |
| NFR-S5 | Existing rate limiting applies to the new endpoints. |
| NFR-S6 | Error responses use ProblemDetails and never expose stack traces or internals outside Development. |
| NFR-S7 | The nginx container sets standard security headers and CORS is not needed because the client and API share an origin through the proxy. |

### 5.3 Reliability and data integrity

| ID | Requirement |
| --- | --- |
| NFR-R1 | Reminders are processed at least once and are effectively once per task and due date: a unique constraint on notifications (task id, type, reminder time) and the reminder-sent marker prevent duplicates. |
| NFR-R2 | Task creation, reminder marking, and outbox message creation happen in one database transaction. |
| NFR-R3 | Failed outbox messages (email delivery) are retried with a limit, and failures are logged without losing the in-app notification. |
| NFR-R4 | All timestamps are stored and processed in UTC. |
| NFR-R5 | Data persists across container restarts through a named Postgres volume. |
| NFR-R6 | The API waits for a healthy database before starting. Migrations run automatically at startup in Development and through an explicit step in other environments. |

### 5.4 Scalability

| ID | Requirement |
| --- | --- |
| NFR-SC1 | The API is stateless, so multiple instances can run behind a load balancer. |
| NFR-SC2 | Quartz uses a clustered, database-backed store so a job runs on one node at a time. |
| NFR-SC3 | If the API scales beyond one instance, SignalR requires a backplane. This is noted as a deployment requirement and is not built in v1. |

### 5.5 Observability

| ID | Requirement |
| --- | --- |
| NFR-O1 | The API exports traces, metrics, and logs via OTLP, with instrumentation for ASP.NET Core, HttpClient, EF Core, Npgsql, and Quartz. |
| NFR-O2 | A trace for a request can be followed from the HTTP call to the database query. |
| NFR-O3 | Health endpoints report liveness and readiness (including database connectivity). |
| NFR-O4 | Logs are structured and carry a correlation id. |
| NFR-O5 | The reminder job logs how many reminders it processed on each run. |

### 5.6 Maintainability and testability

| ID | Requirement |
| --- | --- |
| NFR-M1 | The code follows the existing vertical-slice and CQRS structure. The existing architecture tests continue to pass. |
| NFR-M2 | Task business rules (reminder calculation, completion, rescheduling) live in the `TodoItem` entity and are covered by unit tests. |
| NFR-M3 | Handlers have unit tests, including reminder-time calculation, ownership checks, and edge cases (see section 8). |
| NFR-M4 | Package versions are managed centrally (Central Package Management) so EF Core packages share one version across all projects. |
| NFR-M5 | A `global.json` pins the SDK so local builds and container builds use the same .NET version. |
| NFR-M6 | API documentation is generated from OpenAPI and available through Scalar in Development. |

### 5.7 Deployability

| ID | Requirement |
| --- | --- |
| NFR-D1 | `docker compose up --build` starts the full system with no manual steps other than copying `.env.example` to `.env`. |
| NFR-D2 | The API and web images use multi-stage builds, run as a non-root user, and contain no build tooling in the final stage. |
| NFR-D3 | The compose file defines health checks and `depends_on` conditions so services start in a valid order. |
| NFR-D4 | All configuration is provided through environment variables. |

### 5.8 Usability and accessibility

| ID | Requirement |
| --- | --- |
| NFR-U1 | The UI is keyboard-navigable and shows visible focus. |
| NFR-U2 | Color is never the only way to convey priority or overdue state (text or icon is also used). |
| NFR-U3 | Text and controls meet WCAG 2.2 AA contrast. |
| NFR-U4 | Dates are displayed in the user's local time zone. |

### 5.9 Compatibility

| ID | Requirement |
| --- | --- |
| NFR-CP1 | The client supports the current and previous major versions of Chrome, Edge, Firefox, and Safari. |
| NFR-CP2 | The system runs on Linux containers (amd64 and arm64). |

## 6. Data model

### TodoItem

| Field | Type | Rules |
| --- | --- | --- |
| Id | Guid | Primary key, set on creation. |
| UserId | Guid | Owner. Foreign key to users, indexed. Immutable. |
| Title | string (200) | Required. |
| Description | string? (2000) | Optional. |
| Priority | enum | Low, Medium, High. Stored as text. |
| IsCompleted | bool | Default false. |
| CreatedOnUtc | DateTime | Set by the server. Immutable. |
| DueOnUtc | DateTime | Required, in the future at creation or reschedule. |
| ReminderOnUtc | DateTime | Derived from the reminder rule. Indexed. |
| ReminderSentOnUtc | DateTime? | Null until the reminder is processed. |

### Notification

| Field | Type | Rules |
| --- | --- | --- |
| Id | Guid | Primary key. |
| UserId | Guid | Recipient, indexed. |
| TodoItemId | Guid? | Related task (null if the task was deleted). |
| Type | enum | `DueSoon` for v1. |
| Message | string | Display text. |
| CreatedOnUtc | DateTime | Set by the server. |
| ReadOnUtc | DateTime? | Null while unread. |

A unique index on (UserId, TodoItemId, Type, reminder time) prevents duplicate reminders.

## 7. API surface

All endpoints require authentication and use JSON. Errors use ProblemDetails.

| Method and path | Purpose |
| --- | --- |
| `POST /todos` | Create a task. |
| `GET /todos` | List own tasks (filter, sort, pagination). |
| `GET /todos/{id}` | Get one task. |
| `PUT /todos/{id}` | Edit title, description, priority. |
| `PUT /todos/{id}/due-date` | Reschedule. |
| `POST /todos/{id}/complete` | Mark complete. |
| `POST /todos/{id}/reopen` | Reopen. |
| `DELETE /todos/{id}` | Delete. |
| `GET /notifications` | List own notifications. |
| `GET /notifications/unread-count` | Unread count. |
| `POST /notifications/{id}/read` | Mark one as read. |
| `POST /notifications/read-all` | Mark all as read. |
| `/hubs/notifications` (SignalR) | Live push of new notifications. |

## 8. Edge cases that must be handled

| Case | Expected behavior |
| --- | --- |
| Due date less than one job interval away | Reminder fires at the next job run. |
| Due date in the past on create or reschedule | Rejected with a validation error. |
| Task rescheduled after its reminder was sent | Reminder is recalculated and can fire again for the new due date. |
| Task completed before its reminder time | No reminder. |
| Task deleted after a notification was created | The notification remains and its link shows "task no longer exists". |
| User's email is unverified | In-app notification only. No email. |
| Email delivery fails | Outbox retries. The in-app notification is unaffected. |
| Job runs twice concurrently | Only one run claims each task. No duplicate notifications. |
| User opens the app on two devices | Both receive the live push. Reading on one marks it read for both on next refresh. |

## 9. Out of scope for v1

- Registration, login, and profile features (already built in the Users module).
- Sub-tasks, tags, categories, attachments, sharing, and recurring tasks.
- Push notifications to mobile devices and SMS.
- Drag-and-drop ordering.
- SignalR backplane and multi-region deployment.
- Localization beyond English (the UI text should still be kept in one place so it can be translated later).

## 10. Assumptions and open questions

| # | Item | Status |
| --- | --- | --- |
| 1 | The reminder threshold applies to all users. A per-user setting is a possible later feature. | Assumed |
| 2 | Reminder emails go only to verified addresses. | Assumed |
| 3 | `Entity` base class and `IDomainEvent` conventions will be reused as they exist today. | To confirm |
| 4 | Whether the Users module exposes an email-notification preference (needed for FR-E5). | Open |
| 5 | Whether to add more reminder points later, for example 24 hours before the due date. | Open |
| 6 | Who owns the unit-test scope for the Todo module and the target coverage. | Open |

## 11. Acceptance criteria summary

The release is accepted when:

1. `docker compose up --build` brings up all services healthy from a clean checkout.
2. A user can create, edit, complete, reopen, and delete tasks, and can filter and sort them.
3. Two users never see each other's tasks or notifications (verified by automated tests).
4. A task whose reminder time passes produces exactly one in-app notification, pushed live to a connected client, and one email visible in Mailpit.
5. Completed, deleted, and already-reminded tasks produce no further reminders.
6. Traces for API requests and the reminder job appear in the Aspire Dashboard.
7. Existing architecture tests and all new unit tests pass.
