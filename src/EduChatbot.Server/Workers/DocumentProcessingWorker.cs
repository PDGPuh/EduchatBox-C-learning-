using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using EduChatbot.Core.Enums;
using EduChatbot.Core.Interfaces;
using EduChatbot.Server.Data;
using EduChatbot.Server.Hubs;

namespace EduChatbot.Server.Workers;

public class DocumentProcessingWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IHubContext<ProgressHub> _progressHub;
    private readonly IChunkingService _chunker;
    private readonly IEmbeddingService _embedding;
    private readonly IVectorStoreService _vectorStore;
    private readonly IDocumentParserService _parser;
    private readonly ILogger<DocumentProcessingWorker> _logger;

    public DocumentProcessingWorker(
        IServiceScopeFactory scopeFactory,
        IHubContext<ProgressHub> progressHub,
        IChunkingService chunker,
        IEmbeddingService embedding,
        IVectorStoreService vectorStore,
        IDocumentParserService parser,
        ILogger<DocumentProcessingWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _progressHub = progressHub;
        _chunker = chunker;
        _embedding = embedding;
        _vectorStore = vectorStore;
        _parser = parser;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        _logger.LogInformation("DocumentProcessingWorker started.");
        while (!ct.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                var job = await db.ProcessingJobs
                    .Include(j => j.Document)
                    .Where(j => j.Type == JobType.DocumentProcessing && j.Status == ProcessingStatus.Pending)
                    .OrderBy(j => j.CreatedAt)
                    .FirstOrDefaultAsync(ct);

                if (job != null)
                {
                    await ProcessDocumentAsync(db, job, ct);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Error in DocumentProcessingWorker");
            }

            await Task.Delay(3000, ct); // Poll every 3 seconds
        }
    }

    private async Task ProcessDocumentAsync(AppDbContext db, Core.Models.ProcessingJob job, CancellationToken ct)
    {
        job.Status = ProcessingStatus.Processing;
        job.StartedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);

        try
        {
            // Step 1: Parse (20%)
            await UpdateProgress(job.Id, 10, "Đang đọc tài liệu...");
            string text = await _parser.ParseAsync(job.Document!.FilePath);
            await UpdateProgress(job.Id, 20, "Đọc tài liệu xong.");

            // Step 2: Chunk (50%)
            await UpdateProgress(job.Id, 30, "Đang cắt văn bản (chunking)...");
            var chunks = _chunker.Chunk(text, ChunkingStrategy.Semantic);
            await UpdateProgress(job.Id, 50, $"Đã cắt thành {chunks.Count} đoạn.");

            // Step 3: Embed (90%)
            for (int i = 0; i < chunks.Count; i++)
            {
                int progress = 50 + (int)(40.0 * (i + 1) / chunks.Count);
                await UpdateProgress(job.Id, progress, $"Đang tạo embedding {i + 1}/{chunks.Count}...");

                var embedding = await _embedding.GetEmbeddingAsync(chunks[i]);
                string chunkId = $"doc{job.DocumentId}_chunk{i}";

                await _vectorStore.AddAsync(chunkId, embedding, chunks[i], new Dictionary<string, string>
                {
                    { "document", job.Document.FileName },
                    { "documentId", job.DocumentId.ToString()! },
                    { "chunkIndex", i.ToString() }
                });

                // Save chunk to DB
                db.TextChunks.Add(new Core.Models.TextChunk
                {
                    DocumentId = job.DocumentId!.Value,
                    Content = chunks[i],
                    ChunkIndex = i,
                    ChunkingStrategy = "Semantic",
                    EmbeddingModel = _embedding.ModelName,
                    EmbeddingJson = System.Text.Json.JsonSerializer.Serialize(embedding)
                });

                await Task.Delay(100, ct); // Simulate processing time
            }

            // Complete
            job.Document.Status = ProcessingStatus.Completed;
            job.Document.TotalChunks = chunks.Count;
            job.Status = ProcessingStatus.Completed;
            job.ProgressPercent = 100;
            job.StatusMessage = $"Hoàn thành! {chunks.Count} đoạn đã được index.";
            job.CompletedAt = DateTime.UtcNow;
            await db.SaveChangesAsync(ct);

            await _progressHub.Clients.All.SendAsync("JobCompleted", job.Id,
                $"Tài liệu '{job.Document.FileName}' đã xử lý xong ({chunks.Count} chunks).", ct);

            _logger.LogInformation("Document {DocId} processed: {Chunks} chunks", job.DocumentId, chunks.Count);
        }
        catch (Exception ex)
        {
            job.Status = ProcessingStatus.Failed;
            job.ErrorMessage = ex.Message;
            job.StatusMessage = $"Lỗi: {ex.Message}";
            if (job.Document != null) job.Document.Status = ProcessingStatus.Failed;
            await db.SaveChangesAsync(ct);

            await _progressHub.Clients.All.SendAsync("JobFailed", job.Id, ex.Message, ct);
            _logger.LogError(ex, "Failed to process document {DocId}", job.DocumentId);
        }
    }

    private async Task UpdateProgress(int jobId, int percent, string message)
    {
        await _progressHub.Clients.All.SendAsync("ReceiveProgress", jobId, percent, message);
    }
}
