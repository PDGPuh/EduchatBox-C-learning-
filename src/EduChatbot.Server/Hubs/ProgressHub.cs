using Microsoft.AspNetCore.SignalR;

namespace EduChatbot.Server.Hubs;

public class ProgressHub : Hub
{
    // Workers send progress via IHubContext<ProgressHub>
    // Client listens for: ReceiveProgress(int jobId, int percent, string message)
    // Client listens for: JobCompleted(int jobId, string message)
    // Client listens for: JobFailed(int jobId, string error)
}
