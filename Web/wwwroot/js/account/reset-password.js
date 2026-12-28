/** New password page, opened from the email: /account/resetpassword#email=...&token=... */
const ResetPasswordModule = (() => {

    const $form = $("#resetForm");
    let validator = null;
    let email = "", token = "";

    function init() {
        const link = new URLSearchParams(window.location.hash.slice(1));
        email = link.get("email") || "";
        token = link.get("token") || "";
        // The code must not stay in the address bar or the history.
        history.replaceState(null, "", window.location.pathname);

        if (!email || !token) {
            $form.prop("hidden", true);
            $("#resetBad").prop("hidden", false);
            return;
        }
        $("#resetFor").text(email);

        validator = $form.validate({
            errorElement: "span",
            rules: {
                password: { required: true, minlength: 6, regex: "^(?=.*[a-z])(?=.*[0-9]).+$" },
                confirmPassword: { required: true, equalTo: "#password" }
            },
            messages: {
                password: {
                    required: "Please enter Password",
                    minlength: "Password must be at least 6 characters",
                    regex: "Password needs a lowercase letter and a digit"
                },
                confirmPassword: { required: "Please confirm Password", equalTo: "Passwords do not match" }
            },
            errorPlacement: (error, element) => error.addClass("text-danger small").insertAfter(element.closest(".password-field"))
        });
        $form.on("submit", submit);
        $("#password").trigger("focus");
    }

    function submit(event) {
        event.preventDefault();
        if (!validator.form()) return;
        PasswordToggle.hideAll(event.target);

        callBasePostAPI("authenticate/reset-password", { email, token, password: $("#password").val() }, function (message) {
            AuthModule.clear();       // an old login in this browser no longer works
            sessionStorage.setItem("successMessage", message);
            window.location.href = "/account/login";
        }, commonError, event.originalEvent);
    }

    return { init };
})();

$(document).ready(ResetPasswordModule.init);
