using Dapper;
using CareFlowAI.Api.Data;
using CareFlowAI.Api.Models;

namespace CareFlowAI.Api.Repositories;

public class CaseRepository
{
    private readonly DbConnectionFactory _connectionFactory;

    public CaseRepository(DbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task CreateAsync(CareCase careCase)
    {
        using var connection = _connectionFactory.CreateConnection();
        await connection.ExecuteAsync(
            @"INSERT INTO cases (id, member_id, member_name, status, priority, created_at, updated_at, user_id)
              VALUES (@Id, @MemberId, @MemberName, @Status, @Priority, @CreatedAt, @UpdatedAt, @UserId)",
            careCase);
    }

    public async Task<CareCase?> GetByIdAsync(string caseId, string userId)
    {
        using var connection = _connectionFactory.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<CareCase>(
            @"SELECT id, member_id AS MemberId, member_name AS MemberName, status, priority,
                     created_at AS CreatedAt, updated_at AS UpdatedAt, user_id AS UserId
              FROM cases WHERE id = @caseId AND user_id = @userId",
            new { caseId, userId });
    }
}
