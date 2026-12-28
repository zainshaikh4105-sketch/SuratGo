using System.ComponentModel.DataAnnotations;

namespace Core.Request
{
    /// <summary>"Forgot password" form.</summary>
    public class ForgotPasswordRequest
    {
        [Required(ErrorMessage = "Please enter Email.")]
        [EmailAddress(ErrorMessage = "Please enter a valid Email.")]
        [StringLength(150, ErrorMessage = "Email must be 150 characters or fewer.")]
        public string Email { get; set; } = string.Empty;
    }

    /// <summary>New password, sent from the page that the emailed link opens.</summary>
    public class ResetPasswordRequest
    {
        [Required(ErrorMessage = "The link is not complete.")]
        public string Email { get; set; } = string.Empty;

        /// <summary>(Required) The code from the emailed link.</summary>
        [Required(ErrorMessage = "The link is not complete.")]
        public string Token { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter Password.")]
        [MinLength(6, ErrorMessage = "Password must be at least 6 characters.")]
        public string Password { get; set; } = string.Empty;
    }
}
