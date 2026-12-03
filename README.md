# Торгове підприємство — Варіант 9 (Продавець товару)

Курсовий проєкт з дисципліни **.NET** (Варіант 9: роль **«Продавець товару»**).  
Система забезпечує автентифікацію користувачів за ролями, перегляд списку замовлень, фільтрацію за діапазоном дат і статусом, редагування дозволених реквізитів та позицій замовлення, послідовну зміну статусу та збереження незмінної історії змін (аудиту).

## Структура рішення (`TradingCompany.sln`)

| Проєкт | Призначення |
| :--- | :--- |
| `src/TradingCompany.DAL` | Доступ до даних: сутності предметної області, `AppDbContext` (EF Core Code First), міграції, початкове заповнення даних (`DbSeeder`) та навчальний модуль `ADO.NET`. |
| `src/TradingCompany.BLL` | Бізнес-логіка: DTO, мапінг (`AutoMapper`), сервіси замовлень/автентифікації/каталогу, валідація правил і запис аудиту. |
| `src/TradingCompany.Wpf` | Десктопний клієнт WPF (`net8.0-windows`) за шаблоном MVVM з підтримкою DI, ролей та асинхронних операцій. |
| `src/TradingCompany.Web` | Вебзастосунок ASP.NET Core MVC (`net8.0`) з Cookie-автентифікацією, авторизацією за роллю `Seller`, локалізацією та журналюванням. |
| `tests/TradingCompany.Tests` | Модульні та інтеграційні тести `NUnit` (`net8.0`). |

## Узгоджені бізнес-правила та припущення

1. **Ролі та доступ:** основна роль — `Seller` (Продавець товару). Продавець бачить усі замовлення підприємства. Неавторизовані користувачі та користувачі інших ролей не мають доступу до робочої сторінки продавця.
2. **Статуси замовлення:** `PendingProcessing` (Очікує на обробку) → `Accepted` (Прийняте) → `Paid` (Оплачене) → `Shipped` (Відправлене). Переходи виконуються послідовно вперед.
3. **Редагування замовлення:** поки замовлення не відправлене (`Status != Shipped`), продавець може редагувати адресу доставки, коментар продавця та склад замовлення (за умови збереження щонайменше однієї позиції з додатною кількістю). Ціна товару фіксується в `OrderItem.UnitPrice` на момент додавання позиції.
4. **Аудит (`OrderStatusHistory`):** кожна зміна статусу або істотна зміна реквізитів додає окремий запис історії з фіксацією попереднього й нового значень, опису змін, часу (`UTC`) та автора зміни.

## Безпечна конфігурація підключення до БД

Реальні паролі та рядки підключення з обліковими даними **не зберігаються в репозиторії**.  
За замовчуванням у `appsettings.json` вказано шаблон із Windows-автентифікацією (`Integrated Security=True`). Якщо ваш локальний SQL Server використовує SQL-логін та пароль, скористайтеся **.NET User Secrets** або створіть локальний файл `appsettings.Local.json` (він доданий у `.gitignore`):

Приклад рядка підключення (див. `appsettings.Example.json`):
```text
Server=localhost;Database=TradingCompanyDb;User Id=sa;Password=<вкажіть локально>;TrustServerCertificate=True;
```

Налаштування через User Secrets для вебпроєкту:
```powershell
dotnet user-secrets init --project src/TradingCompany.Web
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=TradingCompanyDb;User Id=sa;Password=<ВАШ_ПАРОЛЬ>;TrustServerCertificate=True;" --project src/TradingCompany.Web
```

## Команди збірки та запуску

```powershell
# Відновлення пакетів та збірка всього рішення
dotnet build TradingCompany.sln

# Запуск модульних тестів
dotnet test TradingCompany.sln

# Запуск вебзастосунку ASP.NET Core MVC
dotnet run --project src/TradingCompany.Web

# Запуск десктопного застосунку WPF
dotnet run --project src/TradingCompany.Wpf
```
