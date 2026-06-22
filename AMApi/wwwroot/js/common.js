// ── Auth helpers ──────────────────────────────────────────────────────────
function getToken() {
    return localStorage.getItem('am_token');
}

function getUser() {
    const raw = localStorage.getItem('am_user');
    return raw ? JSON.parse(raw) : null;
}

function logout() {
    localStorage.removeItem('am_token');
    localStorage.removeItem('am_user');
    location.replace('/login.html');
}

function requireAuth() {
    const token = getToken();
    if (!token) {
        location.replace('/login.html');
        return null;
    }
    return getUser();
}

// ── API fetch ─────────────────────────────────────────────────────────────
async function apiFetch(path, options = {}) {
    const token = getToken();
    const headers = {
        'Content-Type': 'application/json',
        ...(token ? { 'Authorization': `Bearer ${token}` } : {}),
        ...options.headers,
    };

    const response = await fetch(path, { ...options, headers });

    if (response.status === 401) {
        logout();
        return;
    }

    if (!response.ok) {
        const text = await response.text();
        throw new Error(`HTTP ${response.status}: ${text}`);
    }

    const ct = response.headers.get('Content-Type') ?? '';
    return ct.includes('application/json') ? response.json() : response.text();
}

// ── Utilities ─────────────────────────────────────────────────────────────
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
