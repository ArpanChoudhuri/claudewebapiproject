using CareFlowAI.Api.DTOs;

namespace CareFlowAI.Api.Services;

public interface IAuthService
{
    Task<bool> RegisterAsync(RegisterRequest request);
    Task<LoginResponse?> LoginAsync(LoginRequest request);
}
