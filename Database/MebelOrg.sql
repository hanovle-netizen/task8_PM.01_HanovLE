-- Скрипт БД «МебельОрг» (MS SQL Server). Модуль 1, ДЭ 09.02.07-2-2026, вариант 5.
-- Схема в 3НФ, ссылочная целостность обеспечена внешними ключами.
-- Скрипт можно выполнять повторно: база пересоздаётся.
USE master;
GO
IF DB_ID(N'MebelOrg') IS NOT NULL
BEGIN
    ALTER DATABASE MebelOrg SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE MebelOrg;
END
GO
CREATE DATABASE MebelOrg COLLATE Cyrillic_General_CI_AS;
GO
USE MebelOrg;
GO

CREATE TABLE Role (
    RoleId INT IDENTITY(1,1) CONSTRAINT PK_Role PRIMARY KEY,
    RoleName NVARCHAR(50) NOT NULL CONSTRAINT UQ_Role_RoleName UNIQUE
);

CREATE TABLE [User] (
    UserId INT IDENTITY(1,1) CONSTRAINT PK_User PRIMARY KEY,
    RoleId INT NOT NULL CONSTRAINT FK_User_Role REFERENCES Role(RoleId),
    FullName NVARCHAR(150) NOT NULL,
    Login NVARCHAR(100) NOT NULL CONSTRAINT UQ_User_Login UNIQUE,
    Password NVARCHAR(50) NOT NULL
);

CREATE TABLE Unit (
    UnitId INT IDENTITY(1,1) CONSTRAINT PK_Unit PRIMARY KEY,
    UnitName NVARCHAR(20) NOT NULL CONSTRAINT UQ_Unit_UnitName UNIQUE
);

CREATE TABLE Supplier (
    SupplierId INT IDENTITY(1,1) CONSTRAINT PK_Supplier PRIMARY KEY,
    SupplierName NVARCHAR(100) NOT NULL CONSTRAINT UQ_Supplier_SupplierName UNIQUE
);

CREATE TABLE Manufacturer (
    ManufacturerId INT IDENTITY(1,1) CONSTRAINT PK_Manufacturer PRIMARY KEY,
    ManufacturerName NVARCHAR(100) NOT NULL CONSTRAINT UQ_Manufacturer_ManufacturerName UNIQUE
);

CREATE TABLE Category (
    CategoryId INT IDENTITY(1,1) CONSTRAINT PK_Category PRIMARY KEY,
    CategoryName NVARCHAR(100) NOT NULL CONSTRAINT UQ_Category_CategoryName UNIQUE
);

CREATE TABLE Product (
    Article NVARCHAR(20) CONSTRAINT PK_Product PRIMARY KEY,
    ProductName NVARCHAR(250) NOT NULL,
    UnitId INT NOT NULL CONSTRAINT FK_Product_Unit REFERENCES Unit(UnitId),
    Price DECIMAL(10,2) NOT NULL CONSTRAINT CK_Product_Price CHECK (Price >= 0),
    SupplierId INT NOT NULL CONSTRAINT FK_Product_Supplier REFERENCES Supplier(SupplierId),
    ManufacturerId INT NOT NULL CONSTRAINT FK_Product_Manufacturer REFERENCES Manufacturer(ManufacturerId),
    CategoryId INT NOT NULL CONSTRAINT FK_Product_Category REFERENCES Category(CategoryId),
    Discount TINYINT NOT NULL CONSTRAINT DF_Product_Discount DEFAULT 0
        CONSTRAINT CK_Product_Discount CHECK (Discount BETWEEN 0 AND 100),
    Stock INT NOT NULL CONSTRAINT DF_Product_Stock DEFAULT 0
        CONSTRAINT CK_Product_Stock CHECK (Stock >= 0),
    Description NVARCHAR(MAX) NULL,
    Photo NVARCHAR(260) NULL
);

CREATE TABLE PickupPoint (
    PickupPointId INT IDENTITY(1,1) CONSTRAINT PK_PickupPoint PRIMARY KEY,
    Address NVARCHAR(250) NOT NULL
);

