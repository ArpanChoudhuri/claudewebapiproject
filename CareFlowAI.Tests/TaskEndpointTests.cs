using System.Net;
using System.Net.Http.Json;
using FluentAssertions;

namespace CareFlowAI.Tests;

/// <summary>Tests for POST /cases/{caseId}/tasks/approve.</summary>
public sealed class TaskEndpointTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public TaskEndpointTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task ApproveTasks_ValidRequest_Returns200WithTaskList()
    {
        var (client, _) = await AuthHelper.CreateAuthenticatedClientAsync(_factory);
        var caseId = await CreateCaseAsync(client);

        var response = await client.PostAsJsonAsync($"/cases/{caseId}/tasks/approve", new
        {
            taskTitles = new[] { "Schedule follow-up call", "Review medication list" }
        });

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await response.Content.ReadFromJsonAsync<List<CareTaskDto>>();
        body!.Should().HaveCount(2);
        body[0].Title.Should().Be("Schedule follow-up call");
        body[0].Status.Should().Be("Open");
        body[0].Source.Should().Be("AI");
        body[0].CaseId.Should().Be(caseId);
    }

    [Fact]
    public async Task ApproveTasks_SingleTask_Returns200WithOneTask()
    {
        var (client, _) = await AuthHelper.CreateAuthenticatedClientAsync(_factory);
        var caseId = await CreateCaseAsync(client);

        var response = await client.PostAsJsonAsync($"/cases/{caseId}/tasks/approve", new
        {
            taskTitles = new[] { "Coordinate with care team" }
        });

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await response.Content.ReadFromJsonAsync<List<CareTaskDto>>();
        body!.Should().HaveCount(1);
        body[0].Id.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task ApproveTasks_EmptyTaskList_Returns400()
    {
        var (client, _) = await AuthHelper.CreateAuthenticatedClientAsync(_factory);
        var caseId = await CreateCaseAsync(client);

        var response = await client.PostAsJsonAsync($"/cases/{caseId}/tasks/approve", new
        {
            taskTitles = Array.Empty<string>()
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ApproveTasks_NonExistentCase_Returns404()
    {
        var (client, _) = await AuthHelper.CreateAuthenticatedClientAsync(_factory);

        var response = await client.PostAsJsonAsync($"/cases/{Guid.NewGuid()}/tasks/approve", new
        {
            taskTitles = new[] { "Some task" }
        });

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ApproveTasks_OtherUsersCase_Returns404()
    {
        var (clientA, _) = await AuthHelper.CreateAuthenticatedClientAsync(_factory);
        var caseId = await CreateCaseAsync(clientA);

        var (clientB, _) = await AuthHelper.CreateAuthenticatedClientAsync(_factory);
        var response = await clientB.PostAsJsonAsync($"/cases/{caseId}/tasks/approve", new
        {
            taskTitles = new[] { "Unauthorized task" }
        });

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ApproveTasks_WithoutToken_Returns401()
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync($"/cases/{Guid.NewGuid()}/tasks/approve", new
        {
            taskTitles = new[] { "task" }
        });
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    // Helpers

    private static async Task<string> CreateCaseAsync(HttpClient client)
    {
        var r = await client.PostAsJsonAsync("/cases", new { memberId = $"M_{Guid.NewGuid():N}", memberName = "Test Patient" });
        var dto = await r.Content.ReadFromJsonAsync<CareCaseDto>();
        return dto!.Id;
    }

    // DTOs

    private sealed record CareTaskDto(string Id, string CaseId, string Title, string Status, string Source, string CreatedAt);
    private sealed record CareCaseDto(string Id);
}
