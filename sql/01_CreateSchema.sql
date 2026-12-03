-- =============================================================================
-- Курс .NET • Торгове підприємство • Варіант 9 (Продавець товару)
-- Еталонний SQL-скрипт створення схеми БД для SQL Server / SSMS
-- =============================================================================

IF DB_ID(N'TradingCompanyDb') IS NULL
BEGIN
    CREATE DATABASE [TradingCompanyDb];
END
GO

USE [TradingCompanyDb];
GO

IF OBJECT_ID(N'dbo.OrderStatusHistories', N'U') IS NOT NULL DROP TABLE [dbo].[OrderStatusHistories];
IF OBJECT_ID(N'dbo.OrderItems', N'U') IS NOT NULL DROP TABLE [dbo].[OrderItems];
IF OBJECT_ID(N'dbo.Orders', N'U') IS NOT NULL DROP TABLE [dbo].[Orders];
IF OBJECT_ID(N'dbo.Products', N'U') IS NOT NULL DROP TABLE [dbo].[Products];
IF OBJECT_ID(N'dbo.Categories', N'U') IS NOT NULL DROP TABLE [dbo].[Categories];
IF OBJECT_ID(N'dbo.Customers', N'U') IS NOT NULL DROP TABLE [dbo].[Customers];
IF OBJECT_ID(N'dbo.Users', N'U') IS NOT NULL DROP TABLE [dbo].[Users];
IF OBJECT_ID(N'dbo.Roles', N'U') IS NOT NULL DROP TABLE [dbo].[Roles];
GO

CREATE TABLE [dbo].[Roles] (
    [Id] INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_Roles] PRIMARY KEY,
    [Name] NVARCHAR(50) NOT NULL CONSTRAINT [UQ_Roles_Name] UNIQUE
);

CREATE TABLE [dbo].[Users] (
    [Id] INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_Users] PRIMARY KEY,
    [Username] NVARCHAR(64) NOT NULL CONSTRAINT [UQ_Users_Username] UNIQUE,
    [FullName] NVARCHAR(150) NOT NULL,
    [PasswordHash] NVARCHAR(512) NOT NULL,
    [RoleId] INT NOT NULL,
    [IsActive] BIT NOT NULL CONSTRAINT [DF_Users_IsActive] DEFAULT (1),
    CONSTRAINT [FK_Users_Roles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [dbo].[Roles]([Id])
);

CREATE TABLE [dbo].[Customers] (
    [Id] INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_Customers] PRIMARY KEY,
    [FullName] NVARCHAR(150) NOT NULL,
    [Email] NVARCHAR(150) NOT NULL,
    [Phone] NVARCHAR(32) NOT NULL,
    [DefaultShippingAddress] NVARCHAR(300) NOT NULL,
    [UserId] INT NULL,
    CONSTRAINT [FK_Customers_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [dbo].[Users]([Id])
);

CREATE UNIQUE INDEX [IX_Customers_UserId]
    ON [dbo].[Customers]([UserId])
    WHERE [UserId] IS NOT NULL;

CREATE TABLE [dbo].[Categories] (
    [Id] INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_Categories] PRIMARY KEY,
    [Name] NVARCHAR(100) NOT NULL CONSTRAINT [UQ_Categories_Name] UNIQUE,
    [IsActive] BIT NOT NULL CONSTRAINT [DF_Categories_IsActive] DEFAULT (1)
);

CREATE TABLE [dbo].[Products] (
    [Id] INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_Products] PRIMARY KEY,
    [CategoryId] INT NOT NULL,
    [Sku] NVARCHAR(40) NOT NULL CONSTRAINT [UQ_Products_Sku] UNIQUE,
    [Name] NVARCHAR(200) NOT NULL,
    [Description] NVARCHAR(1000) NULL,
    [Price] DECIMAL(18,2) NOT NULL,
    [StockQuantity] INT NOT NULL,
    [IsActive] BIT NOT NULL CONSTRAINT [DF_Products_IsActive] DEFAULT (1),
    CONSTRAINT [FK_Products_Categories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [dbo].[Categories]([Id]),
    CONSTRAINT [CK_Products_Price_NonNegative] CHECK ([Price] >= 0),
    CONSTRAINT [CK_Products_StockQuantity_NonNegative] CHECK ([StockQuantity] >= 0)
);

-- Статуси замовлення:
-- 0 = PendingProcessing (Очікує на обробку)
-- 1 = Accepted          (Прийняте)
-- 2 = Paid              (Оплачене)
-- 3 = Shipped           (Відправлене)
CREATE TABLE [dbo].[Orders] (
    [Id] INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_Orders] PRIMARY KEY,
    [OrderNumber] NVARCHAR(32) NOT NULL CONSTRAINT [UQ_Orders_OrderNumber] UNIQUE,
    [CreatedAtUtc] DATETIME2 NOT NULL,
    [CustomerId] INT NOT NULL,
    [Status] INT NOT NULL,
    [TotalAmount] DECIMAL(18,2) NOT NULL,
    [ShippingAddress] NVARCHAR(300) NOT NULL,
    [SellerNotes] NVARCHAR(1000) NULL,
    [UpdatedAtUtc] DATETIME2 NULL,
    CONSTRAINT [FK_Orders_Customers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [dbo].[Customers]([Id]),
    CONSTRAINT [CK_Orders_Status_Allowed] CHECK ([Status] IN (0, 1, 2, 3)),
    CONSTRAINT [CK_Orders_TotalAmount_NonNegative] CHECK ([TotalAmount] >= 0)
);

CREATE INDEX [IX_Orders_CreatedAtUtc_Status]
    ON [dbo].[Orders]([CreatedAtUtc], [Status]);

CREATE TABLE [dbo].[OrderItems] (
    [Id] INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_OrderItems] PRIMARY KEY,
    [OrderId] INT NOT NULL,
    [ProductId] INT NOT NULL,
    [Quantity] INT NOT NULL,
    [UnitPrice] DECIMAL(18,2) NOT NULL,
    CONSTRAINT [FK_OrderItems_Orders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [dbo].[Orders]([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_OrderItems_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [dbo].[Products]([Id]),
    CONSTRAINT [CK_OrderItems_Quantity_Positive] CHECK ([Quantity] > 0),
    CONSTRAINT [CK_OrderItems_UnitPrice_NonNegative] CHECK ([UnitPrice] >= 0)
);

CREATE TABLE [dbo].[OrderStatusHistories] (
    [Id] INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_OrderStatusHistories] PRIMARY KEY,
    [OrderId] INT NOT NULL,
    [OldStatus] INT NULL,
    [NewStatus] INT NOT NULL,
    [ChangeSummary] NVARCHAR(500) NOT NULL,
    [ChangedAtUtc] DATETIME2 NOT NULL,
    [ChangedByUserId] INT NOT NULL,
    CONSTRAINT [FK_OrderStatusHistories_Orders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [dbo].[Orders]([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_OrderStatusHistories_Users_ChangedByUserId] FOREIGN KEY ([ChangedByUserId]) REFERENCES [dbo].[Users]([Id]),
    CONSTRAINT [CK_OrderStatusHistories_OldStatus_Allowed] CHECK ([OldStatus] IS NULL OR [OldStatus] IN (0, 1, 2, 3)),
    CONSTRAINT [CK_OrderStatusHistories_NewStatus_Allowed] CHECK ([NewStatus] IN (0, 1, 2, 3))
);

CREATE INDEX [IX_OrderStatusHistories_OrderId_ChangedAtUtc]
    ON [dbo].[OrderStatusHistories]([OrderId], [ChangedAtUtc] DESC);
GO
