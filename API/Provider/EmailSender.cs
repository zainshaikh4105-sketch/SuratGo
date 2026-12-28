using System.Net;
using System.Net.Mail;

namespace Api.Provider
{
    /// <summary>
    /// Sends the "forgot password" email through an SMTP account (for example Gmail with an app password).
    /// Settings: "Email" (Host, Port, User, Password, From) and "WebUrl". Keep Email:Password in User Secrets.
    /// Without an SMTP account the link is written to the API window, on a developer's computer only.
    /// </summary>
    public class EmailSender
    {
        private readonly IConfiguration configuration;
        private readonly IWebHostEnvironment environment;
        private readonly ILogger<EmailSender> logger;

        public EmailSender(IConfiguration configuration, IWebHostEnvironment environment, ILogger<EmailSender> logger)
        {
            this.configuration = configuration;
            this.environment = environment;
            this.logger = logger;
        }

        public bool IsConfigured =>
            !string.IsNullOrWhiteSpace(configuration["Email:Host"]) &&
            !string.IsNullOrWhiteSpace(configuration["Email:User"]) &&
            !string.IsNullOrWhiteSpace(configuration["Email:Password"]);

        public bool CanSendResetLink =>
            !string.IsNullOrWhiteSpace(configuration["WebUrl"]) && (IsConfigured || environment.IsDevelopment());

        /// <summary>Sends in the background, so the answer takes the same time for every email address.</summary>
        public void SendResetLink(string email, string name, string token)
        {
            // After "#", so the browser never sends the code to a server or puts it in a log.
            string link = $"{configuration["WebUrl"]!.TrimEnd('/')}/account/resetpassword#email={Uri.EscapeDataString(email)}&token={token}";

            if (!IsConfigured)
            {
                logger.LogWarning("Email is not set up (see README.md). Password reset link for {Email}, valid for 30 minutes:\n{Link}", email, link);
                return;
            }

            _ = Task.Run(async () =>
            {
                try
                {
                    string user = configuration["Email:User"]!;
                    string? from = configuration["Email:From"];
                    using MailMessage message = new()
                    {
                        From = new MailAddress(string.IsNullOrWhiteSpace(from) ? user : from, "SuratGo"),
                        Subject = "Set a new SuratGo password",
                        IsBodyHtml = true,
                        Body = $"""
                            <div style="font-family:Segoe UI,Arial,sans-serif;color:#1f2a44;max-width:480px">
                              <h2 style="color:#0b2563">Set a new password</h2>
                              <p>Hello {WebUtility.HtmlEncode(name)},</p>
                              <p>Someone asked to change the password of your SuratGo account. Press the button to choose a new one. The link works for 30 minutes.</p>
                              <p><a href="{WebUtility.HtmlEncode(link)}" style="display:inline-block;padding:12px 26px;border-radius:24px;background:#0b2563;color:#fff;text-decoration:none">Set new password</a></p>
                              <p style="color:#5b6785">Not you? Ignore this email; your password stays the same.</p>
                            </div>
                            """
                    };
                    message.To.Add(email);

                    using SmtpClient client = new(configuration["Email:Host"], configuration.GetValue("Email:Port", 587))
                    {
                        EnableSsl = true,
                        Credentials = new NetworkCredential(user, configuration["Email:Password"])
                    };
                    await client.SendMailAsync(message);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "The password reset email could not be sent. Check the Email settings.");
                }
            });
        }
    }
}
