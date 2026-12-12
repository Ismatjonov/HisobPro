(() => {
    const state = {
        token: null,
        registering: false,
        fullName: "",
        businesses: [],
        branches: [],
        allBranches: [],
        purchaseBranches: [],
        products: [],
        categories: [],
        stock: new Map(),
        cart: new Map(),
        businessId: "",
        branchId: "",
        currentRole: 0,
        idempotencyKey: newKey(),
        tradeMode: "sales",
        paymentAmountEdited: false
    };

    const $ = (id) => document.getElementById(id);
    const money = (amount, currency) => `${Number(amount).toLocaleString("ru-RU", { minimumFractionDigits: 2, maximumFractionDigits: 2 })} ${currency || "TJS"}`;

    function newKey() {
        return window.crypto?.randomUUID ? window.crypto.randomUUID() : `${Date.now()}-${Math.random().toString(16).slice(2)}`;
    }

    async function api(path, options = {}) {
        const headers = new Headers(options.headers || {});
        if (options.body) headers.set("Content-Type", "application/json");
        if (state.token) headers.set("Authorization", `Bearer ${state.token}`);
        const response = await fetch(path, { credentials: "same-origin", ...options, headers });
        const contentType = response.headers.get("content-type") || "";
        const payload = contentType.includes("application/json") ? await response.json() : null;
        if (!response.ok) {
            const validationErrors = payload?.errors && typeof payload.errors === "object"
                ? Object.values(payload.errors).flatMap(value => Array.isArray(value) ? value : [value]).filter(Boolean)
                : [];
            const details = validationErrors.join(" ");
            const normalized = details.toLocaleLowerCase("ru-RU");
            let validationMessage = details;
            if (/duplicate(user)?name|duplicateemail|already taken|уже используется/i.test(details)) {
                validationMessage = "Этот email уже зарегистрирован. Попробуйте войти.";
            } else if (normalized.includes("at least 10 characters")) {
                validationMessage = "В пароле должно быть не менее 10 символов.";
            } else if (normalized.includes("at least one digit")) {
                validationMessage = "Добавьте в пароль хотя бы одну цифру.";
            } else if (normalized.includes("at least one lowercase")) {
                validationMessage = "Добавьте в пароль хотя бы одну строчную букву.";
            } else if (normalized.includes("at least one uppercase")) {
                validationMessage = "Добавьте в пароль хотя бы одну заглавную букву.";
            } else if (normalized.includes("non alphanumeric")) {
                validationMessage = "Добавьте в пароль спецсимвол, например ! или #.";
            } else if (normalized.includes("not a valid e-mail") || normalized.includes("not a valid email")) {
                validationMessage = "Проверьте правильность email.";
            }
            const message = payload?.error || payload?.detail || validationMessage || payload?.title || `Запрос завершился ошибкой (${response.status}).`;
            const error = new Error(message);
            error.status = response.status;
            error.path = path;
            throw error;
        }
        return payload;
    }

    function message(element, text, isError = false) {
        element.textContent = text || "";
        element.classList.toggle("error", isError);
        element.classList.toggle("success", !isError && Boolean(text));
    }

    function show(element, visible) {
        element.classList.toggle("hidden", !visible);
    }

    function setRegisterMode(registering) {
        state.registering = registering;
        $("loginTab").classList.toggle("active", !registering);
        $("registerTab").classList.toggle("active", registering);
        show($("fullNameWrap"), registering);
        $("authSubmit").textContent = registering ? "Зарегистрироваться" : "Войти";
        $("password").autocomplete = registering ? "new-password" : "current-password";
        message($("authMessage"), "");
    }

    async function loadBusinesses(preferredId = "") {
        state.businesses = await api("/api/businesses");
        const select = $("businessSelect");
        select.replaceChildren();
        for (const business of state.businesses) {
            const option = document.createElement("option");
            option.value = business.id;
            option.textContent = business.name;
            select.append(option);
        }

        if (state.businesses.length === 0) {
            show($("businessSetup"), true);
            show($("posWorkspace"), false);
            show($("joinBusinessPanel"), true);
            return;
        }

        show($("businessSetup"), false);
        show($("posWorkspace"), true);
        show($("joinBusinessPanel"), true);
        state.businessId = state.businesses.some(x => x.id === preferredId) ? preferredId : state.businesses[0].id;
        select.value = state.businessId;
        state.currentRole = state.businesses.find(x => x.id === state.businessId)?.role || 0;
        show($("toggleProductForm"), [1, 3, 5].includes(state.currentRole));
        show($("productForm"), false);
        await loadCategories();
        await loadBranches();
    }

    async function loadCategories() {
        const select = $("productCategory");
        const selected = select.value;
        try {
            state.categories = await api(`/api/businesses/${state.businessId}/categories`);
            state.categoryServiceAvailable = true;
        } catch (error) {
            state.categoryServiceAvailable = false;
            state.categories = [...new Set(state.products.map(product => product.category).filter(Boolean))]
                .map(name => ({ name }));
            message($("productFormMessage"), `Не удалось загрузить список категорий (${error.status || "ошибка"}). Проверьте журнал приложения.`, true);
        }
        select.replaceChildren(new Option("Без категории", ""), ...state.categories.map(category => new Option(category.name, category.name)));
        select.value = state.categories.some(category => category.name === selected) ? selected : "";
        const canManageCatalog = [1, 3, 5].includes(state.currentRole);
        $("addCategoryButton").disabled = !state.categoryServiceAvailable || !canManageCatalog;
        $("addCategoryButton").title = state.categoryServiceAvailable
            ? (canManageCatalog ? "Создать категорию" : "Недостаточно прав для создания категории")
            : "Список категорий не загрузился. Проверьте журнал приложения.";
    }

    async function loadBranches() {
        state.allBranches = await api(`/api/businesses/${state.businessId}/branches`);
        state.branches = state.allBranches.filter(branch => branch.type === 1);
        const permissions = await Promise.all(state.allBranches.map(async branch => {
            try { return { branch, permissions: await api(`/api/businesses/${state.businessId}/branches/${branch.id}/permissions`) }; }
            catch { return { branch, permissions: null }; }
        }));
        state.purchaseBranches = permissions.filter(x => x.permissions?.canManageInventory).map(x => x.branch);
        show($("purchaseModeTab"), state.purchaseBranches.length > 0);
        const select = $("branchSelect");
        fillBranchSelect(state.tradeMode === "purchases" ? state.purchaseBranches : state.branches);
        const modeBranches = state.tradeMode === "purchases" ? state.purchaseBranches : state.branches;
        if (modeBranches.length === 0) {
            message($("catalogMessage"), state.tradeMode === "purchases"
                ? "Для этого аккаунта нет филиала с правом приёма товара."
                : "Для этого аккаунта ещё не назначена торговая точка.", true);
            state.branchId = "";
            return;
        }
        state.branchId = select.value;
        if (!state.branchId) state.branchId = (state.tradeMode === "purchases" ? state.purchaseBranches[0] : state.branches[0]).id;
        select.value = state.branchId;
        await loadCatalog();
        if (state.tradeMode === "purchases") await loadPurchases();
    }

    function fillBranchSelect(branches) {
        const select = $("branchSelect");
        const previous = state.branchId;
        select.replaceChildren();
        for (const branch of branches) select.add(new Option(branch.name, branch.id));
        if (branches.some(branch => branch.id === previous)) select.value = previous;
        else if (branches.length) select.value = branches[0].id;
    }

    async function loadCatalog() {
        if (!state.branchId) return;
        message($("catalogMessage"), "Загружаем товары…");
        try {
            const [businessProducts, inventoryRows] = await Promise.all([
                api(`/api/businesses/${state.businessId}/products`),
                api(`/api/businesses/${state.businessId}/branches/${state.branchId}/inventory`)
            ]);
            state.products = businessProducts;
            for (const row of document.querySelectorAll(".purchase-line")) {
                const select = row.querySelector(".purchase-product");
                const selectedId = select.value;
                select.replaceChildren(...state.products.map(item => new Option(`${item.name} · ${item.sku}`, item.id)));
                const retainedSelection = state.products.some(item => item.id === selectedId);
                if (retainedSelection) select.value = selectedId;
                const selectedProduct = state.products.find(item => item.id === select.value);
                const cost = row.querySelector(".purchase-cost");
                if (selectedProduct && (!retainedSelection || !cost.value)) cost.value = Number(selectedProduct.purchasePrice || 0).toFixed(2);
            }
            if (state.tradeMode === "purchases" && !$("purchaseLines").children.length && state.products.length) addPurchaseLine();
            state.stock = new Map(inventoryRows.map(row => [row.productId, row.quantity]));
            for (const item of state.cart.values()) {
                const available = state.stock.get(item.product.id) || 0;
                if (item.quantity > available) item.quantity = available;
            }
            for (const [id, item] of state.cart) if (item.quantity <= 0) state.cart.delete(id);
            renderProducts();
            renderCart();
            message($("catalogMessage"), state.products.length ? "" : "В каталоге пока нет активных товаров.");
        } catch (error) {
            state.products = [];
            state.stock.clear();
            state.cart.clear();
            renderProducts();
            renderCart();
            message($("catalogMessage"), error.status === 500
                ? `Сервер не загрузил товары или остатки (${error.status}, ${error.path}). Обновите базу скриптом HisobProDb-update.sql; если ошибка останется, пришлите эту строку и серверный лог.`
                : error.message, true);
        }
    }

    function renderProducts() {
        const term = $("productSearch").value.trim().toLocaleLowerCase("ru-RU");
        const grid = $("productGrid");
        grid.replaceChildren();
        const visibleProducts = state.products.filter(product =>
            !term || [product.name, product.sku, product.barcode].filter(Boolean)
                .some(value => value.toLocaleLowerCase("ru-RU").includes(term)));
        $("productCount").textContent = `${visibleProducts.length} позиций`;

        for (const product of visibleProducts) {
            const available = state.stock.get(product.id) || 0;
            const cartItem = state.cart.get(product.id);
            const card = document.createElement("button");
            card.type = "button";
            card.className = "product-card";
            card.disabled = available <= (cartItem?.quantity || 0);
            const name = document.createElement("strong");
            name.textContent = product.name;
            const sku = document.createElement("span");
            sku.className = "product-sku";
            sku.textContent = `SKU ${product.sku}`;
            const price = document.createElement("span");
            price.className = "product-price";
            price.textContent = money(product.salePrice, selectedBusiness()?.currencyCode);
            const quantity = document.createElement("span");
            quantity.className = "product-stock";
            quantity.textContent = `Остаток: ${available}`;
            card.append(name, sku, price, quantity);
            card.addEventListener("click", () => addToCart(product));
            grid.append(card);
        }
    }

    function selectedBusiness() {
        return state.businesses.find(x => x.id === state.businessId);
    }

    async function setTradeMode(mode) {
        state.tradeMode = mode;
        const isPurchase = mode === "purchases";
        $("salesModeTab").classList.toggle("active", !isPurchase);
        $("purchaseModeTab").classList.toggle("active", isPurchase);
        $("salesModeTab").setAttribute("aria-selected", String(!isPurchase));
        $("purchaseModeTab").setAttribute("aria-selected", String(isPurchase));
        show($("salesWorkspace"), !isPurchase);
        show($("purchaseWorkspace"), isPurchase);
        $("productSearch").closest("label").classList.toggle("hidden", isPurchase);
        fillBranchSelect(isPurchase ? state.purchaseBranches : state.branches);
        state.branchId = $("branchSelect").value;
        if (!state.branchId) return;
        if (isPurchase) {
            await loadCatalog();
            if (!$("purchaseLines").children.length && state.products.length) addPurchaseLine();
            await loadPurchases();
        } else await loadCatalog();
    }

    function addPurchaseLine() {
        if (!state.products.length) {
            message($("purchaseMessage"), "Сначала добавьте товар в разделе «Товары», затем вернитесь сюда и оформите закупку.", true);
            return;
        }
        const row = document.createElement("div");
        row.className = "purchase-line";
        const product = document.createElement("select");
        product.className = "purchase-product";
        product.required = true;
        for (const item of state.products) product.add(new Option(`${item.name} · ${item.sku}`, item.id));
        const quantity = document.createElement("input");
        quantity.className = "purchase-quantity"; quantity.type = "number"; quantity.min = "0.001"; quantity.step = "0.001"; quantity.value = "1"; quantity.required = true;
        const cost = document.createElement("input");
        cost.className = "purchase-cost"; cost.type = "number"; cost.min = "0"; cost.step = "0.01"; cost.value = Number(state.products.find(x => x.id === product.value)?.purchasePrice || 0).toFixed(2); cost.required = true;
        const subtotal = document.createElement("strong"); subtotal.className = "purchase-line-total";
        const remove = document.createElement("button"); remove.type = "button"; remove.className = "button quiet purchase-remove"; remove.textContent = "×"; remove.setAttribute("aria-label", "Удалить товар из закупки");
        row.append(fieldWithLabel("Товар", product), fieldWithLabel("Количество", quantity), fieldWithLabel("Цена закупки", cost), subtotal, remove);
        $("purchaseLines").append(row);
        product.addEventListener("change", () => { cost.value = Number(state.products.find(x => x.id === product.value)?.purchasePrice || 0).toFixed(2); updatePurchaseTotal(); });
        quantity.addEventListener("input", updatePurchaseTotal);
        cost.addEventListener("input", updatePurchaseTotal);
        remove.addEventListener("click", () => { row.remove(); updatePurchaseTotal(); });
        updatePurchaseTotal();
    }

    function fieldWithLabel(labelText, control) {
        const label = document.createElement("label"); label.className = "purchase-line-field";
        const caption = document.createElement("span"); caption.textContent = labelText;
        label.append(caption, control); return label;
    }

    function updatePurchaseTotal() {
        let total = 0;
        document.querySelectorAll(".purchase-line").forEach(row => {
            const amount = Number(row.querySelector(".purchase-quantity").value || 0) * Number(row.querySelector(".purchase-cost").value || 0);
            row.querySelector(".purchase-line-total").textContent = money(amount, selectedBusiness()?.currencyCode);
            total += amount;
        });
        $("purchaseTotal").textContent = money(total, selectedBusiness()?.currencyCode);
    }

    async function loadPurchases() {
        if (!state.businessId || !state.branchId) return;
        try {
            const purchases = await api(`/api/businesses/${state.businessId}/purchases?branchId=${state.branchId}`);
            const history = $("purchaseHistory"); history.replaceChildren();
            for (const purchase of purchases.slice(0, 12)) {
                const row = document.createElement("article"); row.className = "purchase-history-row";
                const title = document.createElement("strong"); title.textContent = purchase.supplierName || "Поставщик не указан";
                const info = document.createElement("small"); info.textContent = `${purchase.invoiceNumber || "Без номера"} · ${new Date(purchase.createdAt).toLocaleDateString("ru-RU")} · ${purchase.items.length} поз.`;
                const amount = document.createElement("b"); amount.textContent = money(purchase.total, purchase.currencyCode);
                const status = document.createElement("span"); status.className = purchase.remaining > 0 ? "purchase-due" : "purchase-paid"; status.textContent = purchase.remaining > 0 ? `К оплате ${money(purchase.remaining, purchase.currencyCode)}` : "Оплачено";
                const copy = document.createElement("div"); copy.append(title, info);
                row.append(copy, amount, status); history.append(row);
            }
            if (!purchases.length) { const empty = document.createElement("p"); empty.className = "muted purchase-history-empty"; empty.textContent = "Закупок пока нет. Добавьте первую поставку в форме."; history.append(empty); }
        } catch (error) { message($("purchaseMessage"), error.message, true); }
    }

    function addToCart(product) {
        const current = state.cart.get(product.id);
        const available = state.stock.get(product.id) || 0;
        if ((current?.quantity || 0) >= available) return;
        state.cart.set(product.id, { product, quantity: (current?.quantity || 0) + 1 });
        state.idempotencyKey = newKey();
        renderProducts();
        renderCart();
    }

    function renderCart() {
        const container = $("cartItems");
        container.replaceChildren();
        const currency = selectedBusiness()?.currencyCode || "TJS";
        let subtotal = 0;
        for (const { product, quantity } of state.cart.values()) {
            const amount = Math.round(Number(product.salePrice) * quantity * 100) / 100;
            subtotal += amount;
            const row = document.createElement("div");
            row.className = "cart-row";
            const details = document.createElement("div");
            const name = document.createElement("strong");
            name.textContent = product.name;
            const unit = document.createElement("span");
            unit.className = "cart-unit";
            unit.textContent = `${money(product.salePrice, currency)} за шт.`;
            details.append(name, unit);
            const controls = document.createElement("div");
            controls.className = "quantity-controls";
            const minus = document.createElement("button");
            minus.type = "button";
            minus.className = "quantity-button";
            minus.textContent = "−";
            minus.setAttribute("aria-label", `Уменьшить количество: ${product.name}`);
            minus.addEventListener("click", () => updateQuantity(product.id, -1));
            const count = document.createElement("span");
            count.textContent = String(quantity);
            const plus = document.createElement("button");
            plus.type = "button";
            plus.className = "quantity-button";
            plus.textContent = "+";
            plus.setAttribute("aria-label", `Увеличить количество: ${product.name}`);
            plus.addEventListener("click", () => updateQuantity(product.id, 1));
            controls.append(minus, count, plus);
            const total = document.createElement("strong");
            total.className = "cart-line-total";
            total.textContent = money(amount, currency);
            row.append(details, controls, total);
            container.append(row);
        }
        if (!state.cart.size) {
            const empty = document.createElement("p");
            empty.className = "muted";
            empty.textContent = "Добавьте товары из каталога.";
            container.append(empty);
        }

        const discount = Number($("discount").value) || 0;
        const total = Math.max(0, Math.round((subtotal - discount) * 100) / 100);
        $("saleTotal").textContent = money(total, currency);
        const paymentInput = $("salePaymentAmount");
        if (!state.paymentAmountEdited) paymentInput.value = total.toFixed(2);
        else if (Number(paymentInput.value) > total) paymentInput.value = total.toFixed(2);
        $("completeSale").disabled = !state.cart.size || discount < 0 || discount > subtotal;
    }

    function updateQuantity(productId, delta) {
        const item = state.cart.get(productId);
        if (!item) return;
        const next = item.quantity + delta;
        const available = state.stock.get(productId) || 0;
        if (next > available) return;
        if (next <= 0) state.cart.delete(productId);
        else item.quantity = next;
        state.idempotencyKey = newKey();
        renderProducts();
        renderCart();
    }

    function renderReceipt(receipt) {
        const currency = receipt.currencyCode || selectedBusiness()?.currencyCode || "TJS";
        $("receiptBusiness").textContent = selectedBusiness()?.name || "HisobPro";
        $("receiptBranch").textContent = state.branches.find(x => x.id === state.branchId)?.name || "";
        $("receiptNumber").textContent = receipt.receiptNumber;
        $("receiptDate").textContent = new Date(receipt.createdAt).toLocaleString("ru-RU");
        const rows = $("receiptItems");
        rows.replaceChildren();
        for (const item of receipt.items) {
            const tr = document.createElement("tr");
            for (const value of [item.productName, String(item.quantity), money(item.unitPrice, currency), money(item.lineTotal, currency)]) {
                const td = document.createElement("td");
                td.textContent = value;
                tr.append(td);
            }
            rows.append(tr);
        }
        $("receiptSubtotal").textContent = money(receipt.subtotal, currency);
        $("receiptDiscount").textContent = money(receipt.discount, currency);
        $("receiptTotal").textContent = money(receipt.total, currency);
        const methods = { Cash: "Наличные", Card: "Карта", Transfer: "Перевод" };
        $("receiptPayment").textContent = receipt.payments.length
            ? receipt.payments.map(payment => `${methods[payment.method] || payment.method}: ${money(payment.amount, payment.currencyCode)}`).join(" · ")
            : "Оплата не поступила";
        show($("receiptPrint"), true);
    }

    async function signIn(email, password) {
        await api("/api/auth/login?useCookies=true", {
            method: "POST",
            body: JSON.stringify({ email, password })
        });
        state.token = null;
        if (state.fullName.trim()) {
            await api("/api/auth/profile", {
                method: "PUT",
                body: JSON.stringify({ fullName: state.fullName.trim() })
            });
        }
        $("accountState").textContent = email;
        show($("logoutBtn"), true);
        show($("authPanel"), false);
        await loadBusinesses();
    }

    $("loginTab").addEventListener("click", () => setRegisterMode(false));
    $("registerTab").addEventListener("click", () => setRegisterMode(true));
    $("authForm").addEventListener("submit", async event => {
        event.preventDefault();
        message($("authMessage"), "Обрабатываем запрос…");
        const email = $("email").value.trim();
        const password = $("password").value;
        state.fullName = $("fullName").value.trim();
        try {
            if (state.registering) {
                if (!state.fullName) throw new Error("Введите имя.");
                await api("/api/auth/register", { method: "POST", body: JSON.stringify({ email, password }) });
                setRegisterMode(false);
                $("email").value = email;
                const requireEmailConfirmation = $("posApp").dataset.requireEmailConfirmation === "true";
                message($("authMessage"), requireEmailConfirmation
                    ? "Регистрация создана. Подтвердите почту по ссылке из письма, затем войдите."
                    : "Аккаунт создан. Теперь войдите с этим email и паролем.");
                return;
            }
            await signIn(email, password);
        } catch (error) {
            message($("authMessage"), error.message, true);
        }
    });

    $("businessForm").addEventListener("submit", async event => {
        event.preventDefault();
        try {
            const created = await api("/api/businesses", {
                method: "POST",
                body: JSON.stringify({
                    name: $("businessName").value.trim(),
                    currencyCode: $("businessCurrency").value,
                    initialBalance: Number($("businessInitialBalance").value || 0),
                    initialBalanceLocation: $("businessInitialBalanceLocation").value
                })
            });
            const inviteNotice = $("inviteNotice");
            inviteNotice.textContent = `Бизнес создан. Код приглашения: ${created.inviteCode}. Он действует до ${new Date(created.inviteCodeExpiresAt).toLocaleString("ru-RU")}. Сохраните код сейчас — повторно он не отображается.`;
            show(inviteNotice, true);
            await loadBusinesses(created.id);
        } catch (error) {
            message($("businessMessage"), error.message, true);
        }
    });

    $("joinBusinessForm").addEventListener("submit", async event => {
        event.preventDefault();
        try {
            const joined = await api("/api/businesses/join", {
                method: "POST",
                body: JSON.stringify({ businessId: $("joinBusinessId").value.trim(), inviteCode: $("joinInviteCode").value.trim() })
            });
            message($("businessMessage"), "Вы присоединились. Попросите администратора назначить вас в филиал.");
            await loadBusinesses(joined.id);
        } catch (error) {
            message($("businessMessage"), error.message, true);
        }
    });

    $("businessSelect").addEventListener("change", async event => {
        state.businessId = event.target.value;
        state.currentRole = state.businesses.find(x => x.id === state.businessId)?.role || 0;
        show($("toggleProductForm"), [1, 3, 5].includes(state.currentRole));
        show($("productForm"), false);
        state.products = [];
        state.stock.clear();
        state.cart.clear();
        $("purchaseLines").replaceChildren();
        $("purchaseSupplier").value = "";
        $("purchaseInvoice").value = "";
        message($("purchaseMessage"), "");
        state.idempotencyKey = newKey();
        await loadCategories();
        await loadBranches();
    });
    $("branchSelect").addEventListener("change", async event => {
        state.branchId = event.target.value;
        state.cart.clear();
        state.idempotencyKey = newKey();
        await loadCatalog();
        if (state.tradeMode === "purchases") await loadPurchases();
    });
    $("salesModeTab").addEventListener("click", () => setTradeMode("sales").catch(error => message($("catalogMessage"), error.message, true)));
    $("purchaseModeTab").addEventListener("click", () => setTradeMode("purchases").catch(error => message($("purchaseMessage"), error.message, true)));
    $("addPurchaseLine").addEventListener("click", () => addPurchaseLine());
    $("refreshPurchases").addEventListener("click", () => loadPurchases());
    $("purchaseForm").addEventListener("submit", async event => {
        event.preventDefault();
        const button = $("savePurchase");
        const items = [...document.querySelectorAll(".purchase-line")].map(row => ({
            productId: row.querySelector(".purchase-product").value,
            quantity: Number(row.querySelector(".purchase-quantity").value),
            unitCost: Number(row.querySelector(".purchase-cost").value)
        }));
        if (!items.length || items.some(item => !item.productId || item.quantity <= 0 || item.unitCost < 0)) {
            message($("purchaseMessage"), "Добавьте товар, количество и закупочную цену.", true);
            return;
        }
        button.disabled = true;
        message($("purchaseMessage"), "Сохраняем закупку и обновляем склад…");
        try {
            await api(`/api/businesses/${state.businessId}/purchases`, {
                method: "POST",
                body: JSON.stringify({
                    branchId: state.branchId,
                    supplierName: $("purchaseSupplier").value.trim() || null,
                    invoiceNumber: $("purchaseInvoice").value.trim() || null,
                    items
                })
            });
            $("purchaseSupplier").value = "";
            $("purchaseInvoice").value = "";
            $("purchaseLines").replaceChildren();
            addPurchaseLine();
            await loadCatalog();
            await loadPurchases();
            message($("purchaseMessage"), "Закупка сохранена. Количество товара на складе увеличено.");
        } catch (error) { message($("purchaseMessage"), error.message, true); }
        finally { button.disabled = false; }
    });
    $("toggleProductForm").addEventListener("click", () => show($("productForm"), $("productForm").classList.contains("hidden")));
    $("cancelProductForm").addEventListener("click", () => {
        show($("productForm"), false);
        message($("productFormMessage"), "");
    });
    $("addCategoryButton").addEventListener("click", () => { show($("categoryForm"), true); $("newCategoryName").focus(); });
    $("cancelCategory").addEventListener("click", () => { show($("categoryForm"), false); $("newCategoryName").value = ""; });
    $("saveCategory").addEventListener("click", async () => {
        if (!$("newCategoryName").value.trim()) { $("newCategoryName").focus(); return; }
        try {
            const category = await api(`/api/businesses/${state.businessId}/categories`, { method: "POST", body: JSON.stringify({ name: $("newCategoryName").value.trim() }) });
            state.categories.push(category);
            const select = $("productCategory");
            select.add(new Option(category.name, category.name)); select.value = category.name;
            show($("categoryForm"), false); $("newCategoryName").value = "";
            message($("productFormMessage"), `Категория «${category.name}» добавлена.`);
        } catch (error) { message($("productFormMessage"), error.message, true); }
    });
    $("productForm").addEventListener("submit", async event => {
        event.preventDefault();
        const submit = $("saveProduct");
        if (!state.businessId || ![1, 3, 5].includes(Number(state.currentRole))) {
            message($("productFormMessage"), "Нет доступа к созданию товара. Попросите владельца или администратора выдать роль менеджера либо выше.", true);
            return;
        }
        submit.disabled = true;
        message($("productFormMessage"), "Сохраняем товар…");
        try {
            const product = await api(`/api/businesses/${state.businessId}/products`, {
                method: "POST",
                body: JSON.stringify({
                    name: $("productName").value.trim(),
                    sku: $("productSku").value.trim(),
                    barcode: $("productBarcode").value.trim() || null,
                    category: $("productCategory").value.trim() || null,
                    purchasePrice: Number($("purchasePrice").value),
                    salePrice: Number($("salePrice").value),
                    minimumStockLevel: Number($("minimumStock").value) || 0,
                    initialBranchId: Number($("initialStock").value) > 0 ? state.branchId : null,
                    initialStockQuantity: Number($("initialStock").value) || 0
                })
            });
            $("productForm").reset();
            $("initialStock").value = "0";
            show($("productForm"), false);
            await loadCatalog();
            message($("catalogMessage"), `Товар «${product.name}» сохранён и добавлен в каталог.`);
        } catch (error) {
            message($("productFormMessage"), `${error.message}${error.status ? ` (${error.status})` : ""}`, true);
        } finally { submit.disabled = false; }
    });
    $("productSearch").addEventListener("input", renderProducts);
    $("discount").addEventListener("input", renderCart);
    $("salePaymentAmount").addEventListener("input", () => { state.paymentAmountEdited = true; });
    $("clearCart").addEventListener("click", () => {
        state.cart.clear();
        state.idempotencyKey = newKey();
        renderProducts();
        renderCart();
    });
    $("completeSale").addEventListener("click", async () => {
        const subtotal = [...state.cart.values()].reduce((sum, item) => sum + Math.round(Number(item.product.salePrice) * item.quantity * 100) / 100, 0);
        const discount = Math.round(Number($("discount").value || 0) * 100) / 100;
        const total = Math.round((subtotal - discount) * 100) / 100;
        if (total < 0) return;
        const paymentAmount = Number($("salePaymentAmount").value || 0);
        if (!Number.isFinite(paymentAmount) || paymentAmount < 0 || paymentAmount > total || Math.round(paymentAmount * 100) !== paymentAmount * 100) {
            message($("saleMessage"), "Полученная сумма должна быть от 0 до суммы продажи и содержать не более двух знаков после запятой.", true);
            return;
        }
        const button = $("completeSale");
        button.disabled = true;
        message($("saleMessage"), "Сохраняем продажу…");
        try {
            const sale = await api(`/api/businesses/${state.businessId}/branches/${state.branchId}/sales`, {
                method: "POST",
                headers: { "Idempotency-Key": state.idempotencyKey },
                body: JSON.stringify({
                    discount,
                    paymentMethod: $("paymentMethod").value,
                    paymentAmount,
                    items: [...state.cart.values()].map(item => ({ productId: item.product.id, quantity: item.quantity }))
                })
            });
            const receipt = await api(`/api/businesses/${state.businessId}/branches/${state.branchId}/sales/${sale.id}`);
            renderReceipt(receipt);
            const remaining = Math.max(0, sale.total - paymentAmount);
            message($("saleMessage"), `Продажа ${sale.receiptNumber} завершена. Получено ${money(sale.total - remaining, selectedBusiness()?.currencyCode)}.${remaining > 0 ? ` К получению осталось ${money(remaining, selectedBusiness()?.currencyCode)} — оплату можно внести в разделе «Банк и касса».` : " Оплата получена полностью."}`);
            state.cart.clear();
            state.idempotencyKey = newKey();
            state.paymentAmountEdited = false;
            $("salePaymentAmount").value = "0";
            $("discount").value = "0";
            await loadCatalog();
        } catch (error) {
            message($("saleMessage"), `${error.message} Ключ запроса сохранён; при повторной отправке двойная продажа не создастся.`, true);
        } finally {
            renderCart();
            button.disabled = !state.cart.size;
        }
    });

    $("logoutBtn").addEventListener("click", () => {
        api("/api/auth/signout", { method: "POST" }).catch(() => {}).finally(() => {
            state.token = null;
            state.businesses = [];
            state.branches = [];
            state.products = [];
            state.stock.clear();
            state.cart.clear();
            $("accountState").textContent = "Войдите, чтобы начать";
            show($("logoutBtn"), false);
            show($("authPanel"), true);
            show($("businessSetup"), false);
            show($("posWorkspace"), false);
            show($("joinBusinessPanel"), false);
            $("password").value = "";
        });
    });
    $("printReceipt").addEventListener("click", () => window.print());

    async function restoreSession() {
        try {
            const profile = await api("/api/auth/profile");
            state.fullName = profile.fullName || "";
            $("accountState").textContent = profile.fullName || profile.email || "Вы вошли";
            show($("logoutBtn"), true);
            show($("authPanel"), false);
            await loadBusinesses(localStorage.getItem("hisobpro.businessId") || "");
        } catch (error) {
            if (![401, 403].includes(error.status)) message($("authMessage"), error.message, true);
        }
    }
    $("businessSelect").addEventListener("change", event => localStorage.setItem("hisobpro.businessId", event.target.value));
    restoreSession();
})();
