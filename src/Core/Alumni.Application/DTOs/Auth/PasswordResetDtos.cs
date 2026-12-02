namespace Alumni.Application.DTOs.Auth
{
    public class ForgotPasswordRequest
    {
        public string Email { get; set; } = string.Empty;
    }

    public class ResetPasswordRequest
    {
        public string Email { get; set; } = string.Empty;
        public string Token { get; set; } = string.Empty;
        public string NewPassword { get; set; } = string.Empty;
        public string? ConfirmNewPassword { get; set; }
    }

    public class PasswordResetResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public bool EmailDispatched { get; set; }

        public static PasswordResetResult Ok(string message, bool emailDispatched = false) => new()
        {
            Success = true,
            Message = message,
            EmailDispatched = emailDispatched
        };

        public static PasswordResetResult Fail(string message) => new()
        {
            Success = false,
            Message = message
        };
    }
}
