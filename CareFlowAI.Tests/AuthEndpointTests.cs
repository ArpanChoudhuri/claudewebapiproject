using System.Net;
using System.Net.Http.Json;
using FluentAssertions;

namespace CareFlowAI.Tests;

/// <summary>Tests for POST /auth/register and POST /auth/login.</summary>
public sealed class AuthEndpointTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public AuthEndpointTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    // ── Register ────────────────────────────────────────────────────────────

    [Fact]
    public async Task Register_WithValidCredentials_Returns201()
    {
        var response = await _client.PostAsJsonAsync("/auth/register", new
        {
            email = $"new_{Guid.NewGuid():N}@example.com",
            password = "SecurePass1!"
        });

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var body = await response.Content.ReadFromJsonAsync<MessageDto>();
        body!.Message.Should().Be("User registered successfully.");
    }

    [Fact]
    public async Task Register_DuplicateEmail_Returns400()
    {
        var email = $"dup_{Guid.NewGuid():N}@example.com";
        var payload = new { email, password = "Pass123!" };

        await _client.PostAsJsonAsync("/auth/register", payload);
        var response = await _client.PostAsJsonAsync("/auth/register", payload);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var body = await response.Content.ReadFromJsonAsync<ErrorDto>();
        body!.Error.Should().Be("Email already registered.");
    }

    [Fact]
    public async Task Register_MissingEmail_Returns400()
    {
        var response = await _client.PostAsJsonAsync("/auth/register", new
        {
            email = "",
            password = "Pass123!"
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Register_MissingPassword_Returns400()
    {
        var response = await _client.PostAsJsonAsync("/auth/register", new
        {
            email = $"np_{Guid.NewGuid():N}@example.com",
            password = ""
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // ── Login ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Login_WithValidCredentials_Returns200WithToken()
    {
        var email = $"login_{Guid.NewGuid():N}@example.com";
        const string password = "LoginPass1!";

        await _client.PostAsJsonAsync("/auth/register", new { email, password });
        var response = await _client.PostAsJsonAsync("/auth/login", new { email, password });

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await response.Content.ReadFromJsonAsync<TokenDto>();
        body!.Token.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Login_WrongPassword_Returns401()
    {
        var email = $"wp_{Guid.NewGuid():N}@example.com";
        await _client.PostAsJsonAsync("/auth/register", new { email, password = "CorrectPass1!" });

        var response = await _client.PostAsJsonAsync("/auth/login", new
        {
            email,
            password = "WrongPass999!"
        });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_UnknownEmail_Returns401()
    {
        var response = await _client.PostAsJsonAsync("/auth/login", new
        {
            email = "nobody@nowhere.com",
            password = "Pass123!"
        });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_MissingEmail_Returns400()
    {
        var response = await _client.PostAsJsonAsync("/auth/login", new
        {
            email = "",
            password = "Pass123!"
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Login_MissingPassword_Returns400()
    {
        var response = await _client.PostAsJsonAsync("/auth/login", new
        {
            email = $"mp_{Guid.NewGuid():N}@example.com",
            password = ""
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // ── DTOs (private, scoped to this file) ─────────────────────────────────

    private sealed record MessageDto(string Message);
    private sealed record TokenDto(string Token);
    private sealed record ErrorDto(string Error);
}
