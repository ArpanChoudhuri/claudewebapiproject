using System.Net;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using CareFlowAI.Api.Data;
using CareFlowAI.Api.DTOs;
using CareFlowAI.Api.Repositories;
using CareFlowAI.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "CareFlow AI", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Enter your JWT token"
    });
    c.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});

// CORS
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

// JWT Authentication
var jwtSettings = builder.Configuration.GetSection("Jwt");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSettings["Issuer"],
            ValidAudience = jwtSettings["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings["Key"]!))
        };
    });
builder.Services.AddAuthorization();

// Data
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")!;
builder.Services.AddSingleton(new DbConnectionFactory(connectionString));
builder.Services.AddSingleton<DatabaseInitializer>();

// Repositories
builder.Services.AddScoped<CaseRepository>();
builder.Services.AddScoped<NoteRepository>();
builder.Services.AddScoped<TaskRepository>();
builder.Services.AddScoped<TimelineRepository>();
builder.Services.AddScoped<UserRepository>();

// Services
builder.Services.AddScoped<IAiService, FakeAiService>();
builder.Services.AddScoped<CaseService>();
builder.Services.AddScoped<IAuthService, AuthService>();

var app = builder.Build();

// Initialize database
app.Services.GetRequiredService<DatabaseInitializer>().Initialize();

// Exception handling middleware
app.Use(async (context, next) =>
{
    try
    {
        await next(context);
    }
    catch (Exception ex)
    {
        var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "Unhandled exception");

        context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsync(JsonSerializer.Serialize(new { error = "An unexpected error occurred." }));
    }
});

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "CareFlow AI v1"));
}

// POST /auth/register
app.MapPost("/auth/register", async (RegisterRequest request, IAuthService authService) =>
{
    if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        return Results.BadRequest(new { error = "Email and Password are required." });

    var success = await authService.RegisterAsync(request);
    return success
        ? Results.Created("/auth/register", new { message = "User registered successfully." })
        : Results.BadRequest(new { error = "Email already registered." });
})
.WithName("Register")
.WithTags("Auth");

// POST /auth/login
app.MapPost("/auth/login", async (LoginRequest request, IAuthService authService) =>
{
    if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        return Results.BadRequest(new { error = "Email and Password are required." });

    var response = await authService.LoginAsync(request);
    return response is not null ? Results.Ok(response) : Results.Unauthorized();
})
.WithName("Login")
.WithTags("Auth");

// POST /cases
app.MapPost("/cases", async (CreateCaseRequest request, CaseService caseService, HttpContext ctx) =>
{
    var userId = ctx.User.FindFirstValue(ClaimTypes.NameIdentifier);
    if (userId is null) return Results.Unauthorized();

    if (string.IsNullOrWhiteSpace(request.MemberId) || string.IsNullOrWhiteSpace(request.MemberName))
        return Results.BadRequest(new { error = "MemberId and MemberName are required." });

    var careCase = await caseService.CreateCaseAsync(request, userId);
    return Results.Created($"/cases/{careCase.Id}", careCase);
})
.WithName("CreateCase")
.WithTags("Cases")
.RequireAuthorization();

// GET /cases/{caseId}
app.MapGet("/cases/{caseId}", async (string caseId, CaseService caseService, HttpContext ctx) =>
{
    var userId = ctx.User.FindFirstValue(ClaimTypes.NameIdentifier);
    if (userId is null) return Results.Unauthorized();

    var careCase = await caseService.GetCaseAsync(caseId, userId);
    return careCase is not null ? Results.Ok(careCase) : Results.NotFound();
})
.WithName("GetCase")
.WithTags("Cases")
.RequireAuthorization();

// POST /cases/{caseId}/notes
app.MapPost("/cases/{caseId}/notes", async (string caseId, AddCaseNoteRequest request, CaseService caseService, HttpContext ctx) =>
{
    var userId = ctx.User.FindFirstValue(ClaimTypes.NameIdentifier);
    if (userId is null) return Results.Unauthorized();

    if (string.IsNullOrWhiteSpace(request.NoteText))
        return Results.BadRequest(new { error = "NoteText is required." });

    var note = await caseService.AddNoteAsync(caseId, request, userId);
    return note is not null
        ? Results.Created($"/cases/{caseId}/notes/{note.Id}", note)
        : Results.NotFound();
})
.WithName("AddCaseNote")
.WithTags("Notes")
.RequireAuthorization();

// POST /cases/{caseId}/notes/{noteId}/analyze
app.MapPost("/cases/{caseId}/notes/{noteId}/analyze", async (string caseId, string noteId, CaseService caseService, HttpContext ctx) =>
{
    var userId = ctx.User.FindFirstValue(ClaimTypes.NameIdentifier);
    if (userId is null) return Results.Unauthorized();

    var analysis = await caseService.AnalyzeNoteAsync(caseId, noteId, userId);
    return analysis is not null ? Results.Ok(analysis) : Results.NotFound();
})
.WithName("AnalyzeNote")
.WithTags("Notes")
.RequireAuthorization();

// POST /cases/{caseId}/tasks/approve
app.MapPost("/cases/{caseId}/tasks/approve", async (string caseId, ApproveTasksRequest request, CaseService caseService, HttpContext ctx) =>
{
    var userId = ctx.User.FindFirstValue(ClaimTypes.NameIdentifier);
    if (userId is null) return Results.Unauthorized();

    if (request.TaskTitles.Count == 0)
        return Results.BadRequest(new { error = "At least one task title is required." });

    var tasks = await caseService.ApproveTasksAsync(caseId, request, userId);
    return tasks is not null ? Results.Ok(tasks) : Results.NotFound();
})
.WithName("ApproveTasks")
.WithTags("Tasks")
.RequireAuthorization();

// GET /cases/{caseId}/timeline
app.MapGet("/cases/{caseId}/timeline", async (string caseId, CaseService caseService, HttpContext ctx) =>
{
    var userId = ctx.User.FindFirstValue(ClaimTypes.NameIdentifier);
    if (userId is null) return Results.Unauthorized();

    var events = await caseService.GetTimelineAsync(caseId, userId);
    return events is not null ? Results.Ok(events) : Results.NotFound();
})
.WithName("GetTimeline")
.WithTags("Timeline")
.RequireAuthorization();

app.Run();

// Required so WebApplicationFactory<Program> can reference Program from the test assembly.
public partial class Program { }
