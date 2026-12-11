(() => {
    const $ = id => document.getElementById(id);
    const today = new Date().toISOString().slice(0, 10);
    const presets = {
        custom: { title: "", x: "", xu: "", y: "", yu: "" },
        "price-demand": { title: "Влияние цены на спрос", x: "Цена", xu: "сомони", y: "Количество продаж", yu: "штук" },
        "inflation-buying": { title: "Влияние инфляции на покупательную способность", x: "Инфляция", xu: "%", y: "Покупательная способность", yu: "индекс" },
        "investment-profit": { title: "Закупки и операционная прибыль · оценка", x: "Стоимость закупок", xu: "TJS", y: "Операционная прибыль · оценка", yu: "TJS" },
        "salary-productivity": { title: "Влияние зарплаты на производительность", x: "Средняя зарплата", xu: "сомони", y: "Производительность", yu: "единиц" },
        "currency-cost": { title: "Влияние курса валют на стоимость товара", x: "Курс валюты", xu: "сомони за единицу", y: "Стоимость товара", yu: "сомони" }
    };
    const state = { businesses: [], products: [], businessId: "", rows: [], historyNote: "" };
    const num = value => Number(value).toLocaleString("ru-RU", { maximumFractionDigits: 3 });
    const safeNumber = value => Number.isFinite(Number(value)) ? Number(value) : null;

    function message(text, error = false) {
        $("econometricMessage").textContent = text || "";
        $("econometricMessage").classList.toggle("error", error);
        $("econometricMessage").classList.toggle("success", Boolean(text) && !error);
    }

    async function api(url, options = {}) {
        const headers = new Headers(options.headers || {});
        if (options.body) headers.set("Content-Type", "application/json");
        const response = await fetch(url, { credentials: "same-origin", ...options, headers });
        const data = await response.json().catch(() => null);
        if (!response.ok) throw Object.assign(new Error(data?.error || data?.title || `Ошибка запроса (${response.status}).`), { status: response.status });
        return data;
    }

    function storageKey() { return `hisobpro:economic-analysis:${state.businessId}`; }
    function formData() {
        return {
            preset: $("econPreset").value,
            title: $("econTitle").value,
            xName: $("econXName").value,
            xUnit: $("econXUnit").value,
            yName: $("econYName").value,
            yUnit: $("econYUnit").value,
            rows: state.rows,
            historyNote: state.historyNote,
            productId: $("econHistoryProduct").value
        };
    }

    function save() {
        if (!state.businessId) return;
        try { localStorage.setItem(storageKey(), JSON.stringify(formData())); }
        catch { message("Браузер не смог сохранить черновик. Освободите место в хранилище браузера или скачайте CSV.", true); }
    }

    function load(businessId) {
        state.businessId = businessId;
        const selectedBusiness = state.businesses.find(business => business.id === businessId);
        $("econDemoPanel").classList.toggle("hidden", ![1, 3].includes(selectedBusiness?.role));
        let saved = null;
        try { saved = JSON.parse(localStorage.getItem(storageKey()) || "null"); } catch { saved = null; }
        const preset = presets[saved?.preset] ? saved.preset : "custom";
        $("econPreset").value = preset;
        const defaults = presets[preset];
        $("econTitle").value = saved?.title ?? defaults.title;
        $("econXName").value = saved?.xName ?? defaults.x;
        $("econXUnit").value = saved?.xUnit ?? defaults.xu;
        $("econYName").value = saved?.yName ?? defaults.y;
        $("econYUnit").value = saved?.yUnit ?? defaults.yu;
        if (saved?.productId && [...$("econHistoryProduct").options].some(option => option.value === saved.productId))
            $("econHistoryProduct").value = saved.productId;
        state.historyNote = String(saved?.historyNote || "");
        $("econHistoryDataNote").textContent = state.historyNote;
        $("econHistoryDataNote").classList.toggle("hidden", !state.historyNote);
        state.rows = Array.isArray(saved?.rows) ? saved.rows.slice(0, 100).map(row => ({ period: String(row.period ?? ""), x: String(row.x ?? ""), y: String(row.y ?? "") })) : [];
        if (!state.rows.length) state.rows = Array.from({ length: 3 }, (_, index) => ({ period: "", x: "", y: "" }));
        updateHistoryControls();
        renderRows();
        calculate();
    }

    function updateHistoryControls() {
        const source = $("econPreset").value;
        const supported = source === "price-demand" || source === "investment-profit";
        $("econHistoryImport").classList.toggle("hidden", !supported);
        const isDemand = source === "price-demand";
        $("econHistoryProductWrap").classList.toggle("hidden", !isDemand);
        $("econHistoryDescription").textContent = isDemand
            ? "Средняя цена и проданное количество выбранного товара по месяцам, где были продажи."
            : "Стоимость закупок и оценка операционной прибыли по месяцам. Себестоимость оценивается по текущим закупочным ценам товаров.";
    }

    async function selectBusiness(businessId) {
        state.businessId = businessId;
        state.products = await api(`/api/businesses/${businessId}/products`);
        const select = $("econHistoryProduct");
        select.replaceChildren();
        if (!state.products.length) select.add(new Option("Сначала добавьте товары", ""));
        else state.products.forEach(product => select.add(new Option(`${product.name} · ${product.sku}`, product.id)));
        load(businessId);
    }

    function renderRows() {
        const body = $("econRows");
        body.replaceChildren();
        $("econXHeader").textContent = $("econXName").value.trim() || "Фактор X";
        $("econYHeader").textContent = $("econYName").value.trim() || "Показатель Y";
        state.rows.forEach((item, index) => {
            const tr = document.createElement("tr");
            const periodCell = document.createElement("td");
            const period = document.createElement("input"); period.type = "text"; period.maxLength = 50; period.placeholder = `Период ${index + 1}`; period.value = item.period; period.className = "econ-period-input"; period.setAttribute("aria-label", `Период строки ${index + 1}`);
            period.addEventListener("input", () => { item.period = period.value; save(); }); periodCell.append(period); tr.append(periodCell);
            for (const key of ["x", "y"]) {
                const td = document.createElement("td"), input = document.createElement("input");
                input.type = "number"; input.step = "any"; input.inputMode = "decimal"; input.value = item[key];
                input.setAttribute("aria-label", `${key === "x" ? $("econXName").value || "Фактор X" : $("econYName").value || "Показатель Y"}, строка ${index + 1}`);
                input.addEventListener("input", () => { item[key] = input.value; save(); calculate(); }); td.append(input); tr.append(td);
            }
            const actionCell = document.createElement("td"), remove = document.createElement("button");
            remove.type = "button"; remove.className = "econ-remove-row"; remove.textContent = "×"; remove.title = "Удалить наблюдение"; remove.setAttribute("aria-label", `Удалить строку ${index + 1}`);
            remove.addEventListener("click", () => { state.rows.splice(index, 1); if (!state.rows.length) state.rows.push({ period: "", x: "", y: "" }); renderRows(); save(); calculate(); });
            actionCell.append(remove); tr.append(actionCell); body.append(tr);
        });
        const complete = state.rows.filter(row => row.x !== "" && row.y !== "").length;
        $("econObservationCount").textContent = `${complete} ${complete === 1 ? "наблюдение" : complete > 1 && complete < 5 ? "наблюдения" : "наблюдений"}`;
    }

    function calculate() {
        const xName = $("econXName").value.trim() || "X", yName = $("econYName").value.trim() || "Y";
        const partial = state.rows.some(row => (row.x !== "" && row.y === "") || (row.x === "" && row.y !== ""));
        const pairs = state.rows.filter(row => row.x !== "" && row.y !== "").map(row => ({ x: safeNumber(row.x), y: safeNumber(row.y), period: row.period })).filter(row => row.x !== null && row.y !== null);
        $("econObservationCount").textContent = `${pairs.length} ${pairs.length === 1 ? "наблюдение" : pairs.length > 1 && pairs.length < 5 ? "наблюдения" : "наблюдений"}`;
        $("econResultTitle").textContent = $("econTitle").value.trim() || `${xName} и ${yName}`;
        if (partial) {
            setWaiting("Заполните X и Y в каждой начатой строке.");
            return;
        }
        if (pairs.length < 3) {
            setWaiting("Нужно не менее 3 полных пар наблюдений.");
            return;
        }
        const meanX = pairs.reduce((sum, row) => sum + row.x, 0) / pairs.length;
        const meanY = pairs.reduce((sum, row) => sum + row.y, 0) / pairs.length;
        const varianceX = pairs.reduce((sum, row) => sum + (row.x - meanX) ** 2, 0);
        const varianceY = pairs.reduce((sum, row) => sum + (row.y - meanY) ** 2, 0);
        if (varianceX === 0 || varianceY === 0) {
            setWaiting("Для расчёта нужно, чтобы значения обоих показателей менялись.");
            return;
        }
        const covariance = pairs.reduce((sum, row) => sum + (row.x - meanX) * (row.y - meanY), 0);
        const slope = covariance / varianceX;
        const intercept = meanY - slope * meanX;
        const correlation = covariance / Math.sqrt(varianceX * varianceY);
        const r2 = correlation * correlation;
        const elasticity = meanX > 0 && meanY > 0 ? slope * meanX / meanY : null;
        const xUnit = $("econXUnit").value.trim() || "единицу";
        const yUnit = $("econYUnit").value.trim();
        $("econCorrelation").textContent = num(correlation);
        $("econCorrelationText").textContent = Math.abs(correlation) < .3
            ? "Явного совместного движения почти не видно"
            : correlation > 0 ? `При большем X, Y ${strength} тоже выше` : `При большем X, Y ${strength} ниже`;
        $("econSlope").textContent = `${num(Math.abs(slope))}${yUnit ? ` ${yUnit}` : ""}`;
        $("econSlopeText").textContent = slope > 0 ? `В среднем выше на 1 ${xUnit}` : slope < 0 ? `В среднем ниже на 1 ${xUnit}` : "Средняя разница равна нулю";
        $("econR2").textContent = `${num(r2 * 100)}%`;
        $("econElasticity").textContent = elasticity === null ? "—" : `${num(elasticity * 100)}%`;
        $("econElasticityText").textContent = elasticity === null
            ? "Не рассчитывается при нулевом или отрицательном среднем значении"
            : `В среднем изменение Y связано с изменением X на ${num(elasticity * 100)}%`;
        $("econStatus").textContent = pairs.length < 8 ? `Предварительно · ${pairs.length} периодов` : `${pairs.length} периодов · расчёт готов`;
        $("econStatus").classList.add("is-ready");
        $("econStatus").classList.toggle("is-small-sample", pairs.length < 8);
        $("econPlainResult").classList.add("has-result");
        $("econEquation").textContent = `${yName} = ${num(intercept)} + (${num(slope)}) × ${xName}${$("econYUnit").value.trim() && $("econXUnit").value.trim() ? ` · единицы наклона: ${$("econYUnit").value.trim()} / ${$("econXUnit").value.trim()}` : ""}`;
        const relationship = Math.abs(correlation) < .3
            ? `По этим периодам не видно ясной прямой связи между «${xName}» и «${yName}». Это не исключает других, например сезонных или нелинейных, закономерностей.`
            : `В этих периодах при более высоких значениях «${xName}» значения «${yName}» обычно ${correlation > 0 ? "тоже были выше" : "были ниже"}. ${Math.abs(correlation) >= .7 ? "Это направление выражено достаточно ясно." : "При этом в данных есть заметные исключения."}`;
        const slopeText = slope === 0 ? "Линейная оценка не показывает средней разницы Y при изменении X." :
            `В этой выборке разница X в 1 ${xUnit} сопровождалась средней разницей Y примерно на ${num(Math.abs(slope))}${yUnit ? ` ${yUnit}` : ""} ${slope > 0 ? "больше" : "меньше"}.`;
        const sampleText = pairs.length < 8
            ? ` Сейчас только ${pairs.length} периодов: результат предварительный и может заметно измениться после добавления данных. Постарайтесь собрать хотя бы 8–12 периодов.`
            : ` Расчёт использует ${pairs.length} периодов.`;
        $("econPlainText").textContent = `${relationship} ${slopeText}`;
        $("econPlainCaveat").textContent = `${sampleText} Это не доказывает, что X вызвал изменение Y: могли повлиять реклама, сезон, наличие товара и другие причины.`;
        drawChart(pairs, slope, intercept);
    }

    function setWaiting(reason) {
        $("econCorrelation").textContent = "—"; $("econSlope").textContent = "—"; $("econR2").textContent = "—"; $("econElasticity").textContent = "—";
        $("econCorrelationText").textContent = reason; $("econSlopeText").textContent = "Средняя разница Y при разнице X в одну единицу";
        $("econElasticityText").textContent = "Считается, если оба показателя положительные";
        $("econStatus").textContent = "Ожидаются данные"; $("econStatus").classList.remove("is-ready", "is-small-sample");
        $("econPlainResult").classList.remove("has-result");
        $("econPlainText").textContent = reason;
        $("econPlainCaveat").textContent = "Для расчёта нужны хотя бы три полные пары значений за сопоставимые периоды. Для более устойчивого результата соберите 8–12 и более периодов.";
        $("econEquation").textContent = "Формула появится после ввода данных.";
        $("econChart").innerHTML = '<text class="econ-empty-chart" x="400" y="165" text-anchor="middle">Добавьте минимум три полные пары наблюдений</text>';
    }

    function drawChart(pairs, slope, intercept) {
        const svg = $("econChart"), width = 800, height = 330, pad = { left: 68, right: 24, top: 22, bottom: 50 };
        let minX = Math.min(...pairs.map(p => p.x)), maxX = Math.max(...pairs.map(p => p.x));
        let minY = Math.min(...pairs.map(p => p.y)), maxY = Math.max(...pairs.map(p => p.y));
        if (minX === maxX) { minX -= 1; maxX += 1; }
        if (minY === maxY) { minY -= 1; maxY += 1; }
        const spanX = maxX - minX, spanY = maxY - minY;
        minX -= spanX * .08; maxX += spanX * .08; minY -= spanY * .15; maxY += spanY * .15;
        const x = value => pad.left + (value - minX) / (maxX - minX) * (width - pad.left - pad.right);
        const y = value => height - pad.bottom - (value - minY) / (maxY - minY) * (height - pad.top - pad.bottom);
        const grid = Array.from({ length: 5 }, (_, index) => {
            const fraction = index / 4, gy = pad.top + fraction * (height - pad.top - pad.bottom), gx = pad.left + fraction * (width - pad.left - pad.right);
            const yValue = maxY - fraction * (maxY - minY), xValue = minX + fraction * (maxX - minX);
            return `<line x1="${pad.left}" y1="${gy}" x2="${width - pad.right}" y2="${gy}"/><line x1="${gx}" y1="${pad.top}" x2="${gx}" y2="${height - pad.bottom}"/><text x="${pad.left - 10}" y="${gy + 4}" text-anchor="end">${num(yValue)}</text><text x="${gx}" y="${height - pad.bottom + 18}" text-anchor="middle">${num(xValue)}</text>`;
        }).join("");
        const points = pairs.map(row => `<circle class="econ-chart-point" cx="${x(row.x)}" cy="${y(row.y)}" r="6"><title>${escapeXml(row.period || "Наблюдение")} · ${escapeXml($("econXName").value || "X")}: ${num(row.x)} · ${escapeXml($("econYName").value || "Y")}: ${num(row.y)}</title></circle>`).join("");
        const lineY1 = slope * minX + intercept, lineY2 = slope * maxX + intercept;
        const trend = `<line class="econ-chart-trend" x1="${x(minX)}" y1="${y(lineY1)}" x2="${x(maxX)}" y2="${y(lineY2)}"/>`;
        const xLabel = escapeXml(`${$("econXName").value.trim() || "X"}${$("econXUnit").value.trim() ? `, ${$("econXUnit").value.trim()}` : ""}`);
        const yLabel = escapeXml(`${$("econYName").value.trim() || "Y"}${$("econYUnit").value.trim() ? `, ${$("econYUnit").value.trim()}` : ""}`);
        svg.innerHTML = `<g class="econ-chart-grid">${grid}<text x="${(pad.left + width - pad.right) / 2}" y="${height - 10}" text-anchor="middle">${xLabel}</text><text transform="translate(17 ${(height + pad.top - pad.bottom) / 2}) rotate(-90)" text-anchor="middle">${yLabel}</text></g>${trend}${points}`;
    }

    function escapeXml(value) { return String(value).replaceAll("&", "&amp;").replaceAll("<", "&lt;").replaceAll(">", "&gt;").replaceAll('"', "&quot;").replaceAll("'", "&apos;"); }

    function setPreset(value) {
        const preset = presets[value] || presets.custom;
        $("econTitle").value = preset.title; $("econXName").value = preset.x; $("econXUnit").value = preset.xu;
        $("econYName").value = preset.y; $("econYUnit").value = preset.yu;
        state.historyNote = "";
        $("econHistoryDataNote").textContent = "";
        $("econHistoryDataNote").classList.add("hidden");
        updateHistoryControls(); renderRows(); calculate(); save();
    }

    async function importHistory() {
        const source = $("econPreset").value;
        if (source !== "price-demand" && source !== "investment-profit") return;
        if (!$("econHistoryFrom").value || !$("econHistoryTo").value) {
            message("Укажите обе даты периода.", true);
            return;
        }
        if (source === "price-demand" && !$("econHistoryProduct").value) {
            message("Выберите товар, чтобы загрузить историю цены и спроса.", true);
            return;
        }
        if (state.rows.some(row => row.x !== "" || row.y !== "") &&
            !window.confirm("Загрузить историю и заменить значения в текущей таблице?")) return;
        const button = $("econImportHistory");
        button.disabled = true;
        button.textContent = "Загружаем историю…";
        const query = new URLSearchParams({ source, from: $("econHistoryFrom").value, to: $("econHistoryTo").value });
        if (source === "price-demand") query.set("productId", $("econHistoryProduct").value);
        try {
            const data = await api(`/api/businesses/${state.businessId}/economic-analysis/history?${query}`);
            if (!data.rows?.length) {
                message("В выбранном периоде нет записанных операций для этого исследования.", true);
                return;
            }
            $("econTitle").value = data.title;
            $("econXName").value = data.xName;
            $("econXUnit").value = data.xUnit;
            $("econYName").value = data.yName;
            $("econYUnit").value = data.yUnit;
            state.rows = data.rows.map(row => ({ period: String(row.period).slice(0, 7), x: String(row.x), y: String(row.y) }));
            state.historyNote = data.note;
            $("econHistoryDataNote").textContent = data.note;
            $("econHistoryDataNote").classList.remove("hidden");
            renderRows(); calculate(); save();
            message(`Загружено помесячных наблюдений: ${data.rows.length}. Вы можете проверить и изменить значения.`);
        } catch (error) {
            message(error.status === 403
                ? "Для загрузки истории нужны права просмотра финансов по бизнесу."
                : error.message, true);
        } finally {
            button.disabled = false;
            button.textContent = "Загрузить историю";
        }
    }

    async function createDemoBusiness() {
        const button = $("econCreateDemo"), result = $("econDemoResult");
        button.disabled = true;
        result.classList.remove("is-error");
        result.textContent = "Создаю учебный бизнес и историю операций…";
        try {
            const data = await api(`/api/businesses/${state.businessId}/economic-analysis/demo-business`, { method: "POST" });
            state.businesses = await api("/api/businesses");
            const select = $("econBusiness");
            select.replaceChildren();
            state.businesses.forEach(business => select.add(new Option(business.name, business.id)));
            select.value = data.businessId;
            await selectBusiness(data.businessId);
            result.textContent = data.alreadyExists
                ? "Демо-бизнес уже есть в базе. Выбрал его, повторные данные не добавлялись."
                : `Готово: добавлены 48 продаж, 12 закупок, 12 расходов и 4 товара. Переключитесь на этот бизнес в других разделах для просмотра истории.`;
        } catch (error) {
            result.classList.add("is-error");
            result.textContent = error.status === 403
                ? "Создать демо-бизнес может только владелец или администратор."
                : error.message;
        } finally {
            button.disabled = false;
        }
    }

    function exportCsv() {
        const completeRows = state.rows.filter(row => row.x !== "" && row.y !== "");
        if (!completeRows.length) { message("Сначала добавьте наблюдения.", true); return; }
        const rows = [["Исследование", $("econTitle").value], ["Бизнес", state.businesses.find(b => b.id === state.businessId)?.name || ""], [], ["Период", `${$("econXName").value} (${$("econXUnit").value})`, `${$("econYName").value} (${$("econYUnit").value})`], ...completeRows.map(row => [row.period, row.x, row.y])];
        const csv = "\uFEFF" + rows.map(row => row.map(value => `"${String(value ?? "").replaceAll('"', '""')}"`).join(";")).join("\r\n");
        const link = document.createElement("a"), url = URL.createObjectURL(new Blob([csv], { type: "text/csv;charset=utf-8" }));
        link.href = url; link.download = `hisobpro-economic-analysis-${today}.csv`; link.click(); URL.revokeObjectURL(url); message("Данные исследования скачаны в CSV.");
    }

    $("econAddRow").addEventListener("click", () => {
        if (state.rows.length >= 100) { message("Можно добавить не более 100 наблюдений.", true); return; }
        state.rows.push({ period: "", x: "", y: "" }); renderRows(); save();
        $("econRows").lastElementChild?.querySelector("input")?.focus();
    });
    $("econClear").addEventListener("click", () => { state.rows = [{ period: "", x: "", y: "" }]; renderRows(); save(); calculate(); });
    $("econPreset").addEventListener("change", event => setPreset(event.target.value));
    for (const id of ["econTitle", "econXName", "econXUnit", "econYName", "econYUnit"]) {
        $(id).addEventListener("input", () => { renderRows(); calculate(); save(); });
    }
    $("econBusiness").addEventListener("change", async event => {
        try { await selectBusiness(event.target.value); message(""); }
        catch (error) { message(error.message, true); }
    });
    $("econHistoryProduct").addEventListener("change", save);
    $("econometricExport").addEventListener("click", exportCsv);
    $("econImportHistory").addEventListener("click", importHistory);
    $("econCreateDemo").addEventListener("click", createDemoBusiness);

    async function initialize() {
        try {
            state.businesses = await api("/api/businesses");
            if (!state.businesses.length) { message("Сначала создайте или откройте бизнес в HisobPro."); return; }
            const select = $("econBusiness");
            state.businesses.forEach(business => select.add(new Option(business.name, business.id)));
            const from = new Date(); from.setMonth(from.getMonth() - 23);
            $("econHistoryFrom").value = from.toISOString().slice(0, 10);
            $("econHistoryTo").value = today;
            await selectBusiness(state.businesses[0].id);
            $("econometricContent").classList.remove("hidden");
        } catch (error) {
            if (error.status === 401) $("econometricLogin").classList.remove("hidden");
            else message(error.message, true);
        }
    }

    initialize();
})();
