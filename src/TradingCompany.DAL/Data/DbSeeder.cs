using Microsoft.EntityFrameworkCore;
using TradingCompany.DAL.Entities;
using TradingCompany.DAL.Enums;
using TradingCompany.DAL.Security;

namespace TradingCompany.DAL.Data;

/// <summary>
/// Початкове заповнення демонстраційними даними для локальної розробки та перевірок приймання.
/// </summary>
public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext context, CancellationToken cancellationToken = default)
    {
        if (await context.Roles.AnyAsync(cancellationToken))
        {
            return;
        }

        var adminRole = new Role { Name = RoleNames.Admin };
        var sellerRole = new Role { Name = RoleNames.Seller };
        var customerRole = new Role { Name = RoleNames.Customer };
        context.Roles.AddRange(adminRole, sellerRole, customerRole);

        // Демонстраційні облікові записи для локальної перевірки ролей (зберігаються виключно PBKDF2-хеші):
        // seller1 / Seller123!   (роль Seller — основна роль Варіанта 9)
        // seller2 / Seller123!   (другий продавець для перевірки автора в історії змін)
        // buyer1  / Buyer123!    (роль Customer — для демонстрації відмови в доступі до сторінки продавця)
        // admin   / Admin123!    (роль Admin)
        var seller1 = new User
        {
            Username = "seller1",
            FullName = "Коваленко Олена Ігорівна",
            PasswordHash = PasswordHasherService.HashPassword("Seller123!"),
            Role = sellerRole,
            IsActive = true
        };

        var seller2 = new User
        {
            Username = "seller2",
            FullName = "Мельник Тарас Петрович",
            PasswordHash = PasswordHasherService.HashPassword("Seller123!"),
            Role = sellerRole,
            IsActive = true
        };

        var buyerUser = new User
        {
            Username = "buyer1",
            FullName = "Бондар Андрій Васильович",
            PasswordHash = PasswordHasherService.HashPassword("Buyer123!"),
            Role = customerRole,
            IsActive = true
        };

        var adminUser = new User
        {
            Username = "admin",
            FullName = "Системний Адміністратор",
            PasswordHash = PasswordHasherService.HashPassword("Admin123!"),
            Role = adminRole,
            IsActive = true
        };

        context.Users.AddRange(seller1, seller2, buyerUser, adminUser);

        var customer1 = new Customer
        {
            FullName = "Бондар Андрій Васильович",
            Email = "a.bondar@example.ua",
            Phone = "+380671112233",
            DefaultShippingAddress = "м. Львів, вул. Городоцька, 112, відділення №14",
            User = buyerUser
        };

        var customer2 = new Customer
        {
            FullName = "Шевченко Марія Олександрівна",
            Email = "m.shevchenko@example.ua",
            Phone = "+380502223344",
            DefaultShippingAddress = "м. Київ, просп. Берестейський, 45, кв. 18"
        };

        var customer3 = new Customer
        {
            FullName = "Ткаченко Ігор Романович",
            Email = "i.tkachenko@example.ua",
            Phone = "+380933334455",
            DefaultShippingAddress = "м. Івано-Франківськ, вул. Незалежності, 31"
        };

        context.Customers.AddRange(customer1, customer2, customer3);

        var catLaptops = new Category { Name = "Ноутбуки та комп'ютери", IsActive = true };
        var catPeripherals = new Category { Name = "Периферія та аксесуари", IsActive = true };
        var catNetworking = new Category { Name = "Мережеве обладнання", IsActive = true };
        context.Categories.AddRange(catLaptops, catPeripherals, catNetworking);

        var prodLaptop = new Product
        {
            Category = catLaptops,
            Sku = "NB-PRO-15",
            Name = "Ноутбук ProBook 15 G10 (16GB / 512GB SSD)",
            Description = "Корпоративний ноутбук для офісної роботи та розробки",
            Price = 34500.00m,
            StockQuantity = 18,
            IsActive = true
        };

        var prodMonitor = new Product
        {
            Category = catLaptops,
            Sku = "MON-IPS-27",
            Name = "Монітор UltraSharp 27\" QHD IPS",
            Description = "2560x1440, USB-C Hub, регулювання висоти",
            Price = 14200.00m,
            StockQuantity = 25,
            IsActive = true
        };

        var prodKeyboard = new Product
        {
            Category = catPeripherals,
            Sku = "KB-MECH-UA",
            Name = "Клавіатура механічна KeyPro TKL (UA/EN)",
            Description = "Тактильні перемикачі, гравіювання кирилиці",
            Price = 3200.00m,
            StockQuantity = 40,
            IsActive = true
        };

        var prodMouse = new Product
        {
            Category = catPeripherals,
            Sku = "MS-WL-ERG",
            Name = "Миша бездротова ErgoMaster 3S",
            Description = "Bluetooth / Logi Bolt, тихі кнопки",
            Price = 3950.00m,
            StockQuantity = 35,
            IsActive = true
        };

        var prodRouter = new Product
        {
            Category = catNetworking,
            Sku = "NET-AX3000",
            Name = "Маршрутизатор Wi-Fi 6 Gigabit AX3000",
            Description = "Дводіапазонний гігабітний роутер з підтримкою Mesh",
            Price = 2850.00m,
            StockQuantity = 30,
            IsActive = true
        };

        context.Products.AddRange(prodLaptop, prodMonitor, prodKeyboard, prodMouse, prodRouter);

        var baseUtc = new DateTime(2026, 11, 20, 9, 0, 0, DateTimeKind.Utc);

        // Замовлення 1 — Очікує на обробку (PendingProcessing)
        var order1 = new Order
        {
            OrderNumber = "ORD-2026-0001",
            CreatedAtUtc = baseUtc.AddDays(10),
            Customer = customer1,
            Status = OrderStatus.PendingProcessing,
            ShippingAddress = customer1.DefaultShippingAddress,
            SellerNotes = "Покупець просив зателефонувати за 30 хв до відправлення.",
            Items =
            {
                new OrderItem { Product = prodLaptop, Quantity = 1, UnitPrice = 34500.00m },
                new OrderItem { Product = prodMouse, Quantity = 1, UnitPrice = 3950.00m }
            }
        };
        order1.TotalAmount = order1.Items.Sum(i => i.Quantity * i.UnitPrice);
        order1.StatusHistory.Add(new OrderStatusHistory
        {
            OldStatus = null,
            NewStatus = OrderStatus.PendingProcessing,
            ChangeSummary = "Замовлення створено та очікує на обробку продавцем.",
            ChangedAtUtc = order1.CreatedAtUtc,
            ChangedByUser = seller1
        });

        // Замовлення 2 — Прийняте (Accepted)
        var order2 = new Order
        {
            OrderNumber = "ORD-2026-0002",
            CreatedAtUtc = baseUtc.AddDays(7),
            UpdatedAtUtc = baseUtc.AddDays(7).AddHours(2),
            Customer = customer2,
            Status = OrderStatus.Accepted,
            ShippingAddress = customer2.DefaultShippingAddress,
            SellerNotes = "Перевірено наявність на складі №1.",
            Items =
            {
                new OrderItem { Product = prodMonitor, Quantity = 2, UnitPrice = 14200.00m },
                new OrderItem { Product = prodKeyboard, Quantity = 2, UnitPrice = 3200.00m }
            }
        };
        order2.TotalAmount = order2.Items.Sum(i => i.Quantity * i.UnitPrice);
        order2.StatusHistory.Add(new OrderStatusHistory
        {
            OldStatus = null,
            NewStatus = OrderStatus.PendingProcessing,
            ChangeSummary = "Замовлення зареєстровано.",
            ChangedAtUtc = order2.CreatedAtUtc,
            ChangedByUser = seller1
        });
        order2.StatusHistory.Add(new OrderStatusHistory
        {
            OldStatus = OrderStatus.PendingProcessing,
            NewStatus = OrderStatus.Accepted,
            ChangeSummary = "Статус змінено: Очікує на обробку -> Прийняте. Товар зарезервовано.",
            ChangedAtUtc = order2.UpdatedAtUtc.Value,
            ChangedByUser = seller1
        });

        // Замовлення 3 — Оплачене (Paid)
        var order3 = new Order
        {
            OrderNumber = "ORD-2026-0003",
            CreatedAtUtc = baseUtc.AddDays(4),
            UpdatedAtUtc = baseUtc.AddDays(5),
            Customer = customer3,
            Status = OrderStatus.Paid,
            ShippingAddress = customer3.DefaultShippingAddress,
            SellerNotes = "Отримано безготівкову оплату згідно з рахунком.",
            Items =
            {
                new OrderItem { Product = prodRouter, Quantity = 3, UnitPrice = 2850.00m }
            }
        };
        order3.TotalAmount = order3.Items.Sum(i => i.Quantity * i.UnitPrice);
        order3.StatusHistory.Add(new OrderStatusHistory
        {
            OldStatus = null,
            NewStatus = OrderStatus.PendingProcessing,
            ChangeSummary = "Замовлення створено.",
            ChangedAtUtc = order3.CreatedAtUtc,
            ChangedByUser = seller2
        });
        order3.StatusHistory.Add(new OrderStatusHistory
        {
            OldStatus = OrderStatus.PendingProcessing,
            NewStatus = OrderStatus.Accepted,
            ChangeSummary = "Статус змінено: Очікує на обробку -> Прийняте.",
            ChangedAtUtc = order3.CreatedAtUtc.AddHours(3),
            ChangedByUser = seller2
        });
        order3.StatusHistory.Add(new OrderStatusHistory
        {
            OldStatus = OrderStatus.Accepted,
            NewStatus = OrderStatus.Paid,
            ChangeSummary = "Статус змінено: Прийняте -> Оплачене.",
            ChangedAtUtc = order3.UpdatedAtUtc.Value,
            ChangedByUser = seller1
        });

        // Замовлення 4 — Відправлене (Shipped)
        var order4 = new Order
        {
            OrderNumber = "ORD-2026-0004",
            CreatedAtUtc = baseUtc,
            UpdatedAtUtc = baseUtc.AddDays(1),
            Customer = customer1,
            Status = OrderStatus.Shipped,
            ShippingAddress = "м. Львів, вул. Наукова, 7Д, поштомат №4120",
            SellerNotes = "ТТН відправлено покупцю в SMS.",
            Items =
            {
                new OrderItem { Product = prodKeyboard, Quantity = 1, UnitPrice = 3100.00m }, // історична ціна
                new OrderItem { Product = prodMouse, Quantity = 1, UnitPrice = 3950.00m }
            }
        };
        order4.TotalAmount = order4.Items.Sum(i => i.Quantity * i.UnitPrice);
        order4.StatusHistory.Add(new OrderStatusHistory
        {
            OldStatus = null,
            NewStatus = OrderStatus.PendingProcessing,
            ChangeSummary = "Замовлення створено.",
            ChangedAtUtc = order4.CreatedAtUtc,
            ChangedByUser = seller1
        });
        order4.StatusHistory.Add(new OrderStatusHistory
        {
            OldStatus = OrderStatus.PendingProcessing,
            NewStatus = OrderStatus.Accepted,
            ChangeSummary = "Статус змінено: Очікує на обробку -> Прийняте.",
            ChangedAtUtc = order4.CreatedAtUtc.AddHours(1),
            ChangedByUser = seller1
        });
        order4.StatusHistory.Add(new OrderStatusHistory
        {
            OldStatus = OrderStatus.Accepted,
            NewStatus = OrderStatus.Paid,
            ChangeSummary = "Статус змінено: Прийняте -> Оплачене.",
            ChangedAtUtc = order4.CreatedAtUtc.AddHours(4),
            ChangedByUser = seller1
        });
        order4.StatusHistory.Add(new OrderStatusHistory
        {
            OldStatus = OrderStatus.Paid,
            NewStatus = OrderStatus.Shipped,
            ChangeSummary = "Статус змінено: Оплачене -> Відправлене.",
            ChangedAtUtc = order4.UpdatedAtUtc.Value,
            ChangedByUser = seller2
        });

        context.Orders.AddRange(order1, order2, order3, order4);
        await context.SaveChangesAsync(cancellationToken);
    }
}
