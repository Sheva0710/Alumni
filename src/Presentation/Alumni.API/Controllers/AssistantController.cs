using Alumni.Infrastructure.Options;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Alumni.API.Controllers
{
    [Route("assistant")]
    [Tags("AI Assistant (MVC)")]
    public class AssistantController : Controller
    {
        private readonly GeminiOptions _geminiOptions;

        public AssistantController(IOptions<GeminiOptions> geminiOptions)
        {
            _geminiOptions = geminiOptions.Value;
        }

        [HttpGet]
        public IActionResult Index()
        {
            ViewData["Title"] = "AI Kariyer Asistanı";
            ViewData["ActiveNav"] = "/assistant";
            ViewBag.GeminiEnabled = _geminiOptions.Enabled;
            ViewBag.GeminiConfigured = _geminiOptions.IsConfigured;
            ViewBag.GeminiModel = _geminiOptions.Model;
            return View();
        }
    }
}
