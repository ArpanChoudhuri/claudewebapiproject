using Dapper;
using CareFlowAI.Api.Data;
using CareFlowAI.Api.Models;

namespace CareFlowAI.Api.Repositories;

public class UserRepository
{
    private readonly DbConnectionFactory _connectionFactory;

    public UserRepository(DbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task CreateAsync(AppUser user)
    {
        using var connection = _connectionFactory.CreateConnection();
        await connection.ExecuteAsync(
            "INSERT INTO users (id, email, password_hash, created_at) VALUES (@Id, @Email, @PasswordHash, @CreatedAt)",
            user);
    }

    public async Task<AppUser?> GetByEmailAsync(string email)
    {
        using var connection = _connectionFactory.CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<AppUser>(
            "SELECT id, email, password_hash AS PasswordHash, created_at AS CreatedAt FROM users WHERE email = @Email",
            new { Email = email });
    }
}
