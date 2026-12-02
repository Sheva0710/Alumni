namespace Alumni.Application.DTOs.Ai
{
    public class AiChatTurn
    {
        /// <summary>
        /// "user" veya "model"
        /// </summary>
        public string Role { get; set; } = "user";
        public string Text { get; set; } = string.Empty;
    }

    public class AiChatRequest
    {
        public string Message { get; set; } = string.Empty;
        public List<AiChatTurn>? History { get; set; }
    }

    public class AiChatResult
    {
        public bool Success { get; set; }
        public bool Skipped { get; set; }
        public int? StatusCode { get; set; }
        public string Reply { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        public string? ErrorMessage { get; set; }

        public static AiChatResult Ok(string reply, string model, int statusCode = 200) => new()
        {
            Success = true,
            StatusCode = statusCode,
            Reply = reply,
            Model = model
        };

        public static AiChatResult Skip(string reason, string model = "") => new()
        {
            Success = false,
            Skipped = true,
            Model = model,
            ErrorMessage = reason
        };

        public static AiChatResult Fail(string reason, int? statusCode = null, string model = "") => new()
        {
            Success = false,
            StatusCode = statusCode,
            Model = model,
            ErrorMessage = reason
        };
    }
}
