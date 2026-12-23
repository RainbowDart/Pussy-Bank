const API_URL = (location.hostname === 'localhost' || location.hostname === '127.0.0.1')
    ? 'http://localhost:5088/api'
    : `${location.protocol}//${location.hostname}:5088/api`;

let token = localStorage.getItem('token') || '';
let currentUser = localStorage.getItem('user') ? JSON.parse(localStorage.getItem('user')) : null;
let currentUserRole = 'User';
let currentUserId = null;
let pendingEmail = '';
let pendingPassword = '';
let confirmTimerId = null;

const SECTION_META = {
    accounts:     { title: 'Счета',        sub: 'Остатки, реквизиты и открытие нового счёта' },
    cards:        { title: 'Карты',        sub: 'Выпуск, блокировка и управление картами' },
    transfers:    { title: 'Переводы',     sub: 'Переводы между счетами' },
    credits:      { title: 'Кредиты',      sub: 'Оформление и обслуживание кредитов' },
    transactions: { title: 'История',      sub: 'Все операции по счетам' },
    cashbacks:    { title: 'Кешбек',       sub: 'Категории и начисленный кешбек' },
    stocks:       { title: 'Акции',        sub: 'Котировки и инвестиционный портфель' },
    support:      { title: 'Поддержка',    sub: 'Обращения в банк' },
    admin:        { title: 'Админ',        sub: 'Управление пользователями и ролями' }
};

// === ТЕМЫ ===
function applySavedTheme() {
    const savedTheme = localStorage.getItem('theme') || 'dark';
    document.documentElement.setAttribute('data-theme', savedTheme);
    const sel = document.getElementById('theme-select');
    if (sel) sel.value = savedTheme;
}

function changeTheme(theme) {
    document.documentElement.setAttribute('data-theme', theme);
    localStorage.setItem('theme', theme);
}

// === ВКЛАДКИ АВТОРИЗАЦИИ ===
function switchTab(name) {
    document.querySelectorAll('.form').forEach(f => f.classList.remove('active'));

    document.querySelectorAll('.tab').forEach(t => {
        t.classList.toggle('active', t.dataset.tab === name);
    });

    const form = document.getElementById(name + '-form');
    if (form) form.classList.add('active');

    updatePromo(name);
    const err = document.getElementById('auth-error');
    if (err) err.textContent = '';
}

function updatePromo(name) {
    const tag = document.getElementById('promo-tag');
    const title = document.getElementById('promo-title');
    const sub = document.getElementById('promo-sub');
    const footerMode = document.getElementById('promo-footer-mode');
    if (!tag) return;

    if (name === 'register') {
        tag.textContent = 'НОВЫЙ КЛИЕНТ';
        title.innerHTML = 'Доступ к банку<br>за пару минут.';
        sub.textContent = 'Создайте учётную запись, чтобы открывать счета, выпускать карты и управлять финансами.';
        footerMode.textContent = 'РЕГИСТРАЦИЯ';
    } else if (name === 'confirm') {
        tag.textContent = 'ПОДТВЕРЖДЕНИЕ';
        title.innerHTML = 'Один шаг<br>до доступа.';
        sub.textContent = 'Введите код из письма, чтобы активировать аккаунт и войти в клиентский кабинет.';
        footerMode.textContent = 'EMAIL-ПОДТВЕРЖДЕНИЕ';
    } else {
        tag.textContent = 'ЧАСТНЫЙ КАБИНЕТ';
        title.innerHTML = 'Банк, который<br>работает в вашем ритме.';
        sub.textContent = 'Счета, карты, переводы, кредиты, кешбек и инвестиции — в одном защищённом пространстве.';
        footerMode.textContent = 'JWT-АВТОРИЗАЦИЯ';
    }
}

document.querySelectorAll('.tab').forEach(tab => {
    tab.addEventListener('click', () => switchTab(tab.dataset.tab));
});

// === НАВИГАЦИЯ ДАШБОРДА ===
document.querySelectorAll('.nav-tab').forEach(tab => {
    tab.addEventListener('click', () => {
        document.querySelectorAll('.nav-tab').forEach(t => t.classList.remove('active'));
        document.querySelectorAll('.panel').forEach(p => p.classList.remove('active'));
        tab.classList.add('active');
        const section = tab.dataset.section;
        const panel = document.getElementById(section);
        if (panel) panel.classList.add('active');
        updateSectionHeader(section);
    });
});

function updateSectionHeader(section) {
    const meta = SECTION_META[section];
    if (!meta) return;
    const t = document.getElementById('section-title');
    const s = document.getElementById('section-sub');
    if (t) t.textContent = meta.title;
    if (s) s.textContent = meta.sub;
}

// === API ===
async function apiCall(endpoint, method = 'GET', body = null) {
    const headers = { 'Content-Type': 'application/json' };
    if (token) headers['Authorization'] = `Bearer ${token}`;
    const options = { method, headers };
    if (body) options.body = JSON.stringify(body);

    const res = await fetch(`${API_URL}${endpoint}`, options);
    const text = await res.text();

    if (!res.ok) {
        throw new Error(text || 'Ошибка запроса');
    }
    if (!text) return null;
    try { return JSON.parse(text); } catch { return null; }
}

// === АВТОРИЗАЦИЯ ===
function isValidEmail(email) {
    return /^[^@\s]+@[^@\s]+\.[^@\s]+$/.test(email);
}

function parseTokenPayload() {
    const payload = JSON.parse(atob(token.split('.')[1]));
    const rawName = payload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name'] || payload.name || '';
    const bytes = new Uint8Array([...rawName].map(c => c.charCodeAt(0)));
    const decoder = new TextDecoder('utf-8');
    const rawId = payload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier'] || payload.nameid || payload.sub;
    currentUserId = rawId ? parseInt(rawId) : null;
    currentUser = { name: decoder.decode(bytes), id: currentUserId };
    currentUserRole = payload['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'] || 'User';
}

async function login(emailOverride = null, passwordOverride = null) {
    const email = (emailOverride || document.getElementById('login-email').value || '').trim();
    const password = passwordOverride || document.getElementById('login-password').value;

    if (!isValidEmail(email)) {
        document.getElementById('auth-error').textContent = 'Введите корректный email';
        return;
    }

    try {
        const data = await apiCall('/Auth/login', 'POST', { email, password });
        token = data.token;
        localStorage.setItem('token', token);

        parseTokenPayload();
        localStorage.setItem('user', JSON.stringify(currentUser));

        document.getElementById('auth-error').textContent = '';
        showDashboard();
    } catch (e) {
        document.getElementById('auth-error').textContent = 'Неверный email или пароль';
    }
}

