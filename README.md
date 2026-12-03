# TradingCompany (Варіант 9 — Продавець товару)

Курсовий проєкт з .NET. Реалізація робочого місця продавця товару у двох клієнтах: **WPF (MVVM)** та **ASP.NET Core MVC** зі спільною бізнес-логікою (`BLL`), доступом до даних (`DAL`) та базою даних **SQL Server**.

## Структура проєкту

- `src/TradingCompany.DAL` — сутності БД, `AppDbContext` (EF Core Code First), міграції, `DbSeeder`, хешування паролів (`PBKDF2`) та приклади запитів через `ADO.NET`.
- `src/TradingCompany.BLL` — DTO, `AutoMapper` профіль, сервіси (`AuthService`, `CatalogService`, `OrderService`), валідація та аудит змін.
- `src/TradingCompany.Wpf` — десктопний клієнт на WPF (MVVM, DI, авторизація, фільтри, редагування замовлення та перегляд історії).
- `src/TradingCompany.Web` — вебзастосунок на ASP.NET Core MVC (Cookie-авторизація, ролі, фільтрація, редагування та аудит).
- `tests/TradingCompany.Tests` — модульні й інтеграційні тести на NUnit.
- `sql/01_CreateSchema.sql` — SQL-скрипт схеми БД для SSMS.
- `docs/TradingCompany.Web.postman_collection.json` — колекція запитів для Postman.

## Основні правила роботи продавця

- Доступ до робочої сторінки замовлень мають лише користувачі з роллю `Seller`.
- Продавець бачить усі замовлення, може фільтрувати їх за датами та статусом (`Очікує на обробку`, `Прийняте`, `Оплачене`, `Відправлене`).
- Поки замовлення не відправлене (`Status != Shipped`), можна редагувати адресу доставки, коментар продавця та склад позицій (мінімум 1 позиція, ціна існуючих позицій не змінюється).
- Статуси переводяться послідовно: `PendingProcessing -> Accepted -> Paid -> Shipped`.
- Кожна зміна статусу або редагування реквізитів додає новий запис в `OrderStatusHistories` із часом і користувачем.

## Налаштування БД

У `appsettings.json` прописано локальне підключення через Windows Authentication:
```text
Server=localhost;Database=TradingCompanyDb;Integrated Security=True;TrustServerCertificate=True;
```

Якщо потрібен SQL-логін і пароль, краще задати їх через User Secrets (або `appsettings.Local.json`, він у `.gitignore`):
```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=TradingCompanyDb;User Id=sa;Password=<пароль>;TrustServerCertificate=True;" --project src/TradingCompany.Web
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=TradingCompanyDb;User Id=sa;Password=<пароль>;TrustServerCertificate=True;" --project src/TradingCompany.Wpf
```

Міграції та початкові дані (`DbSeeder`) підтягуються автоматично при запуску, або вручну:
```powershell
dotnet ef database update --project src/TradingCompany.DAL --startup-project src/TradingCompany.Web
```

### Тестові акаунти (створюються при першому запуску)
- `seller1` / `Seller123!` (роль `Seller`)
- `seller2` / `Seller123!` (роль `Seller`)
- `buyer1` / `Buyer123!` (роль `Customer` — для перевірки 403 / обмеження доступу)
- `admin` / `Admin123!` (роль `Admin`)

## Запуск і тести

```powershell
dotnet build TradingCompany.sln
dotnet test TradingCompany.sln

dotnet run --project src/TradingCompany.Web
dotnet run --project src/TradingCompany.Wpf
```
