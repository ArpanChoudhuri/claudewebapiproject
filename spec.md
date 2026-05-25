# Technical Specification – CareFlow AI

## 1. Overview

CareFlow AI is a lightweight healthcare case-management API designed for a live coding interview.

The application allows a care coordinator to:

- Create a member case
- Add a case note
- Generate an AI-assisted summary from the note
- Receive AI-suggested follow-up tasks
- Approve selected tasks
- View a complete case timeline/audit trail

The purpose of this project is to demonstrate:

- ASP.NET Core Web API development
- Healthcare workflow understanding
- API-first design
- SQLite persistence
- Dapper-based data access
- AI-first architecture using an abstraction
- Human-in-the-loop task approval
- Auditability through timeline events

This is intentionally backend-only. Swagger is used as the UI.

---

## 2. Core Features

- Create a member case
- Get case details
- Add notes to a case
- Analyze a note using an AI service abstraction
- Generate AI summary
- Generate AI priority recommendation
- Generate suggested tasks
- Approve selected tasks
- View timeline/audit events for a case
- Register a new user account (email + password)
- Authenticate (login) and receive a signed JWT token
- All case management endpoints require a valid Bearer token — unauthenticated requests are rejected with `401 Unauthorized`

---

## 3. Tech Stack

| Concern | Choice |
|---|---|
| Framework | ASP.NET Core 8 Web API |
| API Style | Minimal APIs |
| Database | SQLite |
| Data Access | Dapper |
| API Documentation | Swagger / OpenAPI |
| Validation | Manual validation first; FluentValidation optional |
| AI | `IAiService` abstraction with `FakeAiService` |
| Authentication | JWT Bearer tokens · `Microsoft.AspNetCore.Authentication.JwtBearer` · users stored in SQLite |
| Password Hashing | `BCrypt.Net-Next` |
| IDE | VS Code |
| Runtime | .NET 8 |

---

## 4. Architecture

Use this exact project structure:

```text
CareFlowAI.Api/
  Program.cs

  Models/
    CareCase.cs
    CaseNote.cs
    CareTask.cs
    TimelineEvent.cs
    AppUser.cs

  DTOs/
    CreateCaseRequest.cs
    AddCaseNoteRequest.cs
    ApproveTasksRequest.cs
    AiAnalysisResponse.cs
    RegisterRequest.cs
    LoginRequest.cs
    LoginResponse.cs

  Data/
    DbConnectionFactory.cs
    DatabaseInitializer.cs

  Repositories/
    CaseRepository.cs
    NoteRepository.cs
    TaskRepository.cs
    TimelineRepository.cs
    UserRepository.cs

  Services/
    IAiService.cs
    FakeAiService.cs
    CaseService.cs
    IAuthService.cs
    AuthService.cs
```

## 5. API Endpoints

| Method | Path | Description | Auth Required |
| ------ | ---------------------------------------- | --------------------------------------- | ------------- |
| POST | `/auth/register` | Register a new user (email + password) | No |
| POST | `/auth/login` | Login and receive a signed JWT token | No |
| POST | `/cases` | Create a member case | Yes — Bearer token |
| GET | `/cases/{caseId}` | Get case details | Yes — Bearer token |
| POST | `/cases/{caseId}/notes` | Add case note | Yes — Bearer token |
| POST | `/cases/{caseId}/notes/{noteId}/analyze` | Generate AI summary and suggested tasks | Yes — Bearer token |
| POST | `/cases/{caseId}/tasks/approve` | Save approved tasks | Yes — Bearer token |
| GET | `/cases/{caseId}/timeline` | View audit/timeline events | Yes — Bearer token |

## 6. Database Structure

The application uses SQLite for local development and live coding simplicity. Data access is handled using Dapper.

The database contains five main tables:

1. `users`
2. `cases`
3. `case_notes`
4. `care_tasks`
5. `timeline_events`

---

### 6.1 `users`

Stores registered user accounts for authentication.