async function register() {
    const fullName = document.getElementById('reg-name').value;
    const email = document.getElementById('reg-email').value.trim();
    const password = document.getElementById('reg-password').value;

    if (!isValidEmail(email)) {
        document.getElementById('auth-error').textContent = 'Введите корректный email';
        return;
    }

    try {
        await apiCall('/Auth/register', 'POST', { email, password, fullName });
        pendingEmail = email;
        pendingPassword = password;
        document.getElementById('confirm-code').value = '';
        resetResendButton();
        switchTab('confirm');
        startConfirmTimer(Date.now() + 15 * 60 * 1000);
    } catch (e) {
        document.getElementById('auth-error').textContent = 'Ошибка регистрации: ' + e.message;
    }
}

function startConfirmTimer(expiresAt) {
    if (confirmTimerId) clearInterval(confirmTimerId);
    const el = document.getElementById('confirm-timer');
    if (!el) return;

    const update = () => {
        const left = Math.max(0, Math.floor((expiresAt - Date.now()) / 1000));
        if (left <= 0) {
            el.textContent = 'Код истёк — запросите новый';
            el.style.color = 'var(--danger)';
            clearInterval(confirmTimerId);
            return;
        }
        const m = String(Math.floor(left / 60)).padStart(2, '0');
        const s = String(left % 60).padStart(2, '0');
        el.textContent = `Код действует ещё ${m}:${s}`;
        el.style.color = 'var(--text-muted)';
    };
    update();
    confirmTimerId = setInterval(update, 1000);
}

async function confirmEmail() {
    const code = document.getElementById('confirm-code').value.trim();
    if (!code) {
        document.getElementById('auth-error').textContent = 'Введите код';
        return;
    }
    try {
        await apiCall('/Auth/confirm', 'POST', { email: pendingEmail, code });
        if (confirmTimerId) clearInterval(confirmTimerId);
        await login(pendingEmail, pendingPassword);
    } catch (e) {
        document.getElementById('auth-error').textContent = 'Ошибка подтверждения: ' + e.message;
    }
}

function backToLogin() {
    pendingEmail = '';
    pendingPassword = '';
    if (confirmTimerId) clearInterval(confirmTimerId);
    switchTab('login');
}

async function resendCode() {
    if (!pendingEmail) {
        setResendStatus('Сначала зарегистрируйтесь или укажите email', true);
        return;
    }
    const btn = document.getElementById('resend-btn');
    if (btn.disabled) return;
    btn.disabled = true;
    try {
        const res = await apiCall('/Auth/resend', 'POST', { email: pendingEmail });
        setResendStatus(res?.message || 'Код отправлен повторно', false);
        startConfirmTimer(Date.now() + 15 * 60 * 1000);
        let sec = 30;
        const timer = setInterval(() => {
            sec--;
            if (sec <= 0) {
                clearInterval(timer);
                btn.disabled = false;
                btn.textContent = 'Отправить код повторно';
            } else {
                btn.textContent = `Отправить код повторно (${sec})`;
            }
        }, 1000);
    } catch (e) {
        btn.disabled = false;
        setResendStatus('Ошибка: ' + e.message, true);
    }
}

function resetResendButton() {
    const btn = document.getElementById('resend-btn');
    if (btn) {
        btn.disabled = false;
        btn.textContent = 'Отправить код повторно';
    }
    setResendStatus('', false);
}

function setResendStatus(text, isError) {
    const el = document.getElementById('resend-status');
    if (!el) return;
    el.textContent = text || '';
    el.style.color = isError ? 'var(--danger)' : 'var(--success)';
    el.style.marginTop = '8px';
    el.style.fontSize = '12px';
}

function logout() {
    token = '';
    currentUser = null;
    currentUserRole = 'User';
    currentUserId = null;
    localStorage.removeItem('token');
    localStorage.removeItem('user');
    document.getElementById('dashboard-screen').classList.remove('active');
    document.getElementById('auth-screen').classList.add('active');
    switchTab('login');
}

function showDashboard() {
    document.getElementById('auth-screen').classList.remove('active');
    document.getElementById('dashboard-screen').classList.add('active');
    document.getElementById('user-name').textContent = currentUser?.name || '';
    const roleEl = document.getElementById('user-role');
    if (roleEl) roleEl.textContent = currentUserRole.toUpperCase();
    const badge = document.getElementById('access-badge');
    if (badge) badge.textContent = currentUserRole.toUpperCase();

    const adminTab = document.getElementById('admin-tab');
    const addStockBtn = document.getElementById('add-stock-btn');

    if (currentUserRole === 'Admin') {
        if (adminTab) adminTab.style.display = 'flex';
        if (addStockBtn) addStockBtn.style.display = 'inline-block';
        loadUsers();
    } else {
        if (adminTab) adminTab.style.display = 'none';
        if (addStockBtn) addStockBtn.style.display = 'none';
    }

    loadAllData();
}

// === ЗАГРУЗКА ДАННЫХ ===
async function loadAllData() {
    try {
        const [accounts, cards, credits, transactions, cashbacks, stocks, portfolio, support] = await Promise.all([
            apiCall('/Accounts'),
            apiCall('/Cards'),
            apiCall('/Credits'),
            apiCall('/Transactions'),
            apiCall('/Cashbacks'),
            apiCall('/Stocks'),
            apiCall('/Stocks/portfolio'),
            apiCall('/Support')
        ]);
        renderAccounts(accounts);
        renderCards(cards);
        renderCredits(credits);
        renderTransactions(transactions);
        renderCashbacks(cashbacks);
        renderStocks(stocks);
        renderPortfolio(portfolio);
        renderSupport(support);
        renderAdminSupport(support);

        if (currentUserRole === 'Admin') {
            const block = document.getElementById('pending-credits-block');
            if (block) block.style.display = 'block';
            const pending = await apiCall('/Credits/pending');
            renderPendingCredits(pending);
        } else {
            const block = document.getElementById('pending-credits-block');
            if (block) block.style.display = 'none';
        }
    } catch (e) {
        console.error(e);
    }
}

