const API_URL = 'http://localhost:5088/api';
let token = localStorage.getItem('token') || '';
let currentUser = localStorage.getItem('user') ? JSON.parse(localStorage.getItem('user')) : null;

// === АВТОРИЗАЦИЯ ===
function showTab(tab) {
    document.querySelectorAll('.tab').forEach(t => t.classList.remove('active'));
    document.querySelectorAll('.form').forEach(f => f.classList.remove('active'));
    event.target.classList.add('active');
    document.getElementById(tab + '-form').classList.add('active');
}

async function login() {
    const email = document.getElementById('login-email').value;
    const password = document.getElementById('login-password').value;

    try {
        const res = await fetch(`${API_URL}/Auth/login`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ email, password })
        });

        if (!res.ok) {
            document.getElementById('auth-error').textContent = 'Неверный email или пароль';
            return;
        }

        const data = await res.json();
        token = data.token;
        localStorage.setItem('token', token);
        
        // Декодируем токен для получения имени
        const payload = JSON.parse(atob(token.split('.')[1]));
        currentUser = { name: payload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name'] || payload.name };
        localStorage.setItem('user', JSON.stringify(currentUser));

        showDashboard();
    } catch (e) {
        document.getElementById('auth-error').textContent = 'Ошибка подключения к серверу';
    }
}

async function register() {
    const fullName = document.getElementById('reg-name').value;
    const email = document.getElementById('reg-email').value;
    const password = document.getElementById('reg-password').value;

    try {
        const res = await fetch(`${API_URL}/Auth/register`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ email, password, fullName })
        });

        if (!res.ok) {
            document.getElementById('auth-error').textContent = 'Ошибка регистрации';
            return;
        }

        await login();
    } catch (e) {
        document.getElementById('auth-error').textContent = 'Ошибка подключения к серверу';
    }
}

function logout() {
    token = '';
    currentUser = null;
    localStorage.removeItem('token');
    localStorage.removeItem('user');
    document.getElementById('dashboard-screen').classList.remove('active');
    document.getElementById('auth-screen').classList.add('active');
}

function showDashboard() {
    document.getElementById('auth-screen').classList.remove('active');
    document.getElementById('dashboard-screen').classList.add('active');
    document.getElementById('user-name').textContent = currentUser?.name || '';
    loadAllData();
}

// === ОБЩАЯ ФУНКЦИЯ ЗАПРОСА ===
async function apiCall(endpoint, method = 'GET', body = null) {
    const headers = { 'Content-Type': 'application/json', 'Authorization': `Bearer ${token}` };
    const options = { method, headers };
    if (body) options.body = JSON.stringify(body);
    const res = await fetch(`${API_URL}${endpoint}`, options);
    if (!res.ok) throw new Error(await res.text());
    return res.status === 204 ? null : await res.json();
}

// === ЗАГРУЗКА ВСЕХ ДАННЫХ ===
async function loadAllData() {
    try {
        const [accounts, cards, credits, transactions, cashbacks, stocks] = await Promise.all([
            apiCall('/Accounts'),
            apiCall('/Cards'),
            apiCall('/Credits'),
            apiCall('/Transactions'),
            apiCall('/Cashbacks'),
            apiCall('/Stocks')
        ]);

        renderAccounts(accounts);
        renderCards(cards);
        renderCredits(credits);
        renderTransactions(transactions);
        renderCashbacks(cashbacks);
        renderStocks(stocks);
    } catch (e) {
        console.error('Ошибка загрузки:', e);
    }
}

// === ОТРИСОВКА ===
function renderAccounts(accounts) {
    const container = document.getElementById('accounts-list');
    const selectFrom = document.getElementById('from-account');
    const selectTo = document.getElementById('to-account');
    
    container.innerHTML = '';
    selectFrom.innerHTML = '';
    selectTo.innerHTML = '';
    
    let total = 0;
    accounts.forEach(a => {
        total += a.balance;
        container.innerHTML += `
            <div class="account-card">
                <p>Счёт №${a.accountNumber}</p>
                <h2>${a.balance.toFixed(2)} ${a.currency}</h2>
                <p style="color:#888;font-size:13px">${a.type}</p>
            </div>
        `;
        selectFrom.innerHTML += `<option value="${a.id}">Счёт ${a.accountNumber} (${a.balance} ${a.currency})</option>`;
        selectTo.innerHTML += `<option value="${a.id}">Счёт ${a.accountNumber}</option>`;
    });
    
    document.getElementById('total-balance').textContent = total.toFixed(2) + ' ₽';
}

