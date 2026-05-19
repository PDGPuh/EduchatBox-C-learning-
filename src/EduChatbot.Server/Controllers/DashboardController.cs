using Microsoft.AspNetCore.Mvc;

namespace EduChatbot.Server.Controllers;

public class DashboardController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}
