using Core.Enumeration;
using System.ComponentModel.DataAnnotations;

namespace Core.Request
{
    /// <summary>Admin: the new role of a user.</summary>
    public class UserRoleRequest
    {
        /// <example>User</example>
        [Required(ErrorMessage = "Please select Role.")]
        [EnumDataType(typeof(RoleType), ErrorMessage = "Please select a valid Role.")]
        public string Role { get; set; } = string.Empty;
    }

    /// <summary>Admin: a new password for a user.</summary>
    public class UserPasswordRequest
    {
        [Required(ErrorMessage = "Please enter Password.")]
        [MinLength(6, ErrorMessage = "Password must be at least 6 characters.")]
        public string Password { get; set; } = string.Empty;
    }
}
