using EduChatbot.Server;
using Microsoft.EntityFrameworkCore;
using EduChatbot.Core.Interfaces;
using EduChatbot.Server.Data;
using EduChatbot.Server.Hubs;
using EduChatbot.Server.Services;
using EduChatbot.Server.Workers;

var builder = WebApplication.CreateBuilder(args);

// ===== CONFIG =====
var geminiApiKey = builder.Configuration["Gemini:ApiKey"] ?? "";

var openRouterApiKey = builder.Configuration["OpenRouter:ApiKey"]
    ?? throw new Exception("OpenRouter:ApiKey is missing!");
var openRouterModel = builder.Configuration["OpenRouter:Model"] ?? "openrouter/free";

// Database
builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseSqlite("Data Source=educhatbot.db"));

// ===== REAL SERVICES (no more mocks!) =====
builder.Services.AddSingleton<IDocumentParserService, RealDocumentParserService>();
builder.Services.AddSingleton<IChunkingService, ChunkingService>();
builder.Services.AddSingleton<IEmbeddingService>(sp =>
{
    if (string.IsNullOrEmpty(geminiApiKey) || geminiApiKey == "YOUR_GEMINI_API_KEY_HERE")
    {
        return new MockEmbeddingService("text-embedding-3-small", 123);
    }
    return new GeminiEmbeddingService(geminiApiKey, sp.GetRequiredService<ILogger<GeminiEmbeddingService>>());
});
builder.Services.AddSingleton<IVectorStoreService, VectorStoreService>();
builder.Services.AddScoped<IRagPipelineService>(sp =>
    new OpenRouterRagPipelineService(
        sp.GetRequiredService<IEmbeddingService>(),
        sp.GetRequiredService<IVectorStoreService>(),
        openRouterApiKey,
        openRouterModel,
        sp.GetRequiredService<ILogger<OpenRouterRagPipelineService>>()));
builder.Services.AddSingleton<IBenchmarkService>(sp =>
    new OpenRouterBenchmarkService(openRouterApiKey, openRouterModel, sp.GetRequiredService<ILogger<OpenRouterBenchmarkService>>()));

// SignalR
builder.Services.AddSignalR();

// Workers
builder.Services.AddHostedService<DocumentProcessingWorker>();
builder.Services.AddHostedService<BenchmarkWorker>();

// CORS for WPF client
builder.Services.AddCors(opt => opt.AddDefaultPolicy(p =>
    p.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()));

// MVC
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Ensure uploads dir exists
var uploadsDir = Path.Combine(Directory.GetCurrentDirectory(), "uploads");
Directory.CreateDirectory(uploadsDir);

// Ensure DB created + seed
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    TestQuestionSeeder.Seed(db);
}

app.UseCors();
app.UseStaticFiles(); // Added for MVC static files

// ---- MVC Endpoints ----
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// ---- API Endpoints ----

// Documents
app.MapGet("/api/documents", async (AppDbContext db) =>
    await db.Documents.OrderByDescending(d => d.UploadedAt).ToListAsync());

