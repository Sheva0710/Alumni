using System.Text;
using Alumni.API.Common;
using Alumni.Application.DTOs.Ai;
using Alumni.Application.Interfaces;
using Alumni.Infrastructure.Options;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Alumni.API.Controllers
{
    /// <summary>
    /// Google Gemini REST API (Out Service) üzerinden çalışan Alumni Kariyer & Mezun Asistanı uç noktaları.
    /// </summary>
    [ApiController]
    [Route("api/assistant")]
    [Tags("AI Assistant (Gemini Out Service)")]
    public class ApiAssistantController : ControllerBase
    {
        private readonly IAiAssistantService _aiAssistantService;
        private readonly IJobPostService _jobPostService;
        private readonly IAnnouncementService _announcementService;
        private readonly IUserService _userService;
        private readonly GeminiOptions _geminiOptions;

        public ApiAssistantController(
            IAiAssistantService aiAssistantService,
            IJobPostService jobPostService,
            IAnnouncementService announcementService,
            IUserService userService,
            IOptions<GeminiOptions> geminiOptions)
        {
            _aiAssistantService = aiAssistantService;
            _jobPostService = jobPostService;
            _announcementService = announcementService;
            _userService = userService;
            _geminiOptions = geminiOptions.Value;
        }

        /// <summary>
        /// GET /api/assistant/status
        /// Gemini AI Asistanı yapılandırma durumunu döner (API Key asla ifşa edilmez).
        /// </summary>
        [HttpGet("status")]
        public IActionResult GetStatus()
        {
            return Ok(new
            {
                provider = "Google Gemini REST API",
                enabled = _geminiOptions.Enabled,
                configured = _geminiOptions.IsConfigured,
                model = _geminiOptions.Model,
                endpoint = _geminiOptions.IsConfigured ? _geminiOptions.BuildGenerateContentEndpoint() : null
            });
        }

        /// <summary>
        /// POST /api/assistant/chat
        /// Platformdaki güncel iş ilanları, duyurular ve (oturum açıksa) kullanıcının mezun profiliyle
        /// zenginleştirilmiş Gemini AI yanıtı üretir.
        /// </summary>
        [HttpPost("chat")]
        public async Task<IActionResult> Chat(
            [FromBody] AiChatRequest? request,
            CancellationToken cancellationToken)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Message))
            {
                return BadRequest(new { error = "Lütfen bir soru veya mesaj yazın." });
            }

            if (request.Message.Trim().Length > 2000)
            {
                return BadRequest(new { error = "Mesaj en fazla 2000 karakter olabilir." });
            }

            var systemInstruction = await BuildPlatformContextAsync();

            var result = await _aiAssistantService.AskAsync(
                request.Message.Trim(),
                systemInstruction,
                request.History,
                cancellationToken);

            if (result.Success)
            {
                return Ok(new
                {
                    success = true,
                    model = result.Model,
                    reply = result.Reply
                });
            }

            if (result.Skipped)
            {
                return BadRequest(new
                {
                    success = false,
                    skipped = true,
                    model = result.Model,
                    error = result.ErrorMessage
                });
            }

            return StatusCode(StatusCodes.Status502BadGateway, new
            {
                success = false,
                statusCode = result.StatusCode,
                model = result.Model,
                error = result.ErrorMessage
            });
        }

        private async Task<string> BuildPlatformContextAsync()
        {
            var sb = new StringBuilder();
            sb.AppendLine("Sen 'Alumni Tracking System (Mezun Takip Sistemi)' platformunun resmi yapay zekâ kariyer ve mezun asistanısın.");
            sb.AppendLine("Her zaman nazik, net, kısa ve yapılandırılmış şekilde Türkçe yanıt ver.");
            sb.AppendLine("Aşağıda platformdaki güncel veriler yer alıyor; kullanıcı iş ilanları veya duyurular hakkında soru sorarsa bu gerçek verileri referans al. Olmayan ilan veya veri uydurma.");
            sb.AppendLine();

            // Oturum açmış kullanıcının profil özeti (gizli bilgi / şifre hash asla eklenmez)
            var currentUserId = User.GetUserId();
            if (currentUserId.HasValue)
            {
                var currentUser = await _userService.GetByIdAsync(currentUserId.Value);
                if (currentUser != null)
                {
                    sb.AppendLine($"Aktif Kullanıcı: {currentUser.FirstName} {currentUser.LastName} (Rol: {currentUser.Role})");
                    if (currentUser.Profile != null)
                    {
                        sb.AppendLine($"Bölüm: {currentUser.Profile.Department}, Mezuniyet Yılı: {currentUser.Profile.GraduationYear}");
                        if (!string.IsNullOrWhiteSpace(currentUser.Profile.CurrentCompany) || !string.IsNullOrWhiteSpace(currentUser.Profile.CurrentTitle))
                        {
                            sb.AppendLine($"Mevcut Pozisyon: {currentUser.Profile.CurrentTitle ?? "-"} @ {currentUser.Profile.CurrentCompany ?? "-"}");
                        }
                    }
                    sb.AppendLine();
                }
            }

            // Platformdaki güncel iş ilanları
            var jobs = await _jobPostService.GetAllAsync();
            sb.AppendLine($"Platformdaki Güncel İş İlanları (Toplam {jobs.Count}):");
            if (jobs.Count == 0)
            {
                sb.AppendLine("- Şu anda yayında iş ilanı bulunmuyor.");
            }
            else
            {
                foreach (var job in jobs.Take(15))
                {
                    var city = string.IsNullOrWhiteSpace(job.City) ? "Uzaktan / Belirtilmedi" : job.City;
                    var desc = string.IsNullOrWhiteSpace(job.Description)
                        ? string.Empty
                        : $" | Özet: {(job.Description.Length > 140 ? job.Description[..140] + "..." : job.Description)}";
                    sb.AppendLine($"- [İlan #{job.Id}] {job.Title} — {job.Company} ({city}){desc}");
                }
            }
            sb.AppendLine();

            // Aktif duyurular
            var announcements = (await _announcementService.GetAllAsync())
                .Where(a => a.IsActive)
                .Take(10)
                .ToList();
            sb.AppendLine($"Aktif Duyurular (Toplam {announcements.Count}):");
            if (announcements.Count == 0)
            {
                sb.AppendLine("- Şu anda aktif duyuru bulunmuyor.");
            }
            else
            {
                foreach (var ann in announcements)
                {
                    var preview = ann.Content.Length > 140 ? ann.Content[..140] + "..." : ann.Content;
                    sb.AppendLine($"- {ann.Title} ({ann.Author}): {preview}");
                }
            }

            return sb.ToString();
        }
    }
}
