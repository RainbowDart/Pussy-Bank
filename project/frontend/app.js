const API_URL = 'http://localhost:5088/api';
let token = localStorage.getItem('token') || '';
let currentUser = localStorage.getItem('user') ? JSON.parse(localStorage.getItem('user')) : null;
let currentUserRole = 'User';

// === ВКЛАДКИ АВТОРИЗАЦИИ ===
document.querySelectorAll('.tab').forEach(tab => {
    tab.addEventListener('click', () => {
        document.querySelectorAll('.tab').forEach(t => t.classList.remove('active'));
        document.querySelectorAll('.form').forEach(f => f.classList.remove('active'));
        tab.classList.add('active');
        document.getElementById(tab.dataset.tab + '-form').classList.add('active');
    });
});

// === НАВИГАЦИЯ ДАШБОРДА ===
document.querySelectorAll('.nav-tab').forEach(tab => {
    tab.addEventListener('click', () => {
        document.querySelectorAll('.nav-tab').forEach(t => t.classList.remove('active'));
        document.querySelectorAll('.panel').forEach(p => p.classList.remove('active'));
        tab.classList.add('active');
        document.getElementById(tab.dataset.section).classList.add('active');
    });
});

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

    try {
        return JSON.parse(text);
    } catch {
        return null;
    }
}

// === АВТОРИЗАЦИЯ ===
async function login(emailOverride = null, passwordOverride = null) {
    const email = emailOverride || document.getElementById('login-email').value;
    const password = passwordOverride || document.getElementById('login-password').value;
    try {
        const data = await apiCall('/Auth/login', 'POST', { email, password });
        token = data.token;
        localStorage.setItem('token', token);

        const payload = JSON.parse(atob(token.split('.')[1]));
        const rawName = payload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name'] || payload.name || '';
        const bytes = new Uint8Array([...rawName].map(c => c.charCodeAt(0)));
        const decoder = new TextDecoder('utf-8');
        currentUser = { name: decoder.decode(bytes) };
        currentUserRole = payload['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'] || 'User';
        localStorage.setItem('user', JSON.stringify(currentUser));

        document.getElementById('auth-error').textContent = '';
        showDashboard();
    } catch (e) {
        document.getElementById('auth-error').textContent = 'Неверный email или пароль';
    }
}

async function register() {
    const fullName = document.getElementById('reg-name').value;
    const email = document.getElementById('reg-email').value;
    const password = document.getElementById('reg-password').value;
    try {
        await apiCall('/Auth/register', 'POST', { email, password, fullName });
        await login(email, password);
    } catch (e) {
        document.getElementById('auth-error').textContent = 'Ошибка регистрации: ' + e.message;
    }
}

function logout() {
    token = '';
    currentUser = null;
    currentUserRole = 'User';
    localStorage.removeItem('token');
    localStorage.removeItem('user');
    document.getElementById('dashboard-screen').classList.remove('active');
    document.getElementById('auth-screen').classList.add('active');
}

