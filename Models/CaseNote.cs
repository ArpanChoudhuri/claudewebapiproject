namespace CareFlowAI.Api.Models;

public class CaseNote
{
    public string Id { get; set; } = string.Empty;
    public string CaseId { get; set; } = string.Empty;
    public string NoteText { get; set; } = string.Empty;
    public string? AiSummary { get; set; }
    public string? AiPriority { get; set; }
    public string? SuggestedTasksJson { get; set; }
    public string CreatedAt { get; set; } = string.Empty;
}
