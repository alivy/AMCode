async function apiFetch(path, options = {}) {
    const response = await fetch(path, {
        headers: { 'Content-Type': 'application/json', ...options.headers },
        ...options,
    });
    if (!response.ok) {
        const text = await response.text();
        throw new Error(`HTTP ${response.status}: ${text}`);
    }
    const ct = response.headers.get('Content-Type') ?? '';
    return ct.includes('application/json') ? response.json() : response.text();
}

function formatDate(isoString) {
    if (!isoString) return '-';
    return new Date(isoString).toLocaleString('zh-CN', { hour12: false });
}

function showError(container, message) {
    const div = document.createElement('div');
    div.className = 'empty-state';
    div.style.color = '#d93025';
    div.textContent = message;
    container.replaceChildren(div);
}
