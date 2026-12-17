```markdown
# Техническое задание: PBank-Mobile (Kotlin, Android 8+)

## 1. Назначение

Мобильное Android-приложение **PBank-Mobile** для работы с банковской системой **P-Bank**. Клиент к существующему REST API сервера. Реализация — **Kotlin**, минимальная версия **Android 8.0 (API 26)**.

> Текущее состояние: сервер и сайт готовы; Android-приложение ещё не создано — этот этап в разработке.

---

## 2. Ссылка на репозиторий

**https://github.com/RainbowDart/Pussy-Bank**, ветка **`project`**.

---

## 3. Подключение к репозиторию и начало работы

### 3.1. Клонирование

```bash
git clone https://github.com/RainbowDart/Pussy-Bank.git
cd Pussy-Bank
```

### 3.2. Рабочая ветка

```bash
git checkout project
git pull origin project
```

### 3.3. Структура

```text
project/
├── PBank/              (сервер — готов)
├── Frontend/           (сайт — готов)
├── PBank-Deckstop/     (WPF — в разработке)
└── PBank-Mobile/       ← сюда новый Android-проект
```

### 3.4. Создание Android-проекта

1. Android Studio → **Empty Views Activity**.
2. Имя: **PBank-Mobile**.
3. Язык: **Kotlin**.
4. Минимальная версия: **API 26 (Android 8.0)**.
5. Путь: `Pussy-Bank\project\PBank-Mobile\`.

### 3.5. Первый коммит

```bash
git add project/PBank-Mobile
git commit -m "Add PBank-Mobile Android project"
git push origin project
```

### 3.6. Правила

- Только ветка `project`.
- Не менять `PBank`, `Frontend`, `PBank-Deckstop`.
- Все изменения — только в `project/PBank-Mobile/`.
- Не использовать `git push --force`.
- Перед push — `git pull origin project`.

---

## 4. Цель проекта

Многостраничное Android-приложение, которое:

1. Подключается к REST API P-Bank.
2. Поддерживает вход, регистрацию и подтверждение email кодом.
3. Работает со счетами, картами, переводами, кредитами, историей, кэшбеком, акциями и поддержкой.
4. Имеет адаптивный интерфейс в стиле P-BANK.
5. Разграничивает доступ по ролям.
6. Поддерживает светлую и тёмную тему.

---

## 5. Технические требования

- Язык: **Kotlin**.
- Минимальная версия: **Android 8.0 (API 26)**.
- Нативное приложение (Views + XML).
- Без тяжёлых фреймворков (Compose, Hilt и т.п.).
- Разрешены AndroidX и Material.
- Сеть: `HttpURLConnection` или `OkHttp`.
- JSON: `org.json` или `Gson`.

---

## 6. Работа с сервером

- Базовый URL: `http://10.0.2.2:5088/api` для эмулятора (или IP ПК для устройства).
- JWT:
  - токен сохраняется в `SharedPreferences`;
  - заголовок `Authorization: Bearer <token>`.
- Запросы — вне главного потока (корутины или `Thread`).
- Ошибки сервера обрабатываются и показываются пользователю.
- **Важно:** вход требует подтверждённого email. При `401 Подтвердите email` — экран ввода кода (`ConfirmActivity`) и вызов `POST /api/Auth/confirm`. Повторная отправка — `POST /api/Auth/resend` (кнопка с таймером 30 сек).

---

## 7. Требования к интерфейсу

Адаптивный, кастомный, в стиле P-BANK:

- тёмная тема по умолчанию: фон `#070d17`, панели `#0b1220`, границы `#1a2740`, акцент `#2563eb`, текст `#e5ecf7`, muted `#7c8ba1`;
- без смайликов, без крупных скруглений;
- единый шрифт, аккуратные отступы;
- навигация через `BottomNavigationView` или `NavigationView` (с нумерацией разделов);
- экран входа — две зоны: промо-блок и форма (на узких экранах промо скрывается);
- переключатель темы (Тёмная / Светлая) в настройках или верхней панели.

