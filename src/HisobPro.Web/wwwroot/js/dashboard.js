(() => {
    const $ = id => document.getElementById(id);
    const palette = ["#12a895", "#3679d4", "#f1a444", "#7659ce", "#e16f86", "#79a8b1"];
    const money = (amount, currency) => `${Number(amount).toLocaleString("ru-RU", { maximumFractionDigits: 0 })} ${currency}`;
    const show = (id, visible) => $(id).classList.toggle("hidden", !visible);
    async function get(url) {
        const response = await fetch(url, { credentials: "same-origin" });
        const body = await response.json().catch(() => null);
        if (!response.ok) throw Object.assign(new Error(body?.error || `Ошибка загрузки (${response.status}).`), { status: response.status });
        return body;
    }
    function drawTrend(days) {
        const svg = $("dashboardChart"), width = 900, height = 290, left = 48, right = 12, top = 14, bottom = 30;
        const max = Math.max(1, ...days.flatMap(day => [day.sales, day.purchases, day.expenses])) * 1.12;
        const x = index => left + index * (width - left - right) / Math.max(1, days.length - 1);
        const y = value => height - bottom - value / max * (height - top - bottom);
        const path = key => days.map((day, index) => `${index ? "L" : "M"}${x(index).toFixed(1)},${y(day[key]).toFixed(1)}`).join(" ");
        const labels = [0, 7, 14, 21, 29].map(index => `<text x="${x(index)}" y="280" text-anchor="middle">${new Date(`${days[index].date}T00:00:00`).toLocaleDateString("ru-RU", { day: "2-digit", month: "short" })}</text>`).join("");
        const grid = [0, 1, 2, 3].map(index => { const gy = top + index * (height - top - bottom) / 3; return `<line x1="${left}" y1="${gy}" x2="${width - right}" y2="${gy}"/><text x="${left - 8}" y="${gy + 4}" text-anchor="end">${Math.round(max * (3 - index) / 3).toLocaleString("ru-RU")}</text>`; }).join("");
        svg.innerHTML = `<g class="chart-grid">${grid}${labels}</g><path class="chart-line sales-line" d="${path("sales")}"/><path class="chart-line purchase-line" d="${path("purchases")}"/><path class="chart-line expense-line" d="${path("expenses")}"/>`;
    }
    function renderBars(container, items, label, value, currency) {
        container.replaceChildren();
        if (!items.length) { const empty = document.createElement("p"); empty.className = "muted analytics-empty"; empty.textContent = "За выбранный период операций нет."; container.append(empty); return; }
        const max = Math.max(1, ...items.map(value));
        items.forEach((item, index) => {
            const row = document.createElement("div"); row.className = "dashboard-bar-row";
            const heading = document.createElement("div"); heading.className = "dashboard-bar-heading";
            const name = document.createElement("span"); name.textContent = label(item);
            const amount = document.createElement("strong"); amount.textContent = money(value(item), currency);
            const track = document.createElement("div"); track.className = "dashboard-bar-track";
            const bar = document.createElement("span"); bar.style.width = `${Math.max(2, value(item) / max * 100)}%`; bar.style.background = palette[index % palette.length]; track.append(bar);
            heading.append(name, amount); row.append(heading, track); container.append(row);
        });
    }
    function renderExpenses(categories, currency, total) {
        const donut = $("expenseDonut"), legend = $("expenseCategoryLegend");
        legend.replaceChildren(); $("expenseDonutTotal").textContent = money(total, currency);
        if (!categories.length || total <= 0) { donut.style.background = "conic-gradient(#e9edf2 0 100%)"; const empty = document.createElement("p"); empty.className = "muted analytics-empty"; empty.textContent = "Расходов пока нет."; legend.append(empty); return; }
        let cursor = 0;
        const ranges = categories.map((item, index) => { const start = cursor; cursor += item.amount / total * 100; return `${palette[index % palette.length]} ${start}% ${cursor}%`; });
        donut.style.background = `conic-gradient(${ranges.join(",")})`;
        categories.forEach((item, index) => {
            const row = document.createElement("div"); row.className = "dashboard-legend-row";
            const dot = document.createElement("i"); dot.style.background = palette[index % palette.length];
            const name = document.createElement("span"); name.textContent = item.name;
            const amount = document.createElement("strong"); amount.textContent = `${Math.round(item.amount / total * 100)}%`;
            row.append(dot, name, amount); legend.append(row);
        });
    }
    function renderLowStock(items) {
        const list = $("lowStockList"); list.replaceChildren();
        if (!items.length) { const empty = document.createElement("p"); empty.className = "muted analytics-empty"; empty.textContent = "Нет позиций ниже минимального остатка."; list.append(empty); return; }
        items.forEach(item => {
            const row = document.createElement("div"); row.className = "low-stock-row";
            const identity = document.createElement("div"); identity.className = "low-stock-identity";
            const name = document.createElement("strong"); name.textContent = item.name;
            const branch = document.createElement("small"); branch.textContent = item.branchName;
            const value = document.createElement("span"); value.textContent = `${Number(item.quantity).toLocaleString("ru-RU")} / ${Number(item.minimumStockLevel).toLocaleString("ru-RU")}`;
            identity.append(name, branch); row.append(identity, value); list.append(row);
        });
    }
    async function loadBusiness(id) {
        const data = await get(`/api/businesses/${id}/dashboard`);
        $("dashboardGreeting").textContent = data.businessName;
        $("dashSales").textContent = money(data.salesTotal, data.currencyCode);
        $("dashPurchases").textContent = money(data.purchasesTotal, data.currencyCode);
        $("dashExpenses").textContent = money(data.expensesTotal, data.currencyCode);
        $("dashResult").textContent = money(data.operatingResult, data.currencyCode);
        $("dashSalesCount").textContent = `${data.salesCount} завершённых продаж`;
        $("dashProducts").textContent = data.productsCount.toLocaleString("ru-RU");
        $("dashBranches").textContent = data.branchesCount.toLocaleString("ru-RU");
        $("dashEmployees").textContent = data.employeesCount.toLocaleString("ru-RU");
        $("dashLowStock").textContent = data.lowStockCount.toLocaleString("ru-RU");
        $("purchaseEstimateNote").textContent = data.purchasesNote;
        drawTrend(data.days);
        renderBars($("topProductsChart"), data.topProducts, item => item.name, item => item.revenue, data.currencyCode);
        renderExpenses(data.expensesByCategory, data.currencyCode, data.expensesTotal);
        renderBars($("branchRevenueChart"), data.revenueByBranch, item => item.name, item => item.revenue, data.currencyCode);
        renderLowStock(data.lowStockProducts);
        show("dashboardContent", true);
    }
    (async () => {
        try {
            const businesses = await get("/api/businesses");
            if (!businesses.length) { show("dashboardEmpty", true); return; }
            const select = $("dashboardBusiness"); businesses.forEach(business => select.add(new Option(business.name, business.id)));
            await loadBusiness(businesses[0].id);
            select.addEventListener("change", () => loadBusiness(select.value).catch(error => $("dashboardMessage").textContent =
                error.status === 403 ? "Для просмотра сводки нужны права руководителя или бухгалтера." : error.message));
        } catch (error) {
            if (error.status === 401) show("dashboardLogin", true);
            else $("dashboardMessage").textContent = error.status === 403 ? "Для просмотра сводки нужны права руководителя или бухгалтера." : error.message;
        }
    })();
    $("lowStockMetric").addEventListener("click", () => {
        const panel = $("lowStockPanel");
        panel.scrollIntoView({ behavior: "smooth", block: "center" });
        panel.focus({ preventScroll: true });
        panel.classList.add("is-highlighted");
        setTimeout(() => panel.classList.remove("is-highlighted"), 1500);
    });
})();
