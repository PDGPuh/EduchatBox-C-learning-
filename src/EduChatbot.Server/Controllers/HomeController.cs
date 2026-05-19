using Microsoft.AspNetCore.Mvc;

namespace EduChatbot.Server.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}