function renderCards(cards) {
    const container = document.getElementById('cards-list');
    container.innerHTML = '';
    cards.forEach(c => {
        container.innerHTML += `
            <div class="card-item">
                <div>${c.status}</div>
                <div class="number">${c.cardNumber.replace(/(\d{4})/g, '$1 ').trim()}</div>
                <div>
                    <div class="holder">${c.cardHolder}</div>
                    <div>${c.expiryDate}</div>
                </div>
            </div>
        `;
    });
}

function renderCredits(credits) {
    const container = document.getElementById('credits-list');
    container.innerHTML = '';
    credits.forEach(c => {
        container.innerHTML += `
            <div class="credit-card">
                <p>Кредит #${c.id}</p>
                <h3>${c.amount} ₽</h3>
                <p>Ставка: ${c.interestRate}% | Срок: ${c.termMonths} мес.</p>
                <p>Платёж: ${c.monthlyPayment} ₽ | Остаток: ${c.remainingDebt} ₽</p>
                <p style="color:#e67e22">${c.status}</p>
            </div>
        `;
    });
}

function renderTransactions(transactions) {
    const container = document.getElementById('transactions-list');
    container.innerHTML = '';
    transactions.forEach(t => {
        container.innerHTML += `
            <div class="transaction-item">
                <div>
                    <strong>${t.type}</strong>
                    <span style="color:#888;font-size:13px"> | ${new Date(t.date).toLocaleString()}</span>
                </div>
                <div><b>${t.amount} ₽</b></div>
            </div>
        `;
    });
}

function renderCashbacks(cashbacks) {
    const container = document.getElementById('cashbacks-list');
    container.innerHTML = '';
    cashbacks.forEach(c => {
        container.innerHTML += `
            <div class="account-card">
                <p>${c.category}</p>
                <h3>${c.balance} ₽</h3>
                <p>Кэшбек: ${c.percent}%</p>
            </div>
        `;
    });
}

function renderStocks(stocks) {
    const container = document.getElementById('stocks-list');
    container.innerHTML = '';
    stocks.forEach(s => {
        container.innerHTML += `
            <div class="transaction-item">
                <div><strong>${s.ticker}</strong> — ${s.companyName}</div>
                <div><b>${s.price} ₽</b></div>
            </div>
        `;
    });
}

// === ДЕЙСТВИЯ ===
async function createAccount() {
    const balance = prompt('Введите начальный баланс:', '10000');
    if (!balance) return;
    await apiCall('/Accounts', 'POST', { balance: parseFloat(balance), currency: 'RUB', type: 'Debit' });
    loadAllData();
}

async function createCard() {
    const accounts = await apiCall('/Accounts');
    if (accounts.length === 0) { alert('Сначала создайте счёт'); return; }
    const accountId = prompt('Введите ID счёта для карты:\n' + accounts.map(a => `${a.id}: ${a.accountNumber}`).join('\n'));
    if (!accountId) return;
    await apiCall('/Cards', 'POST', { accountId: parseInt(accountId) });
    loadAllData();
}

async function makeTransfer() {
    const from = parseInt(document.getElementById('from-account').value);
    const to = parseInt(document.getElementById('to-account').value);
    const amount = parseFloat(document.getElementById('transfer-amount').value);
    const resultEl = document.getElementById('transfer-result');
    
    try {
        const res = await apiCall('/Transfers', 'POST', { fromAccountId: from, toAccountId: to, amount });
        resultEl.textContent = '✅ ' + res.message;
        resultEl.style.color = 'green';
        document.getElementById('transfer-amount').value = '';
        loadAllData();
    } catch (e) {
        resultEl.textContent = '❌ Ошибка: ' + e.message;
        resultEl.style.color = 'red';
    }
}

async function takeCredit() {
    const amount = prompt('Сумма кредита:', '100000');
    const rate = prompt('Ставка %:', '15.5');
    const term = prompt('Срок (мес):', '12');
    if (!amount) return;
    await apiCall('/Credits', 'POST', { amount: parseFloat(amount), interestRate: parseFloat(rate), termMonths: parseInt(term) });
    loadAllData();
}

async function sendSupport() {
    const message = document.getElementById('support-message').value;
    if (!message) return;
    await apiCall('/Support', 'POST', { subject: 'Обращение', message });
    document.getElementById('support-message').value = '';
    alert('✅ Обращение отправлено!');
}

// === АВТОСТАРТ ===
if (token && currentUser) {
    showDashboard();
}