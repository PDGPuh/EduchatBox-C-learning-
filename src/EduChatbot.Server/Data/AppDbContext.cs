using Microsoft.EntityFrameworkCore;
using EduChatbot.Core.Models;

namespace EduChatbot.Server.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Document> Documents => Set<Document>();
    public DbSet<TextChunk> TextChunks => Set<TextChunk>();
    public DbSet<ProcessingJob> ProcessingJobs => Set<ProcessingJob>();
    public DbSet<ChatSession> ChatSessions => Set<ChatSession>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
    public DbSet<TestQuestion> TestQuestions => Set<TestQuestion>();
    public DbSet<BenchmarkRun> BenchmarkRuns => Set<BenchmarkRun>();
    public DbSet<BenchmarkResult> BenchmarkResults => Set<BenchmarkResult>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Document>(e =>
        {
            e.HasMany(d => d.Chunks).WithOne(c => c.Document).HasForeignKey(c => c.DocumentId);
            e.HasMany(d => d.Jobs).WithOne(j => j.Document).HasForeignKey(j => j.DocumentId);
        });

        modelBuilder.Entity<ChatSession>(e =>
        {
            e.HasMany(s => s.Messages).WithOne(m => m.ChatSession).HasForeignKey(m => m.ChatSessionId);
        });

        modelBuilder.Entity<BenchmarkRun>(e =>
        {
            e.HasMany(r => r.Results).WithOne(b => b.BenchmarkRun).HasForeignKey(b => b.BenchmarkRunId);
        });

        modelBuilder.Entity<BenchmarkResult>(e =>
        {
            e.HasOne(b => b.TestQuestion).WithMany().HasForeignKey(b => b.TestQuestionId);
        });
    }
}
