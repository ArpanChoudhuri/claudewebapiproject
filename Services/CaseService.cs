using System.Text.Json;
using CareFlowAI.Api.DTOs;
using CareFlowAI.Api.Models;
using CareFlowAI.Api.Repositories;

namespace CareFlowAI.Api.Services;

public class CaseService
{
    private readonly CaseRepository _caseRepo;
    private readonly NoteRepository _noteRepo;
    private readonly TaskRepository _taskRepo;
    private readonly TimelineRepository _timelineRepo;
    private readonly IAiService _aiService;
    private readonly ILogger<CaseService> _logger;

    public CaseService(
        CaseRepository caseRepo,
        NoteRepository noteRepo,
        TaskRepository taskRepo,
        TimelineRepository timelineRepo,
        IAiService aiService,
        ILogger<CaseService> logger)
    {
        _caseRepo = caseRepo;
        _noteRepo = noteRepo;
        _taskRepo = taskRepo;
        _timelineRepo = timelineRepo;
        _aiService = aiService;
        _logger = logger;
    }

    public async Task<CareCase> CreateCaseAsync(CreateCaseRequest request, string userId)
    {
        var careCase = new CareCase
        {
            Id = Guid.NewGuid().ToString(),
            MemberId = request.MemberId,
            MemberName = request.MemberName,
            Status = "Open",
            Priority = "Medium",
            CreatedAt = DateTime.UtcNow.ToString("o"),
            UpdatedAt = DateTime.UtcNow.ToString("o"),
            UserId = userId
        };

        await _caseRepo.CreateAsync(careCase);
        await AddTimelineEventAsync(careCase.Id, "CaseCreated", $"Case created for member {request.MemberName}");

        _logger.LogInformation("Case {CaseId} created for member {MemberId}", careCase.Id, careCase.MemberId);
        return careCase;
    }

    public async Task<CareCase?> GetCaseAsync(string caseId, string userId)
    {
        return await _caseRepo.GetByIdAsync(caseId, userId);
    }

    public async Task<CaseNote?> AddNoteAsync(string caseId, AddCaseNoteRequest request, string userId)
    {
        var careCase = await _caseRepo.GetByIdAsync(caseId, userId);
        if (careCase is null) return null;

        var note = new CaseNote
        {
            Id = Guid.NewGuid().ToString(),
            CaseId = caseId,
            NoteText = request.NoteText,
            CreatedAt = DateTime.UtcNow.ToString("o")
        };

        await _noteRepo.AddAsync(note);
        await AddTimelineEventAsync(caseId, "NoteAdded", "Case note added by care coordinator");

        _logger.LogInformation("Note {NoteId} added to case {CaseId}", note.Id, caseId);
        return note;
    }

    public async Task<AiAnalysisResponse?> AnalyzeNoteAsync(string caseId, string noteId, string userId)
    {
        var careCase = await _caseRepo.GetByIdAsync(caseId, userId);
        if (careCase is null) return null;

        var note = await _noteRepo.GetByIdAsync(noteId);
        if (note is null || note.CaseId != caseId) return null;

        var analysis = await _aiService.AnalyzeNoteAsync(note.NoteText);

        var tasksJson = JsonSerializer.Serialize(analysis.SuggestedTasks);
        await _noteRepo.UpdateAiFieldsAsync(noteId, analysis.Summary, analysis.Priority, tasksJson);
        await AddTimelineEventAsync(caseId, "AiAnalysisGenerated", $"AI analysis generated. Priority: {analysis.Priority}");

        _logger.LogInformation("AI analysis completed for note {NoteId} on case {CaseId}", noteId, caseId);
        return analysis;
    }

    public async Task<IEnumerable<CareTask>?> ApproveTasksAsync(string caseId, ApproveTasksRequest request, string userId)
    {
        var careCase = await _caseRepo.GetByIdAsync(caseId, userId);
        if (careCase is null) return null;

        var tasks = new List<CareTask>();
        foreach (var title in request.TaskTitles)
        {
            var task = new CareTask
            {
                Id = Guid.NewGuid().ToString(),
                CaseId = caseId,
                Title = title,
                Status = "Open",
                Source = "AI",
                CreatedAt = DateTime.UtcNow.ToString("o")
            };
            await _taskRepo.AddAsync(task);
            tasks.Add(task);
        }

        await AddTimelineEventAsync(caseId, "TasksApproved", $"{tasks.Count} task(s) approved and saved");

        _logger.LogInformation("{TaskCount} tasks approved for case {CaseId}", tasks.Count, caseId);
        return tasks;
    }

    public async Task<IEnumerable<TimelineEvent>?> GetTimelineAsync(string caseId, string userId)
    {
        var careCase = await _caseRepo.GetByIdAsync(caseId, userId);
        if (careCase is null) return null;

        return await _timelineRepo.GetByCaseIdAsync(caseId);
    }

    private async Task AddTimelineEventAsync(string caseId, string eventType, string description)
    {
        var evt = new TimelineEvent
        {
            Id = Guid.NewGuid().ToString(),
            CaseId = caseId,
            EventType = eventType,
            Description = description,
            CreatedAt = DateTime.UtcNow.ToString("o")
        };
        await _timelineRepo.AddAsync(evt);
    }
}
