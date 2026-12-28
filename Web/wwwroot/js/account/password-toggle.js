/**
 * password-toggle.js - the show / hide button in every password box (Views/Shared/_PasswordEye.cshtml).
 * One listener for the whole page, so it also works in popups.
 */
const PasswordToggle = (() => {

    function set(button, visible) {
        const input = document.getElementById(button.getAttribute("aria-controls"));
        if (!input) return;
        input.type = visible ? "text" : "password";
        button.setAttribute("aria-pressed", String(visible));
        button.title = visible ? "Hide password" : "Show password";
        button.setAttribute("aria-label", button.title);
    }

    /** Hides every password in the form again. Call it when the form was filled in correctly and is sent. */
    function hideAll(form) {
        form.querySelectorAll(".password-eye").forEach(button => set(button, false));
    }

    document.addEventListener("mousedown", event => {
        if (event.target.closest?.(".password-eye")) event.preventDefault();      // keeps the cursor in the box
    });
    document.addEventListener("click", event => {
        const button = event.target.closest?.(".password-eye");
        if (button) set(button, button.getAttribute("aria-pressed") !== "true");
    });

    return { hideAll };
})();