// === ОТРИСОВКА ===
function renderAccounts(accounts) {
    const list = document.getElementById('accounts-list');
    const fromSel = document.getElementById('from-account');
    const toSel = document.getElementById('to-account');
    list.innerHTML = '';
    fromSel.innerHTML = '';
    toSel.innerHTML = '';
    let total = 0;

    accounts.forEach(a => {
        total += a.balance;
        const delBtn = currentUserRole === 'Admin'
            ? `<button class="btn btn-small btn-danger" onclick="deleteAccount(${a.id})">Удалить</button>`
            : '';
        list.innerHTML += `
            <div class="item">
                <div class="info">
                    <div class="title">${a.accountNumber}</div>
                    <div class="meta">${a.type} • от ${new Date(a.createdAt).toLocaleDateString()} • Пользователь #${a.userId}</div>
                </div>
                <div style="display:flex;align-items:center;gap:12px">
                    <div class="title">${a.balance.toFixed(2)} <span style="color:var(--text-muted);font-size:11px">${a.currency}</span></div>
                    ${delBtn}
                </div>
            </div>
        `;
        fromSel.innerHTML += `<option value="${a.id}">${a.accountNumber} (${a.balance} ${a.currency})</option>`;
        toSel.innerHTML += `<option value="${a.id}">${a.accountNumber}</option>`;
    });

    const countEl = document.getElementById('accounts-count');
    if (countEl) countEl.textContent = accounts.length;
    document.getElementById('total-balance').textContent = total.toFixed(2) + ' ₽';
}

function renderCards(cards) {
    const grid = document.getElementById('cards-list');
    grid.innerHTML = '';
    cards.forEach(c => {
        const delBtn = currentUserRole === 'Admin'
            ? `<button class="btn btn-small btn-danger" onclick="deleteCard(${c.id})">Удалить</button>`
            : '';
        const design = c.design || 'classic';
        grid.innerHTML += `
            <div class="card-item card-design-${design}">
                <div style="display:flex;justify-content:space-between;align-items:center">
                    <div class="status">${c.status}</div>
                    <span style="font-size:11px;opacity:0.8">${design.toUpperCase()}</span>
                </div>
                <div class="number">${c.cardNumber.replace(/(\d{4})/g, '$1 ').trim()}</div>
                <div>
                    <div class="holder">${c.cardHolder}</div>
                    <div style="font-size:12px">${c.expiryDate}</div>
                    <div class="card-cvv">
                        <span>CVV:</span>
                        <span class="cvv-value" id="cvv-${c.id}">•••</span>
                        <button type="button" onclick="toggleCvv(${c.id}, '${c.cvv}')">👁</button>
                    </div>
                </div>
                <div class="card-actions">
                    <button class="btn btn-small" onclick="openCardDesignForm(${c.id}, '${design}')">Дизайн</button>
                    <button class="btn btn-small btn-danger" onclick="blockCard(${c.id})">Блокировать</button>
                    ${delBtn}
                </div>
            </div>
        `;
    });
}

function toggleCvv(cardId, cvv) {
    const el = document.getElementById('cvv-' + cardId);
    if (!el) return;
    if (el.textContent === '•••') {
        el.textContent = cvv;
        setTimeout(() => {
            if (el.textContent === cvv) el.textContent = '•••';
        }, 10000);
    } else {
        el.textContent = '•••';
    }
}

function openCardDesignForm(cardId, currentDesign) {
    const designs = [
        { key: 'classic', name: 'Классика' },
        { key: 'dark', name: 'Тёмная' },
        { key: 'gradient', name: 'Градиент' },
        { key: 'gold', name: 'Золото' }
    ];
    const options = designs.map(d =>
        `<option value="${d.key}" ${d.key === currentDesign ? 'selected' : ''}>${d.name}</option>`
    ).join('');
    openModal('Дизайн карты', `
        <label>Выберите дизайн</label>
        <select id="card-design-select">${options}</select>
        <button class="btn" onclick="changeCardDesign(${cardId})">Применить</button>
    `);
}

async function changeCardDesign(cardId) {
    const design = document.getElementById('card-design-select').value;
    try {
        await apiCall(`/Cards/${cardId}/design`, 'PATCH', { design });
        closeModal();
        loadAllData();
    } catch (e) {
        alert('Ошибка: ' + e.message);
    }
}

function renderCredits(credits) {
    const list = document.getElementById('credits-list');
    list.innerHTML = '';
    credits.forEach(c => {
        const delBtn = currentUserRole === 'Admin'
            ? `<button class="btn btn-small btn-danger" onclick="deleteCredit(${c.id})">Удалить</button>`
            : '';
        const isOwner = c.userId === currentUserId;
        const repayBtn = (c.status === 'Active' && isOwner)
            ? `<button class="btn btn-small" onclick="openRepayForm(${c.id}, ${c.remainingDebt}, ${c.interestRate})">Погасить</button>`
            : '';
        const statusColor = c.status === 'Active' ? 'var(--success)'
            : c.status === 'Pending' ? 'var(--primary)'
            : c.status === 'Rejected' ? 'var(--danger)'
            : 'var(--text-muted)';

        const details = c.status === 'Pending'
            ? `<div class="meta">Запрошено: ${c.requestedAmount} ₽ • ${c.requestedRate}% • ${c.requestedTermMonths} мес.</div>`
            : `<div class="meta">Ставка: ${c.interestRate}% • Срок: ${c.termMonths} мес.</div>
               <div class="meta">Платёж: ${c.monthlyPayment} ₽ • Остаток: ${c.remainingDebt} ₽</div>`;

        const reject = c.rejectReason ? `<div class="meta" style="color:var(--danger)">Причина: ${c.rejectReason}</div>` : '';

        list.innerHTML += `
            <div class="item">
                <div class="info">
                    <div class="title">Кредит #${c.id}</div>
                    ${details}
                    ${reject}
                </div>
                <div style="text-align:right">
                    <div class="title">${c.amount} ₽</div>
                    <div class="meta" style="color:${statusColor}">${c.status}</div>
                    <div style="display:flex;gap:6px;margin-top:6px">
                        ${repayBtn}
                        ${delBtn}
                    </div>
                </div>
            </div>
        `;
    });
}

