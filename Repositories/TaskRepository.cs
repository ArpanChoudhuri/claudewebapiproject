using Dapper;
using CareFlowAI.Api.Data;
using CareFlowAI.Api.Models;

namespace CareFlowAI.Api.Repositories;

public class TaskRepository
{
    private readonly DbConnectionFactory _connectionFactory;

    public TaskRepository(DbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task AddAsync(CareTask task)
    {
        using var connection = _connectionFactory.CreateConnection();
        await connection.ExecuteAsync(
            @"INSERT INTO care_tasks (id, case_id, title, status, source, created_at)
              VALUES (@Id, @CaseId, @Title, @Status, @Source, @CreatedAt)",
            task);
    }

    public async Task<IEnumerable<CareTask>> GetByCaseIdAsync(string caseId)
    {
        using var connection = _connectionFactory.CreateConnection();
        return await connection.QueryAsync<CareTask>(
            "SELECT id, case_id AS CaseId, title, status, source, created_at AS CreatedAt FROM care_tasks WHERE case_id = @caseId",
            new { caseId });
    }
}
