# Техническое задание: PBank-Deskstop (WPF, C#, .NET 8.0)

## 1. Назначение

Desktop-приложение **PBank-Deskstop** для работы с банковской системой **P-Bank**. Приложение является клиентом к существующему REST API сервера и реализуется на **C# / .NET 8.0 / WPF**.

---

## 2. Ссылка на репозиторий

**https://github.com/RainbowDart/Pussy-Bank**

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
├── pbank/              (C# сервер — готов)
├── frontend/           (HTML/CSS/JS сайт — готов)
├── Deskstop/     (WPF — сюда новый проект)
└── Mobile/       (Kotlin — позже)
```

### 3.4. Создание WPF-проекта

1. Visual Studio → **Приложение WPF (.NET)**.
2. Имя: **Deskstop**.
3. Путь: `Pussy-Bank\project\Deskstop\`.
4. Целевая платформа: **.NET 8.0**.

### 3.5. Первый коммит

```bash
git add project/Deskstop
git commit -m "Add Deskstop WPF project"
git push origin project
```

### 3.6. Правила

- Работать только в ветке `project`.
- Не менять `PBank` и `Frontend`.
- Все изменения — только в `project/PBank-Deskstop/`.
- Не использовать `git push --force`.
- Перед push — `git pull origin project`.

---

## 4. Цель проекта

Многостраничное WPF-приложение, которое:

1. Подключается к REST API `http://localhost:5088/api`.
2. Поддерживает вход, регистрацию и подтверждение email кодом.
3. Работает со счетами, картами, переводами, кредитами, историей, кэшбеком, акциями и поддержкой.
4. Имеет кастомный тёмный интерфейс в стиле P-BANK (как сайт).
5. Разграничивает доступ по ролям.

---

## 5. Технические требования

- Язык: **C#**
- Платформа: **.NET 8.0**, **WPF**
- Название проекта: **Deskstop**
- Без сторонних библиотек, кроме стандартных (System.Net.Http, System.Text.Json).
- Архитектура: простая MVVM-подобная структура (Models / Services / Views).

---

## 6. Работа с сервером

- Базовый URL: `http://localhost:5088/api`.
- Все запросы через `HttpClient`.
- JWT:
  - при входе сервер возвращает `token`;
  - токен хранится в памяти (`SessionService`);
  - заголовок `Authorization: Bearer <token>`.
- Ответы десериализуются через `System.Text.Json`.
- Ошибки сервера (`400`, `401`, `403`) читаются из тела ответа и показываются пользователю.
- **Важно:** вход требует подтверждённого email. Если сервер вернул `401 Подтвердите email`, приложение должно предложить ввести код подтверждения (экран `ConfirmPage`) и вызвать `POST /api/Auth/confirm`. Повторная отправка — `POST /api/Auth/resend`.

---

## 7. Требования к интерфейсу

Кастомный, строгий, единообразный, в стиле сайта P-BANK:

- тёмная тема по умолчанию: фон `#070d17`, панели `#0b1220`, границы `#1a2740`, акцент `#2563eb`, текст `#e5ecf7`, muted `#7c8ba1`;
- без смайликов, без крупных скруглений, без стандартного стиля WPF;
- единый шрифт (Segoe UI), аккуратные отступы;
- навигация: боковое меню с нумерацией разделов (01–09) + профиль внизу;
- экран входа — две колонки: промо слева, форма справа (как на сайте);
- переключатель темы (Тёмная / Светлая / Кастом) в верхней панели.

Только стандартные элементы WPF: `Window`, `Page`, `UserControl`, `Grid`, `StackPanel`, `Button`, `TextBox`, `PasswordBox`, `ComboBox`, `ListBox`, `DataGrid`, `Label`, `TextBlock`.

---

## 8. Структура проекта

```text
PBank-Deskstop/
│
├── Models/
│   ├── User.cs
│   ├── Account.cs
│   ├── Card.cs
│   ├── Credit.cs
│   ├── Transaction.cs
│   ├── Cashback.cs
│   ├── CashbackCategory.cs
│   ├── Stock.cs
│   ├── UserStock.cs
│   ├── SupportTicket.cs
│   └── AuthModels.cs
│
├── Services/
│   ├── ApiService.cs
│   └── SessionService.cs
│
├── Views/
│   ├── LoginPage.xaml
│   ├── RegisterPage.xaml
│   ├── ConfirmPage.xaml
│   ├── AccountsPage.xaml
│   ├── CardsPage.xaml
│   ├── TransfersPage.xaml
│   ├── CreditsPage.xaml
│   ├── TransactionsPage.xaml
│   ├── CashbacksPage.xaml
│   ├── StocksPage.xaml
│   ├── SupportPage.xaml
│   └── AdminPage.xaml
│
├── App.xaml
├── App.xaml.cs
└── MainWindow.xaml
```

---

## 9. Функциональные требования

### 9.1. Авторизация
- Email, Пароль, кнопка «Войти».
- Переход на регистрацию.
- Если `401 Подтвердите email` — переход на `ConfirmPage`.

### 9.2. Регистрация
- ФИО, Email, Пароль, кнопка «Зарегистрироваться».
- После регистрации — переход на `ConfirmPage` (ввод кода из письма).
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
9. Админ-панель (только `Admin`)

### 9.4. Счета
- просмотр (`GET /api/Accounts`);
- создание (`POST /api/Accounts`, поля: баланс, валюта, тип);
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
- выбор категории из `ComboBox` (ручной ввод запрещён);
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
- Тёмная (по умолчанию), Светлая, Кастом;
- выбор сохраняется локально (файл настроек или `Properties.Settings`);
- цвета — как в CSS-переменных сайта.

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

Свойства совпадают с JSON-полями сервера (camelCase); при необходимости — `[JsonPropertyName]`.

Особенности:
- `Cashback` содержит вложенный `Category` (`CashbackCategory`).
- `GET /api/Stocks/portfolio` возвращает **объект** `{ items: UserStock[], totalInvested, totalCurrent, totalProfit }`, а не массив.
- `UserStock` в портфеле содержит вычисляемые поля `ticker`, `companyName`, `currentPrice`, `currentValue`, `profit`.

---

## 12. Сервисы

### 12.1. `ApiService`
- базовый URL `http://localhost:5088/api`;
- методы GET, POST, PATCH, PUT, DELETE;
- добавление `Authorization: Bearer <token>`;
- обработка ошибок (чтение тела ответа);
- десериализация JSON (`System.Text.Json`, `PropertyNameCaseInsensitive = true`).

### 12.2. `SessionService`
- текущий JWT;
- текущий пользователь (имя из claim `name`, email, id);
- роль (claim `role`);
- методы `IsAdmin`, `IsEmployeeOrAdmin`.

---

## 13. Требования к качеству

- приложение запускается без ошибок;
- ошибки сервера обрабатываются и показываются;
- пустой ответ сервера не ломает приложение;
- интерфейс читаемый и единообразный;
- все страницы доступны через навигацию;
- роли реально влияют на отображаемые элементы.

---

## 14. Сценарий проверки

1. Запустить сервер (`dotnet run` в `project/PBank`).
2. Запустить PBank-Deckstop.
3. Зарегистрироваться → ввести код из письма (или из консоли сервера в dev).
4. Войти.
5. Открыть счёт.
6. Выпустить карту.
7. Выполнить перевод.
8. Оформить кредит.
9. Выбрать категорию кэшбека из списка.
10. Купить акцию, проверить портфель и итог.
11. Отправить обращение.
12. Войти под `Admin` (роль поднята через БД или админ-панель).
13. Открыть админ-панель, изменить роль.
14. Проверить скрытие кнопок удаления.

---

## 15. Требования к Git

Ветка `project`. Коммиты по этапам:

```bash
git commit -m "Add PBank-Deckstop WPF project"
git commit -m "Add API service and models"
git commit -m "Add login, register and confirm pages"
git commit -m "Add accounts and cards pages"
git commit -m "Add transfers and credits pages"
git commit -m "Add cashbacks, stocks and support pages"
git commit -m "Add admin panel and role restrictions"
git commit -m "Customize WPF interface and themes"
git push origin project
```

---

## 16. Критерии готовности

- [ ] Проект создан на .NET 8.0 WPF.
- [ ] Расположен в `project/PBank-Deskstop/` в ветке `project`.
- [ ] Подключение к API, JWT, обработка ошибок.
- [ ] Вход, регистрация, подтверждение email, повторная отправка кода.
- [ ] Все разделы реализованы.
- [ ] Кэшбэк — только выбор из готовых категорий.
- [ ] Акции: покупка, портфель с итогом.
- [ ] Админ-панель и смена ролей.
- [ ] Роли влияют на UI (удаление скрыто).
- [ ] Кастомный тёмный интерфейс + переключатель тем.
- [ ] Код закоммичен и запушен в `project`.
```

