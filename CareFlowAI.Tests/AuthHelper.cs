using System.Net.Http.Json;
using System.Net.Http.Headers;

namespace CareFlowAI.Tests;

/// <summary>
/// Performs a real register + login cycle against the test server and returns
/// an HttpClient pre-loaded with the Bearer token.
/// </summary>
public static class AuthHelper
{
    public static async Task<(HttpClient Client, string Token)> CreateAuthenticatedClientAsync(
        CustomWebApplicationFactory factory,
        string? email = null,
        string? password = null)
    {
        email ??= $"user_{Guid.NewGuid():N}@test.com";
        password ??= "TestPass123!";

        var client = factory.CreateClient();

        // Register
        var registerResponse = await client.PostAsJsonAsync("/auth/register", new { email, password });
        registerResponse.EnsureSuccessStatusCode();

        // Login
        var loginResponse = await client.PostAsJsonAsync("/auth/login", new { email, password });
        loginResponse.EnsureSuccessStatusCode();

        var loginBody = await loginResponse.Content.ReadFromJsonAsync<LoginResponseDto>()
            ?? throw new InvalidOperationException("Login response body was null.");

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", loginBody.Token);

        return (client, loginBody.Token);
    }

    private sealed record LoginResponseDto(string Token);
}