Только стандартные элементы: `Activity`, `Fragment`, `LinearLayout`, `ConstraintLayout`, `EditText`, `Button`, `TextView`, `RecyclerView`, `Spinner`, `Switch`.

---

## 8. Структура проекта

```text
PBank-Mobile/
│
├── app/
│   ├── build.gradle
│   └── src/
│       └── main/
│           ├── AndroidManifest.xml
│           ├── java/
│           │   └── com/example/pbank_mobile/
│           │       ├── MainActivity.kt
│           │       ├── LoginActivity.kt
│           │       ├── RegisterActivity.kt
│           │       ├── ConfirmActivity.kt
│           │       ├── AccountsActivity.kt
│           │       ├── CardsActivity.kt
│           │       ├── TransfersActivity.kt
│           │       ├── CreditsActivity.kt
│           │       ├── TransactionsActivity.kt
│           │       ├── CashbacksActivity.kt
│           │       ├── StocksActivity.kt
│           │       ├── SupportActivity.kt
│           │       ├── AdminActivity.kt
│           │       ├── ApiClient.kt
│           │       ├── Session.kt
│           │       └── Models.kt
│           └── res/
│               ├── layout/
│               ├── values/
│               └── drawable/
│
└── build.gradle
```

---

## 9. Функциональные требования

### 9.1. Авторизация
- Email, Пароль, кнопка «Войти», переход на регистрацию.
- После входа токен в `SharedPreferences`, открывается главный экран.
- При `401 Подтвердите email` — переход на `ConfirmActivity`.

### 9.2. Регистрация
- ФИО, Email, Пароль, кнопка «Зарегистрироваться», переход на вход/подтверждение.
- После регистрации — `ConfirmActivity` (код из письма).
- Кнопка «Отправить код повторно» (`POST /api/Auth/resend`), блокировка на 30 сек.

### 9.3. Основная навигация
1. Счета
2. Карты
3. Переводы
4. Кредиты
5. История операций
6. Кэшбек
7. Акции
8. Поддержка
9. Админ-панель — только `Admin`

### 9.4. Счета
- просмотр (`GET /api/Accounts`);
- создание (`POST /api/Accounts`, баланс/валюта/тип);
- удаление только `Admin`.

### 9.5. Карты
- просмотр (`GET /api/Cards`);
- выпуск для счёта (`POST /api/Cards`, `{ accountId }`);
- блокировка (`PATCH /api/Cards/{id}/block`);
- удаление только `Admin`.

### 9.6. Переводы
- выбор счёта отправителя и получателя;
- сумма;
- `POST /api/Transfers`;
- вывод результата/ошибки.

### 9.7. Кредиты
- просмотр (`GET /api/Credits`);
- оформление (`POST /api/Credits`, `{ amount, interestRate, termMonths }`);
- удаление только `Admin`.

### 9.8. История операций
- `GET /api/Transactions`: тип, сумма, дата, связанные счета.

### 9.9. Кэшбек
- загрузка категорий (`GET /api/Cashbacks/categories`);
- выбор категории из `Spinner` (ручной ввод запрещён);
- уже подключённые категории помечаются и недоступны;
- сохранение (`POST /api/Cashbacks`, `{ categoryId, balance: 0 }`);
- просмотр списка (`GET /api/Cashbacks`);
- удаление только `Admin`.

### 9.10. Акции и портфель
- просмотр акций (`GET /api/Stocks`) — цены двигаются при каждом запросе (имитация ±1.5%);
- покупка (`POST /api/Stocks/buy`, `{ stockId, accountId, quantity }`);
- портфель (`GET /api/Stocks/portfolio`) — объект `{ items, totalInvested, totalCurrent, totalProfit }`; показывать позиции и **итог по портфелю**;
- добавление/удаление акций и удаление позиций портфеля — только `Admin`.

### 9.11. Поддержка
- тема, сообщение, отправка (`POST /api/Support`);
- просмотр списка (`GET /api/Support`);
- удаление только `Admin`.

