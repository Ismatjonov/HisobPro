(() => {
    const toggle = document.getElementById("sidebarToggle");
    const backdrop = document.getElementById("sidebarBackdrop");
    if (!toggle || !backdrop) return;

    function setOpen(open) {
        document.body.classList.toggle("sidebar-open", open);
        toggle.setAttribute("aria-expanded", String(open));
        toggle.setAttribute("aria-label", open ? "Закрыть меню" : "Открыть меню");
    }

    toggle.addEventListener("click", () => setOpen(toggle.getAttribute("aria-expanded") !== "true"));
    backdrop.addEventListener("click", () => setOpen(false));
    document.querySelectorAll(".app-nav-link").forEach(link => link.addEventListener("click", () => setOpen(false)));
    document.addEventListener("keydown", event => {
        if (event.key === "Escape") setOpen(false);
    });
    window.matchMedia("(min-width: 821px)").addEventListener("change", event => {
        if (event.matches) setOpen(false);
    });
    fetch("/api/auth/profile", { credentials: "same-origin" }).then(response => response.ok ? response.json() : null).then(profile => {
        if (!profile) return;
        const name = document.getElementById("headerProfileName");
        const avatar = document.getElementById("headerAvatar");
        if (name) name.textContent = profile.fullName || profile.email || "Профиль";
        if (avatar) avatar.textContent = (profile.fullName || profile.email || "HP").trim().split(/\s+/).slice(0, 2).map(x => x[0]).join("").toUpperCase();
    }).catch(() => {});
})();