function renderPendingCredits(pending) {
    const list = document.getElementById('pending-credits-list');
    if (!list) return;
    list.innerHTML = '';
    if (!pending || pending.length === 0) {
        list.innerHTML = `<div class="meta">Нет заявок на рассмотрении</div>`;
        return;
    }
    pending.forEach(c => {
        list.innerHTML += `
            <div class="item">
                <div class="info">
                    <div class="title">Заявка #${c.id} — пользователь #${c.userId}</div>
                    <div class="meta">Сумма: ${c.requestedAmount} ₽ • Ставка: ${c.requestedRate}% • Срок: ${c.requestedTermMonths} мес.</div>
                    <div class="meta">${new Date(c.issuedAt).toLocaleString()}</div>
                </div>
                <div style="display:flex;gap:6px">
                    <button class="btn btn-small" onclick="openApproveForm(${c.id}, ${c.requestedAmount}, ${c.requestedRate}, ${c.requestedTermMonths})">Одобрить</button>
                    <button class="btn btn-small btn-danger" onclick="rejectCredit(${c.id})">Отклонить</button>
                </div>
            </div>
        `;
    });
}

function renderTransactions(transactions) {
    const list = document.getElementById('transactions-list');
    list.innerHTML = '';
    if (!transactions || transactions.length === 0) {
        list.innerHTML = `<div class="meta">Операций пока нет</div>`;
        return;
    }

    let lastDate = '';
    transactions.forEach(t => {
        const dt = new Date(t.date);
        const dateKey = dt.toLocaleDateString();
        if (dateKey !== lastDate) {
            lastDate = dateKey;
            list.innerHTML += `<div class="meta" style="margin-top:10px;font-weight:600;color:var(--text-muted)">${dateKey}</div>`;
        }

        const msg = t.message ? `<div class="meta">Сообщение: ${t.message}</div>` : '';
        list.innerHTML += `
            <div class="item">
                <div class="info">
                    <div class="title">${t.type}</div>
                    <div class="meta">${dt.toLocaleTimeString()}</div>
                    ${msg}
                </div>
                <div class="title">${t.amount} ₽</div>
            </div>
        `;
    });
}

function renderCashbacks(cashbacks) {
    const list = document.getElementById('cashbacks-list');
    list.innerHTML = '';
    cashbacks.forEach(c => {
        const delBtn = currentUserRole === 'Admin'
            ? `<button class="btn btn-small btn-danger" onclick="deleteCashback(${c.id})">Удалить</button>`
            : '';
        const categoryName = c.category ? c.category.name : 'Категория';
        const categoryPercent = c.category ? c.category.percent : 0;
        const week = c.weekKey ? ` • ${c.weekKey}` : '';
        list.innerHTML += `
            <div class="item">
                <div class="info">
                    <div class="title">${categoryName}</div>
                    <div class="meta">Кешбек: ${categoryPercent}%${week}</div>
                </div>
                <div style="text-align:right">
                    <div class="title">${c.balance} ₽</div>
                    ${delBtn}
                </div>
            </div>
        `;
    });
}

function renderStocks(stocks) {
    const list = document.getElementById('stocks-list');
    list.innerHTML = '';
    stocks.forEach(s => {
        const delBtn = currentUserRole === 'Admin'
            ? `<button class="btn btn-small btn-danger" onclick="deleteStock(${s.id})">Удалить</button>`
            : '';
        list.innerHTML += `
            <div class="item">
                <div class="info">
                    <div class="title">${s.ticker}</div>
                    <div class="meta">${s.companyName}</div>
                </div>
                <div style="text-align:right">
                    <div class="title">${s.price} ₽</div>
                    <div style="display:flex;gap:6px;margin-top:6px">
                        <button class="btn btn-small" onclick="openBuyStockForm(${s.id}, '${s.ticker}', ${s.price})">Купить</button>
                        <button class="btn btn-small" onclick="openChart('${s.ticker}')">График</button>
                        ${delBtn}
                    </div>
                </div>
            </div>
        `;
    });
}

function renderPortfolio(portfolio) {
    const list = document.getElementById('portfolio-list');
    list.innerHTML = '';
    const items = portfolio?.items || [];

    if (items.length === 0) {
        list.innerHTML = `<div class="meta">Портфель пуст</div>`;
        return;
    }

    items.forEach(p => {
        const profitColor = p.profit >= 0 ? 'var(--success)' : 'var(--danger)';
        const delBtn = currentUserRole === 'Admin'
            ? `<button class="btn btn-small btn-danger" onclick="deletePortfolioItem(${p.id})">Удалить</button>`
            : '';
        list.innerHTML += `
            <div class="item">
                <div class="info">
                    <div class="title">${p.ticker} — ${p.companyName}</div>
                    <div class="meta">${p.quantity} шт. • средняя ${p.averagePrice.toFixed(2)} ₽ • текущая ${p.currentPrice.toFixed(2)} ₽ • стоимость ${p.currentValue.toFixed(2)} ₽</div>
                </div>
                <div style="text-align:right">
                    <div class="title" style="color:${profitColor}">${p.profit.toFixed(2)} ₽</div>
                    <div style="display:flex;gap:6px;margin-top:6px;justify-content:flex-end">
                        <button class="btn btn-small" onclick="openSellStockForm(${p.stockId}, '${p.ticker}', ${p.currentPrice}, ${p.quantity})">Продать</button>
                        ${delBtn}
                    </div>
                </div>
            </div>
        `;
    });

    const totalColor = portfolio.totalProfit >= 0 ? 'var(--success)' : 'var(--danger)';
    list.innerHTML += `
        <div class="item" style="border-left-color:var(--primary);background:var(--primary-soft)">
            <div class="info">
                <div class="title">Итого по портфелю</div>
                <div class="meta">Вложено: ${portfolio.totalInvested.toFixed(2)} ₽ • Текущая стоимость: ${portfolio.totalCurrent.toFixed(2)} ₽</div>
            </div>
            <div style="text-align:right">
                <div class="title" style="color:${totalColor}">${portfolio.totalProfit.toFixed(2)} ₽</div>
            </div>
        </div>
    `;
}

