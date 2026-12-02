using Alumni.Application.DTOs.Ai;

namespace Alumni.Application.Interfaces
{
    /// <summary>
    /// Yapay zekâ asistanı dış servis (Out Service) sözleşmesi.
    /// Core katmanı sağlayıcı (Google Gemini vb.) detayını bilmez; yalnızca bu arayüzü çağırır.
    /// </summary>
    public interface IAiAssistantService
    {
        Task<AiChatResult> AskAsync(
            string userMessage,
            string? systemInstruction = null,
            IReadOnlyList<AiChatTurn>? history = null,
            CancellationToken cancellationToken = default);
    }
}