// REAL file upload
app.MapPost("/api/documents/upload", async (HttpRequest request, AppDbContext db) =>
{
    if (!request.HasFormContentType)
        return Results.BadRequest("Request must be multipart/form-data");

    var form = await request.ReadFormAsync();
    var file = form.Files.GetFile("file");

    if (file == null || file.Length == 0)
        return Results.BadRequest("Không tìm thấy file trong request");

    // Validate file type
    var ext = Path.GetExtension(file.FileName).ToLower();
    if (ext != ".pdf" && ext != ".txt" && ext != ".docx" && ext != ".pptx")
        return Results.BadRequest($"Định dạng '{ext}' không được hỗ trợ. Chỉ chấp nhận .pdf, .txt, .docx hoặc .pptx");

    // Save file to disk
    var savedFileName = $"{Guid.NewGuid()}{ext}";
    var filePath = Path.Combine(uploadsDir, savedFileName);
    using (var stream = new FileStream(filePath, FileMode.Create))
    {
        await file.CopyToAsync(stream);
    }

    // Get metadata from form
    var subject = form["subject"].FirstOrDefault() ?? "Lập trình C";
    var chapter = form["chapter"].FirstOrDefault() ?? "";

    // Save document record
    var doc = new EduChatbot.Core.Models.Document
    {
        FileName = file.FileName,
        OriginalFileName = file.FileName,
        Subject = subject,
        Chapter = chapter,
        FilePath = filePath,
        FileSizeBytes = file.Length
    };
    db.Documents.Add(doc);
    await db.SaveChangesAsync();

    // Create processing job for worker
    var job = new EduChatbot.Core.Models.ProcessingJob
    {
        DocumentId = doc.Id,
        Type = EduChatbot.Core.Enums.JobType.DocumentProcessing
    };
    db.ProcessingJobs.Add(job);
    await db.SaveChangesAsync();

    return Results.Ok(new
    {
        doc.Id,
        JobId = job.Id,
        FileName = file.FileName,
        SizeBytes = file.Length,
        Message = "Đã nhận file! Worker sẽ xử lý ngầm (parse → chunk → embed)."
    });
}).DisableAntiforgery();

app.MapDelete("/api/documents/{id}", async (int id, AppDbContext db) =>
{
    var doc = await db.Documents.FindAsync(id);
    if (doc == null) return Results.NotFound();

    // Delete file from disk
    if (File.Exists(doc.FilePath))
        File.Delete(doc.FilePath);

    db.Documents.Remove(doc);
    await db.SaveChangesAsync();
    return Results.Ok();
});

// Chat sessions
app.MapGet("/api/chat/sessions", async (AppDbContext db) =>
    await db.ChatSessions.OrderByDescending(s => s.LastMessageAt ?? s.CreatedAt).ToListAsync());

app.MapGet("/api/chat/sessions/{id}/messages", async (int id, AppDbContext db) =>
    await db.ChatMessages.Where(m => m.ChatSessionId == id).OrderBy(m => m.CreatedAt).ToListAsync());

// Processing jobs
app.MapGet("/api/jobs", async (AppDbContext db) =>
    await db.ProcessingJobs.OrderByDescending(j => j.CreatedAt).Take(20).ToListAsync());

// Benchmark
app.MapGet("/api/benchmark/runs", async (AppDbContext db) =>
    await db.BenchmarkRuns.OrderByDescending(r => r.StartedAt).ToListAsync());

app.MapGet("/api/benchmark/runs/{id}/results", async (int id, AppDbContext db) =>
    await db.BenchmarkResults.Where(r => r.BenchmarkRunId == id)
        .Include(r => r.TestQuestion).ToListAsync());

app.MapPost("/api/benchmark/start", async (AppDbContext db) =>
{
    var job = new EduChatbot.Core.Models.ProcessingJob
    {
        Type = EduChatbot.Core.Enums.JobType.Benchmark,
        StatusMessage = "Đang chờ chạy benchmark..."
    };
    db.ProcessingJobs.Add(job);
    await db.SaveChangesAsync();
    return Results.Ok(new { JobId = job.Id, Message = "Benchmark đã được đưa vào hàng đợi!" });
});

app.MapGet("/api/benchmark/summary", async (AppDbContext db) =>
{
    var runs = await db.BenchmarkRuns.Where(r => r.CompletedAt != null).ToListAsync();
    return runs.Select(r => new
    {
        r.Name, r.EmbeddingModel, r.ChunkingStrategy, r.PipelineType,
        r.AvgFaithfulness, r.AvgAnswerRelevancy, r.AvgContextPrecision,
        r.AvgContextRecall, r.OverallScore
    });
});

// Test questions
app.MapGet("/api/test-questions", async (AppDbContext db) =>
    await db.TestQuestions.ToListAsync());

// SignalR hubs
app.MapHub<ChatHub>("/hubs/chat");
app.MapHub<ProgressHub>("/hubs/progress");

app.Run();
