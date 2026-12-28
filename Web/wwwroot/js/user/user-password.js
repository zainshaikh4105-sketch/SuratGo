/**
 * "Set New Password" popup (Admin > User Management).
 */
const UserPasswordModule = (() => {

    const $form = $("#userPasswordForm");
    const $modal = $("#userPasswordModal");
    let userId = null;
    let validator = null;

    function init() {
        validator = $form.validate({
            errorElement: "span",
            rules: { userPassword: { required: true, minlength: 6, regex: "^(?=.*[a-z])(?=.*[0-9]).+$" } },
            messages: {
                userPassword: {
                    required: "Please enter Password",
                    minlength: "Password must be at least 6 characters",
                    regex: "Password needs a lowercase letter and a digit"
                }
            },
            errorPlacement: (error, element) => error.addClass("text-danger d-block").insertAfter(element.closest(".password-field"))
        });
        $form.on("submit", save);
        $modal.on("shown.bs.modal", () => $("#userPassword").trigger("focus"));
        $modal.on("hidden.bs.modal", () => {
            userId = null;
            $form[0].reset();
            validator.resetForm();
            PasswordToggle.hideAll($form[0]);
        });
    }

    function openModal(user) {
        userId = user.id;
        $("#userPasswordName").text(`${user.name} (${user.email})`);
        $modal.modal("show");
    }

    function save(event) {
        event.preventDefault();
        if (!validator.form()) return;

        callBasePutAPI(`user/${encodeURIComponent(userId)}/password`, { password: $("#userPassword").val() }, function () {
            successToastr(MessageProvider.format(MessageProvider.UPDATE_SUCCESS, "Password"));
            $modal.modal("hide");
        }, commonError, event.originalEvent);
    }

    return { init, openModal };
})();

$(document).ready(UserPasswordModule.init);
