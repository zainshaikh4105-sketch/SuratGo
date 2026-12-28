/**
 * public.js - SuratGo public website (plain JavaScript, no libraries).
 * Language popup, dark / light colours, mobile menu, logged-in state in the header, logout, and small toast messages.
 */
const SuratGo = (() => {

    // Same keys that auth.js uses for the login stored in the browser.
    const TOKEN_KEY = "token";
    const REFRESH_TOKEN_KEY = "refreshToken";
    const USER_KEY = "user";

    const apiBase = (typeof ConfigApiUrl === "string" ? ConfigApiUrl : "/") + "api/";

    function getUser() {
        try { return JSON.parse(localStorage.getItem(USER_KEY)) || null; }
        catch { return null; }
    }

    function getRoles() {
        const token = localStorage.getItem(TOKEN_KEY);
        if (!token) return [];
        try {
            const base64 = token.split(".")[1].replace(/-/g, "+").replace(/_/g, "/");
            const payload = JSON.parse(decodeURIComponent(escape(atob(base64))));
            const roles = payload["role"] || payload["http://schemas.microsoft.com/ws/2008/06/identity/claims/role"] || [];
            return Array.isArray(roles) ? roles : [roles];
        }
        catch { return []; }
    }

    /** Shows a message in the top-right corner for a few seconds. */
    function toast(message, type = "info") {
        const area = document.getElementById("toastArea");
        if (!area) return;
        const el = document.createElement("div");
        el.className = "toast" + (type === "error" ? " toast--error" : "");
        el.textContent = message;
        area.appendChild(el);
        setTimeout(() => el.remove(), 5000);
    }

    function initMobileMenu() {
        const toggle = document.getElementById("navToggle");
        const nav = document.getElementById("mainNav");
        if (!toggle || !nav) return;

        toggle.addEventListener("click", () => {
            const open = nav.classList.toggle("is-open");
            toggle.setAttribute("aria-expanded", String(open));
            toggle.setAttribute("aria-label", open ? "Close menu" : "Open menu");
        });
    }

    /** Opens on the first visit (no language chosen yet) and from the globe button. */
    function initLanguage() {
        const dialog = document.getElementById("langDialog");
        dialog.querySelectorAll(".lang-option").forEach(b => {
            if (I18n.chosen() && b.dataset.lang === I18n.lang) b.setAttribute("aria-current", "true");
            b.addEventListener("click", async () => {
                dialog.classList.add("is-busy");
                b.classList.add("is-picked");
                if (b.dataset.lang === I18n.lang) { I18n.setCookie("sg_lang", b.dataset.lang); dialog.close(); dialog.classList.remove("is-busy"); return; }
                await I18n.choose(b.dataset.lang);
            });
        });
        // Clicking outside closes it, but only once a language has been chosen
        dialog.addEventListener("click", e => { if (e.target === dialog && I18n.chosen()) dialog.close(); });
        dialog.addEventListener("cancel", () => { if (!I18n.chosen()) I18n.setCookie("sg_lang", I18n.lang); });
        document.getElementById("btnLang").addEventListener("click", () => dialog.showModal());
        if (!I18n.chosen()) dialog.showModal();
    }

    function initTheme() {
        const btn = document.getElementById("btnTheme"), root = document.documentElement;
        btn.addEventListener("click", () => {
            const dark = root.dataset.theme !== "dark";
            root.dataset.theme = dark ? "dark" : "light";
            I18n.setCookie("sg_theme", root.dataset.theme);
            const label = I18n.tr(dark ? "Light mode" : "Dark mode");
            btn.setAttribute("aria-label", label);
            btn.title = label;
        });
    }

    function initAccount() {
        if (!localStorage.getItem(TOKEN_KEY)) return;

        const guest = document.getElementById("navGuest");
        const userBox = document.getElementById("navUser");
        const menuBtn = document.getElementById("userMenuBtn");
        const dropdown = document.getElementById("userDropdown");

        guest.hidden = true;
        guest.style.display = "none";
        userBox.hidden = false;
        showAccount();

        menuBtn.addEventListener("click", event => {
            event.stopPropagation();
            dropdown.hidden = !dropdown.hidden;
            menuBtn.setAttribute("aria-expanded", String(!dropdown.hidden));
        });
        document.addEventListener("click", () => {
            dropdown.hidden = true;
            menuBtn.setAttribute("aria-expanded", "false");
        });

        document.getElementById("btnLogout").addEventListener("click", logout);
    }

    /** Name and menu links for the login in this browser. */
    function showAccount() {
        const user = getUser();
        document.getElementById("navUserName").textContent = user?.name || "Account";
        document.getElementById("navAdminLink").hidden = !getRoles().includes("Admin");
        document.getElementById("navLoginLink").hidden = !user?.isGuest;
    }

    /**
     * Once per visit (and when the login is older than an hour) asks the API for a new login. This is how a new role
     * reaches the visitor, how a switched-off account is logged out, and how the admin sees the last visit.
     */
    async function renewLogin() {
        const token = localStorage.getItem(TOKEN_KEY);
        if (!token || window.location.pathname.toLowerCase().startsWith("/account/")) return;

        let ends = 0;
        try { ends = JSON.parse(atob(token.split(".")[1].replace(/-/g, "+").replace(/_/g, "/"))).exp * 1000; } catch { /* renew it */ }
        if (sessionStorage.getItem("sg_renewed") && ends > Date.now()) return;

        const renew = async () => {
            const refreshToken = localStorage.getItem(REFRESH_TOKEN_KEY);
            if (!refreshToken) return;
            let response;
            try {
                response = await fetch(apiBase + "authenticate/refresh-token", {
                    method: "POST",
                    headers: { "Content-Type": "application/json" },
                    body: JSON.stringify({ refreshToken })
                });
            }
            catch { return; }          // API not reachable: keep the login

            if (response.ok) {
                const data = await response.json();
                localStorage.setItem(TOKEN_KEY, data.token);
                localStorage.setItem(REFRESH_TOKEN_KEY, data.refreshToken);
                localStorage.setItem(USER_KEY, JSON.stringify({ id: data.id, name: data.name, email: data.email, phone: data.phone, isGuest: data.is_guest }));
                sessionStorage.setItem("sg_renewed", "1");
                showAccount();
            }
            else if (response.status === 401 && localStorage.getItem(REFRESH_TOKEN_KEY) === refreshToken) {
                [TOKEN_KEY, REFRESH_TOKEN_KEY, USER_KEY].forEach(key => localStorage.removeItem(key));
                window.location.replace("/account/login?returnUrl=" + encodeURIComponent(window.location.pathname + window.location.search));
            }
        };
        // One tab at a time: a refresh token works only once.
        if (navigator.locks) await navigator.locks.request("sg_renew", renew); else await renew();
    }

    /** Revokes the refresh token on the server, clears the browser and goes home. */
    function logout() {
        const token = localStorage.getItem(TOKEN_KEY);
        const refreshToken = localStorage.getItem(REFRESH_TOKEN_KEY);
        localStorage.removeItem(TOKEN_KEY);
        localStorage.removeItem(REFRESH_TOKEN_KEY);
        localStorage.removeItem(USER_KEY);

        if (!token || !refreshToken) {
            window.location.href = "/";
            return;
        }

        fetch(apiBase + "authenticate/revoke-token", {
            method: "POST",
            headers: { "Content-Type": "application/json", "Authorization": "Bearer " + token },
            body: JSON.stringify({ refreshToken })
        }).catch(() => { }).finally(() => { window.location.href = "/"; });
    }

    function showStoredMessage() {
        // Set by route-guard.js when someone opens the admin panel without access.
        const msg = sessionStorage.getItem("unauthorized_msg");
        if (msg) {
            toast(msg, "error");
            sessionStorage.removeItem("unauthorized_msg");
        }
    }

    document.addEventListener("DOMContentLoaded", () => {
        initLanguage();
        initTheme();
        initMobileMenu();
        initAccount();
        renewLogin();
        showStoredMessage();
    });

    return { toast, getUser, logout };
})();
