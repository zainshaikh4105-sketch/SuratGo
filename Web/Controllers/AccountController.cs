using Microsoft.AspNetCore.Mvc;

namespace Web.Controllers
{
    /// <summary>Login (also the first page for new visitors), register and forgot password pages. The forms call the API from JavaScript (js/account/*.js).</summary>
    public class AccountController : Controller
    {
        public IActionResult Login()
        {
            return View();
        }

        public IActionResult Register()
        {
            return View();
        }

        public IActionResult ForgotPassword()
        {
            return View();
        }

        /// <summary>Opened from the email. The code is after "#" in the address, so only the browser sees it.</summary>
        public IActionResult ResetPassword()
        {
            return View();
        }
    }
}
