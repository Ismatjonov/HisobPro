(() => {
    const $ = id => document.getElementById(id);
    const state = { businesses: [], businessId: "", branchId: "", currency: "TJS", data: null };
    const today = new Date().toISOString().slice(0, 10);
    const money = value => `${Number(value).toLocaleString("ru-RU", { minimumFractionDigits: 2, maximumFractionDigits: 2 })} ${state.currency}`;
    function message(text, error = false) { $("cashflowMessage").textContent = text || ""; $("cashflowMessage").classList.toggle("error", error); $("cashflowMessage").classList.toggle("success", Boolean(text) && !error); }
    async function api(url, options = {}) { const response = await fetch(url, { credentials: "same-origin", ...options, headers: { ...(options.body ? { "Content-Type": "application/json" } : {}), ...(options.headers || {}) } }); const data = response.status === 204 ? null : await response.json().catch(() => null); if (!response.ok) throw Object.assign(new Error(data?.error || data?.title || `Ошибка запроса (${response.status}).`), { status: response.status }); return data; }
    async function selectBusiness(id) { state.businessId = id; const business = state.businesses.find(x => x.id === id); state.currency = business?.currencyCode || "TJS"; const branches = await api(`/api/businesses/${id}/branches`); const select = $("cashflowBranch"); select.replaceChildren(); if (business?.role !== 2) select.add(new Option("Все филиалы", "")); branches.forEach(branch => select.add(new Option(branch.name, branch.id))); state.branchId = select.value; }
    function render(data) {
        state.data = data; $("cashflowIncoming").textContent = money(data.incoming); $("cashflowOutgoing").textContent = money(data.outgoing);
        $("cashflowBalanceTotal").textContent = money(data.totalBalance);
        $("cashflowBalanceBank").textContent = money(data.bankBalance);
        $("cashflowBalanceCash").textContent = money(data.cashBalance);
        const due = data.unpaidPurchases.reduce((sum, item) => sum + item.total - item.paid, 0);
        $("cashflowDue").textContent = money(due); $("cashflowDueCount").textContent = `${data.unpaidPurchases.length} закупок ожидают оплату`;
        const salesDue = data.unpaidSales.reduce((sum, item) => sum + item.total - item.paid, 0);
        $("cashflowSalesDue").textContent = money(salesDue); $("cashflowSalesDueCount").textContent = `${data.unpaidSales.length} продаж ожидают оплату`;
        const sale = $("cashflowSale"), oldSaleId = sale.value; sale.replaceChildren();
        for (const item of data.unpaidSales) { const remaining = item.total - item.paid; const option = new Option(`${item.receiptNumber} · осталось ${money(remaining)}`, item.id); option.dataset.remaining = remaining; sale.add(option); }
        if (!data.unpaidSales.length) sale.add(new Option("Нет продаж к получению", ""));
        if ([...sale.options].some(x => x.value === oldSaleId)) sale.value = oldSaleId;
        $("cashflowSaleAmount").value = Number(sale.selectedOptions[0]?.dataset.remaining || 0).toFixed(2);
        $("cashflowReceiveButton").disabled = !data.unpaidSales.length;
        const purchase = $("cashflowPurchase"), oldId = purchase.value; purchase.replaceChildren();
        for (const item of data.unpaidPurchases) { const remaining = item.total - item.paid; const label = `${item.invoiceNumber || item.supplierName || "Закупка"} · осталось ${money(remaining)}`; const option = new Option(label, item.id); option.dataset.remaining = remaining; purchase.add(option); }
        if (!data.unpaidPurchases.length) purchase.add(new Option("Нет закупок к оплате", ""));
        if ([...purchase.options].some(x => x.value === oldId)) purchase.value = oldId;
        $("cashflowAmount").value = Number(purchase.selectedOptions[0]?.dataset.remaining || 0).toFixed(2);
        $("cashflowPayButton").disabled = !data.unpaidPurchases.length;
        const rows = $("cashflowRows"); rows.replaceChildren();
        const method = { Cash: "Наличные", Bank: "Банк", Card: "Банк / карта", Transfer: "Перевод" };
        for (const item of data.entries) {
            const tr = document.createElement("tr");
            const date = new Date(item.date);
            const isOpening = item.direction === "Opening";
            const isIncoming = item.direction === "Incoming" || isOpening;
            const operationLabel = isOpening ? "Начальный остаток" : isIncoming ? "Поступление" : "Выплата";
            const values = [date.toLocaleDateString("ru-RU"), operationLabel, `${item.sourceType} · ${item.sourceReference}`, method[item.method] || item.method, `${isIncoming ? "+" : "−"}${money(item.amount)}`];
            values.forEach((value, index) => {
                const td = document.createElement("td");
                td.textContent = value;
                if (index === 0) { td.className = "cashflow-date"; td.title = date.toLocaleString("ru-RU"); td.textContent = `${values[0]} · ${date.toLocaleTimeString("ru-RU", { hour: "2-digit", minute: "2-digit" })}`; }
                if (index === 1) { td.className = `cashflow-operation ${isIncoming ? "is-incoming" : "is-outgoing"}`; }
                if (index === 2) { td.className = "cashflow-reference"; }
                if (index === 3) { td.className = "cashflow-method-cell"; }
                if (index === 4) { td.className = `cashflow-amount ${isIncoming ? "cashflow-positive" : "cashflow-negative"}`; }
                tr.append(td);
            });
            rows.append(tr);
        }
        if (!data.entries.length) { const tr = document.createElement("tr"), td = document.createElement("td"); td.colSpan = 5; td.textContent = "За период операций нет."; tr.append(td); rows.append(tr); }
        $("cashflowRowsCount").textContent = `${data.entries.length} операций`; $("cashflowContent").classList.remove("hidden");
    }
    async function refresh() { if (!state.businessId) return; const query = new URLSearchParams({ from: $("cashflowFrom").value, to: $("cashflowTo").value }); if (state.branchId) query.set("branchId", state.branchId); message("Обновляем операции…"); try { render(await api(`/api/businesses/${state.businessId}/cashflow?${query}`)); message(""); } catch (error) { message(error.message, true); } }
    async function initialize() { $("cashflowTo").value = today; $("cashflowFrom").value = new Date(Date.now() - 29 * 86400000).toISOString().slice(0, 10); try { state.businesses = await api("/api/businesses"); if (!state.businesses.length) { message("Сначала создайте бизнес в разделе «Продажи и покупки»."); return; } state.businesses.forEach(business => $("cashflowBusiness").add(new Option(business.name, business.id))); await selectBusiness(state.businesses[0].id); await refresh(); } catch (error) { if (error.status === 401) $("cashflowLogin").classList.remove("hidden"); else message(error.message, true); } }
    $("cashflowBusiness").addEventListener("change", async event => { try { await selectBusiness(event.target.value); await refresh(); } catch (error) { message(error.message, true); } });
    $("cashflowBranch").addEventListener("change", event => { state.branchId = event.target.value; refresh(); }); $("refreshCashflow").addEventListener("click", refresh); $("cashflowPurchase").addEventListener("change", event => { $("cashflowAmount").value = Number(event.target.selectedOptions[0]?.dataset.remaining || 0).toFixed(2); }); $("cashflowSale").addEventListener("change", event => { $("cashflowSaleAmount").value = Number(event.target.selectedOptions[0]?.dataset.remaining || 0).toFixed(2); });
    function validateAmount(selectId, amountId) {
        const selected = $(selectId).selectedOptions[0];
        const amount = Number($(amountId).value);
        const remaining = Number(selected?.dataset.remaining || 0);
        if (!selected?.value) { message("Сначала выберите неоплаченную операцию.", true); $(selectId).focus(); return false; }
        if (!Number.isFinite(amount) || amount <= 0 || Math.round(amount * 100) !== amount * 100) { message("Введите сумму больше нуля, максимум с двумя знаками после запятой.", true); $(amountId).focus(); return false; }
        if (amount > remaining) { message(`Сумма больше остатка ${money(remaining)}.`, true); $(amountId).focus(); return false; }
        return true;
    }
    $("salePaymentForm").addEventListener("submit", async event => { event.preventDefault(); if (!validateAmount("cashflowSale", "cashflowSaleAmount")) return; const button = $("cashflowReceiveButton"); button.disabled = true; try { await api(`/api/businesses/${state.businessId}/cashflow/sales/${$("cashflowSale").value}/payments`, { method: "POST", body: JSON.stringify({ amount: Number($("cashflowSaleAmount").value), method: $("cashflowSaleMethod").value }) }); message("Поступление по продаже сохранено."); await refresh(); } catch (error) { message(error.message, true); button.disabled = false; } });
    $("purchasePaymentForm").addEventListener("submit", async event => { event.preventDefault(); if (!validateAmount("cashflowPurchase", "cashflowAmount")) return; const button = $("cashflowPayButton"); button.disabled = true; try { await api(`/api/businesses/${state.businessId}/cashflow/purchases/${$("cashflowPurchase").value}/payments`, { method: "POST", body: JSON.stringify({ amount: Number($("cashflowAmount").value), method: $("cashflowMethod").value }) }); message("Оплата закупки сохранена."); await refresh(); } catch (error) { message(error.message, true); button.disabled = false; } });
    initialize();
})();
