namespace CareFlowAI.Api.DTOs;

public class AiAnalysisResponse
{
    public string Summary { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public List<string> SuggestedTasks { get; set; } = new();
}
