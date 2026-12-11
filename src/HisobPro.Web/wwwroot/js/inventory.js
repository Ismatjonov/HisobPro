(() => {
    const state = { businesses: [], branches: [], members: [], products: [], businessId: "", branchId: "", currentRole: 0, permissions: null, stock: [] };
    const $ = id => document.getElementById(id);
    const typeNames = { 1: "Начальный остаток", 2: "Поступление", 3: "Продажа", 4: "Корректировка", 5: "Перемещение со склада", 6: "Перемещение на склад", 7: "Возврат продажи" };

    async function api(path, options = {}) {
        const headers = new Headers(options.headers || {});
        if (options.body) headers.set("Content-Type", "application/json");
        const response = await fetch(path, { credentials: "same-origin", ...options, headers });
        const type = response.headers.get("content-type") || "";
        const body = type.includes("application/json") ? await response.json() : null;
        if (!response.ok) {
            const error = new Error(body?.error || body?.detail || body?.title || `Ошибка запроса (${response.status}).`);
            error.status = response.status;
            throw error;
        }
        return body;
    }

    function showMessage(text, isError = false) {
        $("inventoryMessage").textContent = text || "";
        $("inventoryMessage").classList.toggle("error", isError);
        $("inventoryMessage").classList.toggle("success", !isError && Boolean(text));
    }

    function fillSelect(select, values, getId, getLabel, placeholder) {
        select.replaceChildren();
        if (placeholder) {
            const option = document.createElement("option");
            option.value = "";
            option.textContent = placeholder;
            select.append(option);
        }
        for (const value of values) {
            const option = document.createElement("option");
            option.value = getId(value);
            option.textContent = getLabel(value);
            select.append(option);
        }
    }

    async function initialize() {
        try {
            state.businesses = await api("/api/businesses");
            fillSelect($("inventoryBusiness"), state.businesses, x => x.id, x => x.name);
            if (!state.businesses.length) {
                showMessage("Нет доступных бизнесов. Создайте бизнес в кассе или попросите администратора пригласить вас.");
                return;
            }
            state.businessId = state.businesses[0].id;
            $("inventoryBusiness").value = state.businessId;
            state.currentRole = state.businesses[0].role;
            setAdminControls();
            await loadBranches();
        } catch (error) {
            showMessage(error.message, true);
            if (error.status === 401) $("inventoryLogin").classList.remove("hidden");
        }
    }

    async function loadBranches() {
        state.branches = await api(`/api/businesses/${state.businessId}/branches`);
        fillSelect($("inventoryBranch"), state.branches, x => x.id, x => `${x.name}${x.type === 3 ? " · Центральный склад" : x.type === 2 ? " · Склад" : " · Торговая точка"}`);
        fillSelect($("memberBranch"), state.branches, x => x.id, x => x.name);
        fillSelect($("deactivateBranch"), state.branches, x => x.id, x => x.name);
        if ([1, 3, 5].includes(state.currentRole)) {
            try {
                state.members = await api(`/api/businesses/${state.businessId}/members`);
                fillSelect($("memberUser"), state.members.filter(x => x.isActive), x => x.userId, x => `${x.fullName || x.email || x.userId} · ${x.role}`);
            } catch { state.members = []; }
        }
        if (!state.branches.length) {
            state.branchId = "";
            $("inventoryContent").classList.add("hidden");
            showMessage("Вам не назначен ни один филиал.", true);
            return;
        }
        state.branchId = state.branches[0].id;
        $("inventoryBranch").value = state.branchId;
        await loadBranchData();
    }

    async function loadBranchData() {
        if (!state.branchId) return;
        showMessage("Обновляем остатки…");
        try {
            const [products, stock, movements, permissions] = await Promise.all([
                api(`/api/businesses/${state.businessId}/products`),
                api(`/api/businesses/${state.businessId}/branches/${state.branchId}/inventory`),
                api(`/api/businesses/${state.businessId}/branches/${state.branchId}/inventory/movements`),
                api(`/api/businesses/${state.businessId}/branches/${state.branchId}/permissions`)
            ]);
            state.products = products;
            state.stock = stock;
            state.permissions = permissions;
            $("inventorySkuCount").textContent = products.length.toLocaleString("ru-RU");
            $("inventoryUnitCount").textContent = stock.reduce((sum, item) => sum + Number(item.quantity), 0).toLocaleString("ru-RU", { maximumFractionDigits: 3 });
            $("inventoryLowCount").textContent = products.filter(product => {
                const current = stock.find(item => item.productId === product.id);
                return Number(current?.quantity || 0) <= Number(product.minimumStockLevel || 0);
            }).length.toLocaleString("ru-RU");
            $("receiveForm").classList.toggle("hidden", !permissions.canManageInventory);
            $("adjustForm").classList.toggle("hidden", !permissions.canManageInventory);
            $("transferForm").classList.toggle("hidden", !permissions.canManageInventory);
            $("inventoryReadOnly").classList.toggle("hidden", permissions.canManageInventory);
            fillSelect($("receiveProduct"), products, x => x.id, x => `${x.name} · ${x.sku}`);
            fillSelect($("adjustProduct"), products, x => x.id, x => `${x.name} · ${x.sku}`);
            fillSelect($("transferProduct"), products, x => x.id, x => `${x.name} · ${x.sku}`);
            const targets = state.branches.filter(x => x.id !== state.branchId);
            fillSelect($("transferTarget"), targets, x => x.id, x => x.name, "Выберите филиал назначения");
            renderStock();
            renderMovements(movements, products);
            $("inventoryContent").classList.remove("hidden");
            showMessage("");
        } catch (error) {
            $("inventoryContent").classList.add("hidden");
            showMessage(error.message, true);
        }
    }

    function cell(row, value, className = "") {
        const td = document.createElement("td");
        td.textContent = value ?? "—";
        if (className) td.className = className;
        row.append(td);
    }

    function renderStock() {
        const rows = $("stockRows");
        rows.replaceChildren();
        const query = $("stockSearch").value.trim().toLocaleLowerCase("ru-RU");
        const visible = state.products.filter(product => {
            return !query || [product.name, product.sku, product.barcode].filter(Boolean)
                .some(value => value.toLocaleLowerCase("ru-RU").includes(query));
        });
        for (const item of visible) {
            const tr = document.createElement("tr");
            const stock = state.stock.find(x => x.productId === item.id) ||
                { quantity: 0, minimumStockLevel: item.minimumStockLevel, isLowStock: 0 <= item.minimumStockLevel };
            cell(tr, item.name);
            cell(tr, item.sku);
            cell(tr, item.barcode);
            cell(tr, String(stock.quantity));
            cell(tr, String(item.minimumStockLevel));
            cell(tr, stock.isLowStock ? "Низкий остаток" : "В наличии", stock.isLowStock ? "stock-low" : "stock-ok");
            rows.append(tr);
        }
        if (!visible.length) {
            const tr = document.createElement("tr");
            const td = document.createElement("td");
            td.colSpan = 6;
            td.className = "muted empty-cell";
            td.textContent = query ? "Совпадений не найдено." : "В этом филиале пока нет товаров на остатке.";
            tr.append(td);
            rows.append(tr);
        }
    }

    function renderMovements(movements, products) {
        const rows = $("movementRows");
        rows.replaceChildren();
        const names = new Map(products.map(x => [x.id, x.name]));
        for (const item of movements) {
            const tr = document.createElement("tr");
            cell(tr, new Date(item.createdAt).toLocaleString("ru-RU"));
            cell(tr, names.get(item.productId) || item.productId);
            cell(tr, typeNames[item.type] || "Операция");
            cell(tr, String(item.quantity));
            cell(tr, item.reference);
            rows.append(tr);
        }
        if (!movements.length) {
            const tr = document.createElement("tr");
            const td = document.createElement("td");
            td.colSpan = 5;
            td.className = "muted empty-cell";
            td.textContent = "Движений пока нет.";
            tr.append(td);
            rows.append(tr);
        }
    }

    $("inventoryBusiness").addEventListener("change", async event => {
        state.businessId = event.target.value;
        state.currentRole = state.businesses.find(x => x.id === state.businessId)?.role || 0;
        setAdminControls();
        try { await loadBranches(); } catch (error) { showMessage(error.message, true); }
    });
    $("inventoryBranch").addEventListener("change", async event => {
        state.branchId = event.target.value;
        await loadBranchData();
    });
    $("stockSearch").addEventListener("input", renderStock);

    $("receiveForm").addEventListener("submit", async event => {
        event.preventDefault();
        const form = event.currentTarget;
        try {
            await api(`/api/businesses/${state.businessId}/branches/${state.branchId}/inventory/receive`, {
                method: "POST",
                body: JSON.stringify({ productId: $("receiveProduct").value, quantity: Number($("receiveQuantity").value), reference: $("receiveReference").value.trim() })
            });
            form.reset();
            await loadBranchData();
            showMessage("Поступление записано.");
        } catch (error) { showMessage(error.message, true); }
    });

    $("adjustForm").addEventListener("submit", async event => {
        event.preventDefault();
        const form = event.currentTarget;
        const delta = Number($("adjustDelta").value);
        if (!delta) { showMessage("Изменение количества не должно быть равно нулю.", true); return; }
        try {
            await api(`/api/businesses/${state.businessId}/branches/${state.branchId}/inventory/adjust`, {
                method: "POST",
                body: JSON.stringify({ productId: $("adjustProduct").value, quantity: Math.abs(delta), delta, reference: $("adjustReference").value.trim() })
            });
            form.reset();
            await loadBranchData();
            showMessage("Корректировка записана.");
        } catch (error) { showMessage(error.message, true); }
    });

    $("transferForm").addEventListener("submit", async event => {
        event.preventDefault();
        const form = event.currentTarget;
        try {
            await api(`/api/businesses/${state.businessId}/branches/${state.branchId}/inventory/transfers`, {
                method: "POST",
                body: JSON.stringify({ productId: $("transferProduct").value, toBranchId: $("transferTarget").value, quantity: Number($("transferQuantity").value) })
            });
            form.reset();
            await loadBranchData();
            showMessage("Перемещение завершено и записано для обоих филиалов.");
        } catch (error) { showMessage(error.message, true); }
    });

    $("branchForm").addEventListener("submit", async event => {
        event.preventDefault();
        const form = event.currentTarget;
        try {
            await api(`/api/businesses/${state.businessId}/branches`, {
                method: "POST",
                body: JSON.stringify({
                    name: $("branchName").value.trim(),
                    type: Number($("branchType").value),
                    address: $("branchAddress").value.trim() || null,
                    phoneNumber: $("branchPhone").value.trim() || null
                })
            });
            form.reset();
            state.branches = await api(`/api/businesses/${state.businessId}/branches`);
            fillSelect($("inventoryBranch"), state.branches, x => x.id, x => `${x.name}${x.type === 3 ? " · Центральный склад" : x.type === 2 ? " · Склад" : " · Торговая точка"}`);
            fillSelect($("memberBranch"), state.branches, x => x.id, x => x.name);
            fillSelect($("deactivateBranch"), state.branches, x => x.id, x => x.name);
            $("inventoryBranch").value = state.branchId;
            await loadBranchData();
            showMessage("Филиал создан.");
        } catch (error) { showMessage(error.message, true); }
    });

    $("memberAssignForm").addEventListener("submit", async event => {
        event.preventDefault();
        try {
            await api(`/api/businesses/${state.businessId}/branches/${$("memberBranch").value}/members/${$("memberUser").value}`, {
                method: "PUT",
                body: JSON.stringify({ role: Number($("memberBranchRole").value) })
            });
            showMessage("Роль сотрудника в филиале обновлена.");
        } catch (error) { showMessage(error.message, true); }
    });

    $("deactivateBranchForm").addEventListener("submit", async event => {
        event.preventDefault();
        const branchId = $("deactivateBranch").value;
        const branch = state.branches.find(x => x.id === branchId);
        if (!branch || !window.confirm(`Деактивировать филиал «${branch.name}»? История останется доступна.`)) return;
        try {
            await api(`/api/businesses/${state.businessId}/branches/${branchId}`, { method: "DELETE" });
            state.branches = await api(`/api/businesses/${state.businessId}/branches`);
            fillSelect($("inventoryBranch"), state.branches, x => x.id, x => `${x.name}${x.type === 3 ? " · Центральный склад" : x.type === 2 ? " · Склад" : " · Торговая точка"}`);
            fillSelect($("memberBranch"), state.branches, x => x.id, x => x.name);
            fillSelect($("deactivateBranch"), state.branches, x => x.id, x => x.name);
            state.branchId = state.branches[0]?.id || "";
            if (!state.branchId) {
                $("inventoryContent").classList.add("hidden");
                showMessage("Активных филиалов не осталось. Историю можно открыть по ID деактивированного филиала.");
                return;
            }
            $("inventoryBranch").value = state.branchId;
            await loadBranchData();
            showMessage("Филиал деактивирован. Его записи сохранены.");
        } catch (error) { showMessage(error.message, true); }
    });

    function setAdminControls() {
        const role = state.currentRole;
        $("branchAdmin").classList.toggle("hidden", ![1, 3, 5].includes(role));
        $("branchForm").classList.toggle("hidden", ![1, 3].includes(role));
        $("memberAssignForm").classList.toggle("hidden", ![1, 3, 5].includes(role));
    }

    initialize();
})();

const lowEl = document.getElementById('inventoryLowCount');
lowEl.closest('.stat').classList.toggle('is-ok', Number(lowEl.textContent) === 0);

const isIn = Number(m.quantity) > 0;
`<td><span class="move-badge ${isIn ? 'move-badge--in' : 'move-badge--out'}">${typeName}</span></td>
 <td class="${isIn ? 'qty-in' : 'qty-out'}">${isIn ? '+' : ''}${m.quantity}</td>`
async function submitGuarded(form, action) {
    const btn = form.querySelector('button[type="submit"]');
    btn.disabled = true;
    const text = btn.textContent;
    btn.textContent = 'Сохранение…';
    try {
        await action();
        form.reset();                       // очищаем поля после успеха
        showMessage('Операция сохранена', 'success');
    } catch (e) {
        showMessage(e.message || 'Не удалось сохранить', 'error');
    } finally {
        btn.disabled = false;
        btn.textContent = text;
    }
}