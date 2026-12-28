namespace Core.Enumeration
{
    /// <summary>Role names stored in aspnet_roles. Keep in sync with 01_seed.sql and 11_guest_role.sql.</summary>
    public enum RoleType
    {
        Admin = 1,
        User = 2,
        Guest = 3
    }
}
