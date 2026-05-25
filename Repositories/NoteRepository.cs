using Dapper;
using CareFlowAI.Api.Data;
using CareFlowAI.Api.Models;

namespace CareFlowAI.Api.Repositories;

public class NoteRepository
{
    private readonly DbConnectionFactory _connectionFactory;

    public NoteRepository(DbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task AddAsync(CaseNote note)
    {
        using var connection = _connectionFactory.CreateConnection();
        await connection.ExecuteAsync(
            @"INSERT INTO case_notes (id, case_id, note_text, ai_summary, ai_priority, suggested_tasks_json, created_at)
              VALUES (@Id, @CaseId, @NoteText, @AiSummary, @AiPriority, @SuggestedTasksJson, @CreatedAt)",
            note);
    }

    public async Task<CaseNote?> GetByIdAsync(string noteId)
    {
        using var connection = _connectionFactory.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<CaseNote>(
            @"SELECT id, case_id AS CaseId, note_text AS NoteText, ai_summary AS AiSummary,
                     ai_priority AS AiPriority, suggested_tasks_json AS SuggestedTasksJson, created_at AS CreatedAt
              FROM case_notes WHERE id = @noteId",
            new { noteId });
    }

    public async Task UpdateAiFieldsAsync(string noteId, string summary, string priority, string tasksJson)
    {
        using var connection = _connectionFactory.CreateConnection();
        await connection.ExecuteAsync(
            @"UPDATE case_notes SET ai_summary = @summary, ai_priority = @priority, suggested_tasks_json = @tasksJson
              WHERE id = @noteId",
            new { noteId, summary, priority, tasksJson });
    }
}
