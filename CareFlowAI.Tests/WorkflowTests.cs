using System.Net;
using System.Net.Http.Json;
using FluentAssertions;

namespace CareFlowAI.Tests;

/// <summary>
/// End-to-end happy-path test that exercises the full CareFlow AI workflow
/// in a single linear scenario: register, login, create case, add note,
/// analyze note, approve tasks, verify timeline.
/// </summary>
public sealed class WorkflowTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public WorkflowTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task FullCareFlowWorkflow_HappyPath_Succeeds()
    {
        // 1. Register a new user
        var client = _factory.CreateClient();
        var email = $"workflow_{Guid.NewGuid():N}@test.com";
        const string password = "WorkflowPass1!";

        var registerResponse = await client.PostAsJsonAsync("/auth/register", new { email, password });
        registerResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        // 2. Login and attach token
        var loginResponse = await client.PostAsJsonAsync("/auth/login", new { email, password });
        loginResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var loginBody = await loginResponse.Content.ReadFromJsonAsync<TokenDto>();
        loginBody!.Token.Should().NotBeNullOrWhiteSpace();

        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", loginBody.Token);

        // 3. Create a care case
        var createCaseResponse = await client.PostAsJsonAsync("/cases", new
        {
            memberId = "WFMEMBER001",
            memberName = "Jane Workflow"
        });
        createCaseResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var careCase = await createCaseResponse.Content.ReadFromJsonAsync<CareCaseDto>();
        careCase!.MemberId.Should().Be("WFMEMBER001");
        careCase.Status.Should().Be("Open");

        // 4. Retrieve the case
        var getCaseResponse = await client.GetAsync($"/cases/{careCase.Id}");
        getCaseResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var retrievedCase = await getCaseResponse.Content.ReadFromJsonAsync<CareCaseDto>();
        retrievedCase!.Id.Should().Be(careCase.Id);

        // 5. Add a note
        var noteText = "Patient reports improvement in daily functioning after therapy sessions.";
        var addNoteResponse = await client.PostAsJsonAsync($"/cases/{careCase.Id}/notes", new { noteText });
        addNoteResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var note = await addNoteResponse.Content.ReadFromJsonAsync<CaseNoteDto>();
        note!.NoteText.Should().Be(noteText);

        // 6. Analyze the note
        var analyzeResponse = await client.PostAsync($"/cases/{careCase.Id}/notes/{note.Id}/analyze", null);
        analyzeResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var analysis = await analyzeResponse.Content.ReadFromJsonAsync<AiAnalysisDto>();
        analysis!.Summary.Should().StartWith("AI Summary:");
        analysis.Priority.Should().BeOneOf("Low", "Medium", "High");
        analysis.SuggestedTasks.Should().HaveCount(3);

        // 7. Approve tasks from the AI suggestion
        var approveResponse = await client.PostAsJsonAsync($"/cases/{careCase.Id}/tasks/approve", new
        {
            taskTitles = analysis.SuggestedTasks
        });
        approveResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var tasks = await approveResponse.Content.ReadFromJsonAsync<List<CareTaskDto>>();
        tasks!.Should().HaveCount(3);
        tasks.Should().AllSatisfy(t =>
        {
            t.Status.Should().Be("Open");
            t.Source.Should().Be("AI");
            t.CaseId.Should().Be(careCase.Id);
        });

        // 8. Verify the full timeline
        var timelineResponse = await client.GetAsync($"/cases/{careCase.Id}/timeline");
        timelineResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var events = await timelineResponse.Content.ReadFromJsonAsync<List<TimelineEventDto>>();
        events!.Should().HaveCountGreaterThanOrEqualTo(4);

        var eventTypes = events.Select(e => e.EventType).ToList();
        eventTypes.Should().Contain("CaseCreated");
        eventTypes.Should().Contain("NoteAdded");
        eventTypes.Should().Contain("AiAnalysisGenerated");
        eventTypes.Should().Contain("TasksApproved");
    }

    [Fact]
    public async Task TwoUsers_CannotAccessEachOthersCases()
    {
        var (clientA, _) = await AuthHelper.CreateAuthenticatedClientAsync(_factory);
        var (clientB, _) = await AuthHelper.CreateAuthenticatedClientAsync(_factory);

        // User A creates a case
        var createResponse = await clientA.PostAsJsonAsync("/cases", new
        {
            memberId = "MTX001",
            memberName = "Tenant X Member"
        });
        var caseA = await createResponse.Content.ReadFromJsonAsync<CareCaseDto>();

        // User B cannot read it
        var getResponse = await clientB.GetAsync($"/cases/{caseA!.Id}");
        getResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);

        // User B cannot add notes to it
        var noteResponse = await clientB.PostAsJsonAsync($"/cases/{caseA.Id}/notes",
            new { noteText = "Cross-tenant note." });
        noteResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);

        // User B cannot view its timeline
        var timelineResponse = await clientB.GetAsync($"/cases/{caseA.Id}/timeline");
        timelineResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // DTOs

    private sealed record TokenDto(string Token);
    private sealed record CareCaseDto(string Id, string MemberId, string MemberName, string Status);
    private sealed record CaseNoteDto(string Id, string NoteText);
    private sealed record AiAnalysisDto(string Summary, string Priority, List<string> SuggestedTasks);
    private sealed record CareTaskDto(string Id, string CaseId, string Title, string Status, string Source);
    private sealed record TimelineEventDto(string Id, string EventType, string CreatedAt);
}

