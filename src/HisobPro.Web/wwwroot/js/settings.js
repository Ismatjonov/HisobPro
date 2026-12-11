(() => {
    const storeKey = 'hisobpro.preferences.v1';
    const defaults = { language: 'ru', theme: 'light', font: 'system', fontSize: 100, notificationPosition: 'bottom-right' };
    const translations = {
        'preferences': ['ПЕРСОНАЛЬНЫЕ ПРЕДПОЧТЕНИЯ', 'ТАНЗИМОТИ ШАХСӢ', 'PERSONAL PREFERENCES'],
        'settings_title': ['Настройки интерфейса', 'Танзимоти интерфейс', 'Interface settings'],
        'settings_intro': ['Подстройте HisobPro под себя. Изменения применяются сразу и сохраняются в этом браузере.', 'HisobPro-ро мувофиқи хоҳиши худ танзим кунед. Тағйирот фавран татбиқ ва дар ин браузер нигоҳ дошта мешаванд.', 'Personalize HisobPro. Changes apply immediately and are saved in this browser.'],
        'language': ['Язык интерфейса', 'Забони интерфейс', 'Interface language'],
        'language_help': ['Выберите язык, на котором удобно работать.', 'Забонеро интихоб кунед, ки бо он кор кардан бароятон қулай аст.', 'Choose the language you prefer to work in.'],
        'display_language': ['Язык', 'Забон', 'Language'], 'appearance': ['Внешний вид', 'Намуди зоҳирӣ', 'Appearance'],
        'appearance_help': ['Выберите оформление для рабочего пространства.', 'Намуди фазои кориро интихоб кунед.', 'Choose a look for your workspace.'],
        'light_theme': ['Светлая', 'Равшан', 'Light'], 'dark_theme': ['Тёмная', 'Торик', 'Dark'],
        'text_style': ['Текст', 'Матн', 'Text'], 'text_help': ['Настройте начертание и удобный размер текста.', 'Навъи ҳуруф ва андозаи қулайи матнро интихоб кунед.', 'Choose a typeface and comfortable text size.'],
        'font': ['Шрифт', 'Ҳуруф', 'Font'], 'text_size': ['Размер текста', 'Андозаи матн', 'Text size'],
        'preview_text': ['Так будет выглядеть текст в HisobPro', 'Намуди матн дар HisobPro чунин мешавад', 'This is how text will look in HisobPro'],
        'settings_saved_note': ['Ваши настройки сохраняются только в этом браузере. При работе на другом устройстве их можно выбрать заново.', 'Танзимот танҳо дар ин браузер нигоҳ дошта мешаванд. Дар дастгоҳи дигар онҳоро аз нав интихоб кардан мумкин аст.', 'Your preferences are saved in this browser. You can choose them again on another device.'],
        'Уведомления': ['Уведомления', 'Огоҳиномаҳо', 'Notifications'], 'Выберите, в каком углу экрана показывать сообщения об операциях.': ['Выберите, в каком углу экрана показывать сообщения об операциях.', 'Гӯшаи экранро барои нишон додани паёмҳои амалиёт интихоб кунед.', 'Choose which screen corner shows operation messages.'],
        'Положение уведомлений': ['Положение уведомлений', 'Ҷойгиршавии огоҳиномаҳо', 'Notification position'], 'Внизу справа · по умолчанию': ['Внизу справа · по умолчанию', 'Поёни рост · пешфарз', 'Bottom right · default'],
        'Внизу слева': ['Внизу слева', 'Поёни чап', 'Bottom left'], 'Вверху справа': ['Вверху справа', 'Болои рост', 'Top right'], 'Вверху слева': ['Вверху слева', 'Болои чап', 'Top left'],
        'Обзор': ['Обзор', 'Шарҳ', 'Overview'], 'Банк и касса': ['Банк и касса', 'Бонк ва хазина', 'Bank & Cash'],
        'Продажи и покупки': ['Продажи и покупки', 'Фурӯш ва харид', 'Sales & Purchases'], 'Склад': ['Склад', 'Анбор', 'Inventory'],
        'Товары': ['Товары', 'Молҳо', 'Products'], 'Финансы': ['Финансы', 'Молия', 'Finance'], 'Сотрудники': ['Сотрудники', 'Кормандон', 'Employees'],
        'Отчёты': ['Отчёты', 'Ҳисоботҳо', 'Reports'], 'Экономический анализ': ['Экономический анализ', 'Таҳлили иқтисодӣ', 'Economic analysis'],
        'Настройки': ['Настройки', 'Танзимот', 'Settings'], 'Рабочий стол': ['Рабочий стол', 'Мизи корӣ', 'Dashboard'],
        'Управление бизнесом': ['Управление бизнесом', 'Идоракунии бизнес', 'Business management'], 'РАБОЧЕЕ ПРОСТРАНСТВО': ['РАБОЧЕЕ ПРОСТРАНСТВО', 'ФАЗОИ КОРӢ', 'WORKSPACE'],
        'РАБОЧИЙ СТОЛ': ['РАБОЧИЙ СТОЛ', 'МИЗИ КОРӢ', 'DASHBOARD'], 'Рабочая среда': ['Рабочая среда', 'Муҳити корӣ', 'Workspace'],
        'Профиль': ['Профиль', 'Профил', 'Profile'], 'Конфиденциальность': ['Конфиденциальность', 'Махфият', 'Privacy'],
        'Всё под контролем': ['Всё под контролем', 'Ҳама чиз зери назорат аст', 'Everything under control'], 'Данные бизнеса защищены': ['Данные бизнеса защищены', 'Маълумоти бизнес ҳифз шудааст', 'Your business data is protected'],
        'Учёт бизнеса в одном месте': ['Учёт бизнеса в одном месте', 'Ҳисоби бизнес дар як ҷо', 'Business management in one place'],
        'Настройки интерфейса': ['Настройки интерфейса', 'Танзимоти интерфейс', 'Interface settings'],
        'ПЕРСОНАЛЬНЫЕ ПРЕДПОЧТЕНИЯ': ['ПЕРСОНАЛЬНЫЕ ПРЕДПОЧТЕНИЯ', 'ТАНЗИМОТИ ШАХСӢ', 'PERSONAL PREFERENCES'],
        'Подстройте HisobPro под себя. Изменения применяются сразу и сохраняются в этом браузере.': ['Подстройте HisobPro под себя. Изменения применяются сразу и сохраняются в этом браузере.', 'HisobPro-ро мувофиқи хоҳиши худ танзим кунед. Тағйирот фавран татбиқ ва дар ин браузер нигоҳ дошта мешаванд.', 'Personalize HisobPro. Changes apply immediately and are saved in this browser.'],
        'Язык интерфейса': ['Язык интерфейса', 'Забони интерфейс', 'Interface language'], 'Выберите язык, на котором удобно работать.': ['Выберите язык, на котором удобно работать.', 'Забонеро интихоб кунед, ки бо он кор кардан бароятон қулай аст.', 'Choose the language you prefer to work in.'],
        'Язык': ['Язык', 'Забон', 'Language'], 'Внешний вид': ['Внешний вид', 'Намуди зоҳирӣ', 'Appearance'], 'Выберите оформление для рабочего пространства.': ['Выберите оформление для рабочего пространства.', 'Намуди фазои кориро интихоб кунед.', 'Choose a look for your workspace.'],
        'Светлая': ['Светлая', 'Равшан', 'Light'], 'Тёмная': ['Тёмная', 'Торик', 'Dark'], 'Текст': ['Текст', 'Матн', 'Text'], 'Настройте начертание и удобный размер текста.': ['Настройте начертание и удобный размер текста.', 'Навъи ҳуруф ва андозаи қулайи матнро интихоб кунед.', 'Choose a typeface and comfortable text size.'],
        'Шрифт': ['Шрифт', 'Ҳуруф', 'Font'], 'Системный': ['Системный', 'Системавӣ', 'System'], 'Размер текста': ['Размер текста', 'Андозаи матн', 'Text size'],
        'Так будет выглядеть текст в HisobPro': ['Так будет выглядеть текст в HisobPro', 'Намуди матн дар HisobPro чунин мешавад', 'This is how text will look in HisobPro'],
        'Ваши настройки сохраняются только в этом браузере. При работе на другом устройстве их можно выбрать заново.': ['Ваши настройки сохраняются только в этом браузере. При работе на другом устройстве их можно выбрать заново.', 'Танзимот танҳо дар ин браузер нигоҳ дошта мешаванд. Дар дастгоҳи дигар онҳоро аз нав интихоб кардан мумкин аст.', 'Your preferences are saved in this browser. You can choose them again on another device.'],
        'Сохранить': ['Сохранить', 'Захира кардан', 'Save'], 'Отмена': ['Отмена', 'Бекор кардан', 'Cancel'], 'Поиск': ['Поиск', 'Ҷустуҷӯ', 'Search'], 'Добавить': ['Добавить', 'Илова кардан', 'Add'], 'Добавить товар': ['Добавить товар', 'Иловаи мол', 'Add product'],
        'Сохранено': ['Сохранено', 'Захира шуд', 'Saved'], 'Загрузка...': ['Загрузка...', 'Боргирӣ...', 'Loading...'], 'Нет данных': ['Нет данных', 'Маълумот нест', 'No data'],
        'Добро пожаловать в HisobPro': ['Добро пожаловать в HisobPro', 'Ба HisobPro хуш омадед', 'Welcome to HisobPro'],
        'Динамика денежных потоков': ['Динамика денежных потоков', 'Тағйирёбии гардиши пул', 'Cash flow trends'], 'Топ товаров': ['Топ товаров', 'Молҳои пешсаф', 'Top products'],
        'Расходы по категориям': ['Расходы по категориям', 'Хароҷот аз рӯи гурӯҳҳо', 'Expenses by category'], 'Войдите, чтобы увидеть показатели': ['Войдите, чтобы увидеть показатели', 'Барои дидани нишондиҳандаҳо ворид шавед', 'Sign in to view your metrics'],
        'Создайте бизнес, чтобы начать': ['Создайте бизнес, чтобы начать', 'Барои оғоз бизнес созед', 'Create a business to get started'],
        'Баланс и движение денег': ['Баланс и движение денег', 'Тавозун ва гардиши пул', 'Balance and cash flow'], 'Принять оплату': ['Принять оплату', 'Қабули пардохт', 'Receive payment'],
        'Оплатить закупку': ['Оплатить закупку', 'Пардохти харид', 'Pay for purchase'], 'История операций': ['История операций', 'Таърихи амалиёт', 'Transaction history'],
        'Выручка и расходы': ['Выручка и расходы', 'Даромад ва хароҷот', 'Revenue and expenses'], 'Добавить расход': ['Добавить расход', 'Иловаи хароҷот', 'Add expense'], 'Журнал расходов': ['Журнал расходов', 'Дафтари хароҷот', 'Expense log'],
        'Что будем сравнивать?': ['Что будем сравнивать?', 'Чиро муқоиса мекунем?', 'What would you like to compare?'], 'Нужно больше данных?': ['Нужно больше данных?', 'Маълумоти бештар лозим аст?', 'Need more data?'],
        'Как читать расчёт?': ['Как читать расчёт?', 'Натиҷаро чӣ гуна фаҳмем?', 'How to read the results'], 'Данные по периодам': ['Данные по периодам', 'Маълумот аз рӯи давра', 'Data by period'],
        'Диаграмма наблюдений': ['Диаграмма наблюдений', 'Диаграммаи мушоҳидаҳо', 'Observation chart'], 'Название исследования': ['Название исследования', 'Номи таҳқиқот', 'Study name'],
        'Поиск товара': ['Поиск товара', 'Ҷустуҷӯи мол', 'Search products'], 'Корзина': ['Корзина', 'Сабад', 'Cart'], 'Новая закупка': ['Новая закупка', 'Хариди нав', 'New purchase'],
        'Состав закупки': ['Состав закупки', 'Таркиби харид', 'Purchase items'], 'Последние закупки': ['Последние закупки', 'Харидҳои охирин', 'Recent purchases'], 'Остатки товаров': ['Остатки товаров', 'Бақияи молҳо', 'Product stock'],
        'Выберите бизнес': ['Выберите бизнес', 'Бизнесро интихоб кунед', 'Select a business'], 'Категория': ['Категория', 'Гурӯҳ', 'Category'], 'Количество': ['Количество', 'Миқдор', 'Quantity'], 'Цена': ['Цена', 'Нарх', 'Price'], 'Дата': ['Дата', 'Сана', 'Date'], 'Сумма': ['Сумма', 'Маблағ', 'Amount']
    };
    let prefs = { ...defaults };
    try { prefs = { ...defaults, ...JSON.parse(localStorage.getItem(storeKey) || '{}') }; } catch { }
    const langIndex = () => ({ ru: 0, tg: 1, en: 2 }[prefs.language] ?? 0);
    const originalNodes = new WeakMap();
    const translate = (value) => translations[value]?.[langIndex()] ?? value;
    function apply() {
        const root = document.documentElement;
        root.lang = { ru: 'ru', tg: 'tg', en: 'en' }[prefs.language] || 'ru';
        root.dataset.theme = prefs.theme === 'dark' ? 'dark' : 'light';
        root.dataset.font = prefs.font || 'system';
        document.body.dataset.toastPosition = prefs.notificationPosition || 'bottom-right';
        root.style.setProperty('--user-font-scale', `${Number(prefs.fontSize) || 100}%`);
        document.querySelectorAll('[data-i18n]').forEach(el => {
            const key = el.getAttribute('data-i18n');
            if (translations[key] && el.textContent !== translate(key)) el.textContent = translate(key);
        });
        document.querySelectorAll('#settingFont option').forEach(option => {
            const raw = option.dataset.rawLabel || option.textContent;
            option.dataset.rawLabel = raw;
            const mapped = translate(raw);
            if (option.textContent !== mapped) option.textContent = mapped;
        });
        document.querySelectorAll('#settingNotificationPosition option').forEach(option => {
            const raw = option.dataset.rawLabel || option.textContent;
            option.dataset.rawLabel = raw;
            const mapped = translate(raw);
            if (option.textContent !== mapped) option.textContent = mapped;
        });
        const walker = document.createTreeWalker(document.body, NodeFilter.SHOW_TEXT);
        let node;
        while ((node = walker.nextNode())) {
            const raw = originalNodes.get(node) ?? node.nodeValue;
            if (!originalNodes.has(node)) originalNodes.set(node, raw);
            const trimmed = raw.trim();
            if (!trimmed || node.parentElement?.closest('[data-i18n-skip]')) continue;
            const mapped = translate(trimmed);
            if (mapped !== trimmed) {
                const next = raw.replace(trimmed, mapped);
                if (node.nodeValue !== next) node.nodeValue = next;
            }
        }
        document.querySelectorAll('[data-i18n-aria]').forEach(el => el.setAttribute('aria-label', translate(el.dataset.i18nAria === 'settings_title' ? 'Настройки' : el.getAttribute('aria-label') || '')));
        document.querySelectorAll('#settingLanguage, #settingFont, #settingFontSize, #settingNotificationPosition').forEach(el => {
            if (el.id === 'settingLanguage') el.value = prefs.language;
            if (el.id === 'settingFont') el.value = prefs.font;
            if (el.id === 'settingFontSize') el.value = prefs.fontSize;
            if (el.id === 'settingNotificationPosition') el.value = prefs.notificationPosition || 'bottom-right';
        });
        const sizeLabel = document.getElementById('fontSizeLabel');
        if (sizeLabel && sizeLabel.textContent !== `${prefs.fontSize}%`) sizeLabel.textContent = `${prefs.fontSize}%`;
        document.querySelectorAll('[data-theme-choice]').forEach(button => button.classList.toggle('selected', button.dataset.themeChoice === prefs.theme));
        const title = document.body.dataset.originalTitle || document.title.split(' — ')[0];
        document.body.dataset.originalTitle = title;
        const nextTitle = `${translate(title)} — HisobPro`;
        if (document.title !== nextTitle) document.title = nextTitle;
    }
    function save() { localStorage.setItem(storeKey, JSON.stringify(prefs)); apply(); }
    document.addEventListener('change', e => {
        if (e.target.id === 'settingLanguage') { prefs.language = e.target.value; save(); }
        if (e.target.id === 'settingFont') { prefs.font = e.target.value; save(); }
        if (e.target.id === 'settingFontSize') { prefs.fontSize = Number(e.target.value); save(); }
        if (e.target.id === 'settingNotificationPosition') { prefs.notificationPosition = e.target.value; save(); }
    });
    document.addEventListener('click', e => {
        const button = e.target.closest('[data-theme-choice]');
        if (button) { prefs.theme = button.dataset.themeChoice; save(); }
    });
    apply();
})();