function renderSupport(tickets) {
    const list = document.getElementById('support-list');
    list.innerHTML = '';
    tickets.forEach(t => {
        const delBtn = currentUserRole === 'Admin'
            ? `<button class="btn btn-small btn-danger" onclick="deleteSupport(${t.id})">Удалить</button>`
            : '';
        const reply = t.reply
            ? `<div class="meta" style="color:var(--success);margin-top:6px">Ответ банка: ${t.reply}</div>`
            : '';
        list.innerHTML += `
            <div class="item">
                <div class="info">
                    <div class="title">${t.subject}</div>
                    <div class="meta">${t.message}</div>
                    ${reply}
                </div>
                <div style="text-align:right">
                    <div class="meta">${t.status}</div>
                    ${delBtn}
                </div>
            </div>
        `;
    });
}

function renderAdminSupport(tickets) {
    const list = document.getElementById('admin-support-list');
    if (!list) return;
    if (currentUserRole !== 'Admin') {
        list.innerHTML = '';
        return;
    }
    list.innerHTML = '';
    if (!tickets || tickets.length === 0) {
        list.innerHTML = `<div class="meta">Тикетов нет</div>`;
        return;
    }
    tickets.forEach(t => {
        const replyBlock = t.reply
            ? `<div class="meta" style="color:var(--success)">Ответ: ${t.reply}</div>`
            : `<div style="display:flex;gap:6px;margin-top:8px">
                 <input type="text" id="reply-${t.id}" placeholder="Ответ пользователю" style="flex:1">
                 <button class="btn btn-small" onclick="replyTicket(${t.id})">Ответить</button>
               </div>`;
        list.innerHTML += `
            <div class="item">
                <div class="info" style="flex:1">
                    <div class="title">#${t.id} — ${t.subject} (пользователь #${t.userId})</div>
                    <div class="meta">${t.message}</div>
                    ${replyBlock}
                </div>
                <div style="text-align:right">
                    <div class="meta">${t.status}</div>
                </div>
            </div>
        `;
    });
}

function renderUsers(users) {
    const list = document.getElementById('users-list');
    if (!list) return;
    list.innerHTML = '';
    users.forEach(u => {
        list.innerHTML += `
            <div class="item">
                <div class="info">
                    <div class="title">${u.fullName} (ID: ${u.id})</div>
                    <div class="meta">${u.email} • ${u.role}</div>
                </div>
                <div style="display:flex;gap:8px;align-items:center">
                    <select onchange="changeRole(${u.id}, this.value)" style="width:auto">
                        <option value="User" ${u.role === 'User' ? 'selected' : ''}>User</option>
                        <option value="Employee" ${u.role === 'Employee' ? 'selected' : ''}>Employee</option>
                        <option value="Admin" ${u.role === 'Admin' ? 'selected' : ''}>Admin</option>
                    </select>
                    <button class="btn btn-small btn-danger" onclick="deleteUser(${u.id})">Удалить</button>
                </div>
            </div>
        `;
    });
}

// === МОДАЛКА ===
function openModal(title, bodyHtml) {
    document.getElementById('modal-title').textContent = title;
    document.getElementById('modal-body').innerHTML = bodyHtml;
    document.getElementById('modal').classList.add('active');
}

function closeModal() {
    document.getElementById('modal').classList.remove('active');
}

// === ДЕЙСТВИЯ ===
function openAccountForm() {
    openModal('Открыть счёт', `
        <label>Начальный баланс</label>
        <input type="number" id="acc-balance-modal" value="0">
        <label>Валюта</label>
        <select id="acc-currency-modal"><option value="RUB">RUB</option><option value="USD">USD</option><option value="EUR">EUR</option></select>
        <label>Тип</label>
        <select id="acc-type-modal"><option value="Debit">Дебетовый</option><option value="Credit">Кредитный</option><option value="Broker">Брокерский</option></select>
        <button class="btn" onclick="createAccount()">Создать</button>
    `);
}

async function createAccount() {
    const balance = parseFloat(document.getElementById('acc-balance-modal').value) || 0;
    const currency = document.getElementById('acc-currency-modal').value;
    const type = document.getElementById('acc-type-modal').value;
    try {
        await apiCall('/Accounts', 'POST', { balance, currency, type });
        closeModal();
        loadAllData();
    } catch (e) { alert('Ошибка: ' + e.message); }
}

async function createAccountFromSidebar() {
    const balance = parseFloat(document.getElementById('acc-balance').value) || 0;
    const currency = document.getElementById('acc-currency').value;
    const type = document.getElementById('acc-type').value;
    try {
        await apiCall('/Accounts', 'POST', { balance, currency, type });
        loadAllData();
    } catch (e) { alert('Ошибка: ' + e.message); }
}

async function deleteAccount(id) {
    if (!confirm('Удалить счёт?')) return;
    try { await apiCall(`/Accounts/${id}`, 'DELETE'); loadAllData(); }
    catch (e) { alert('Ошибка: ' + e.message); }
}

function openCardForm() {
    const accountsHtml = Array.from(document.getElementById('from-account').options)
        .map(o => `<option value="${o.value}">${o.text}</option>`).join('');
    openModal('Выпустить карту', `
        <label>Счёт для привязки</label>
        <select id="card-account">${accountsHtml}</select>
        <button class="btn" onclick="createCard()">Выпустить</button>
    `);
}

async function createCard() {
    const accountId = parseInt(document.getElementById('card-account').value);
    try { await apiCall('/Cards', 'POST', { accountId }); closeModal(); loadAllData(); }
    catch (e) { alert('Ошибка: ' + e.message); }
}

async function blockCard(id) {
    if (!confirm('Заблокировать карту?')) return;
    try { await apiCall(`/Cards/${id}/block`, 'PATCH'); loadAllData(); }
    catch (e) { alert('Ошибка: ' + e.message); }
}

async function deleteCard(id) {
    if (!confirm('Удалить карту?')) return;
    try { await apiCall(`/Cards/${id}`, 'DELETE'); loadAllData(); }
    catch (e) { alert('Ошибка: ' + e.message); }
}

function onTransferModeChange() {
    const mode = document.getElementById('transfer-mode').value;
    document.getElementById('transfer-target-account').style.display = mode === 'account' ? 'block' : 'none';
    document.getElementById('transfer-target-email').style.display = mode === 'email' ? 'block' : 'none';
    document.getElementById('transfer-target-name').style.display = mode === 'name' ? 'block' : 'none';
}