function showDashboard() {
    document.getElementById('auth-screen').classList.remove('active');
    document.getElementById('dashboard-screen').classList.add('active');
    document.getElementById('user-name').textContent = currentUser?.name || '';

    if (currentUserRole === 'Admin') {
        const adminTab = document.getElementById('admin-tab');
        if (adminTab) adminTab.style.display = 'block';
        loadUsers();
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
                    <div class="title">Счёт ${a.accountNumber}</div>
                    <div class="meta">${a.type} • ${a.currency}</div>
                </div>
                <div style="text-align:right">
                    <div class="title">${a.balance.toFixed(2)} ${a.currency}</div>
                    ${delBtn}
                </div>
            </div>
        `;
        fromSel.innerHTML += `<option value="${a.id}">${a.accountNumber} (${a.balance} ${a.currency})</option>`;
        toSel.innerHTML += `<option value="${a.id}">${a.accountNumber}</option>`;
    });

    document.getElementById('total-balance').textContent = total.toFixed(2) + ' ₽';
}

function renderCards(cards) {
    const grid = document.getElementById('cards-list');
    grid.innerHTML = '';
    cards.forEach(c => {
        const delBtn = currentUserRole === 'Admin'
            ? `<button class="btn btn-small btn-danger" onclick="deleteCard(${c.id})">Удалить</button>`
            : '';
        grid.innerHTML += `
            <div class="card-item">
                <div>
                    <div class="status">${c.status}</div>
                </div>
                <div class="number">${c.cardNumber.replace(/(\d{4})/g, '$1 ').trim()}</div>
                <div>
                    <div class="holder">${c.cardHolder}</div>
                    <div style="font-size:12px">${c.expiryDate}</div>
                </div>
                <button class="btn btn-small btn-danger" onclick="blockCard(${c.id})">Заблокировать</button>
                ${delBtn}
            </div>
        `;
    });
}

function renderCredits(credits) {
    const list = document.getElementById('credits-list');
    list.innerHTML = '';
    credits.forEach(c => {
        const delBtn = currentUserRole === 'Admin'
            ? `<button class="btn btn-small btn-danger" onclick="deleteCredit(${c.id})">Удалить</button>`
            : '';
        list.innerHTML += `
            <div class="item">
                <div class="info">
                    <div class="title">Кредит #${c.id}</div>
                    <div class="meta">Ставка: ${c.interestRate}% • Срок: ${c.termMonths} мес.</div>
                    <div class="meta">Платёж: ${c.monthlyPayment} ₽ • Остаток: ${c.remainingDebt} ₽</div>
                </div>
                <div style="text-align:right">
                    <div class="title">${c.amount} ₽</div>
                    <div class="meta">${c.status}</div>
                    ${delBtn}
                </div>
            </div>
        `;
    });
}

function renderTransactions(transactions) {
    const list = document.getElementById('transactions-list');
    list.innerHTML = '';
    transactions.forEach(t => {
        list.innerHTML += `
            <div class="item">
                <div class="info">
                    <div class="title">${t.type}</div>
                    <div class="meta">${new Date(t.date).toLocaleString()}</div>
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
        list.innerHTML += `
            <div class="item">
                <div class="info">
                    <div class="title">${categoryName}</div>
                    <div class="meta">Кэшбек: ${categoryPercent}%</div>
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
        const profitClass = p.profit >= 0 ? '#2e7d32' : '#c62828';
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
                    <div class="title" style="color:${profitClass}">${p.profit.toFixed(2)} ₽</div>
                    ${delBtn}
                </div>
            </div>
        `;
    });

    const totalClass = portfolio.totalProfit >= 0 ? '#2e7d32' : '#c62828';
    list.innerHTML += `
        <div class="item" style="border-left-color:#1a56db;background:#eef3ff">
            <div class="info">
                <div class="title">Итого по портфелю</div>
                <div class="meta">Вложено: ${portfolio.totalInvested.toFixed(2)} ₽ • Текущая стоимость: ${portfolio.totalCurrent.toFixed(2)} ₽</div>
            </div>
            <div style="text-align:right">
                <div class="title" style="color:${totalClass}">${portfolio.totalProfit.toFixed(2)} ₽</div>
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
        list.innerHTML += `
            <div class="item">
                <div class="info">
                    <div class="title">${t.subject}</div>
                    <div class="meta">${t.message}</div>
                </div>
                <div style="text-align:right">
                    <div class="meta">${t.status}</div>
                    ${delBtn}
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
                <select onchange="changeRole(${u.id}, this.value)">
                    <option value="User" ${u.role === 'User' ? 'selected' : ''}>User</option>
                    <option value="Employee" ${u.role === 'Employee' ? 'selected' : ''}>Employee</option>
                    <option value="Admin" ${u.role === 'Admin' ? 'selected' : ''}>Admin</option>
                </select>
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
        <input type="number" id="acc-balance" value="1000">
        <label>Валюта</label>
        <select id="acc-currency">
            <option value="RUB">RUB</option>
            <option value="USD">USD</option>
            <option value="EUR">EUR</option>
        </select>
        <label>Тип</label>
        <select id="acc-type">
            <option value="Debit">Дебетовый</option>
            <option value="Credit">Кредитный</option>
            <option value="Broker">Брокерский</option>
        </select>
        <button class="btn" onclick="createAccount()">Создать</button>
    `);
}

async function createAccount() {
    const balance = parseFloat(document.getElementById('acc-balance').value);
    const currency = document.getElementById('acc-currency').value;
    const type = document.getElementById('acc-type').value;
    try {
        await apiCall('/Accounts', 'POST', { balance, currency, type });
        closeModal();
        loadAllData();
    } catch (e) {
        alert('Ошибка: ' + e.message);
    }
}

async function deleteAccount(id) {
    if (!confirm('Удалить счёт?')) return;
    try {
        await apiCall(`/Accounts/${id}`, 'DELETE');
        loadAllData();
    } catch (e) {
        alert('Ошибка: ' + e.message);
    }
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
    try {
        await apiCall('/Cards', 'POST', { accountId });
        closeModal();
        loadAllData();
    } catch (e) {
        alert('Ошибка: ' + e.message);
    }
}

async function blockCard(id) {
    if (!confirm('Заблокировать карту?')) return;
    try {
        await apiCall(`/Cards/${id}/block`, 'PATCH');
        loadAllData();
    } catch (e) {
        alert('Ошибка: ' + e.message);
    }
}

async function deleteCard(id) {
    if (!confirm('Удалить карту?')) return;
    try {
        await apiCall(`/Cards/${id}`, 'DELETE');
        loadAllData();
    } catch (e) {
        alert('Ошибка: ' + e.message);
    }
}

async function makeTransfer() {
    const from = parseInt(document.getElementById('from-account').value);
    const to = parseInt(document.getElementById('to-account').value);
    const amount = parseFloat(document.getElementById('transfer-amount').value);
    const resultEl = document.getElementById('transfer-result');
    try {
        const res = await apiCall('/Transfers', 'POST', { fromAccountId: from, toAccountId: to, amount });
        resultEl.textContent = res.message;
        resultEl.style.color = '#2e7d32';
        document.getElementById('transfer-amount').value = '';
        loadAllData();
    } catch (e) {
        resultEl.textContent = 'Ошибка: ' + e.message;
        resultEl.style.color = '#c62828';
    }
}

function openCreditForm() {
    openModal('Взять кредит', `
        <label>Сумма</label>
        <input type="number" id="cr-amount" value="100000">
        <label>Ставка (%)</label>
        <input type="number" id="cr-rate" value="15.5">
        <label>Срок (мес.)</label>
        <input type="number" id="cr-term" value="12">
        <button class="btn" onclick="createCredit()">Оформить</button>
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
    } catch (e) {
        alert('Ошибка: ' + e.message);
    }
}