CREATE TABLE OrderStatus (
    StatusId INT IDENTITY(1,1) CONSTRAINT PK_OrderStatus PRIMARY KEY,
    StatusName NVARCHAR(50) NOT NULL CONSTRAINT UQ_OrderStatus_StatusName UNIQUE
);

CREATE TABLE [Order] (
    OrderId INT CONSTRAINT PK_Order PRIMARY KEY,
    OrderDate DATE NOT NULL,
    DeliveryDate DATE NOT NULL,
    PickupPointId INT NOT NULL CONSTRAINT FK_Order_PickupPoint REFERENCES PickupPoint(PickupPointId),
    UserId INT NOT NULL CONSTRAINT FK_Order_User REFERENCES [User](UserId),
    ReceiveCode INT NOT NULL,
    StatusId INT NOT NULL CONSTRAINT FK_Order_OrderStatus REFERENCES OrderStatus(StatusId),
    CONSTRAINT CK_Order_Dates CHECK (DeliveryDate >= OrderDate)
);

CREATE TABLE OrderItem (
    OrderId INT NOT NULL CONSTRAINT FK_OrderItem_Order REFERENCES [Order](OrderId) ON DELETE CASCADE,
    Article NVARCHAR(20) NOT NULL CONSTRAINT FK_OrderItem_Product REFERENCES Product(Article),
    Quantity INT NOT NULL CONSTRAINT CK_OrderItem_Quantity CHECK (Quantity > 0),
    CONSTRAINT PK_OrderItem PRIMARY KEY (OrderId, Article)
);
GO
INSERT INTO Role (RoleName) VALUES
    (N'Администратор'),
    (N'Менеджер'),
    (N'Авторизированный клиент');
GO

INSERT INTO Unit (UnitName) VALUES
    (N'шт.');
GO

INSERT INTO Supplier (SupplierName) VALUES
    (N'Стройландия'),
    (N'Кромма'),
    (N'ЗолотоеРуно'),
    (N'KRYLOVMANUFACTURA');
GO

INSERT INTO Manufacturer (ManufacturerName) VALUES
    (N'SVМЕБЕЛЬ'),
    (N'Мебелони'),
    (N'Инвуд'),
    (N'RIDBERG');
GO

INSERT INTO Category (CategoryName) VALUES
    (N'Прихожая'),
    (N'Диван'),
    (N'Обувница'),
    (N'Пуф'),
    (N'Полка'),
    (N'Стул');
GO

INSERT INTO OrderStatus (StatusName) VALUES
    (N'Новый'),
    (N'Завершен');
GO

INSERT INTO PickupPoint (Address) VALUES
    (N'420151, г. Лесной, ул. Вишневая, 32'),
    (N'125061, г. Лесной, ул. Подгорная, 8'),
    (N'630370, г. Лесной, ул. Шоссейная, 24'),
    (N'400562, г. Лесной, ул. Зеленая, 32'),
    (N'614510, г. Лесной, ул. Маяковского, 47'),
    (N'410542, г. Лесной, ул. Светлая, 46'),
    (N'620839, г. Лесной, ул. Цветочная, 8'),
    (N'443890, г. Лесной, ул. Коммунистическая, 1'),
    (N'603379, г. Лесной, ул. Спортивная, 46'),
    (N'603721, г. Лесной, ул. Гоголя, 41'),
    (N'410172, г. Лесной, ул. Северная, 13'),
    (N'614611, г. Лесной, ул. Молодежная, 50'),
    (N'454311, г. Лесной, ул. Новая, 19'),
    (N'660007, г. Лесной, ул. Октябрьская, 19'),
    (N'603036, г. Лесной, ул. Садовая, 4'),
    (N'394060, г. Лесной, ул. Фрунзе, 43'),
    (N'410661, г. Лесной, ул. Школьная, 50'),
    (N'625590, г. Лесной, ул. Коммунистическая, 20'),
    (N'625683, г. Лесной, ул. 8 Марта'),
    (N'450983, г. Лесной, ул. Комсомольская, 26'),
    (N'394782, г. Лесной, ул. Чехова, 3'),
    (N'603002, г. Лесной, ул. Дзержинского, 28'),
    (N'450558, г. Лесной, ул. Набережная, 30'),
    (N'344288, г. Лесной, ул. Чехова, 1'),
    (N'614164, г. Лесной, ул. Степная, 30'),
    (N'394242, г. Лесной, ул. Коммунистическая, 43'),
    (N'660540, г. Лесной, ул. Солнечная, 25'),
    (N'125837, г. Лесной, ул. Шоссейная, 40'),
    (N'125703, г. Лесной, ул. Партизанская, 49'),
    (N'625283, г. Лесной, ул. Победы, 46'),
    (N'614753, г. Лесной, ул. Полевая, 35'),
    (N'426030, г. Лесной, ул. Маяковского, 44'),
    (N'450375, г. Лесной, ул. Клубная, 44'),
    (N'625560, г. Лесной, ул. Некрасова, 12'),
    (N'630201, г. Лесной, ул. Комсомольская, 17'),
    (N'190949, г. Лесной, ул. Мичурина, 26');