async function makeTransfer() {
    const from = parseInt(document.getElementById('from-account').value);
    const mode = document.getElementById('transfer-mode').value;
    const amount = parseFloat(document.getElementById('transfer-amount').value);
    const message = document.getElementById('transfer-message').value.trim();
    const resultEl = document.getElementById('transfer-result');

    if (!amount || amount <= 0) {
        resultEl.textContent = 'Введите сумму больше нуля';
        resultEl.style.color = 'var(--danger)';
        return;
    }

    let payload = { fromAccountId: from, amount, message };

    if (mode === 'account') {
        payload.toAccountId = parseInt(document.getElementById('to-account').value);
    } else if (mode === 'email') {
        const email = document.getElementById('to-email').value.trim();
        if (!isValidEmail(email)) {
            resultEl.textContent = 'Введите корректный email получателя';
            resultEl.style.color = 'var(--danger)';
            return;
        }
        payload.toEmail = email;
    } else {
        const name = document.getElementById('to-name').value.trim();
        if (!name) {
            resultEl.textContent = 'Введите имя получателя';
            resultEl.style.color = 'var(--danger)';
            return;
        }
        payload.toName = name;
    }

    try {
        const res = await apiCall('/Transfers', 'POST', payload);
        resultEl.textContent = res.message;
        resultEl.style.color = 'var(--success)';
        document.getElementById('transfer-amount').value = '';
        document.getElementById('transfer-message').value = '';
        loadAllData();
    } catch (e) {
        resultEl.textContent = 'Ошибка: ' + e.message;
        resultEl.style.color = 'var(--danger)';
    }
}

function openCreditForm() {
    openModal('Заявка на кредит', `
        <label>Желаемая сумма</label>
        <input type="number" id="cr-amount" value="100000">
        <label>Желаемая ставка (%)</label>
        <input type="number" id="cr-rate" value="15.5">
        <label>Желаемый срок (мес.)</label>
        <input type="number" id="cr-term" value="12">
        <p class="form-hint">Заявка уйдёт сотруднику или админу на рассмотрение.</p>
        <button class="btn" onclick="createCredit()">Отправить заявку</button>
    `);
}

async function createCredit() {
    const amount = parseFloat(document.getElementById('cr-amount').value);
    const interestRate = parseFloat(document.getElementById('cr-rate').value);
    const termMonths = parseInt(document.getElementById('cr-term').value);
    try {
        await apiCall('/Credits', 'POST', { amount, interestRate, termMonths });
        closeModal();
        loadAllData();
    } catch (e) { alert('Ошибка: ' + e.message); }
}

function openApproveForm(id, amount, rate, term) {
    openModal('Одобрить кредит #' + id, `
        <label>Сумма</label>
        <input type="number" id="ap-amount" value="${amount}">
        <label>Ставка (%)</label>
        <input type="number" id="ap-rate" value="${rate}">
        <label>Срок (мес.)</label>
        <input type="number" id="ap-term" value="${term}">
        <button class="btn" onclick="approveCredit(${id})">Одобрить</button>
    `);
}

async function approveCredit(id) {
    const amount = parseFloat(document.getElementById('ap-amount').value);
    const interestRate = parseFloat(document.getElementById('ap-rate').value);
    const termMonths = parseInt(document.getElementById('ap-term').value);
    try {
        await apiCall(`/Credits/${id}/approve`, 'PATCH', { amount, interestRate, termMonths });
        closeModal();
        loadAllData();
    } catch (e) { alert('Ошибка: ' + e.message); }
}

async function rejectCredit(id) {
    const reason = prompt('Причина отказа (необязательно):') || '';
    try {
        await apiCall(`/Credits/${id}/reject`, 'PATCH', { reason });
        loadAllData();
    } catch (e) { alert('Ошибка: ' + e.message); }
}

function openRepayForm(id, remainingDebt, rate) {
    const monthlyInterest = (remainingDebt * rate / 100 / 12).toFixed(2);
    const accountsHtml = Array.from(document.getElementById('from-account').options)
        .map(o => `<option value="${o.value}">${o.text}</option>`).join('');
    openModal('Погашение кредита #' + id, `
        <label>Счёт списания</label>
        <select id="repay-account">${accountsHtml}</select>
        <label>Режим</label>
        <select id="repay-mode" onchange="onRepayModeChange(${remainingDebt})">
            <option value="partial">Частичное погашение</option>
            <option value="interest">Только проценты (${monthlyInterest} ₽)</option>
            <option value="full">Полное досрочное (${remainingDebt} ₽)</option>
        </select>
        <div id="repay-amount-block">
            <label>Сумма</label>
            <input type="number" id="repay-amount" value="1000">
        </div>
        <button class="btn" onclick="repayCredit(${id})">Оплатить</button>
    `);
}

function onRepayModeChange(remainingDebt) {
    const mode = document.getElementById('repay-mode').value;
    const block = document.getElementById('repay-amount-block');
    block.style.display = mode === 'partial' ? 'block' : 'none';
}

async function repayCredit(id) {
    const accountId = parseInt(document.getElementById('repay-account').value);
    const mode = document.getElementById('repay-mode').value;
    const amount = mode === 'partial' ? parseFloat(document.getElementById('repay-amount').value) : 0;
    try {
        const res = await apiCall(`/Credits/${id}/repay`, 'POST', { accountId, amount, mode });
        alert(res.message);
        closeModal();
        loadAllData();
    } catch (e) { alert('Ошибка: ' + e.message); }
}

async function deleteCredit(id) {
    if (!confirm('Удалить кредит?')) return;
    try { await apiCall(`/Credits/${id}`, 'DELETE'); loadAllData(); }
    catch (e) { alert('Ошибка: ' + e.message); }
}

async function openCashbackForm() {
    const data = await apiCall('/Cashbacks/pool');
    const selected = data.selectedIds || [];

    const itemsHtml = data.pool.map(c => {
        const checked = selected.includes(c.id);
        return `
            <label style="display:flex;align-items:center;gap:10px;margin-top:10px;font-size:13px;cursor:pointer">
                <input type="checkbox" class="cb-checkbox" value="${c.id}" ${checked ? 'checked' : ''} onchange="limitCashbackChecks(this)">
                <span>${c.name} — ${c.percent}%</span>
            </label>
        `;
    }).join('');

    openModal(`Кэшбек на неделю ${data.weekKey}`, `
        <p class="form-hint">Выберите 1–2 категории из пула текущей недели.</p>
        <div id="cb-pool">${itemsHtml}</div>
        <button class="btn" onclick="selectCashback()">Сохранить</button>
    `);
}

