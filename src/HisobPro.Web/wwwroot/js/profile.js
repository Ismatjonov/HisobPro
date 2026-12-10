(() => {
    const $ = id => document.getElementById(id);
    const message = (text, error = false) => { const node = $("profileMessage"); node.textContent = text; node.classList.toggle("error", error); node.classList.toggle("success", !error && Boolean(text)); };
    async function api(url, options = {}) {
        const response = await fetch(url, { credentials: "same-origin", ...options, headers: { ...(options.body ? { "Content-Type": "application/json" } : {}), ...(options.headers || {}) } });
        const data = response.status === 204 ? null : await response.json().catch(() => null);
        if (!response.ok) throw new Error(data?.error || data?.title || data?.errors && Object.values(data.errors).flat().join(" ") || `Ошибка запроса (${response.status}).`);
        return data;
    }
    function initials(name) { return (name || "HP").trim().split(/\s+/).slice(0, 2).map(x => x[0]).join("").toUpperCase(); }
    async function loadBusiness() {
        const item = await api(`/api/businesses/${$("profileBusiness").value}`);
        $("businessProfileName").value = item.name; $("businessProfilePhone").value = item.phoneNumber || "";
        $("businessProfileAddress").value = item.address || ""; $("businessProfileCurrency").value = item.currencyCode;
        const role = $("profileBusiness").selectedOptions[0]?.dataset.role;
        const canEdit = ["1", "3"].includes(role);
        $("businessProfileForm").querySelectorAll("input,select,button").forEach(x => x.disabled = !canEdit);
    }
    (async () => {
        try {
            const profile = await api("/api/auth/profile");
            $("profileName").value = profile.fullName; $("profileEmail").value = profile.email || ""; $("profileInitials").textContent = initials(profile.fullName);
            const businesses = await api("/api/businesses");
            const select = $("profileBusiness");
            businesses.forEach(b => { const option = new Option(`${b.name} · ${b.currencyCode}`, b.id); option.dataset.role = b.role; select.add(option); });
            $("saveBusinessProfile").disabled = !businesses.length;
            if (businesses.length) await loadBusiness(); else { $("businessProfileForm").classList.add("hidden"); message("Сначала создайте бизнес в разделе «Касса и продажи»."); }
        } catch (e) { message(e.message, true); }
    })();
    $("profileBusiness").addEventListener("change", () => loadBusiness().catch(e => message(e.message, true)));
    $("accountProfileForm").addEventListener("submit", async e => { e.preventDefault(); try { const p = await api("/api/auth/profile", { method: "PUT", body: JSON.stringify({ fullName: $("profileName").value.trim() }) }); $("profileInitials").textContent = initials(p.fullName); message("Профиль сохранён."); } catch (error) { message(error.message, true); } });
    $("profilePasswordForm").addEventListener("submit", async e => {
        e.preventDefault();
        const form = e.currentTarget;
        const newPassword = $("profileNewPassword").value;
        if (newPassword !== $("profileConfirmPassword").value) { message("Новые пароли не совпадают.", true); return; }
        try {
            await api("/api/auth/profile/change-password", { method: "POST", body: JSON.stringify({ currentPassword: $("profileCurrentPassword").value, newPassword }) });
            form.reset(); message("Пароль изменён.");
        } catch (error) { message(error.message, true); }
    });
    $("businessProfileForm").addEventListener("submit", async e => { e.preventDefault(); try { await api(`/api/businesses/${$("profileBusiness").value}`, { method: "PUT", body: JSON.stringify({ name: $("businessProfileName").value.trim(), currencyCode: $("businessProfileCurrency").value, address: $("businessProfileAddress").value.trim() || null, phoneNumber: $("businessProfilePhone").value.trim() || null }) }); $("profileBusiness").selectedOptions[0].textContent = `${$("businessProfileName").value.trim()} · ${$("businessProfileCurrency").value}`; message("Данные бизнеса сохранены."); } catch (error) { message(error.message, true); } });

    $("logoutBtn").addEventListener("click", () => {
        api("/api/auth/signout", { method: "POST" }).catch(() => {}).finally(() => { 
            window.open("/");
        });
    });
})();
