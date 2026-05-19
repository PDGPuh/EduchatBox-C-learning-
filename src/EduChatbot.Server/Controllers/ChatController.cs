using Microsoft.AspNetCore.Mvc;

namespace EduChatbot.Server.Controllers;

public class ChatController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}
