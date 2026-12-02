using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Alumni.Application.DTOs.Ai;
using Alumni.Application.Interfaces;
using Alumni.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Alumni.Infrastructure.Services
{
    /// <summary>
    /// Google Gemini REST API v1beta (https://ai.google.dev/api) adaptörü.
    /// POST https://generativelanguage.googleapis.com/v1beta/models/{Model}:generateContent
    /// Header: x-goog-api-key: &lt;ApiKey&gt;
    /// Fail-safe tasarım: API erişilemez veya kota dolu olsa bile uygulamayı çökertmez; logs/error.logs'a kaydeder.
    /// </summary>
    public class GeminiAssistantService : IAiAssistantService
    {
        private static readonly SemaphoreSlim LogFileLock = new(1, 1);
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        private readonly HttpClient _httpClient;
        private readonly GeminiOptions _options;
        private readonly ILogger<GeminiAssistantService> _logger;

        public GeminiAssistantService(
            HttpClient httpClient,
            IOptions<GeminiOptions> options,
            ILogger<GeminiAssistantService> logger)
        {
            _httpClient = httpClient;
            _options = options.Value;
            _logger = logger;
        }

        public async Task<AiChatResult> AskAsync(
            string userMessage,
            string? systemInstruction = null,
            IReadOnlyList<AiChatTurn>? history = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(userMessage))
            {
                return AiChatResult.Fail("Mesaj içeriği boş olamaz.", 400, _options.Model);
            }

            if (!_options.Enabled)
            {
                return AiChatResult.Skip("Gemini AI Asistanı devre dışı (Gemini:Enabled=false).", _options.Model);
            }

            if (!_options.IsConfigured)
            {
                const string reason = "Gemini API anahtarı yapılandırılmamış (.env içinde Gemini__ApiKey tanımlanmalıdır).";
                _logger.LogWarning("{Reason}", reason);
                await AppendErrorLogAsync("GEMINI_CONFIG", reason, $"Model={_options.Model}");
                return AiChatResult.Skip(reason, _options.Model);
            }

            var endpoint = _options.BuildGenerateContentEndpoint();
            var contents = new List<GeminiContent>();

            // Son 10 tur geçmişi ekleyerek çok turlu sohbeti destekle
            if (history != null && history.Count > 0)
            {
                foreach (var turn in history.TakeLast(10))
                {
                    if (string.IsNullOrWhiteSpace(turn.Text)) continue;
                    var normalizedRole = string.Equals(turn.Role, "model", StringComparison.OrdinalIgnoreCase)
                        ? "model"
                        : "user";
                    contents.Add(new GeminiContent
                    {
                        Role = normalizedRole,
                        Parts = [new GeminiPart { Text = turn.Text.Trim() }]
                    });
                }
            }

            contents.Add(new GeminiContent
            {
                Role = "user",
                Parts = [new GeminiPart { Text = userMessage.Trim() }]
            });

            var payload = new GeminiRequestPayload
            {
                SystemInstruction = string.IsNullOrWhiteSpace(systemInstruction)
                    ? null
                    : new GeminiContent
                    {
                        Parts = [new GeminiPart { Text = systemInstruction.Trim() }]
                    },
                Contents = contents,
                GenerationConfig = new GeminiGenerationConfig
                {
                    Temperature = 0.6,
                    MaxOutputTokens = 1024
                }
            };

            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
                request.Headers.Add("x-goog-api-key", _options.ApiKey.Trim());
                request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var json = JsonSerializer.Serialize(payload, JsonOptions);
                request.Content = new StringContent(json, Encoding.UTF8, "application/json");

                using var response = await _httpClient.SendAsync(request, cancellationToken);
                var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    var failReason = $"Gemini API başarısız yanıt döndürdü (HTTP {(int)response.StatusCode}).";
                    _logger.LogWarning("{Reason} Yanıt: {Body}", failReason, responseBody);
                    await AppendErrorLogAsync(
                        "GEMINI_API_ERROR",
                        failReason,
                        $"Endpoint={endpoint} | Response={responseBody}",
                        (int)response.StatusCode);

                    return AiChatResult.Fail(failReason, (int)response.StatusCode, _options.Model);
                }

                var replyText = ExtractTextFromResponse(responseBody);
                if (string.IsNullOrWhiteSpace(replyText))
                {
                    const string emptyReason = "Gemini API geçerli ancak boş metin yanıtı döndürdü.";
                    _logger.LogWarning("{Reason} Yanıt: {Body}", emptyReason, responseBody);
                    return AiChatResult.Fail(emptyReason, (int)response.StatusCode, _options.Model);
                }

                _logger.LogInformation(
                    "Gemini API yanıtı başarıyla alındı (Model: {Model}, HTTP {StatusCode})",
                    _options.Model, (int)response.StatusCode);

                return AiChatResult.Ok(replyText.Trim(), _options.Model, (int)response.StatusCode);
            }
            catch (Exception ex)
            {
                var errorReason = $"Gemini API çağrısı sırasında beklenmeyen hata oluştu: {ex.Message}";
                _logger.LogError(ex, "Gemini API hatası");
                await AppendErrorLogAsync("GEMINI_EXCEPTION", errorReason, $"Endpoint={endpoint} | Exception={ex}");
                return AiChatResult.Fail(errorReason, null, _options.Model);
            }
        }

        private static string ExtractTextFromResponse(string json)
        {
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("candidates", out var candidates) ||
                candidates.ValueKind != JsonValueKind.Array ||
                candidates.GetArrayLength() == 0)
            {
                return string.Empty;
            }

            var firstCandidate = candidates[0];
            if (!firstCandidate.TryGetProperty("content", out var content) ||
                !content.TryGetProperty("parts", out var parts) ||
                parts.ValueKind != JsonValueKind.Array)
            {
                return string.Empty;
            }

            var sb = new StringBuilder();
            foreach (var part in parts.EnumerateArray())
            {
                if (part.TryGetProperty("text", out var textProp) &&
                    textProp.ValueKind == JsonValueKind.String)
                {
                    if (sb.Length > 0) sb.AppendLine();
                    sb.Append(textProp.GetString());
                }
            }

            return sb.ToString();
        }

        private static async Task AppendErrorLogAsync(string level, string reason, string details, int statusCode = 502)
        {
            await LogFileLock.WaitAsync();
            try
            {
                var logsDir = ResolveLogsDirectory();
                var filePath = Path.Combine(logsDir, "error.logs");
                var entry = new StringBuilder()
                    .AppendLine("================================================================================")
                    .AppendLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{level} {statusCode}]")
                    .AppendLine("Method: OUTBOUND | Route: Gemini.API")
                    .AppendLine($"Reason: {reason}")
                    .AppendLine($"Details: {details}")
                    .AppendLine("================================================================================")
                    .AppendLine()
                    .ToString();

                await File.AppendAllTextAsync(filePath, entry, Encoding.UTF8);
            }
            catch
            {
                // Log dosyasına yazma hatası ana akışı bozmamalıdır.
            }
            finally
            {
                LogFileLock.Release();
            }
        }

        private static string ResolveLogsDirectory()
        {
            var current = new DirectoryInfo(Directory.GetCurrentDirectory());
            while (current != null)
            {
                if (File.Exists(Path.Combine(current.FullName, "Alumni.slnx")) ||
                    Directory.Exists(Path.Combine(current.FullName, ".git")) ||
                    File.Exists(Path.Combine(current.FullName, "docker-compose.yml")))
                {
                    var dir = Path.Combine(current.FullName, "logs");
                    Directory.CreateDirectory(dir);
                    return dir;
                }
                current = current.Parent;
            }

            var fallback = Path.Combine(Directory.GetCurrentDirectory(), "logs");
            Directory.CreateDirectory(fallback);
            return fallback;
        }

        private sealed class GeminiRequestPayload
        {
            public GeminiContent? SystemInstruction { get; set; }
            public List<GeminiContent> Contents { get; set; } = [];
            public GeminiGenerationConfig? GenerationConfig { get; set; }
        }

        private sealed class GeminiContent
        {
            public string? Role { get; set; }
            public List<GeminiPart> Parts { get; set; } = [];
        }

        private sealed class GeminiPart
        {
            public string Text { get; set; } = string.Empty;
        }

        private sealed class GeminiGenerationConfig
        {
            public double Temperature { get; set; } = 0.6;
            public int MaxOutputTokens { get; set; } = 1024;
        }
    }
}