function limitCashbackChecks(changed) {
    const all = document.querySelectorAll('.cb-checkbox');
    const checked = Array.from(all).filter(x => x.checked);
    if (checked.length > 2) {
        changed.checked = false;
        alert('Можно выбрать не более 2 категорий');
    }
}

async function selectCashback() {
    const checked = Array.from(document.querySelectorAll('.cb-checkbox'))
        .filter(x => x.checked)
        .map(x => parseInt(x.value));

    if (checked.length === 0) {
        alert('Выберите хотя бы одну категорию');
        return;
    }
    if (checked.length > 2) {
        alert('Можно выбрать не более 2 категорий');
        return;
    }

    try {
        await apiCall('/Cashbacks/select', 'POST', { categoryIds: checked });
        closeModal();
        loadAllData();
    } catch (e) {
        alert('Ошибка: ' + e.message);
    }
}

async function deleteCashback(id) {
    if (!confirm('Удалить кешбек?')) return;
    try { await apiCall(`/Cashbacks/${id}`, 'DELETE'); loadAllData(); }
    catch (e) { alert('Ошибка: ' + e.message); }
}

function openStockForm() {
    openModal('Добавить акцию', `
        <label>Тикер</label>
        <input type="text" id="st-ticker" value="AAPL">
        <label>Компания</label>
        <input type="text" id="st-company" value="Apple">
        <label>Цена</label>
        <input type="number" id="st-price" value="180">
        <button class="btn" onclick="createStock()">Добавить</button>
    `);
}

async function createStock() {
    const ticker = document.getElementById('st-ticker').value;
    const companyName = document.getElementById('st-company').value;
    const price = parseFloat(document.getElementById('st-price').value);
    try { await apiCall('/Stocks', 'POST', { ticker, companyName, price }); closeModal(); loadAllData(); }
    catch (e) { alert('Ошибка: ' + e.message); }
}

async function deleteStock(id) {
    if (!confirm('Удалить акцию?')) return;
    try { await apiCall(`/Stocks/${id}`, 'DELETE'); loadAllData(); }
    catch (e) { alert('Ошибка: ' + e.message); }
}

function openBuyStockForm(stockId, ticker, price) {
    const accountsHtml = Array.from(document.getElementById('from-account').options)
        .map(o => `<option value="${o.value}">${o.text}</option>`).join('');
    openModal(`Купить ${ticker}`, `
        <label>Счёт списания</label>
        <select id="buy-account">${accountsHtml}</select>
        <label>Цена за шт.</label>
        <input type="number" id="buy-price" value="${price}" disabled>
        <label>Количество</label>
        <input type="number" id="buy-quantity" value="1" min="1">
        <button class="btn" onclick="buyStock(${stockId})">Купить</button>
    `);
}

async function buyStock(stockId) {
    const accountId = parseInt(document.getElementById('buy-account').value);
    const quantity = parseInt(document.getElementById('buy-quantity').value);
    try {
        const res = await apiCall('/Stocks/buy', 'POST', { stockId, accountId, quantity });
        alert(res.message);
        closeModal();
        loadAllData();
    } catch (e) { alert('Ошибка: ' + e.message); }
}

function openSellStockForm(stockId, ticker, price, maxQty) {
    const accountsHtml = Array.from(document.getElementById('from-account').options)
        .map(o => `<option value="${o.value}">${o.text}</option>`).join('');
    openModal(`Продать ${ticker}`, `
        <label>Счёт зачисления</label>
        <select id="sell-account">${accountsHtml}</select>
        <label>Цена за шт.</label>
        <input type="number" id="sell-price" value="${price}" disabled>
        <label>Количество (макс. ${maxQty})</label>
        <input type="number" id="sell-quantity" value="1" min="1" max="${maxQty}">
        <button class="btn" onclick="sellStock(${stockId})">Продать</button>
    `);
}

async function sellStock(stockId) {
    const accountId = parseInt(document.getElementById('sell-account').value);
    const quantity = parseInt(document.getElementById('sell-quantity').value);
    try {
        const res = await apiCall('/Stocks/sell', 'POST', { stockId, accountId, quantity });
        alert(res.message);
        closeModal();
        loadAllData();
    } catch (e) { alert('Ошибка: ' + e.message); }
}

async function deletePortfolioItem(id) {
    if (!confirm('Удалить позицию портфеля?')) return;
    try { await apiCall(`/Stocks/portfolio/${id}`, 'DELETE'); loadAllData(); }
    catch (e) { alert('Ошибка: ' + e.message); }
}

function openChart(ticker) {
    openModal('График ' + ticker, `
        <div style="position:relative">
            <canvas id="stock-chart" width="360" height="200" style="width:100%;background:var(--item-bg);border:1px solid var(--border);border-radius:4px;cursor:crosshair"></canvas>
            <div id="chart-tooltip" style="position:absolute;display:none;pointer-events:none;background:var(--panel-bg);border:1px solid var(--border);border-radius:4px;padding:4px 8px;font-size:11px;color:var(--text);white-space:nowrap;box-shadow:0 2px 8px rgba(0,0,0,0.3)"></div>
        </div>
        <p class="form-hint">Последние 24 часа (наведите на точку)</p>
    `);
    apiCall(`/Stocks/chart/${ticker}`).then(data => {
        const points = data.c || [];
        const times = data.t || [];
        window.__lastChartPoints = points;
        window.__lastChartTimes = times;
        drawChart(points, times);
        attachChartHover();
    }).catch(e => {
        alert('Ошибка загрузки графика: ' + e.message);
    });
}

