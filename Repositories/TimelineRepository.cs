using Dapper;
using CareFlowAI.Api.Data;
using CareFlowAI.Api.Models;

namespace CareFlowAI.Api.Repositories;

public class TimelineRepository
{
    private readonly DbConnectionFactory _connectionFactory;

    public TimelineRepository(DbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task AddAsync(TimelineEvent timelineEvent)
    {
        using var connection = _connectionFactory.CreateConnection();
        await connection.ExecuteAsync(
            @"INSERT INTO timeline_events (id, case_id, event_type, description, created_at)
              VALUES (@Id, @CaseId, @EventType, @Description, @CreatedAt)",
            timelineEvent);
    }

    public async Task<IEnumerable<TimelineEvent>> GetByCaseIdAsync(string caseId)
    {
        using var connection = _connectionFactory.CreateConnection();
        return await connection.QueryAsync<TimelineEvent>(
            @"SELECT id, case_id AS CaseId, event_type AS EventType, description, created_at AS CreatedAt
              FROM timeline_events WHERE case_id = @caseId ORDER BY created_at ASC",
            new { caseId });
    }
}