GO

INSERT INTO [User] (RoleId, FullName, Login, Password) VALUES
    (1, N'Никифорова Анна Семеновна', N'94d5ous@gmail.com', N'uzWC67'),
    (1, N'Стелина Евгения Петровна', N'uth4iz@mail.com', N'2L6KZG'),
    (1, N'Никифорова Весения Николаевна', N'5d4zbu@tutanota.com', N'rwVDh9'),
    (2, N'Сазонов Руслан Германович', N'ptec8ym@yahoo.com', N'LdNyos'),
    (2, N'Одинцов Серафим Артёмович', N'1qz4kw@mail.com', N'gynQMT'),
    (2, N'Старикова Елена Павловна', N'4np6se@mail.com', N'AtnDjr'),
    (3, N'Степанов Михаил Артёмович', N'yzls62@outlook.com', N'JlFRCZ'),
    (3, N'Михайлюк Анна Вячеславовна', N'1diph5e@tutanota.com', N'8ntwUp'),
    (3, N'Ситдикова Елена Анатольевна', N'tjde7c@yahoo.com', N'YOyhfR'),
    (3, N'Ворсин Петр Евгеньевич', N'wpmrc3do@tutanota.com', N'RSbvHv');
GO

INSERT INTO Product (Article, ProductName, UnitId, Price, SupplierId, ManufacturerId, CategoryId, Discount, Stock, Description, Photo) VALUES
    (N'А112Т4', N'Прихожая Фаворит 1 1420х2056х352ммм Дуб Делано/Цемент Светлый SV-М 1 шт', 1, 9577, 1, 1, 1, 10, 0, N'Удивительно функциональная и практичная прихожая Фаворит 1, обладая характерными чертами Скандинавского стиля, выглядит эффектно и способна задать тон интерьеру дома, встречая вас и ваших гостей.', N'1.jpg'),
    (N'G843H5', N'Прихожая в коридор Твист с зеркалом мебель со шкафами, 120х37х202 см', 1, 8803, 1, 2, 1, 25, 9, N'Этот стеллаж со шкафом в прихожую комнату станет отличным элементом для вашего интерьера. Мебель для дома обеспечивает удобное хранение перчаток, шапок, зонтов, сумок и других аксессуаров.', N'2.jpg'),
    (N'D325D4', N'Угловой диван Кромма Инвуд Лайт, серый двухместный диван, Velutto 32', 1, 29125, 2, 3, 2, 5, 12, N'Угловой диван Инвуд Лайт 2 - стильный и комфортный диван подойдет для комнаты любого размера.', N'3.jpg'),
    (N'S432T5', N'Обувница RIDBERG, с вешалкой, стальная, 170x60x26 см, 5 полок, вместимость до 15 пар', 1, 885, 2, 4, 3, 15, 15, N'Обувница Ridberg с 5 полками и вешалкой - идеальное решение для организации хранения обуви в прихожей или гардеробной.', N'4.jpg'),
    (N'F325D4', N'Диван, Прямой диван, Диван-кровать Сити темно-коричневый. Квест-33', 1, 14322, 3, 3, 2, 18, 3, N'Прямой диван-кровать Сити - это современное и функциональное решение для вашего дома.', N'5.jpg'),
    (N'G432G6', N'Пуф трансформер кровать раскладушка светло-коричневый велюр', 1, 6149, 4, 3, 4, 22, 3, N'Пуф трансформер 5в1 представляет собой уникальное сочетание функций, выступая в качестве пуфика, столика, кресла, шезлонга и дополнительного спального места.', N'6.jpg'),
    (N'H542F5', N'Диван, Прямой диван, диван кровать, Рио симпл механизм Пантограф. Симпл-16', 1, 20708, 3, 3, 2, 4, 5, N'Диван Рио симпл от "Золотое Руно" - это сочетание комфорта, функциональности и стильного дизайна.', N'7.jpg'),
    (N'C346F5', N'Полка настенная ромб Лофт, черная, 40 см', 1, 2843, 4, 4, 5, 5, 4, N'Полочки для цветов в стиле лофт. Подойдут как для цветов, так и в качестве декоративного элемента. Полки подойдут для дома, офиса, кафе, ресторана. ​', N'8.jpg'),
    (N'F256G6', N'Стулья для кухни', 1, 4760, 4, 4, 6, 6, 2, N'Набор из четырех стульев в лофт-дизайне станет любимой мебелью для отдыха и подойдет для взрослых и детей.', N'9.jpg'),
    (N'J532V5', N'Магнитная полка, для холодильника, металл, 3шт, универсальная, чёрная', 1, 1387, 4, 4, 5, 8, 6, N'Магнитная полка для холодильника - это удобный и практичный аксессуар, который поможет организовать пространство в вашем доме.', N'10.jpg');
