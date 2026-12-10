(() => {
    const $ = id => document.getElementById(id);
    const roles = { 2: "Сотрудник", 3: "Администратор", 4: "Бухгалтер", 5: "Менеджер" };
    const state = { businesses: [], businessId: "", canManage: false };
    const show = (id, yes) => $(id).classList.toggle("hidden", !yes);
    function message(text, error = false) { $("employeeMessage").textContent = text || ""; $("employeeMessage").classList.toggle("error", error); $("employeeMessage").classList.toggle("success", Boolean(text) && !error); }
    async function api(url, options = {}) { const response = await fetch(url, { credentials: "same-origin", ...options, headers: { ...(options.body ? { "Content-Type": "application/json" } : {}), ...(options.headers || {}) } }); const data = response.status === 204 ? null : await response.json().catch(() => null); if (!response.ok) { const details = Array.isArray(data?.errors) ? data.errors.join(" ") : ""; throw Object.assign(new Error(data?.error || data?.title || details || `Ошибка запроса (${response.status}).`), { status: response.status }); } return data; }
    async function load() {
        const business = state.businesses.find(x => x.id === state.businessId);
        state.canManage = [1, 3].includes(business?.role);
        $("refreshInvite").classList.toggle("hidden", !state.canManage);
        $("employeeCreatePanel").classList.toggle("hidden", !state.canManage);
        const branches = await api(`/api/businesses/${state.businessId}/branches`);
        const branchSelect = $("newEmployeeBranch"); const previousBranch = branchSelect.value;
        branchSelect.replaceChildren(new Option("Без филиала", ""));
        branches.forEach(branch => branchSelect.add(new Option(branch.name, branch.id)));
        if ([...branchSelect.options].some(option => option.value === previousBranch)) branchSelect.value = previousBranch;
        const members = await api(`/api/businesses/${state.businessId}/members`);
        $("employeeSummary").textContent = `${members.filter(x => x.isActive).length} активных участников`;
        const rows = $("employeeRows"); rows.replaceChildren();
        for (const member of members) {
            const tr = document.createElement("tr");
            const identity = document.createElement("td"); identity.innerHTML = `<strong></strong><small></small>`; identity.querySelector("strong").textContent = member.fullName || "Имя не указано"; identity.querySelector("small").textContent = member.email || member.userId; tr.append(identity);
            const roleCell = document.createElement("td");
            if (state.canManage && member.role !== 1 && member.isActive) { const select = document.createElement("select"); select.className = "employee-role"; for (const [value, name] of Object.entries(roles)) select.add(new Option(name, value)); select.value = member.role; select.addEventListener("change", async () => { try { await api(`/api/businesses/${state.businessId}/members/${member.userId}/role`, { method: "PUT", body: JSON.stringify({ role: Number(select.value) }) }); message("Роль сотрудника обновлена."); await load(); } catch (e) { message(e.message, true); } }); roleCell.append(select); }
            else roleCell.textContent = member.role === 1 ? "Владелец" : roles[member.role] || "Сотрудник";
            const status = document.createElement("td"); status.innerHTML = `<span class="status-pill ${member.isActive ? "status-active" : "status-inactive"}">${member.isActive ? "Активен" : "Отключён"}</span>`;
            const date = document.createElement("td"); date.textContent = new Date(member.joinedAt).toLocaleDateString("ru-RU");
            const actions = document.createElement("td");
            if (state.canManage && member.isActive && member.role !== 1) { const button = document.createElement("button"); button.className = "button quiet employee-disable"; button.type = "button"; button.textContent = "Отключить"; button.addEventListener("click", async () => { if (!window.confirm(`Отключить доступ для ${member.fullName || member.email}?`)) return; try { await api(`/api/businesses/${state.businessId}/members/${member.userId}`, { method: "DELETE" }); message("Доступ сотрудника отключён."); await load(); } catch (e) { message(e.message, true); } }); actions.append(button); }
            tr.append(roleCell, status, date, actions); rows.append(tr);
        }
        show("employeeContent", true);
    }
    async function initialize() { try { state.businesses = await api("/api/businesses"); if (!state.businesses.length) { message("Сначала создайте бизнес в разделе «Продажи и покупки».", true); show("employeeContent", true); return; } const select = $("employeeBusiness"); state.businesses.forEach(x => select.add(new Option(x.name, x.id))); state.businessId = state.businesses[0].id; await load(); } catch (e) { if (e.status === 401) show("employeeLogin", true); else message(e.message, true); } }
    $("employeeBusiness").addEventListener("change", async e => { state.businessId = e.target.value; try { await load(); } catch (error) { message(error.message, true); } });
    $("employeeCreateForm").addEventListener("submit", async event => {
        event.preventDefault();
        const form = event.currentTarget;
        const button = form.querySelector('button[type="submit"]'); button.disabled = true;
        $("employeeCreateMessage").textContent = "";
        $("employeeCreateMessage").classList.remove("error", "success");
        const branchId = $("newEmployeeBranch").value || null;
        try {
            const created = await api(`/api/businesses/${state.businessId}/members`, {
                method: "POST",
                body: JSON.stringify({
                    fullName: $("newEmployeeName").value.trim(),
                    email: $("newEmployeeEmail").value.trim(),
                    temporaryPassword: $("newEmployeePassword").value,
                    role: Number($("newEmployeeRole").value),
                    branchId,
                    branchRole: Number($("newEmployeeBranchRole").value)
                })
            });
            form.reset();
            $("newEmployeeBranch").value = "";
            $("employeeCreateMessage").textContent = created.emailConfirmationRequired
                ? "Сотрудник добавлен. Ссылка для подтверждения почты отправлена."
                : "Сотрудник добавлен. Он может войти с указанной почтой и временным паролем.";
            $("employeeCreateMessage").classList.add("success");
            await load();
        } catch (error) {
            $("employeeCreateMessage").textContent = error.message;
            $("employeeCreateMessage").classList.add("error");
        } finally { button.disabled = false; }
    });
    $("refreshInvite").addEventListener("click", async () => { try { const result = await api(`/api/businesses/${state.businessId}/invite-code`, { method: "POST" }); $("inviteCode").textContent = result.inviteCode; $("inviteExpires").textContent = `Действует до ${new Date(result.expiresAt).toLocaleString("ru-RU")}`; show("inviteResult", true); message(""); } catch (e) { message(e.message, true); } });
    $("copyInvite").addEventListener("click", async () => { try { await navigator.clipboard.writeText($("inviteCode").textContent); $("copyInvite").textContent = "Скопировано"; setTimeout(() => $("copyInvite").textContent = "Скопировать", 1600); } catch { message("Не удалось скопировать код. Выделите его и скопируйте вручную.", true); } });
    initialize();
})();
