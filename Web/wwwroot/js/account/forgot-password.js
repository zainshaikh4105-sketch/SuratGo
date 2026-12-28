/** Forgot password: asks the API to email a link. */
const ForgotPasswordModule = (() => {

    const $form = $("#forgotForm");
    let validator = null;

    function init() {
        validator = $form.validate({
            errorElement: "span",
            rules: { email: { required: true, email: true } },
            messages: { email: { required: "Please enter Email", email: "Please enter a valid Email" } },
            errorPlacement: (error, element) => error.addClass("text-danger small").insertAfter(element)
        });
        $form.on("submit", submit);
        $("#email").val(sessionStorage.getItem("loginEmail") || "").trigger("focus");
    }

    function submit(event) {
        event.preventDefault();
        if (!validator.form()) return;

        callBasePostAPI("authenticate/forgot-password", { email: $("#email").val().trim() }, function (message) {
            $form.prop("hidden", true);
            $("#forgotDone").text(message).prop("hidden", false);
        }, commonError, event.originalEvent);
    }

    return { init };
})();

$(document).ready(ForgotPasswordModule.init);
