(() => {
    const $ = id => document.getElementById(id);
    const state = {
        businesses: [],
        businessId: "",
        currency: "TJS",
        role: 0,
        canManageCatalog: false,
        branches: [],
        inventoryBranches: [],
        categories: [],
        products: [],
        stock: new Map()
    };

    const show = (node, visible) => node.classList.toggle("hidden", !visible);
    const money = value => Number(value || 0).toLocaleString("ru-RU", { minimumFractionDigits: 2, maximumFractionDigits: 2 });
    const roleCanManageCatalog = role => [1, 3, 5].includes(Number(role));

    function message(text, error = false, target = "productsMessage") {
        const node = $(target);
        node.textContent = text || "";
        node.classList.toggle("error", error);
        node.classList.toggle("success", Boolean(text) && !error);
    }

    async function api(url, options = {}) {
        const headers = new Headers(options.headers || {});
        if (options.body) headers.set("Content-Type", "application/json");
        const response = await fetch(url, { credentials: "same-origin", ...options, headers });
        const type = response.headers.get("content-type") || "";
        const data = response.status === 204 ? null : type.includes("application/json") ? await response.json() : null;
        if (!response.ok) {
            const errors = data?.errors && typeof data.errors === "object"
                ? Object.values(data.errors).flatMap(value => Array.isArray(value) ? value : [value]).filter(Boolean).join(" ")
                : "";
            const error = new Error(data?.error || data?.detail || data?.title || errors || "Ошибка запроса (" + response.status + ").");
            error.status = response.status;
            error.path = url;
            throw error;
        }
        return data;
    }

    function fillCategories() {
        const selected = $("productCategory").value;
        $("productCategory").replaceChildren(new Option("Без категории", ""),
            ...state.categories.map(item => new Option(item.name, item.name)));
        if (state.categories.some(item => item.name === selected)) $("productCategory").value = selected;

        const filter = $("productFilterCategory"), filterValue = filter.value;
        filter.replaceChildren(new Option("Все категории", ""),
            ...state.categories.map(item => new Option(item.name, item.name)));
        if (state.categories.some(item => item.name === filterValue)) filter.value = filterValue;
    }

    async function loadCategories() {
        try {
            state.categories = await api("/api/businesses/" + state.businessId + "/categories");
            fillCategories();
        } catch (error) {
            state.categories = [];
            fillCategories();
            message("Не удалось загрузить категории (" + (error.status || "ошибка") + "). Можно проверить ответ сервера и повторить попытку.", true);
        }
    }

    async function loadBranches() {
        state.branches = await api("/api/businesses/" + state.businessId + "/branches");
        const permissions = await Promise.all(state.branches.map(async branch => {
            try {
                return { branch, access: await api("/api/businesses/" + state.businessId + "/branches/" + branch.id + "/permissions") };
            } catch {
                return { branch, access: null };
            }
        }));
        state.inventoryBranches = permissions.filter(item => item.access?.canManageInventory).map(item => item.branch);

        const select = $("productInitialBranch"), previous = select.value;
        select.replaceChildren(new Option("Без начального остатка", ""));
        for (const branch of state.inventoryBranches) {
            const suffix = branch.type === 3 ? " · Центральный склад" : branch.type === 2 ? " · Склад" : "";
            select.add(new Option(branch.name + suffix, branch.id));
        }
        if (state.inventoryBranches.some(branch => branch.id === previous)) select.value = previous;
        else if (state.inventoryBranches.length) select.value = state.inventoryBranches[0].id;

        $("productInitialStock").disabled = !state.inventoryBranches.length;
        $("productInitialStock").title = state.inventoryBranches.length
            ? ""
            : "У этого аккаунта нет филиала с правом управления складом.";
    }

    async function loadProducts() {
        state.products = await api("/api/businesses/" + state.businessId + "/products");
        const stockRequests = await Promise.all(state.branches.map(async branch => {
            try {
                return await api("/api/businesses/" + state.businessId + "/branches/" + branch.id + "/inventory");
            } catch {
                return [];
            }
        }));
        state.stock = new Map();
        for (const rows of stockRequests) {
            for (const row of rows) state.stock.set(row.productId, (state.stock.get(row.productId) || 0) + Number(row.quantity || 0));
        }
        renderProducts();
    }

    function renderProducts() {
        const term = $("productSearch").value.trim().toLocaleLowerCase("ru-RU");
        const category = $("productFilterCategory").value.toLocaleLowerCase("ru-RU");
        const visible = state.products.filter(product =>
            (!term || [product.name, product.sku, product.barcode || ""].some(value => value.toLocaleLowerCase("ru-RU").includes(term))) &&
            (!category || (product.category || "").toLocaleLowerCase("ru-RU") === category));
        const body = $("productRows");
        body.replaceChildren();

        for (const product of visible) {
            const row = document.createElement("tr");
            const nameCell = document.createElement("td");
            const name = document.createElement("strong");
            name.textContent = product.name;
            const description = document.createElement("small");
            description.textContent = product.description || "Товар каталога";
            nameCell.append(name, description);

            const categoryCell = document.createElement("td");
            const tag = document.createElement("span");
            tag.className = "category-tag";
            tag.textContent = product.category || "Без категории";
            categoryCell.append(tag);

            const skuCell = document.createElement("td");
            skuCell.textContent = product.sku;
            const purchaseCell = document.createElement("td");
            purchaseCell.textContent = money(product.purchasePrice);
            const saleCell = document.createElement("td");
            saleCell.className = "product-sale-price";
            saleCell.textContent = money(product.salePrice);
            const stockCell = document.createElement("td");
            stockCell.textContent = Number(state.stock.get(product.id) || 0).toLocaleString("ru-RU", { maximumFractionDigits: 3 });
            const marginCell = document.createElement("td");
            const margin = Number(product.purchasePrice) > 0
                ? (Number(product.salePrice) - Number(product.purchasePrice)) / Number(product.purchasePrice) * 100
                : 0;
            marginCell.textContent = Math.round(margin) + "%";
            row.append(nameCell, categoryCell, skuCell, purchaseCell, saleCell, stockCell, marginCell);
            body.append(row);
        }

        $("productResultCount").textContent = visible.length + (visible.length === 1 ? " позиция" : " позиций");
        $("productMetricCount").textContent = state.products.length.toLocaleString("ru-RU");
        $("productMetricCategories").textContent = new Set(state.products.map(item => item.category).filter(Boolean)).size.toLocaleString("ru-RU");
        const average = state.products.length ? state.products.reduce((sum, item) => sum + Number(item.salePrice), 0) / state.products.length : 0;
        $("productMetricAverage").textContent = money(average);
        $("productMetricCurrency").textContent = "Валюта бизнеса: " + state.currency;

        const empty = $("productsEmpty");
        show(empty, visible.length === 0);
        $("emptyAddProduct").classList.toggle("hidden", state.products.length > 0);
        if (state.products.length > 0 && visible.length === 0) {
            empty.querySelector("h2").textContent = "Ничего не найдено";
            empty.querySelector("p").textContent = "Измените строку поиска или выберите другую категорию.";
        } else {
            empty.querySelector("h2").textContent = "Каталог пока пуст";
            empty.querySelector("p").textContent = "Добавьте первый товар, чтобы он появился здесь, в продажах и на складе.";
        }
    }

    async function selectBusiness(businessId) {
        state.businessId = businessId;
        const business = state.businesses.find(item => item.id === businessId);
        state.currency = business?.currencyCode || "TJS";
        state.role = Number(business?.role || 0);
        state.canManageCatalog = roleCanManageCatalog(state.role);
        $("openProductForm").classList.toggle("hidden", !state.canManageCatalog);
        state.branches = [];
        state.inventoryBranches = [];
        state.products = [];
        state.stock.clear();
        renderProducts();
        await loadCategories();
        await loadBranches();
        await loadProducts();
    }

    async function initialize() {
        try {
            state.businesses = await api("/api/businesses");
            if (!state.businesses.length) {
                show($("productsNoBusiness"), true);
                return;
            }
            const select = $("productsBusiness");
            select.replaceChildren(...state.businesses.map(item => new Option(item.name, item.id)));
            show($("productsContent"), true);
            await selectBusiness(state.businesses[0].id);
        } catch (error) {
            if (error.status === 401) show($("productsLogin"), true);
            else message(error.message + (error.path ? " (" + error.path + ")" : ""), true);
        }
    }

    function toggleCreateForm(visible) {
        if (!state.canManageCatalog) return;
        show($("productCreatePanel"), visible);
        if (visible) $("productName").focus();
        else message("", false, "productCreateMessage");
    }

    $("productsBusiness").addEventListener("change", async event => {
        message("Загружаем товары и склады…");
        try {
            await selectBusiness(event.target.value);
            message("");
        } catch (error) {
            message(error.message + (error.path ? " (" + error.path + ")" : ""), true);
        }
    });
    $("openProductForm").addEventListener("click", () => toggleCreateForm(true));
    $("emptyAddProduct").addEventListener("click", () => toggleCreateForm(true));
    $("cancelProductCreate").addEventListener("click", () => toggleCreateForm(false));
    $("productSearch").addEventListener("input", renderProducts);
    $("productFilterCategory").addEventListener("change", renderProducts);

    $("addProductCategory").addEventListener("click", () => {
        if (!state.canManageCatalog) return;
        show($("productCategoryForm"), true);
        $("newProductCategoryName").focus();
    });
    $("cancelProductCategory").addEventListener("click", () => {
        show($("productCategoryForm"), false);
        $("newProductCategoryName").value = "";
    });
    $("saveProductCategory").addEventListener("click", async event => {
        const button = event.currentTarget;
        const name = $("newProductCategoryName").value.trim();
        if (!name) {
            $("newProductCategoryName").focus();
            return;
        }
        button.disabled = true;
        try {
            const created = await api("/api/businesses/" + state.businessId + "/categories", {
                method: "POST",
                body: JSON.stringify({ name })
            });
            state.categories.push(created);
            fillCategories();
            $("productCategory").value = created.name;
            $("newProductCategoryName").value = "";
            show($("productCategoryForm"), false);
            message("Категория «" + created.name + "» добавлена.", false, "productCreateMessage");
        } catch (error) {
            message(error.message + (error.path ? " (" + error.path + ")" : ""), true, "productCreateMessage");
        } finally {
            button.disabled = false;
        }
    });

    $("productCreateForm").addEventListener("submit", async event => {
        event.preventDefault();
        const form = event.currentTarget;
        const button = $("saveProduct");
        const initialStock = Number($("productInitialStock").value || 0);
        const initialBranchId = $("productInitialBranch").value || null;
        if (initialStock > 0 && !initialBranchId) {
            message("Выберите склад для начального остатка.", true, "productCreateMessage");
            $("productInitialBranch").focus();
            return;
        }
        button.disabled = true;
        message("Сохраняем карточку и начальный остаток…", false, "productCreateMessage");
        try {
            const created = await api("/api/businesses/" + state.businessId + "/products", {
                method: "POST",
                body: JSON.stringify({
                    name: $("productName").value.trim(),
                    sku: $("productSku").value.trim(),
                    barcode: $("productBarcode").value.trim() || null,
                    category: $("productCategory").value || null,
                    description: $("productDescription").value.trim() || null,
                    purchasePrice: Number($("productPurchasePrice").value),
                    salePrice: Number($("productSalePrice").value),
                    minimumStockLevel: Number($("productMinimumStock").value || 0),
                    initialBranchId,
                    initialStockQuantity: initialStock
                })
            });
            const preferredBranch = initialBranchId || state.inventoryBranches[0]?.id || "";
            form.reset();
            $("productInitialStock").value = "0";
            $("productInitialBranch").value = preferredBranch;
            toggleCreateForm(false);
            await loadProducts();
            message(initialStock > 0
                ? "Товар «" + created.name + "» добавлен. Начальный остаток " + initialStock + " записан на склад."
                : "Товар «" + created.name + "» добавлен в каталог.", false, "productsMessage");
        } catch (error) {
            message(error.message + (error.path ? " (" + error.path + ")" : ""), true, "productCreateMessage");
        } finally {
            button.disabled = false;
        }
    });

    $("exportProducts").addEventListener("click", () => {
        const visibleRows = [...$("productRows").rows];
        const data = [
            ["Товар", "Категория", "SKU", "Закупка", "Продажа", "Остаток", "Наценка, %"],
            ...visibleRows.map(row => [...row.cells].map(cell => cell.textContent.trim()))
        ];
        const csv = "\uFEFF" + data.map(line => line.map(value => "\"" + String(value).replaceAll("\"", "\"\"") + "\"").join(";")).join("\r\n");
        const link = document.createElement("a");
        link.href = URL.createObjectURL(new Blob([csv], { type: "text/csv;charset=utf-8" }));
        link.download = "HisobPro-products.csv";
        link.click();
        URL.revokeObjectURL(link.href);
    });

    initialize();
})();
