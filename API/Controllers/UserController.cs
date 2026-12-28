using Api.Provider;
using AutoMapper;
using Core.Domain;
using Core.Enumeration;
using Core.Request;
using Infrastructure;
using Infrastructure.Base;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers
{
    /// <summary>Admin > User Management. An admin can not change the own account here, so one Admin always stays.</summary>
    [Tags("User")]
    [Authorize(Roles = "Admin")]
    [Route("api/user")]
    [ApiController]
    public class UserController : BaseController
    {
        private const string USER = "User";

        private readonly UserRepository repoUser;
        private readonly TokenRepository repoToken;

        public UserController(IConfiguration configuration, IMapper mapper, DBContext dbContext,
            UserRepository repoUser, TokenRepository repoToken) : base(configuration, mapper, dbContext)
        {
            this.repoUser = repoUser;
            this.repoToken = repoToken;
        }

        /// <summary>
        /// Admin: every user and guest with role, status and last visit. Never returns passwords.
        /// </summary>
        [HttpGet("get")]
        public async Task<IActionResult> Get()
        {
            try
            {
                return Ok(await repoUser.SelectAll());
            }
            catch (Exception ex)
            {
                return Problem(ex.Message, statusCode: StatusCodes.Status500InternalServerError);
            }
        }

        /// <summary>
        /// Admin: change the role of a user (Admin, User or Guest). Works at once, also when the user is logged in.
        /// </summary>
        [HttpPut("{id}/role")]
        public Task<IActionResult> PutRole(string id, UserRoleRequest request) => Change(id, async user =>
        {
            RoleType role = Enum.Parse<RoleType>(request.Role);
            if (role == RoleType.Admin && user.PasswordHash == null)
                return IdentityResult.Failed(new IdentityError { Description = MessageProvider.GUEST_NO_ADMIN });

            return await repoUser.ChangeRole(user, role.ToString());
        });

        /// <summary>
        /// Admin: switch an account on or off. An account that is off can not log in.
        /// </summary>
        [HttpPut("update-status/{id}")]
        public Task<IActionResult> UpdateStatus(string id) => Change(id, repoUser.ChangeStatus);

        /// <summary>
        /// Admin: set a new password for a user who forgot it. The user is logged out everywhere.
        /// </summary>
        [HttpPut("{id}/password")]
        public Task<IActionResult> PutPassword(string id, UserPasswordRequest request) => Change(id, async user =>
        {
            if (user.PasswordHash == null)
                return IdentityResult.Failed(new IdentityError { Description = MessageProvider.GUEST_NO_PASSWORD });

            IdentityResult result = await repoUser.ResetPassword(user, await repoUser.CreateResetToken(user), request.Password);
            if (result.Succeeded) await repoToken.RevokeAllTokensAsync(user.Id, RemoteIpAddress);
            return result;
        });

        /// <summary>
        /// Admin: delete a user. Favourites are deleted too; feedback stays, without the name.
        /// </summary>
        [HttpDelete("{id}")]
        public Task<IActionResult> Delete(string id) => Change(id, repoUser.Delete);

        /// <summary>Finds the user, refuses the admin's own account, runs the change and turns errors into messages.</summary>
        private async Task<IActionResult> Change(string id, Func<AspNetUsers, Task<IdentityResult>> change)
        {
            try
            {
                if (id == TokenId)
                    return Problem(MessageProvider.OWN_ACCOUNT, statusCode: StatusCodes.Status400BadRequest);

                AspNetUsers? user = await repoUser.SelectOne(id);
                if (user == null)
                    return Problem(string.Format(MessageProvider.NOT_FOUND, USER), statusCode: StatusCodes.Status404NotFound);

                IdentityResult result = await change(user);
                return result.Succeeded
                    ? Ok(new { id = user.Id })
                    : Problem(string.Join(" ", result.Errors.Select(e => e.Description)), statusCode: StatusCodes.Status400BadRequest);
            }
            catch (Exception ex)
            {
                return Problem(ex.Message, statusCode: StatusCodes.Status500InternalServerError);
            }
        }
    }
}