function drawChart(points, times = []) {
    const canvas = document.getElementById('stock-chart');
    if (!canvas || !points || points.length === 0) return;
    const ctx = canvas.getContext('2d');
    const w = canvas.width, h = canvas.height;
    ctx.clearRect(0, 0, w, h);

    const min = Math.min(...points);
    const max = Math.max(...points);
    const range = (max - min) || 1;

    const padLeft = 48;
    const padRight = 12;
    const padTop = 18;
    const padBottom = 26;

    ctx.font = '10px Segoe UI';
    ctx.fillStyle = 'rgba(255,255,255,0.45)';
    ctx.strokeStyle = 'rgba(255,255,255,0.06)';
    ctx.lineWidth = 1;

    for (let i = 0; i <= 4; i++) {
        const y = padTop + (h - padTop - padBottom) * (i / 4);
        const val = max - (range * (i / 4));
        ctx.beginPath();
        ctx.moveTo(padLeft, y);
        ctx.lineTo(w - padRight, y);
        ctx.stroke();
        ctx.fillText(val.toFixed(2), 4, y + 3);
    }

    const coords = points.map((p, i) => {
        const x = padLeft + (i / (points.length - 1)) * (w - padLeft - padRight);
        const y = h - padBottom - ((p - min) / range) * (h - padTop - padBottom);
        return { x, y, value: p, index: i };
    });

    const grad = ctx.createLinearGradient(0, padTop, 0, h - padBottom);
    grad.addColorStop(0, 'rgba(37, 99, 235, 0.35)');
    grad.addColorStop(1, 'rgba(37, 99, 235, 0.02)');

    ctx.beginPath();
    ctx.moveTo(coords[0].x, h - padBottom);
    coords.forEach(c => ctx.lineTo(c.x, c.y));
    ctx.lineTo(coords[coords.length - 1].x, h - padBottom);
    ctx.closePath();
    ctx.fillStyle = grad;
    ctx.fill();

    ctx.beginPath();
    ctx.strokeStyle = '#2563eb';
    ctx.lineWidth = 2;
    coords.forEach((c, i) => {
        if (i === 0) ctx.moveTo(c.x, c.y);
        else ctx.lineTo(c.x, c.y);
    });
    ctx.stroke();

    coords.forEach(c => {
        ctx.beginPath();
        ctx.arc(c.x, c.y, 3, 0, Math.PI * 2);
        ctx.fillStyle = '#2563eb';
        ctx.fill();
        ctx.strokeStyle = '#0b1220';
        ctx.lineWidth = 1;
        ctx.stroke();
    });

    ctx.fillStyle = 'rgba(255,255,255,0.45)';
    ctx.font = '10px Segoe UI';
    const step = Math.max(1, Math.floor(points.length / 6));
    for (let i = 0; i < points.length; i += step) {
        const c = coords[i];
        const dt = times[i] ? new Date(times[i] * 1000) : null;
        const label = dt ? dt.toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' }) : (i + 'ч');
        ctx.fillText(label, c.x - 12, h - 8);
    }
}

function attachChartHover() {
    const canvas = document.getElementById('stock-chart');
    const tooltip = document.getElementById('chart-tooltip');
    if (!canvas || !tooltip) return;

    canvas.onmousemove = (e) => {
        const rect = canvas.getBoundingClientRect();
        const scaleX = canvas.width / rect.width;
        const x = (e.clientX - rect.left) * scaleX;

        const points = window.__lastChartPoints || [];
        const times = window.__lastChartTimes || [];
        if (points.length === 0) return;

        const padLeft = 48;
        const padRight = 12;
        const usableW = canvas.width - padLeft - padRight;
        const rel = (x - padLeft) / usableW;
        let idx = Math.round(rel * (points.length - 1));
        idx = Math.max(0, Math.min(points.length - 1, idx));

        const price = points[idx];
        const ts = times[idx];
        const dt = ts ? new Date(ts * 1000) : null;
        const timeLabel = dt ? dt.toLocaleString([], { hour: '2-digit', minute: '2-digit', day: '2-digit', month: '2-digit' }) : '';

        tooltip.style.display = 'block';
        tooltip.textContent = `${price.toFixed(2)} ₽ • ${timeLabel}`;
        tooltip.style.left = Math.min(rect.width - 120, Math.max(0, e.clientX - rect.left + 10)) + 'px';
        tooltip.style.top = (e.clientY - rect.top - 28) + 'px';
    };

    canvas.onmouseleave = () => {
        if (tooltip) tooltip.style.display = 'none';
    };
}

async function sendSupport() {
    const subject = document.getElementById('support-subject').value;
    const message = document.getElementById('support-message').value;
    if (!subject || !message) { alert('Заполните все поля'); return; }
    try {
        await apiCall('/Support', 'POST', { subject, message });
        document.getElementById('support-subject').value = '';
        document.getElementById('support-message').value = '';
        loadAllData();
    } catch (e) { alert('Ошибка: ' + e.message); }
}

async function deleteSupport(id) {
    if (!confirm('Удалить тикет?')) return;
    try { await apiCall(`/Support/${id}`, 'DELETE'); loadAllData(); }
    catch (e) { alert('Ошибка: ' + e.message); }
}

async function replyTicket(id) {
    const input = document.getElementById('reply-' + id);
    const text = input.value.trim();
    if (!text) { alert('Введите ответ'); return; }
    try {
        await apiCall(`/Support/${id}/reply`, 'PATCH', { reply: text });
        loadAllData();
    } catch (e) { alert('Ошибка: ' + e.message); }
}

let searchUsersTimer = null;
function searchUsersDebounced() {
    clearTimeout(searchUsersTimer);
    searchUsersTimer = setTimeout(async () => {
        const q = document.getElementById('user-search').value.trim();
        const users = q
            ? await apiCall('/Users/search?query=' + encodeURIComponent(q))
            : await apiCall('/Users');
        renderUsers(users);
    }, 300);
}

async function loadUsers() {
    const searchInput = document.getElementById('user-search');
    if (searchInput) searchInput.value = '';
    const users = await apiCall('/Users');
    renderUsers(users);
}

async function changeRole(userId, role) {
    await apiCall(`/Users/${userId}/role`, 'PATCH', { role });
    loadUsers();
}

async function deleteUser(id) {
    if (!confirm('Удалить пользователя #' + id + ' из базы данных?')) return;
    try {
        await apiCall(`/Users/${id}`, 'DELETE');
        loadUsers();
    } catch (e) { alert('Ошибка: ' + e.message); }
}

// === СТАРТ ===
applySavedTheme();

if (token && currentUser) {
    parseTokenPayload();
    showDashboard();
} else {
    updatePromo('login');
}