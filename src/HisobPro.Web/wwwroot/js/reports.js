(() => {
    const $ = id => document.getElementById(id);
    const state = { businesses: [], businessId: "", branchId: "", currency: "TJS", last: null };
    const today = new Date().toISOString().slice(0, 10);
    const money = value => `${Number(value).toLocaleString("ru-RU", { minimumFractionDigits: 2, maximumFractionDigits: 2 })} ${state.currency}`;
    function message(text, error = false) { $("reportMessage").textContent = text || ""; $("reportMessage").classList.toggle("error", error); }
    async function api(url) {
        const response = await fetch(url, { credentials: "same-origin" });
        const data = await response.json().catch(() => null);
        if (!response.ok) throw Object.assign(new Error(data?.error || data?.title || `Ошибка запроса (${response.status}).`), { status: response.status });
        return data;
    }
    async function selectBusiness(id) {
        state.businessId = id;
        const business = state.businesses.find(x => x.id === id);
        state.currency = business?.currencyCode || "TJS";
        const branches = await api(`/api/businesses/${id}/branches`);
        const select = $("reportBranch");
        select.replaceChildren();
        if (business?.role !== 2) select.add(new Option("Все филиалы", ""));
        branches.forEach(branch => select.add(new Option(branch.name, branch.id)));
        state.branchId = select.value;
    }
    function draw(days) {
        const svg = $("reportChart"), width = 900, height = 280, left = 48, right = 10, top = 14, bottom = 32;
        const max = Math.max(1, ...days.flatMap(day => [day.sales, day.purchases])) * 1.12;
        const x = index => left + index * (width - left - right) / Math.max(1, days.length - 1);
        const y = amount => height - bottom - amount / max * (height - top - bottom);
        const path = key => days.map((day, index) => `${index ? "L" : "M"}${x(index).toFixed(1)},${y(day[key]).toFixed(1)}`).join(" ");
        const step = Math.max(1, Math.floor(days.length / 5));
        const labels = days.filter((_, index) => index % step === 0 || index === days.length - 1).map(day => {
            const index = days.indexOf(day);
            return `<text x="${x(index)}" y="272" text-anchor="middle">${new Date(`${day.date}T00:00:00`).toLocaleDateString("ru-RU", { day: "2-digit", month: "short" })}</text>`;
        }).join("");
        const grid = [0, 1, 2, 3].map(index => {
            const gy = top + index * (height - top - bottom) / 3;
            return `<line x1="${left}" y1="${gy}" x2="${width - right}" y2="${gy}"/><text x="${left - 8}" y="${gy + 4}" text-anchor="end">${Math.round(max * (3 - index) / 3).toLocaleString("ru-RU")}</text>`;
        }).join("");
        svg.innerHTML = `<g class="chart-grid">${grid}${labels}</g><path class="chart-line sales-line" d="${path("sales")}"/><path class="chart-line purchase-line" d="${path("purchases")}"/>`;
    }
    function render(data) {
        state.last = data;
        $("reportSales").textContent = money(data.sales);
        $("reportPurchases").textContent = money(data.purchases);
        $("reportExpenses").textContent = money(data.expenses);
        $("reportStockValue").textContent = money(data.stockValue);
        $("reportSaleCount").textContent = `${data.saleCount} завершённых продаж`;
        $("reportStockQuantity").textContent = `${Number(data.stockQuantity).toLocaleString("ru-RU")} единиц на складе`;
        $("reportPeriodLabel").textContent = `${data.from} — ${data.to}`;
        $("reportValuationNote").textContent = data.valuationNote;
        draw(data.days);
        const rows = $("reportStockRows"); rows.replaceChildren();
        for (const item of data.stock) {
            const tr = document.createElement("tr");
            for (const value of [item.name, item.sku, Number(item.quantity).toLocaleString("ru-RU"), money(item.unitCost), money(item.quantity * item.unitCost)]) {
                const td = document.createElement("td"); td.textContent = value; tr.append(td);
            }
            rows.append(tr);
        }
        if (!data.stock.length) { const tr = document.createElement("tr"), td = document.createElement("td"); td.colSpan = 5; td.textContent = "За этим выбором нет остатков товаров."; tr.append(td); rows.append(tr); }
        $("reportContent").classList.remove("hidden");
    }
    async function run() {
        if (!state.businessId) return;
        const query = new URLSearchParams({ from: $("reportFrom").value, to: $("reportTo").value });
        if (state.branchId) query.set("branchId", state.branchId);
        message("Формируем отчёт…");
        try { render(await api(`/api/businesses/${state.businessId}/reports/overview?${query}`)); message(""); }
        catch (error) { message(error.message, true); }
    }
    async function initialize() {
        $("reportTo").value = today;
        $("reportFrom").value = new Date(Date.now() - 29 * 86400000).toISOString().slice(0, 10);
        try {
            state.businesses = await api("/api/businesses");
            if (!state.businesses.length) { message("Создайте бизнес в разделе «Касса и продажи», чтобы сформировать отчёт."); return; }
            state.businesses.forEach(business => $("reportBusiness").add(new Option(business.name, business.id)));
            await selectBusiness(state.businesses[0].id); await run();
        } catch (error) { if (error.status === 401) $("reportLogin").classList.remove("hidden"); else message(error.message, true); }
    }
    $("reportBusiness").addEventListener("change", async event => { try { await selectBusiness(event.target.value); await run(); } catch (error) { message(error.message, true); } });
    $("reportBranch").addEventListener("change", event => { state.branchId = event.target.value; run(); });
    $("runReport").addEventListener("click", run);
    $("exportReport").addEventListener("click", () => {
        if (!state.last) { message("Сначала сформируйте отчёт.", true); return; }
        const rows = [["Показатель", "Значение"], ["Бизнес", state.last.businessName], ["Период", `${state.last.from} - ${state.last.to}`], ["Продажи", state.last.sales], ["Закупки", state.last.purchases], ["Расходы", state.last.expenses], ["Количество продаж", state.last.saleCount], ["Остатки, единиц", state.last.stockQuantity], ["Стоимость остатков", state.last.stockValue], [], ["Товар", "SKU", "Остаток", "Закупочная цена", "Стоимость"]];
        for (const product of state.last.stock) rows.push([product.name, product.sku, product.quantity, product.unitCost, product.quantity * product.unitCost]);
        const csv = "\uFEFF" + rows.map(row => row.map(value => `"${String(value ?? "").replaceAll('"', '""')}"`).join(";")).join("\r\n");
        const link = document.createElement("a"); link.href = URL.createObjectURL(new Blob([csv], { type: "text/csv;charset=utf-8" })); link.download = `HisobPro-report-${state.last.from}-${state.last.to}.csv`; link.click(); URL.revokeObjectURL(link.href);
    });
    initialize();
})();