### 9.12. Админ-панель (только `Admin`)
- список пользователей (`GET /api/Users`): ID, ФИО, Email, роль;
- смена роли (`PATCH /api/Users/{id}/role`, `{ role }`): `User`, `Employee`, `Admin`.

### 9.13. Темы
- Тёмная (по умолчанию) и Светлая;
- выбор сохраняется в `SharedPreferences` и применяется между запусками.

---

## 10. Разграничение доступа

| Роль | Возможности |
|---|---|
| `User` | Только свои данные |
| `Employee` | Просмотр всех данных, создание/редактирование без удаления |
| `Admin` | Полный доступ, удаление, админ-панель |

Кнопки удаления скрыты для `User` и `Employee`.

---

## 11. Модели данных

Классы: `User`, `Account`, `Card`, `Credit`, `Transaction`, `Cashback`, `CashbackCategory`, `Stock`, `UserStock`, `SupportTicket`, `LoginDto`, `RegisterDto`, `AuthResponse`, `ConfirmDto`, `ResendDto`, `RoleDto`, `TransferDto`, `CreditDto`, `CashbackDto`, `BuyStockDto`.

Имена JSON-полей — camelCase. Особенности:
- `Cashback` содержит вложенный `category`.
- `GET /api/Stocks/portfolio` возвращает **объект** `{ items, totalInvested, totalCurrent, totalProfit }`, а не массив.
- Элемент портфеля содержит `ticker`, `companyName`, `quantity`, `averagePrice`, `currentPrice`, `currentValue`, `profit`.

---

## 12. Сервисы

### 12.1. `ApiClient`
- базовый URL;
- методы GET, POST, PATCH, PUT, DELETE;
- заголовок `Authorization: Bearer <token>`;
- обработка ошибок и парсинг JSON.

### 12.2. `Session`
- текущий JWT;
- текущий пользователь;
- роль;
- `isAdmin`, `isEmployeeOrAdmin`.

---

## 13. Требования к качеству

- приложение запускается без ошибок;
- ошибки сервера обрабатываются;
- пустой ответ сервера не ломает приложение;
- интерфейс адаптивный и читаемый;
- все экраны доступны через навигацию;
- роли реально влияют на отображаемые элементы;
- тема сохраняется между запусками.

---

## 14. Сценарий проверки

1. Запустить сервер.
2. Запустить PBank-Mobile (эмулятор или устройство).
3. Зарегистрироваться → ввести код из письма (или из консоли сервера в dev).
4. Войти.
5. Открыть счёт.
6. Выпустить карту.
7. Выполнить перевод.
8. Оформить кредит.
9. Выбрать категорию кэшбека из `Spinner`.
10. Купить акцию, проверить портфель и итог.
11. Отправить обращение.
12. Войти под `Admin`.
13. Открыть админ-панель, изменить роль.
14. Проверить скрытие кнопок удаления.

---

## 15. Требования к Git

Ветка `project`. Коммиты:

```bash
git commit -m "Add PBank-Mobile Android project"
git commit -m "Add API client and models"
git commit -m "Add login, register and confirm screens"
git commit -m "Add accounts and cards screens"
git commit -m "Add transfers and credits screens"
git commit -m "Add cashbacks, stocks and support screens"
git commit -m "Add admin panel and role restrictions"
git commit -m "Customize Android interface and themes"
git push origin project
```

---

## 16. Критерии готовности

- [ ] Проект создан на Kotlin, API 26+.
- [ ] Расположен в `project/PBank-Mobile/` в ветке `project`.
- [ ] Подключение к API, JWT, обработка ошибок.
- [ ] Вход, регистрация, подтверждение email, повторная отправка кода.
- [ ] Все разделы реализованы.
- [ ] Кэшбэк — только выбор из готовых категорий.
- [ ] Акции: покупка, портфель с итогом.
- [ ] Админ-панель и смена ролей.
- [ ] Роли влияют на UI.
- [ ] Адаптивный интерфейс и темы.
- [ ] Код закоммичен и запушен в `project`.
```
