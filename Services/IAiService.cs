using CareFlowAI.Api.DTOs;

namespace CareFlowAI.Api.Services;

public interface IAiService
{
    Task<AiAnalysisResponse> AnalyzeNoteAsync(string noteText);
}
