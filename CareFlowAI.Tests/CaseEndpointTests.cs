using System.Net;
using System.Net.Http.Json;
using FluentAssertions;

namespace CareFlowAI.Tests;

/// <summary>Tests for POST /cases and GET /cases/{caseId}.</summary>
public sealed class CaseEndpointTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public CaseEndpointTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    // ── POST /cases ──────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateCase_WithValidRequest_Returns201WithCareCase()
    {
        var (client, _) = await AuthHelper.CreateAuthenticatedClientAsync(_factory);

        var response = await client.PostAsJsonAsync("/cases", new
        {
            memberId = "M001",
            memberName = "Alice Smith"
        });

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var body = await response.Content.ReadFromJsonAsync<CareCaseDto>();
        body!.Id.Should().NotBeNullOrWhiteSpace();
        body.MemberId.Should().Be("M001");
        body.MemberName.Should().Be("Alice Smith");
        body.Status.Should().Be("Open");
        body.Priority.Should().Be("Medium");
    }

    [Fact]
    public async Task CreateCase_MissingMemberId_Returns400()
    {
        var (client, _) = await AuthHelper.CreateAuthenticatedClientAsync(_factory);

        var response = await client.PostAsJsonAsync("/cases", new
        {
            memberId = "",
            memberName = "Bob Jones"
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateCase_MissingMemberName_Returns400()
    {
        var (client, _) = await AuthHelper.CreateAuthenticatedClientAsync(_factory);

        var response = await client.PostAsJsonAsync("/cases", new
        {
            memberId = "M002",
            memberName = ""
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateCase_WithoutToken_Returns401()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/cases", new
        {
            memberId = "M003",
            memberName = "Charlie Brown"
        });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    // ── GET /cases/{caseId} ──────────────────────────────────────────────────

    [Fact]
    public async Task GetCase_ExistingCase_Returns200WithCareCase()
    {
        var (client, _) = await AuthHelper.CreateAuthenticatedClientAsync(_factory);

        var createResponse = await client.PostAsJsonAsync("/cases", new
        {
            memberId = "M010",
            memberName = "Dana White"
        });
        var created = await createResponse.Content.ReadFromJsonAsync<CareCaseDto>();

        var getResponse = await client.GetAsync($"/cases/{created!.Id}");

        getResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await getResponse.Content.ReadFromJsonAsync<CareCaseDto>();
        body!.Id.Should().Be(created.Id);
        body.MemberId.Should().Be("M010");
    }

    [Fact]
    public async Task GetCase_NonExistentCaseId_Returns404()
    {
        var (client, _) = await AuthHelper.CreateAuthenticatedClientAsync(_factory);

        var response = await client.GetAsync($"/cases/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetCase_OtherUserCase_Returns404()
    {
        // User A creates a case
        var (clientA, _) = await AuthHelper.CreateAuthenticatedClientAsync(_factory);
        var createResponse = await clientA.PostAsJsonAsync("/cases", new
        {
            memberId = "M020",
            memberName = "Eve Adams"
        });
        var created = await createResponse.Content.ReadFromJsonAsync<CareCaseDto>();

        // User B cannot see it — multi-tenancy check
        var (clientB, _) = await AuthHelper.CreateAuthenticatedClientAsync(_factory);
        var getResponse = await clientB.GetAsync($"/cases/{created!.Id}");

        getResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetCase_WithoutToken_Returns401()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync($"/cases/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    // ── DTO ──────────────────────────────────────────────────────────────────

    private sealed record CareCaseDto(
        string Id,
        string MemberId,
        string MemberName,
        string Status,
        string Priority,
        string CreatedAt,
        string UpdatedAt,
        string UserId);
}
