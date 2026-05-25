using System.Net;
using System.Net.Http.Json;
using FluentAssertions;

namespace CareFlowAI.Tests;

/// <summary>Tests for GET /cases/{caseId}/timeline.</summary>
public sealed class TimelineEndpointTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public TimelineEndpointTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetTimeline_AfterCaseCreated_ContainsCaseCreatedEvent()
    {
        var (client, _) = await AuthHelper.CreateAuthenticatedClientAsync(_factory);
        var caseId = await CreateCaseAsync(client);

        var response = await client.GetAsync($"/cases/{caseId}/timeline");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var events = await response.Content.ReadFromJsonAsync<List<TimelineEventDto>>();
        events!.Should().HaveCountGreaterThanOrEqualTo(1);
        events.Should().Contain(e => e.EventType == "CaseCreated");
    }

    [Fact]
    public async Task GetTimeline_AfterAddingNote_ContainsNoteAddedEvent()
    {
        var (client, _) = await AuthHelper.CreateAuthenticatedClientAsync(_factory);
        var caseId = await CreateCaseAsync(client);

        await client.PostAsJsonAsync($"/cases/{caseId}/notes", new { noteText = "Routine check-in completed." });

        var response = await client.GetAsync($"/cases/{caseId}/timeline");
        var events = await response.Content.ReadFromJsonAsync<List<TimelineEventDto>>();

        events!.Should().Contain(e => e.EventType == "NoteAdded");
    }

    [Fact]
    public async Task GetTimeline_AfterAnalyzeNote_ContainsAiAnalysisGeneratedEvent()
    {
        var (client, _) = await AuthHelper.CreateAuthenticatedClientAsync(_factory);
        var caseId = await CreateCaseAsync(client);

        var noteResponse = await client.PostAsJsonAsync($"/cases/{caseId}/notes", new { noteText = "Detailed patient observation note." });
        var note = await noteResponse.Content.ReadFromJsonAsync<CaseNoteDto>();

        await client.PostAsync($"/cases/{caseId}/notes/{note!.Id}/analyze", null);

        var response = await client.GetAsync($"/cases/{caseId}/timeline");
        var events = await response.Content.ReadFromJsonAsync<List<TimelineEventDto>>();

        events!.Should().Contain(e => e.EventType == "AiAnalysisGenerated");
    }

    [Fact]
    public async Task GetTimeline_AfterApprovingTasks_ContainsTasksApprovedEvent()
    {
        var (client, _) = await AuthHelper.CreateAuthenticatedClientAsync(_factory);
        var caseId = await CreateCaseAsync(client);

        await client.PostAsJsonAsync($"/cases/{caseId}/tasks/approve", new
        {
            taskTitles = new[] { "Follow-up call" }
        });

        var response = await client.GetAsync($"/cases/{caseId}/timeline");
        var events = await response.Content.ReadFromJsonAsync<List<TimelineEventDto>>();

        events!.Should().Contain(e => e.EventType == "TasksApproved");
    }

    [Fact]
    public async Task GetTimeline_EventsAreOrderedChronologically()
    {
        var (client, _) = await AuthHelper.CreateAuthenticatedClientAsync(_factory);
        var caseId = await CreateCaseAsync(client);

        await client.PostAsJsonAsync($"/cases/{caseId}/notes", new { noteText = "First note." });
        await client.PostAsJsonAsync($"/cases/{caseId}/notes", new { noteText = "Second note." });

        var response = await client.GetAsync($"/cases/{caseId}/timeline");
        var events = await response.Content.ReadFromJsonAsync<List<TimelineEventDto>>();

        var timestamps = events!.Select(e => e.CreatedAt).ToList();
        timestamps.Should().BeInAscendingOrder();
    }

    [Fact]
    public async Task GetTimeline_FullWorkflow_ContainsAllFourEventTypes()
    {
        var (client, _) = await AuthHelper.CreateAuthenticatedClientAsync(_factory);
        var caseId = await CreateCaseAsync(client);

        var noteResponse = await client.PostAsJsonAsync($"/cases/{caseId}/notes", new { noteText = "Comprehensive patient assessment complete." });
        var note = await noteResponse.Content.ReadFromJsonAsync<CaseNoteDto>();

        await client.PostAsync($"/cases/{caseId}/notes/{note!.Id}/analyze", null);

        await client.PostAsJsonAsync($"/cases/{caseId}/tasks/approve", new
        {
            taskTitles = new[] { "Schedule follow-up call", "Review medication list", "Coordinate with care team" }
        });

        var timelineResponse = await client.GetAsync($"/cases/{caseId}/timeline");
        var events = await timelineResponse.Content.ReadFromJsonAsync<List<TimelineEventDto>>();

        var eventTypes = events!.Select(e => e.EventType).Distinct().ToList();
        eventTypes.Should().Contain("CaseCreated");
        eventTypes.Should().Contain("NoteAdded");
        eventTypes.Should().Contain("AiAnalysisGenerated");
        eventTypes.Should().Contain("TasksApproved");
    }

    [Fact]
    public async Task GetTimeline_NonExistentCase_Returns404()
    {
        var (client, _) = await AuthHelper.CreateAuthenticatedClientAsync(_factory);

        var response = await client.GetAsync($"/cases/{Guid.NewGuid()}/timeline");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetTimeline_OtherUsersCase_Returns404()
    {
        var (clientA, _) = await AuthHelper.CreateAuthenticatedClientAsync(_factory);
        var caseId = await CreateCaseAsync(clientA);

        var (clientB, _) = await AuthHelper.CreateAuthenticatedClientAsync(_factory);
        var response = await clientB.GetAsync($"/cases/{caseId}/timeline");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetTimeline_WithoutToken_Returns401()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync($"/cases/{Guid.NewGuid()}/timeline");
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

    private sealed record TimelineEventDto(string Id, string CaseId, string EventType, string Description, string CreatedAt);
    private sealed record CaseNoteDto(string Id);
    private sealed record CareCaseDto(string Id);
}