```sql
CREATE TABLE IF NOT EXISTS users (
    id TEXT PRIMARY KEY,
    email TEXT NOT NULL UNIQUE,
    password_hash TEXT NOT NULL,
    created_at TEXT NOT NULL
);

CREATE UNIQUE INDEX IF NOT EXISTS idx_users_email ON users(email);
```

| Column        | Type | Description                              |
| ------------- | ---- | ---------------------------------------- |
| id            | TEXT | Unique user ID. Use GUID string.         |
| email         | TEXT | User email address. Must be unique.      |
| password_hash | TEXT | BCrypt-hashed password. Never plain text.|
| created_at    | TEXT | UTC timestamp.                           |

---

### 6.3 `cases`

Stores member case details.

```sql
CREATE TABLE IF NOT EXISTS cases (
    id TEXT PRIMARY KEY,
    member_id TEXT NOT NULL,
    member_name TEXT NOT NULL,
    status TEXT NOT NULL,
    priority TEXT NOT NULL,
    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL
);
```

| Column      | Type | Description                                      |
| ----------- | ---- | ------------------------------------------------ |
| id          | TEXT | Unique case ID. Use GUID string.                 |
| member_id   | TEXT | Member identifier.                               |
| member_name | TEXT | Member display name.                             |
| status      | TEXT | Case status. Example: `Open`, `Closed`.          |
| priority    | TEXT | Case priority. Example: `Low`, `Medium`, `High`. |
| created_at  | TEXT | UTC timestamp.                                   |
| updated_at  | TEXT | UTC timestamp.                                   |

### 6.4 `case_notes`

```sql
CREATE TABLE IF NOT EXISTS case_notes (
    id TEXT PRIMARY KEY,
    case_id TEXT NOT NULL,
    note_text TEXT NOT NULL,
    ai_summary TEXT NULL,
    ai_priority TEXT NULL,
    suggested_tasks_json TEXT NULL,
    created_at TEXT NOT NULL,
    FOREIGN KEY (case_id) REFERENCES cases(id)
);
```

| Column               | Type | Description                                                         |
| -------------------- | ---- | ------------------------------------------------------------------- |
| id                   | TEXT | Unique note ID. Use GUID string.                                    |
| case_id              | TEXT | Parent case ID.                                                     |
| note_text            | TEXT | Original note entered by care coordinator.                          |
| ai_summary           | TEXT | AI-generated summary. Nullable until analysis runs.                 |
| ai_priority          | TEXT | AI-generated priority recommendation. Nullable until analysis runs. |
| suggested_tasks_json | TEXT | JSON array of AI-suggested tasks.                                   |
| created_at           | TEXT | UTC timestamp.                                                      |

### 6.5 `care_tasks`

```sql
CREATE TABLE IF NOT EXISTS care_tasks (
    id TEXT PRIMARY KEY,
    case_id TEXT NOT NULL,
    title TEXT NOT NULL,
    status TEXT NOT NULL,
    source TEXT NOT NULL,
    created_at TEXT NOT NULL,
    FOREIGN KEY (case_id) REFERENCES cases(id)
);
```

| Column     | Type | Description                                |
| ---------- | ---- | ------------------------------------------ |
| id         | TEXT | Unique task ID. Use GUID string.           |
| case_id    | TEXT | Parent case ID.                            |
| title      | TEXT | Task title.                                |
| status     | TEXT | Task status. Example: `Open`, `Completed`. |
| source     | TEXT | Task source. Example: `AI`, `Manual`.      |
| created_at | TEXT | UTC timestamp.                             |

### 6.6 `timeline_events`

```sql
CREATE TABLE IF NOT EXISTS timeline_events (
    id TEXT PRIMARY KEY,
    case_id TEXT NOT NULL,
    event_type TEXT NOT NULL,
    description TEXT NOT NULL,
    created_at TEXT NOT NULL,
    FOREIGN KEY (case_id) REFERENCES cases(id)
);
```

