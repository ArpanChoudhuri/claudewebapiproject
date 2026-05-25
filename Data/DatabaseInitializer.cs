using Dapper;

namespace CareFlowAI.Api.Data;

public class DatabaseInitializer
{
    private readonly DbConnectionFactory _connectionFactory;

    public DatabaseInitializer(DbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public void Initialize()
    {
        using var connection = _connectionFactory.CreateConnection();

        connection.Execute(@"
            CREATE TABLE IF NOT EXISTS cases (
                id TEXT PRIMARY KEY,
                member_id TEXT NOT NULL,
                member_name TEXT NOT NULL,
                status TEXT NOT NULL,
                priority TEXT NOT NULL,
                created_at TEXT NOT NULL,
                updated_at TEXT NOT NULL,
                user_id TEXT NOT NULL DEFAULT ''
            );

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

            CREATE TABLE IF NOT EXISTS care_tasks (
                id TEXT PRIMARY KEY,
                case_id TEXT NOT NULL,
                title TEXT NOT NULL,
                status TEXT NOT NULL,
                source TEXT NOT NULL,
                created_at TEXT NOT NULL,
                FOREIGN KEY (case_id) REFERENCES cases(id)
            );

            CREATE TABLE IF NOT EXISTS timeline_events (
                id TEXT PRIMARY KEY,
                case_id TEXT NOT NULL,
                event_type TEXT NOT NULL,
                description TEXT NOT NULL,
                created_at TEXT NOT NULL,
                FOREIGN KEY (case_id) REFERENCES cases(id)
            );

            CREATE TABLE IF NOT EXISTS users (
                id TEXT PRIMARY KEY,
                email TEXT NOT NULL UNIQUE,
                password_hash TEXT NOT NULL,
                created_at TEXT NOT NULL
            );

            CREATE UNIQUE INDEX IF NOT EXISTS idx_users_email ON users(email);
            CREATE INDEX IF NOT EXISTS idx_cases_member_id ON cases(member_id);
            CREATE INDEX IF NOT EXISTS idx_cases_user_id ON cases(user_id);
            CREATE INDEX IF NOT EXISTS idx_case_notes_case_id ON case_notes(case_id);
            CREATE INDEX IF NOT EXISTS idx_care_tasks_case_id ON care_tasks(case_id);
            CREATE INDEX IF NOT EXISTS idx_timeline_events_case_id ON timeline_events(case_id);
        ");

        // Migrate existing databases that predate the user_id column.
        // SQLite has no ALTER TABLE ... ADD COLUMN IF NOT EXISTS, so swallow the duplicate-column error.
        try { connection.Execute("ALTER TABLE cases ADD COLUMN user_id TEXT NOT NULL DEFAULT ''"); }
        catch { }
    }
}
