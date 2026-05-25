namespace CareFlowAI.Api.DTOs;

public class ApproveTasksRequest
{
    public List<string> TaskTitles { get; set; } = new();
}
