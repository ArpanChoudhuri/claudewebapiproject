using CareFlowAI.Api.DTOs;

namespace CareFlowAI.Api.Services;

public class FakeAiService : IAiService
{
    private static readonly string[] Priorities = ["Low", "Medium", "High"];

    private static readonly List<string> DefaultTasks =
    [
        "Schedule follow-up call",
        "Review medication list",
        "Coordinate with care team"
    ];

    public Task<AiAnalysisResponse> AnalyzeNoteAsync(string noteText)
    {
        var preview = noteText.Length > 80 ? noteText[..80] + "..." : noteText;
        var priority = Priorities[noteText.Length % 3];

        var response = new AiAnalysisResponse
        {
            Summary = $"AI Summary: {preview}",
            Priority = priority,
            SuggestedTasks = DefaultTasks
        };

        return Task.FromResult(response);
    }
}
