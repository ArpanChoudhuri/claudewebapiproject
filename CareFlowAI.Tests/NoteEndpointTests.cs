using System.Net;
using System.Net.Http.Json;
using FluentAssertions;

namespace CareFlowAI.Tests;

/// <summary>Tests for POST /cases/{caseId}/notes and POST /cases/{caseId}/notes/{noteId}/analyze.</summary>
public sealed class NoteEndpointTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public NoteEndpointTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    // POST /cases/{caseId}/notes

    [Fact]
    public async Task AddNote_ToExistingCase_Returns201WithCaseNote()
    {
        var (client, _) = await AuthHelper.CreateAuthenticatedClientAsync(_factory);
        var caseId = await CreateCaseAsync(client);

        var response = await client.PostAsJsonAsync($"/cases/{caseId}/notes", new
        {
            noteText = "Patient shows improvement after recent medication adjustment."
        });

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var body = await response.Content.ReadFromJsonAsync<CaseNoteDto>();
        body!.Id.Should().NotBeNullOrWhiteSpace();
        body.CaseId.Should().Be(caseId);
        body.NoteText.Should().Be("Patient shows improvement after recent medication adjustment.");
    }

    [Fact]
    public async Task AddNote_EmptyNoteText_Returns400()
    {
        var (client, _) = await AuthHelper.CreateAuthenticatedClientAsync(_factory);
        var caseId = await CreateCaseAsync(client);

        var response = await client.PostAsJsonAsync($"/cases/{caseId}/notes", new { noteText = "" });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task AddNote_NonExistentCaseId_Returns404()
    {
        var (client, _) = await AuthHelper.CreateAuthenticatedClientAsync(_factory);

        var response = await client.PostAsJsonAsync($"/cases/{Guid.NewGuid()}/notes", new { noteText = "Some text." });

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task AddNote_OtherUsersCase_Returns404()
    {
        var (clientA, _) = await AuthHelper.CreateAuthenticatedClientAsync(_factory);
        var caseId = await CreateCaseAsync(clientA);

        var (clientB, _) = await AuthHelper.CreateAuthenticatedClientAsync(_factory);
        var response = await clientB.PostAsJsonAsync($"/cases/{caseId}/notes", new { noteText = "Unauthorized." });

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task AddNote_WithoutToken_Returns401()
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync($"/cases/{Guid.NewGuid()}/notes", new { noteText = "text" });
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    // POST /cases/{caseId}/notes/{noteId}/analyze

    [Fact]
    public async Task AnalyzeNote_ExistingNote_Returns200WithAiAnalysis()
    {
        var (client, _) = await AuthHelper.CreateAuthenticatedClientAsync(_factory);
        var caseId = await CreateCaseAsync(client);

        var noteText = "Patient reports shortness of breath and mild chest discomfort during exercise.";
        var noteResponse = await client.PostAsJsonAsync($"/cases/{caseId}/notes", new { noteText });
        var note = await noteResponse.Content.ReadFromJsonAsync<CaseNoteDto>();

        var analyzeResponse = await client.PostAsync($"/cases/{caseId}/notes/{note!.Id}/analyze", null);

        analyzeResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await analyzeResponse.Content.ReadFromJsonAsync<AiAnalysisDto>();
        body!.Summary.Should().StartWith("AI Summary:");
        body.Priority.Should().BeOneOf("Low", "Medium", "High");
        body.SuggestedTasks.Should().HaveCount(3);
    }

    [Fact]
    public async Task AnalyzeNote_PriorityDeterminism_IsBasedOnNoteTextLength()
    {
        // FakeAiService: priority = Priorities[noteText.Length % 3] maps to ["Low","Medium","High"]
        var (client, _) = await AuthHelper.CreateAuthenticatedClientAsync(_factory);
        var caseId = await CreateCaseAsync(client);

        async Task<string> GetPriorityAsync(string text)
        {
            var nr = await client.PostAsJsonAsync($"/cases/{caseId}/notes", new { noteText = text });
            var n = await nr.Content.ReadFromJsonAsync<CaseNoteDto>();
            var ar = await client.PostAsync($"/cases/{caseId}/notes/{n!.Id}/analyze", null);
            var a = await ar.Content.ReadFromJsonAsync<AiAnalysisDto>();
            return a!.Priority;
        }

        (await GetPriorityAsync(new string('x', 3))).Should().Be("Low");    // 3 % 3 = 0
        (await GetPriorityAsync(new string('x', 4))).Should().Be("Medium"); // 4 % 3 = 1
        (await GetPriorityAsync(new string('x', 5))).Should().Be("High");   // 5 % 3 = 2
    }

    [Fact]
    public async Task AnalyzeNote_SummaryTruncatedAt80Chars()
    {
        var (client, _) = await AuthHelper.CreateAuthenticatedClientAsync(_factory);
        var caseId = await CreateCaseAsync(client);

        var longText = new string('A', 100);
        var noteResponse = await client.PostAsJsonAsync($"/cases/{caseId}/notes", new { noteText = longText });
        var note = await noteResponse.Content.ReadFromJsonAsync<CaseNoteDto>();

        var analyzeResponse = await client.PostAsync($"/cases/{caseId}/notes/{note!.Id}/analyze", null);
        var body = await analyzeResponse.Content.ReadFromJsonAsync<AiAnalysisDto>();

        body!.Summary.Should().EndWith("...");
        body.Summary.Length.Should().Be("AI Summary: ".Length + 80 + 3);
    }

    [Fact]
    public async Task AnalyzeNote_NonExistentNote_Returns404()
    {
        var (client, _) = await AuthHelper.CreateAuthenticatedClientAsync(_factory);
        var caseId = await CreateCaseAsync(client);

        var response = await client.PostAsync($"/cases/{caseId}/notes/{Guid.NewGuid()}/analyze", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task AnalyzeNote_NonExistentCase_Returns404()
    {
        var (client, _) = await AuthHelper.CreateAuthenticatedClientAsync(_factory);
        var response = await client.PostAsync($"/cases/{Guid.NewGuid()}/notes/{Guid.NewGuid()}/analyze", null);
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task AnalyzeNote_WithoutToken_Returns401()
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsync($"/cases/{Guid.NewGuid()}/notes/{Guid.NewGuid()}/analyze", null);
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

    private sealed record CaseNoteDto(string Id, string CaseId, string NoteText, string? AiSummary, string? AiPriority, string? SuggestedTasksJson, string CreatedAt);
    private sealed record AiAnalysisDto(string Summary, string Priority, List<string> SuggestedTasks);
    private sealed record CareCaseDto(string Id);
}