GO

INSERT INTO [Order] (OrderId, OrderDate, DeliveryDate, PickupPointId, UserId, ReceiveCode, StatusId) VALUES
    (1, '2024-02-27', '2024-04-20', 1, 7, 901, 1),
    (2, '2023-09-28', '2024-04-21', 11, 8, 902, 1),
    (3, '2024-03-21', '2024-04-22', 2, 9, 903, 1),
    (4, '2024-02-20', '2024-04-23', 11, 10, 904, 2),
    (5, '2024-03-17', '2024-04-24', 2, 7, 905, 2),
    (6, '2024-03-01', '2024-04-25', 15, 8, 906, 2),
    (7, '2024-02-29', '2024-04-26', 3, 9, 907, 2),
    (8, '2024-03-31', '2024-04-27', 19, 10, 908, 1),
    (9, '2024-04-02', '2024-04-28', 5, 9, 909, 1),
    (10, '2024-04-03', '2024-04-29', 19, 10, 910, 1);
GO

INSERT INTO OrderItem (OrderId, Article, Quantity) VALUES
    (1, N'А112Т4', 2),
    (1, N'G843H5', 2),
    (2, N'G843H5', 1),
    (2, N'А112Т4', 1),
    (3, N'D325D4', 10),
    (3, N'S432T5', 10),
    (4, N'F325D4', 5),
    (4, N'D325D4', 4),
    (5, N'G432G6', 20),
    (5, N'H542F5', 20),
    (6, N'А112Т4', 2),
    (6, N'G843H5', 2),
    (7, N'G843H5', 1),
    (7, N'А112Т4', 1),
    (8, N'D325D4', 10),
    (8, N'S432T5', 10),
    (9, N'F325D4', 5),
    (9, N'D325D4', 4),
    (10, N'G432G6', 20),
    (10, N'H542F5', 20);
GO

