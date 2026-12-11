(() => {
    const state = { businesses: [], branches: [], businessId: "", branchId: "", role: 0, page: 1, pageSize: 20, total: 0, currency: "TJS" };
    const $ = id => document.getElementById(id);
    const today = new Date().toISOString().slice(0, 10);

    async function api(path, options = {}) {
        const headers = new Headers(options.headers || {});
        if (options.body) headers.set("Content-Type", "application/json");
        const response = await fetch(path, { credentials: "same-origin", ...options, headers });
        const type = response.headers.get("content-type") || "";
        const data = type.includes("application/json") ? await response.json() : null;
        if (!response.ok) {
            const error = new Error(data?.error || data?.detail || data?.title || `Ошибка запроса (${response.status}).`);
            error.status = response.status;
            throw error;
        }
        return data;
    }

    function message(text, error = false) {
        $("financeMessage").textContent = text || "";
        $("financeMessage").classList.toggle("success", !error && Boolean(text));
    }

    function url(path) {
        const query = new URLSearchParams({ from: $("financeFrom").value, to: $("financeTo").value });
        if (state.branchId) query.set("branchId", state.branchId);
        return `${path}?${query}`;
    }

    function money(value) {
        return `${Number(value).toLocaleString("ru-RU", { minimumFractionDigits: 2, maximumFractionDigits: 2 })} ${state.currency}`;
    }

    function renderFinanceCharts(summary) {
        const svg = $("financeTrendChart"), days = summary.daily, width = 800, height = 230, left = 44, right = 8, top = 12, bottom = 26;
        const max = Math.max(1, ...days.flatMap(item => [item.sales, item.expenses])) * 1.1;
        const x = index => left + index * (width - left - right) / Math.max(1, days.length - 1);
        const y = amount => height - bottom - amount / max * (height - top - bottom);
        const line = key => days.map((item, index) => `${index ? "L" : "M"}${x(index).toFixed(1)},${y(item[key]).toFixed(1)}`).join(" ");
        const grid = [0, 1, 2, 3].map(index => { const gy = top + index * (height - top - bottom) / 3; return `<line x1="${left}" y1="${gy}" x2="${width-right}" y2="${gy}"/><text x="${left-8}" y="${gy+4}" text-anchor="end">${Math.round(max * (3-index) / 3).toLocaleString("ru-RU")}</text>`; }).join("");
        svg.innerHTML = `<g class="chart-grid">${grid}</g><path class="chart-line sales-line" d="${line("sales")}"/><path class="chart-line expense-line" d="${line("expenses")}"/>`;
        const donut = $("financeExpenseDonut"), legend = $("financeExpenseLegend"), total = summary.recordedExpenses;
        $("financeExpenseDonutTotal").textContent = money(total); legend.replaceChildren();
        if (!summary.expensesByCategory.length || total <= 0) { donut.style.background = "conic-gradient(#e9edf2 0 100%)"; const empty = document.createElement("p"); empty.className = "muted"; empty.textContent = "Расходов в периоде нет."; legend.append(empty); return; }
        const colors = ["#12a895", "#3679d4", "#f1a444", "#7659ce", "#e16f86", "#79a8b1", "#78ad6d", "#8b8fa8"];
        let cursor = 0;
        const ranges = summary.expensesByCategory.map((item, index) => { const start = cursor; cursor += item.amount / total * 100; return `${colors[index % colors.length]} ${start}% ${cursor}%`; });
        donut.style.background = `conic-gradient(${ranges.join(",")})`;
        summary.expensesByCategory.forEach((item, index) => { const row = document.createElement("div"); row.className = "dashboard-legend-row"; const dot = document.createElement("i"); dot.style.background = colors[index % colors.length]; const name = document.createElement("span"); name.textContent = item.name; const amount = document.createElement("strong"); amount.textContent = money(item.amount); row.append(dot, name, amount); legend.append(row); });
    }

    async function initialize() {
        $("financeFrom").value = new Date(Date.now() - 29 * 86400000).toISOString().slice(0, 10);
        $("financeTo").value = today;
        $("expenseDate").value = today;
        try {
            state.businesses = await api("/api/businesses");
            if (!state.businesses.length) { message("Сначала создайте бизнес в POS или присоединитесь к существующему.", true); return; }
            const businessSelect = $("financeBusiness");
            for (const business of state.businesses) {
                const option = document.createElement("option"); option.value = business.id; option.textContent = business.name; businessSelect.append(option);
            }
            await selectBusiness(state.businesses[0].id);
            $("financeContent").classList.remove("hidden");
            await refresh();
        } catch (error) {
            if (error.status === 401) $("financeLogin").classList.remove("hidden");
            else message(error.message, true);
        }
    }

    async function selectBusiness(id) {
        state.businessId = id;
        const business = state.businesses.find(x => x.id === id);
        state.role = business?.role || 0;
        state.currency = business?.currencyCode || "TJS";
        state.branches = await api(`/api/businesses/${id}/branches`);
        const select = $("financeBranch"); select.replaceChildren();
        if ([1, 3, 4, 5].includes(state.role)) {
            const all = document.createElement("option"); all.value = ""; all.textContent = "Весь бизнес"; select.append(all);
        }
        for (const branch of state.branches) {
            const option = document.createElement("option"); option.value = branch.id;
            option.textContent = `${branch.name}${branch.type === 3 ? " · склад" : ""}`; select.append(option);
        }
        state.branchId = select.value;
        state.page = 1;
    }

    async function refresh() {
        if (!state.businessId) return;
        message("Загружаем финансовые данные…");
        try {
            const [summary, expenses] = await Promise.all([
                api(url(`/api/businesses/${state.businessId}/finance/summary`)),
                api(`${url(`/api/businesses/${state.businessId}/finance/expenses`)}&page=${state.page}&pageSize=${state.pageSize}`)
            ]);
            state.currency = summary.currencyCode;
            state.total = expenses.totalCount;
            $("financeRevenue").textContent = money(summary.salesRevenue);
            $("financeExpenses").textContent = money(summary.recordedExpenses);
            $("financeResult").textContent = money(summary.operatingResultBeforeCostOfGoodsAndTax);
            $("financeSalesCount").textContent = `${summary.completedSales} продаж`;
            $("financeAverageSale").textContent = money(summary.averageSaleAmount);
            $("financeExpenseShare").textContent = summary.expenseSharePercent == null ? "—" : `${Number(summary.expenseSharePercent).toLocaleString("ru-RU", { maximumFractionDigits: 1 })}%`;
            $("financeNote").textContent = summary.calculationNote;
            renderFinanceCharts(summary);
            renderExpenses(expenses.items);
            $("expenseCount").textContent = `${expenses.totalCount} записей`;
            $("expensePage").textContent = `${state.page} / ${Math.max(1, Math.ceil(state.total / state.pageSize))}`;
            $("expensePrevious").disabled = state.page <= 1;
            $("expenseNext").disabled = state.page * state.pageSize >= state.total;
            message("");
        } catch (error) { message(error.message, true); }
    }

    function renderExpenses(items) {
        const body = $("expenseRows"); body.replaceChildren();
        for (const expense of items) {
            const row = document.createElement("tr");
            const date = document.createElement("td"); date.textContent = expense.expenseDate;
            const detail = document.createElement("td"); detail.textContent = `${expense.category} · ${expense.description}`;
            const amount = document.createElement("td"); amount.textContent = money(expense.amount);
            const methodNames = { Cash: "Наличные", Card: "Банк / карта", Transfer: "Перевод" };
            const method = document.createElement("td"); method.textContent = methodNames[expense.paymentMethod] || expense.paymentMethod;
            const status = document.createElement("td"); status.textContent = expense.isVoided ? "Отменён" : "Активен";
            const action = document.createElement("td");
            if (!expense.isVoided) {
                const button = document.createElement("button"); button.type = "button"; button.className = "finance-button";
                button.textContent = "Отменить"; button.addEventListener("click", async () => {
                    button.disabled = true;
                    try { await api(`/api/businesses/${state.businessId}/finance/expenses/${expense.id}/void`, { method: "POST" }); await refresh(); }
                    catch (error) { message(error.message, true); button.disabled = false; }
                }); action.append(button);
            }
            row.append(date, detail, method, amount, status, action); body.append(row);
        }
        if (!items.length) { const row = document.createElement("tr"); const cell = document.createElement("td"); cell.colSpan = 6; cell.textContent = "За этот период расходов нет."; row.append(cell); body.append(row); }
    }

    $("financeBusiness").addEventListener("change", async event => { try { await selectBusiness(event.target.value); await refresh(); } catch (error) { message(error.message, true); } });
    $("financeBranch").addEventListener("change", event => { state.branchId = event.target.value; state.page = 1; refresh(); });
    $("refreshFinance").addEventListener("click", () => { state.page = 1; refresh(); });
    function dateInputValue(date) { return `${date.getUTCFullYear()}-${String(date.getUTCMonth() + 1).padStart(2, "0")}-${String(date.getUTCDate()).padStart(2, "0")}`; }
    document.querySelectorAll("[data-finance-days]").forEach(button => button.addEventListener("click", () => {
        const end = new Date(`${today}T00:00:00Z`); const start = new Date(end); start.setUTCDate(start.getUTCDate() - Number(button.dataset.financeDays) + 1);
        $("financeFrom").value = dateInputValue(start); $("financeTo").value = dateInputValue(end); state.page = 1; refresh();
    }));
    document.querySelector("[data-finance-month]").addEventListener("click", () => {
        const now = new Date(`${today}T00:00:00Z`); $("financeFrom").value = dateInputValue(new Date(Date.UTC(now.getUTCFullYear(), now.getUTCMonth(), 1))); $("financeTo").value = dateInputValue(now); state.page = 1; refresh();
    });
    $("expensePrevious").addEventListener("click", () => { if (state.page > 1) { state.page--; refresh(); } });
    $("expenseNext").addEventListener("click", () => { if (state.page * state.pageSize < state.total) { state.page++; refresh(); } });
    $("expenseForm").addEventListener("submit", async event => {
        event.preventDefault();
        const form = event.currentTarget;
        const button = form.querySelector("button[type=submit]"); button.disabled = true;
        try {
            await api(`/api/businesses/${state.businessId}/finance/expenses`, { method: "POST", body: JSON.stringify({
                branchId: state.branchId || null, category: $("expenseCategory").value.trim(), description: $("expenseDescription").value.trim(),
                amount: Number($("expenseAmount").value), expenseDate: $("expenseDate").value, paymentMethod: $("expensePaymentMethod").value
            }) });
            form.reset(); $("expenseDate").value = today;
            state.page = 1; await refresh(); message("Расход сохранён.");
        } catch (error) { message(error.message, true); }
        finally { button.disabled = false; }
    });
    initialize();
})();
