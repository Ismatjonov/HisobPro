(() => {
    const region = document.createElement('div');
    region.className = 'toast-region';
    region.setAttribute('aria-live', 'polite');
    region.setAttribute('aria-atomic', 'false');
    document.body.append(region);

    window.hisobToast = (text, type = 'success') => {
        const message = String(text || '').trim();
        if (!message) return;
        const toast = document.createElement('div');
        toast.className = `app-toast app-toast-${type}`;
        toast.setAttribute('role', type === 'error' ? 'alert' : 'status');
        const mark = document.createElement('span');
        mark.className = 'app-toast-mark';
        mark.setAttribute('aria-hidden', 'true');
        mark.textContent = type === 'error' ? '!' : type === 'info' ? 'i' : '✓';
        const content = document.createElement('span');
        content.className = 'app-toast-content';
        content.textContent = message;
        const close = document.createElement('button');
        close.className = 'app-toast-close';
        close.type = 'button';
        close.setAttribute('aria-label', 'Закрыть уведомление');
        close.textContent = '×';
        const dismiss = () => { toast.classList.add('is-leaving'); setTimeout(() => toast.remove(), 180); };
        close.addEventListener('click', dismiss);
        toast.append(mark, content, close);
        region.append(toast);
        const timer = setTimeout(dismiss, type === 'error' ? 7000 : 5200);
        close.addEventListener('click', () => clearTimeout(timer), { once: true });
    };

    const observer = new MutationObserver(records => {
        const changed = new Set();
        for (const record of records) {
            const node = record.target.nodeType === Node.ELEMENT_NODE ? record.target : record.target.parentElement;
            const status = node?.closest('[role="status"], [role="alert"]');
            if (status && !status.closest('.toast-region')) changed.add(status);
        }
        for (const status of changed) {
            if (status.hidden || status.classList.contains('hidden')) continue;
            const text = status.textContent.trim();
            if (!text) continue;
            const type = status.classList.contains('error') ? 'error' : status.classList.contains('success') ? 'success' : 'info';
            window.hisobToast(text, type);
        }
    });
    observer.observe(document.body, { childList: true, subtree: true, characterData: true, attributes: true, attributeFilter: ['class', 'hidden'] });
})();
