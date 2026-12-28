using Core.Domain;
using Infrastructure.Base;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Dapper;
using System.Text.Json.Nodes;

namespace Infrastructure
{
    /// <summary>Users and roles, through ASP.NET Identity's UserManager.</summary>
    public class UserRepository : BaseRepository
    {
        private readonly UserManager<AspNetUsers> userManager;

        public UserRepository(UserManager<AspNetUsers> userManager, DBContext dbContext) : base(dbContext)
        {
            this.userManager = userManager;
        }

        public async Task<AspNetUsers?> SelectOne(string id) =>
            await userManager.FindByIdAsync(id);

        public async Task<AspNetUsers?> SelectByEmail(string email) =>
            await userManager.FindByEmailAsync(email);

        public async Task<bool> AnyInRole(string role) =>
            (await userManager.GetUsersInRoleAsync(role)).Count > 0;

        public async Task<bool> CheckPassword(AspNetUsers user, string password) =>
            await userManager.CheckPasswordAsync(user, password);

        public async Task<IList<string>> SelectUserRole(AspNetUsers user) =>
            await userManager.GetRolesAsync(user);

        public async Task<bool> RoleExists(string role) =>
            await dbContext.Roles.AnyAsync(x => x.NormalizedName == role.ToUpperInvariant());

        /// <summary>Creates the user (password is hashed by Identity) and adds the role, in one transaction. Guests have no password.</summary>
        public async Task<IdentityResult> InsertUser(AspNetUsers user, string? password, string role)
        {
            await using var transaction = await BeginTransaction();

            IdentityResult result = password == null
                ? await userManager.CreateAsync(user)
                : await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
                return result;

            result = await userManager.AddToRoleAsync(user, role);
            if (!result.Succeeded)
                return result;

            if (transaction != null) await transaction.CommitAsync();
            return result;
        }

        public async Task<IdentityResult> Update(AspNetUsers user) =>
            await userManager.UpdateAsync(user);

        public async Task<bool> EmailExists(string email) =>
            await dbContext.Users.AnyAsync(user => user.NormalizedEmail == email.ToUpperInvariant());

        #region Forgot password

        public async Task<string> CreateResetToken(AspNetUsers user) =>
            await userManager.GeneratePasswordResetTokenAsync(user);

        /// <summary>Checks the token, saves the new password and changes the security stamp (so the token works only once).</summary>
        public async Task<IdentityResult> ResetPassword(AspNetUsers user, string token, string password)
        {
            user.Modified_date = DateTime.Now;
            return await userManager.ResetPasswordAsync(user, token, password);
        }

        #endregion Forgot password

        #region Admin

        /// <summary>Admin list. Calls DBScript/user_selectall.sql.</summary>
        public async Task<JsonNode> SelectAll() =>
            await QueryJsonArray("SELECT user_selectall()", new DynamicParameters());

        /// <summary>Gives the user this one role instead of the old one. Logins made before the change must be renewed.</summary>
        public async Task<IdentityResult> ChangeRole(AspNetUsers user, string role)
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync();

            IdentityResult result = await userManager.RemoveFromRolesAsync(user, await userManager.GetRolesAsync(user));
            if (result.Succeeded) result = await userManager.AddToRoleAsync(user, role);
            if (result.Succeeded)
            {
                user.Modified_date = DateTime.Now;
                result = await userManager.UpdateSecurityStampAsync(user);
            }
            if (!result.Succeeded) return result;

            await transaction.CommitAsync();
            return result;
        }

        /// <summary>Switches the account on or off. Switching off also ends its logins.</summary>
        public async Task<IdentityResult> ChangeStatus(AspNetUsers user)
        {
            user.Is_active = !user.Is_active;
            user.Modified_date = DateTime.Now;
            return await userManager.UpdateSecurityStampAsync(user);
        }

        /// <summary>Favourites and logins are deleted too; feedback and notices stay, without a name.</summary>
        public async Task<IdentityResult> Delete(AspNetUsers user) =>
            await userManager.DeleteAsync(user);

        #endregion Admin
    }
}