| Column      | Type | Description                                                                            |
| ----------- | ---- | -------------------------------------------------------------------------------------- |
| id          | TEXT | Unique event ID. Use GUID string.                                                      |
| case_id     | TEXT | Parent case ID.                                                                        |
| event_type  | TEXT | Event type such as `CaseCreated`, `NoteAdded`, `AiAnalysisGenerated`, `TasksApproved`. |
| description | TEXT | Human-readable event description.                                                      |
| created_at  | TEXT | UTC timestamp.                                                                         |

### 6.7 `Indexes`

```sql
CREATE INDEX IF NOT EXISTS idx_cases_member_id ON cases(member_id);
CREATE INDEX IF NOT EXISTS idx_case_notes_case_id ON case_notes(case_id);
CREATE INDEX IF NOT EXISTS idx_care_tasks_case_id ON care_tasks(case_id);
CREATE INDEX IF NOT EXISTS idx_timeline_events_case_id ON timeline_events(case_id);
```


---


## Coding Style

- Keep methods short.
- Keep DTOs simple.
- Use clear names.
- Return proper HTTP status codes.
- Prefer `Results.Ok`, `Results.Created`, `Results.NotFound`, `Results.BadRequest`.
- Do not expose database internals in API responses.
- Do not save AI tasks automatically; require approval.
- Keep Minimal API endpoints thin.
- Put workflow logic inside `CaseService`.
- Put SQL inside repository classes.
- Use `ILogger<T>` for logging.
- Use middleware for exception handling and CORS.
- Register `AddAuthentication().AddJwtBearer(...)` and `AddAuthorization()` in `Program.cs`.
- Read JWT settings (`Key`, `Issuer`, `Audience`, `ExpiryMinutes`) from `appsettings.json` under a `"Jwt"` section.
- Protect all `/cases/**` endpoints with `.RequireAuthorization()`.
- Never store plain-text passwords — always hash with BCrypt before saving.
- Return `401 Unauthorized` for missing or invalid tokens; return `400 BadRequest` for duplicate email on register.

## 7. Non-Functional Requirements

| Concern | Requirement |
|---------|-------------|
| Performance | API endpoints should return within milliseconds for normal SQLite/local development workloads. Keep queries simple, indexed, and scoped by `case_id` where applicable. |
| Reliability | Gracefully handle database errors and unexpected failures. Return consistent error responses instead of raw exceptions. |
| Exception Handling | Use centralized exception handling middleware. Do not scatter try/catch blocks in every endpoint unless handling a known business case. |
| CORS | Use CORS middleware. Allow local development origins when needed. Keep production origins restricted. |
| Logging | Use ASP.NET Core logging middleware and `ILogger<T>`. Log important actions such as case creation, note creation, AI analysis, task approval, and unexpected errors. |
| Maintainability | Keep endpoints thin. Put workflow logic in `CaseService`. Put SQL logic in repositories. Keep DTOs and models simple. |
| Testability | Keep AI behind `IAiService` so `FakeAiService` can be swapped with real AI later. Keep repositories and services injectable. |
| Security | Do not expose database internals in API responses. Do not return stack traces to the client. Do not automatically persist AI suggestions as approved tasks. Hash all passwords with BCrypt before storage — never store plain text. Issue short-lived JWTs (configurable expiry, default 60 minutes). Validate JWT signature and expiry on every protected request. Return `401` for invalid or expired tokens. |
| Data Integrity | Use foreign keys between cases, notes, tasks, and timeline events. Validate case and note existence before performing operations. |
| Auditability | Every important action must create a timeline event. Timeline should show the full workflow history for a case. |
| AI Safety | AI output is advisory only. Suggested tasks must be explicitly approved before saving. Store original note separately from AI-generated summary. |
| Observability | Log request flow, failures, and key workflow actions. In production, this can be extended with metrics and distributed tracing. |
| API Usability | Use Swagger/OpenAPI for testing. Return proper HTTP status codes such as `200`, `201`, `400`, and `404`. |