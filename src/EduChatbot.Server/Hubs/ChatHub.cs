using Microsoft.AspNetCore.SignalR;
using EduChatbot.Core.Interfaces;
using EduChatbot.Server.Data;
using EduChatbot.Core.Models;

namespace EduChatbot.Server.Hubs;

public class ChatHub : Hub
{
    private readonly IRagPipelineService _rag;
    private readonly AppDbContext _db;

    public ChatHub(IRagPipelineService rag, AppDbContext db)
    {
        _rag = rag;
        _db = db;
    }

    public async Task SendMessage(int sessionId, string message)
    {
        // Save user message
        var userMsg = new ChatMessage
        {
            ChatSessionId = sessionId,
            Role = "user",
            Content = message
        };
        _db.ChatMessages.Add(userMsg);
        await _db.SaveChangesAsync();

        // Stream response tokens
        var fullAnswer = new System.Text.StringBuilder();
        var sources = new List<SourceReference>();

        await foreach (var token in _rag.StreamQueryAsync(message))
        {
            fullAnswer.Append(token);
            await Clients.Caller.SendAsync("ReceiveToken", token);
            await Task.Delay(30); // Smooth typing effect
        }

        // Get sources from a full query
        var fullResponse = await _rag.QueryAsync(message);
        sources = fullResponse.Sources;

        // Save assistant message
        var assistantMsg = new ChatMessage
        {
            ChatSessionId = sessionId,
            Role = "assistant",
            Content = fullAnswer.ToString(),
            SourcesJson = System.Text.Json.JsonSerializer.Serialize(
                sources.Select(s => new { s.DocumentName, s.ChunkContent, s.RelevanceScore }))
        };
        _db.ChatMessages.Add(assistantMsg);

        // Update session title from first question
        var session = await _db.ChatSessions.FindAsync(sessionId);
        if (session != null && session.Title == "Phiên chat mới")
        {
            session.Title = message.Length > 50 ? message[..50] + "..." : message;
        }
        if (session != null) session.LastMessageAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        await Clients.Caller.SendAsync("MessageComplete",
            System.Text.Json.JsonSerializer.Serialize(sources.Select(s => new
            {
                s.DocumentName,
                Content = s.ChunkContent,
                Score = Math.Round(s.RelevanceScore, 3)
            })));
    }

    public async Task CreateSession()
    {
        var session = new ChatSession();
        _db.ChatSessions.Add(session);
        await _db.SaveChangesAsync();
        await Clients.Caller.SendAsync("SessionCreated", session.Id, session.Title);
    }
}
