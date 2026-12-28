const LoginModule = (() => {

    const AUTH_API = "authenticate";
    const $loginForm = $("#loginForm");
    let loginValidator = null;

    function loginInit() {
        if (AuthModule.isLoggedIn() && !AuthModule.isGuest()) {
            redirectAfterLogin();
            return;
        }

        loginFormValidation();
        $loginForm.on("submit", loginSubmit);
        $("#btnGuest").on("click", guestLogin);
        $("#forgotLink").on("click", () => sessionStorage.setItem("loginEmail", $("#email").val().trim()));

        const successMessage = sessionStorage.getItem("successMessage");
        if (successMessage) {
            successToastr(successMessage);
            sessionStorage.removeItem("successMessage");
        }

    }

    /** A guest who came back here (header > Login) simply goes on; otherwise the API makes a guest account. */
    function guestLogin(event) {
        if (AuthModule.isLoggedIn()) { redirectAfterLogin(); return; }
        callBasePostAPI(`${AUTH_API}/guest`, null, loginSuccess, commonError, { submitter: event.currentTarget });
    }

    function loginFormValidation() {
        loginValidator = $loginForm.validate({
            errorElement: "span",
            rules: {
                email: { required: true, email: true },
                password: { required: true }
            },
            messages: {
                email: { required: "Please enter Email", email: "Please enter a valid Email" },
                password: { required: "Please enter Password" }
            },
            errorPlacement: function (error, element) {
                error.addClass("text-danger small").insertAfter(element.closest(".password-field").length ? element.closest(".password-field") : element);
            }
        });
    }

    function loginSubmit(event) {
        event.preventDefault();
        if (!loginValidator.form()) return;
        PasswordToggle.hideAll(event.target);

        const data = {
            email: $("#email").val().trim(),
            password: $("#password").val()
        };

        callBasePostAPI(`${AUTH_API}/login`, data, loginSuccess, commonError, event.originalEvent);
    }

    function loginSuccess(response) {
        if (!response || !response.token) {
            errorToastr("Invalid response from server.");
            return;
        }

        AuthModule.saveLogin(response);
        redirectAfterLogin();
    }

    /** Back to the page that asked for login (same site only), else Admin panel / home. */
    function redirectAfterLogin() {
        const home = AuthModule.isAdmin() ? "/admin/dashboard" : "/";
        const returnUrl = new URLSearchParams(window.location.search).get("returnUrl");
        let target = home;
        if (returnUrl && returnUrl !== "/") {
            try {
                const url = new URL(returnUrl, window.location.origin);
                const allowed = AuthModule.isAdmin() || !/^\/admin(\/|$)/i.test(url.pathname);
                if (url.origin === window.location.origin && allowed) target = url.pathname + url.search + url.hash;
            } catch { /* not an address: use home */ }
        }
        window.location.href = target;
    }

    return { loginInit };
})();

$(document).ready(LoginModule.loginInit);
