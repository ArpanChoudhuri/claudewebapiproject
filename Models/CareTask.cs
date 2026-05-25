namespace CareFlowAI.Api.Models;

public class CareTask
{
    public string Id { get; set; } = string.Empty;
    public string CaseId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public string CreatedAt { get; set; } = string.Empty;
}
