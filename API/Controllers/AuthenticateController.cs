using Api.Provider;
using AutoMapper;
using Core.Domain;
using Core.Enumeration;
using Core.Request;
using Core.Response;
using Infrastructure;
using Infrastructure.Base;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.WebUtilities;
using System.Text;

namespace Api.Controllers
{
    [Tags("Authenticate")]
    [Route("api/authenticate")]
    [ApiController]
    public class AuthenticateController : BaseController
    {
        private readonly UserRepository repoUser;
        private readonly TokenRepository repoToken;
        private readonly EmailSender emailSender;

        public AuthenticateController(IConfiguration configuration, IMapper mapper, DBContext dbContext,
            UserRepository repoUser, TokenRepository repoToken, EmailSender emailSender) : base(configuration, mapper, dbContext)
        {
            this.repoUser = repoUser;
            this.repoToken = repoToken;
            this.emailSender = emailSender;
        }

        /// <summary>
        /// Log in with email and password. Returns an access token (JWT) and a refresh token.
        /// </summary>
        /// <returns>200 - Tokens and user details, 401 - Wrong email/password or inactive account</returns>
        [HttpPost("login")]
        [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> Login(LoginRequest request)
        {
            try
            {
                AspNetUsers? user = await repoUser.SelectByEmail(request.Email);

                if (user == null || !await repoUser.CheckPassword(user, request.Password))
                    return Problem(MessageProvider.INVALID_CREDENTIALS, statusCode: StatusCodes.Status401Unauthorized);

                if (!user.Is_active)
                    return Problem(MessageProvider.USER_INACTIVE, statusCode: StatusCodes.Status401Unauthorized);

                user.Last_login_date = CurrentTime;
                await repoUser.Update(user);

                return Ok(await repoToken.GenerateTokensAsync(user, RemoteIpAddress));
            }
            catch (Exception ex)
            {
                return Problem(ex.Message, statusCode: StatusCodes.Status500InternalServerError);
            }
        }

        /// <summary>
        /// "Continue as Guest": makes a guest account without email or password, so the admin can see it in User Management.
        /// </summary>
        [EnableRateLimiting("guest")]
        [HttpPost("guest")]
        [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> Guest()
        {
            try
            {
                if (!await repoUser.RoleExists(RoleType.Guest.ToString()))
                    return Problem(MessageProvider.GUEST_NOT_READY, statusCode: StatusCodes.Status503ServiceUnavailable);

                // Identity wants a unique email for every user. This one is never shown and receives nothing.
                string address = $"guest-{Guid.NewGuid():N}@guest.suratgo.local";
                AspNetUsers user = new()
                {
                    Name = "Guest",
                    UserName = address,
                    Email = address,
                    Is_active = true,
                    Created_date = CurrentTime,
                    Last_login_date = CurrentTime
                };

                // The guest and the login are saved together: if anything stops halfway, no half-made guest stays behind.
                await using var transaction = await dbContext.Database.BeginTransactionAsync();

                IdentityResult result = await repoUser.InsertUser(user, null, RoleType.Guest.ToString());
                if (!result.Succeeded)
                    return Problem(MessageProvider.SOMETHING_WRONG, statusCode: StatusCodes.Status500InternalServerError);

                LoginResponse response = await repoToken.GenerateTokensAsync(user, RemoteIpAddress);
                await transaction.CommitAsync();
                return Ok(response);
            }
            catch (Exception ex)
            {
                return Problem(ex.Message, statusCode: StatusCodes.Status500InternalServerError);
            }
        }

        /// <summary>
        /// Forgot password: emails a link that is valid for 30 minutes. The answer is the same whether or not the
        /// email has an account, so nobody can use it to find out who is registered.
        /// </summary>
        [EnableRateLimiting("account")]
        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request)
        {
            try
            {
                if (!emailSender.CanSendResetLink)
                    return Problem(MessageProvider.RESET_NOT_AVAILABLE, statusCode: StatusCodes.Status503ServiceUnavailable);

                AspNetUsers? user = await repoUser.SelectByEmail(request.Email.Trim());
                if (user != null && user.Is_active && user.PasswordHash != null)
                {
                    string token = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(await repoUser.CreateResetToken(user)));
                    emailSender.SendResetLink(user.Email!, user.Name, token);
                }

                return Ok(emailSender.IsConfigured ? MessageProvider.RESET_LINK_SENT : MessageProvider.RESET_LINK_LOGGED);
            }
            catch (Exception ex)
            {
                return Problem(ex.Message, statusCode: StatusCodes.Status500InternalServerError);
            }
        }

