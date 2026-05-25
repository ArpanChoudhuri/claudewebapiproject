# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

We are building the app specified in @spec.md. Read that file for the full technical specification, database schema, API endpoints, architecture, and constraints.

Keep replies extremely concise and focused on key implementation details. Check official documentation first for any third-party library or framework before writing code.

Whenever working with any third party library or something similar, you MUST look at the official documentation to ensure that you are working with upto date information. Use the DocsExplorer.md subagent under CLAUDEDOTNET/.claude/agents folder for efficient documentation lookup.

---

## Commands

```bash
dotnet build
dotnet run                        # starts on http://localhost:5083, Swagger at /swagger
dotnet run --launch-profile https # also binds https://localhost:7185
```

There are no automated tests. The app is tested manually via Swagger UI or curl against the running server.

**Add packages:**
```bash
dotnet add package <PackageName>
```

---

## Architecture

**Runtime:** .NET 10 (project targets `net10.0`, not .NET 8 as the spec header states).  
**Project file:** `claudedotnet.csproj` — namespace throughout is `CareFlowAI.Api`.  
**Database:** SQLite file `careflow.db` in the project root. All tables are created on startup via `DatabaseInitializer.Initialize()`, called from `Program.cs` before the middleware pipeline runs.

### Request flow

```
HTTP request
  → Exception-handling middleware (wraps everything, returns JSON error)
  → CORS → UseAuthentication → UseAuthorization
  → Minimal API endpoint handler (thin — validation only)
      → CaseService  (all orchestration logic lives here)
          → CaseRepository / NoteRepository / TaskRepository / TimelineRepository
          → IAiService (FakeAiService in dev)
          → TimelineRepository  (every significant action writes a timeline event)
```

### Layering rules

- **Endpoints** (`Program.cs`): input validation and HTTP mapping only. No business logic.
- **CaseService**: all workflow logic — case creation, note addition, AI analysis, task approval, timeline writes. Single service for all case operations.
- **Repositories**: SQL via Dapper only. No logic. Each returns domain models.
- **AuthService**: register (BCrypt hash + persist) and login (BCrypt verify + JWT issue). Reads JWT config from `IConfiguration` on each `GenerateToken` call.

### Dapper column mapping convention

SQLite columns use `snake_case`; C# models use `PascalCase`. There is no ORM convention — every SELECT must manually alias columns:

```sql
SELECT id, member_id AS MemberId, created_at AS CreatedAt ...
```

All INSERTs use Dapper's `@PropertyName` parameter binding directly against model objects.

### Authentication

- Endpoints under `/cases/**` all have `.RequireAuthorization()`. Auth and unauth endpoints are distinguished solely by this — no global fallback policy.
- JWT settings live in `appsettings.json` under `"Jwt"`: Key, Issuer, Audience, ExpiryMinutes (default 60).
- `AuthService` normalises email to lowercase before storage and lookup.
- Swagger is configured with the Swashbuckle 10.x Bearer security definition syntax (`OpenApiSecuritySchemeReference`, not the legacy `OpenApiReference`).

### AI service contract

`IAiService` has a single method: `AnalyzeNoteAsync(string noteText) → AiAnalysisResponse`.  
`FakeAiService` derives priority from `noteText.Length % 3` (index into `["Low","Medium","High"]`) and truncates the summary at 80 characters. AI-suggested tasks are **never saved automatically** — they are returned to the caller, and only tasks explicitly submitted to `POST /cases/{id}/tasks/approve` are persisted.

### Timeline events

`CaseService.AddTimelineEventAsync` is called after every state-changing operation. Event types used: `CaseCreated`, `NoteAdded`, `AiAnalysisGenerated`, `TasksApproved`.