async function deleteCredit(id) {
    if (!confirm('Удалить кредит?')) return;
    try {
        await apiCall(`/Credits/${id}`, 'DELETE');
        loadAllData();
    } catch (e) {
        alert('Ошибка: ' + e.message);
    }
}

async function openCashbackForm() {
    const categories = await apiCall('/Cashbacks/categories');
    const myCashbacks = await apiCall('/Cashbacks');
    const activeIds = myCashbacks.map(c => c.categoryId);

    const optionsHtml = categories.map(c => {
        const isActive = activeIds.includes(c.id);
        return `<option value="${c.id}" ${isActive ? 'disabled' : ''}>${c.name} — ${c.percent}%${isActive ? ' (подключено)' : ''}</option>`;
    }).join('');

    openModal('Выбрать кэшбек', `
        <label>Категория</label>
        <select id="cb-category">${optionsHtml}</select>
        <p class="meta" style="margin-top:8px;font-size:12px;color:#666">
            Кэшбэк начисляется автоматически при тратах в выбранной категории.
        </p>
        <button class="btn" onclick="createCashback()">Подключить</button>
    `);
}

async function createCashback() {
    const categoryId = parseInt(document.getElementById('cb-category').value);
    try {
        await apiCall('/Cashbacks', 'POST', { categoryId, balance: 0 });
        closeModal();
        loadAllData();
    } catch (e) {
        alert('Ошибка: ' + e.message);
    }
}

async function deleteCashback(id) {
    if (!confirm('Удалить кэшбек?')) return;
    try {
        await apiCall(`/Cashbacks/${id}`, 'DELETE');
        loadAllData();
    } catch (e) {
        alert('Ошибка: ' + e.message);
    }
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
    try {
        await apiCall('/Stocks', 'POST', { ticker, companyName, price });
        closeModal();
        loadAllData();
    } catch (e) {
        alert('Ошибка: ' + e.message);
    }
}

async function deleteStock(id) {
    if (!confirm('Удалить акцию?')) return;
    try {
        await apiCall(`/Stocks/${id}`, 'DELETE');
        loadAllData();
    } catch (e) {
        alert('Ошибка: ' + e.message);
    }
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
    } catch (e) {
        alert('Ошибка: ' + e.message);
    }
}

async function deletePortfolioItem(id) {
    if (!confirm('Удалить позицию портфеля?')) return;
    try {
        await apiCall(`/Stocks/portfolio/${id}`, 'DELETE');
        loadAllData();
    } catch (e) {
        alert('Ошибка: ' + e.message);
    }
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
    } catch (e) {
        alert('Ошибка: ' + e.message);
    }
}

async function deleteSupport(id) {
    if (!confirm('Удалить тикет?')) return;
    try {
        await apiCall(`/Support/${id}`, 'DELETE');
        loadAllData();
    } catch (e) {
        alert('Ошибка: ' + e.message);
    }
}

async function loadUsers() {
    const users = await apiCall('/Users');
    renderUsers(users);
}

async function changeRole(userId, role) {
    await apiCall(`/Users/${userId}/role`, 'PATCH', { role });
    loadUsers();
}

// === СТАРТ ===
if (token && currentUser) {
    const payload = JSON.parse(atob(token.split('.')[1]));
    currentUserRole = payload['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'] || 'User';
    showDashboard();
}