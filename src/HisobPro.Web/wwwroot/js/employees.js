(() => {
    const $ = id => document.getElementById(id);
    const businessRoles = [[2, "Сотрудник"], [3, "Администратор"], [4, "Бухгалтер"], [5, "Менеджер"]];
    const branchRoles = [[1, "Руководитель филиала"], [2, "Кассир"], [3, "Кладовщик"], [4, "Оператор продаж"]];
    const state = { businesses: [], branches: [], businessId: "", canManage: false };
    const show = (id, yes) => $(id).classList.toggle("hidden", !yes);
    function message(text, error = false) { $("employeeMessage").textContent = text || ""; $("employeeMessage").classList.toggle("error", error); $("employeeMessage").classList.toggle("success", Boolean(text) && !error); }
    async function api(url, options = {}) {
        const response = await fetch(url, { credentials: "same-origin", ...options, headers: { ...(options.body ? { "Content-Type": "application/json" } : {}), ...(options.headers || {}) } });
        const data = response.status === 204 ? null : await response.json().catch(() => null);
        if (!response.ok) { const details = Array.isArray(data?.errors) ? data.errors.join(" ") : ""; throw Object.assign(new Error(data?.error || data?.title || details || `Ошибка запроса (${response.status}).`), { status: response.status }); }
        return data;
    }
    const roleName = role => businessRoles.find(([value]) => Number(value) === Number(role))?.[1] || "Сотрудник";

    async function saveBusinessRole(member, select) {
        select.disabled = true;
        try { await api(`/api/businesses/${state.businessId}/members/${member.userId}/role`, { method: "PUT", body: JSON.stringify({ role: Number(select.value) }) }); message("Роль в бизнесе обновлена."); await load(); }
        catch (error) { message(error.message, true); select.disabled = false; }
    }

    function buildEditor(member) {
        const row = document.createElement("tr"); row.className = "employee-access-row hidden";
        const cell = document.createElement("td"); cell.colSpan = 5;
        const panel = document.createElement("div"); panel.className = "employee-access-panel";
        const heading = document.createElement("div"); heading.className = "employee-access-heading";
        const title = document.createElement("strong"); title.textContent = `Доступы: ${member.fullName || member.email || "сотрудник"}`;
        const close = document.createElement("button"); close.type = "button"; close.className = "button quiet"; close.textContent = "Закрыть"; close.addEventListener("click", () => row.classList.add("hidden"));
        heading.append(title, close);

        const profile = document.createElement("form"); profile.className = "employee-inline-edit";
        const nameLabel = document.createElement("label"); nameLabel.textContent = "Имя и фамилия";
        const name = document.createElement("input"); name.maxLength = 160; name.required = true; name.value = member.fullName || ""; nameLabel.append(name);
        const roleLabel = document.createElement("label"); roleLabel.textContent = "Роль в бизнесе";
        const role = document.createElement("select"); businessRoles.forEach(([value, label]) => role.add(new Option(label, value))); role.value = member.role; roleLabel.append(role);
        const saveProfile = document.createElement("button"); saveProfile.type = "button"; saveProfile.className = "button primary"; saveProfile.textContent = "Сохранить данные";
        saveProfile.addEventListener("click", async () => {
            if (!name.value.trim()) { name.focus(); return; }
            saveProfile.disabled = true;
            try {
                if (name.value.trim() !== member.fullName) await api(`/api/businesses/${state.businessId}/members/${member.userId}`, { method: "PUT", body: JSON.stringify({ fullName: name.value.trim() }) });
                if (Number(role.value) !== Number(member.role)) await api(`/api/businesses/${state.businessId}/members/${member.userId}/role`, { method: "PUT", body: JSON.stringify({ role: Number(role.value) }) });
                message("Данные и роль сотрудника сохранены."); await load();
            } catch (error) { message(error.message, true); saveProfile.disabled = false; }
        });
        profile.append(nameLabel, roleLabel, saveProfile);

        const accessTitle = document.createElement("h4"); accessTitle.textContent = "Доступ по филиалам";
        const accessList = document.createElement("div"); accessList.className = "employee-branch-access-list";
        for (const branch of state.branches) {
            const current = member.branchAccess?.find(item => item.branchId === branch.id);
            const line = document.createElement("div"); line.className = "employee-branch-access";
            const branchName = document.createElement("strong"); branchName.textContent = branch.name;
            const select = document.createElement("select"); select.add(new Option("Нет доступа", ""));
            branchRoles.forEach(([value, label]) => select.add(new Option(label, value)));
            select.value = current?.isActive ? String(current.role) : "";
            const save = document.createElement("button"); save.type = "button"; save.className = "button secondary"; save.textContent = "Сохранить";
            save.addEventListener("click", async () => {
                const value = select.value;
                save.disabled = true;
                try {
                    if (value) await api(`/api/businesses/${state.businessId}/branches/${branch.id}/members/${member.userId}`, { method: "PUT", body: JSON.stringify({ role: Number(value) }) });
                    else if (current?.isActive) await api(`/api/businesses/${state.businessId}/branches/${branch.id}/members/${member.userId}`, { method: "DELETE" });
                    message(value ? `Доступ к филиалу «${branch.name}» сохранён.` : `Доступ к филиалу «${branch.name}» удалён.`);
                    await load();
                } catch (error) { message(error.message, true); save.disabled = false; }
            });
            line.append(branchName, select, save); accessList.append(line);
        }
        if (!state.branches.length) { const note = document.createElement("p"); note.className = "muted"; note.textContent = "У бизнеса пока нет активных филиалов."; accessList.append(note); }
        panel.append(heading, profile, accessTitle, accessList); cell.append(panel); row.append(cell);
        return row;
    }

    async function load() {
        const business = state.businesses.find(x => x.id === state.businessId);
        state.canManage = [1, 3].includes(business?.role);
        $("refreshInvite").classList.toggle("hidden", !state.canManage);
        $("employeeCreatePanel").classList.toggle("hidden", !state.canManage);
        state.branches = await api(`/api/businesses/${state.businessId}/branches`);
        const branchSelect = $("newEmployeeBranch"), previousBranch = branchSelect.value;
        branchSelect.replaceChildren(new Option("Без филиала", ""));
        state.branches.forEach(branch => branchSelect.add(new Option(branch.name, branch.id)));
        if ([...branchSelect.options].some(option => option.value === previousBranch)) branchSelect.value = previousBranch;
        const members = await api(`/api/businesses/${state.businessId}/members`);
        $("employeeSummary").textContent = `${members.filter(x => x.isActive).length} активных участников`;
        const rows = $("employeeRows"); rows.replaceChildren();
        for (const member of members) {
            const tr = document.createElement("tr");
            const identity = document.createElement("td"); identity.innerHTML = `<strong></strong><small></small>`; identity.querySelector("strong").textContent = member.fullName || "Имя не указано"; identity.querySelector("small").textContent = member.email || member.userId;
            const role = document.createElement("td"); role.textContent = roleName(member.role);
            const status = document.createElement("td"); status.innerHTML = `<span class="status-pill ${member.isActive ? "status-active" : "status-inactive"}">${member.isActive ? "Активен" : "Отключён"}</span>`;
            const date = document.createElement("td"); date.textContent = new Date(member.joinedAt).toLocaleDateString("ru-RU");
            const actions = document.createElement("td");
            if (state.canManage && member.role !== 1 && member.isActive) {
                const edit = document.createElement("button"); edit.className = "button quiet"; edit.type = "button"; edit.textContent = "Изменить";
                const editor = buildEditor(member); edit.addEventListener("click", () => editor.classList.toggle("hidden"));
                const deactivate = document.createElement("button"); deactivate.className = "button quiet employee-disable"; deactivate.type = "button"; deactivate.textContent = "Удалить";
                deactivate.title = "Отключить доступ сотрудника; историю операций сохраним.";
                deactivate.addEventListener("click", async () => { if (!window.confirm(`Отключить доступ для ${member.fullName || member.email}? История операций сохранится.`)) return; try { await api(`/api/businesses/${state.businessId}/members/${member.userId}`, { method: "DELETE" }); message("Доступ сотрудника отключён. История сохранена."); await load(); } catch (error) { message(error.message, true); } });
                actions.append(edit, deactivate); tr.append(identity, role, status, date, actions); rows.append(tr, editor);
            } else { tr.append(identity, role, status, date, actions); rows.append(tr); }
        }
        show("employeeContent", true);
    }
    async function initialize() {
        try {
            state.businesses = await api("/api/businesses");
            if (!state.businesses.length) { message("Сначала создайте бизнес в разделе «Продажи и покупки».", true); show("employeeContent", true); return; }
            const select = $("employeeBusiness"); state.businesses.forEach(item => select.add(new Option(item.name, item.id)));
            state.businessId = state.businesses[0].id; await load();
        } catch (error) { if (error.status === 401) show("employeeLogin", true); else message(error.message, true); }
    }
    $("employeeBusiness").addEventListener("change", async event => { state.businessId = event.target.value; try { await load(); } catch (error) { message(error.message, true); } });
    $("employeeCreateForm").addEventListener("submit", async event => {
        event.preventDefault(); const form = event.currentTarget; const button = form.querySelector('button[type="submit"]'); button.disabled = true;
        $("employeeCreateMessage").textContent = ""; $("employeeCreateMessage").classList.remove("error", "success");
        try {
            const created = await api(`/api/businesses/${state.businessId}/members`, { method: "POST", body: JSON.stringify({
                fullName: $("newEmployeeName").value.trim(), email: $("newEmployeeEmail").value.trim(), temporaryPassword: $("newEmployeePassword").value,
                role: Number($("newEmployeeRole").value), branchId: $("newEmployeeBranch").value || null, branchRole: Number($("newEmployeeBranchRole").value)
            }) });
            form.reset();
            $("employeeCreateMessage").textContent = created.emailConfirmationRequired ? "Сотрудник добавлен. Ссылка для подтверждения почты отправлена." : "Сотрудник добавлен. Он может войти с указанной почтой и временным паролем.";
            $("employeeCreateMessage").classList.add("success"); await load();
        } catch (error) { $("employeeCreateMessage").textContent = error.message; $("employeeCreateMessage").classList.add("error"); }
        finally { button.disabled = false; }
    });
    $("refreshInvite").addEventListener("click", async () => { try { const result = await api(`/api/businesses/${state.businessId}/invite-code`, { method: "POST" }); $("inviteCode").textContent = result.inviteCode; $("inviteExpires").textContent = `Действует до ${new Date(result.expiresAt).toLocaleString("ru-RU")}`; show("inviteResult", true); message(""); } catch (error) { message(error.message, true); } });
    $("copyInvite").addEventListener("click", async () => { try { await navigator.clipboard.writeText($("inviteCode").textContent); $("copyInvite").textContent = "Скопировано"; setTimeout(() => $("copyInvite").textContent = "Скопировать", 1600); } catch { message("Не удалось скопировать код. Выделите его и скопируйте вручную.", true); } });
    initialize();
})();
