namespace Api.Provider
{
    /// <summary>All user-facing API messages in one place. {0} is the entity name.</summary>
    internal static class MessageProvider
    {
        public static readonly string INSERT_FAILED = "Failed to add '{0}'.";
        public static readonly string UPDATE_FAILED = "Failed to update '{0}'.";
        public static readonly string DELETE_SUCCESS = "'{0}' deleted successfully.";
        public static readonly string NOT_FOUND = "'{0}' does not exist.";
        public static readonly string ALREADY_EXISTS = "{0} already exists.";
        public static readonly string CHILD_FOUND = "You can not delete this record because other records use it. Deactivate it instead.";
        public static readonly string SOMETHING_WRONG = "Something went wrong, please try again.";

        #region Authentication

        public static readonly string INVALID_CREDENTIALS = "Invalid email or password.";
        public static readonly string USER_INACTIVE = "Your account is inactive. Please contact the admin.";
        public static readonly string USER_UNAUTHORIZED = "You are not authorized to access this feature.";
        public static readonly string EMAIL_ALREADY_REGISTERED = "This email is already registered.";
        public static readonly string REGISTER_SUCCESS = "Registration successful. You can log in now.";
        public static readonly string REFRESH_TOKEN_INVALID = "Invalid or expired refresh token.";
        public static readonly string TOKEN_REVOKED = "Logged out successfully.";

        public static readonly string GUEST_NOT_READY = "Guest login is not set up in the database yet. Run 11_guest_role.sql.";
        public static readonly string RESET_LINK_SENT = "If this email has a SuratGo account, a link to set a new password is on its way. Check your inbox and spam folder.";
        public static readonly string RESET_LINK_LOGGED = "Email sending is not set up yet. If this email has an account, its reset link is shown in the API window.";
        public static readonly string RESET_NOT_AVAILABLE = "Resetting by email is not available right now. Please ask the admin to set a new password for you.";
        public static readonly string RESET_LINK_INVALID = "This link is wrong or has expired. Please ask for a new one.";
        public static readonly string PASSWORD_CHANGED = "Your password has been changed. You can log in now.";

        #endregion Authentication

        #region User management

        public static readonly string OWN_ACCOUNT = "You can not change your own role, switch yourself off or delete yourself.";
        public static readonly string GUEST_NO_ADMIN = "A guest has no email and password, so it can not be an Admin. Ask this person to register first.";
        public static readonly string GUEST_NO_PASSWORD = "A guest has no email, so it can not have a password.";

        #endregion User management
    }
}