        /// <summary>
        /// Sets a new password with the emailed link. The link works once, and every device is logged out.
        /// </summary>
        [EnableRateLimiting("account")]
        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword(ResetPasswordRequest request)
        {
            try
            {
                string token;
                try { token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(request.Token)); }
                catch (FormatException) { return Problem(MessageProvider.RESET_LINK_INVALID, statusCode: StatusCodes.Status400BadRequest); }

                AspNetUsers? user = await repoUser.SelectByEmail(request.Email.Trim());
                if (user == null || !user.Is_active)
                    return Problem(MessageProvider.RESET_LINK_INVALID, statusCode: StatusCodes.Status400BadRequest);

                IdentityResult result = await repoUser.ResetPassword(user, token, request.Password);
                if (!result.Succeeded)
                    return Problem(result.Errors.Any(e => e.Code == "InvalidToken")
                            ? MessageProvider.RESET_LINK_INVALID
                            : string.Join(" ", result.Errors.Select(e => e.Description)),
                        statusCode: StatusCodes.Status400BadRequest);

                await repoToken.RevokeAllTokensAsync(user.Id, RemoteIpAddress);
                return Ok(MessageProvider.PASSWORD_CHANGED);
            }
            catch (Exception ex)
            {
                return Problem(ex.Message, statusCode: StatusCodes.Status500InternalServerError);
            }
        }

        /// <summary>
        /// Register a new commuter account. New accounts always get the "User" role.
        /// </summary>
        /// <returns>200 - Success message, 400 - Email already registered or weak password</returns>
        [HttpPost("register")]
        public async Task<IActionResult> Register(RegisterRequest request)
        {
            try
            {
                if (await repoUser.EmailExists(request.Email))
                    return Problem(MessageProvider.EMAIL_ALREADY_REGISTERED, statusCode: StatusCodes.Status400BadRequest);

                AspNetUsers user = new()
                {
                    Name = request.Name.Trim(),
                    UserName = request.Email.Trim(),
                    Email = request.Email.Trim(),
                    PhoneNumber = request.Phone,
                    Is_active = true,
                    Created_date = CurrentTime
                };

                IdentityResult result = await repoUser.InsertUser(user, request.Password, RoleType.User.ToString());

                return result.Succeeded
                    ? Ok(MessageProvider.REGISTER_SUCCESS)
                    : Problem(string.Join(" ", result.Errors.Select(e => e.Description)), statusCode: StatusCodes.Status400BadRequest);
            }
            catch (Exception ex)
            {
                return Problem(ex.Message, statusCode: StatusCodes.Status500InternalServerError);
            }
        }

        /// <summary>
        /// Exchange a refresh token for a new access token and a new refresh token.
        /// </summary>
        [HttpPost("refresh-token")]
        [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> RefreshToken(RefreshRequest request)
        {
            LoginResponse? response = await repoToken.RefreshTokenAsync(request.RefreshToken, RemoteIpAddress);

            return response == null
                ? Problem(MessageProvider.REFRESH_TOKEN_INVALID, statusCode: StatusCodes.Status401Unauthorized)
                : Ok(response);
        }

        /// <summary>
        /// Log out: the refresh token can no longer be used.
        /// </summary>
        [Authorize]
        [HttpPost("revoke-token")]
        public async Task<IActionResult> RevokeToken(RefreshRequest request)
        {
            bool revoked = await repoToken.RevokeTokenAsync(request.RefreshToken, RemoteIpAddress);

            return revoked
                ? Ok(MessageProvider.TOKEN_REVOKED)
                : Problem(MessageProvider.REFRESH_TOKEN_INVALID, statusCode: StatusCodes.Status404NotFound);
        }
    }
}
