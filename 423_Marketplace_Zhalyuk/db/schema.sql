/* PINK DREAM MARKET — полное создание новой базы данных
   SQL Server / SSMS. Если база с таким именем уже существует, скрипт остановится,
   чтобы случайно не удалить существующие данные.
   Демонстрационные логины: admin1, seller1, buyer1; пароль Pink1234
   Пароль хранится в SHA1 — так устроена исходная версия приложения.
*/
USE [master];
GO
IF DB_ID(N'DB_Marketplace_ZhalyukPolina') IS NOT NULL
    THROW 51000, N'База DB_Marketplace_ZhalyukPolina уже существует. Выберите другое имя или сделайте резервную копию и удалите старую базу вручную.', 1;
GO
CREATE DATABASE [DB_Marketplace_ZhalyukPolina];
GO
USE [DB_Marketplace_ZhalyukPolina];
GO
SET NOCOUNT ON;
GO
CREATE TABLE dbo.Role(
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Role PRIMARY KEY,
 Name nvarchar(50) NOT NULL CONSTRAINT UQ_Role_Name UNIQUE
);
CREATE TABLE dbo.[User](
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_User PRIMARY KEY,
 [Login] nvarchar(50) NOT NULL,
 [Password] nvarchar(max) NOT NULL,
 RoleID int NOT NULL,
 FIO nvarchar(max) NOT NULL,
 Email nvarchar(100) NULL,
 Phone nvarchar(20) NULL,
 Photo nvarchar(max) NULL,
 CreatedAt datetime NOT NULL CONSTRAINT DF_User_CreatedAt DEFAULT(GETDATE()),
 CONSTRAINT UQ_User_Login UNIQUE([Login]),
 CONSTRAINT FK_User_Role FOREIGN KEY(RoleID) REFERENCES dbo.Role(ID)
);
CREATE TABLE dbo.Category(
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Category PRIMARY KEY,
 Name nvarchar(100) NOT NULL,
 ParentID int NULL,
 CONSTRAINT FK_Category_Parent FOREIGN KEY(ParentID) REFERENCES dbo.Category(ID)
);
CREATE TABLE dbo.OrderStatus(
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_OrderStatus PRIMARY KEY,
 Name nvarchar(50) NOT NULL CONSTRAINT UQ_OrderStatus_Name UNIQUE
);
CREATE TABLE dbo.Product(
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Product PRIMARY KEY,
 Name nvarchar(200) NOT NULL,
 Description nvarchar(max) NULL,
 Price decimal(18,2) NOT NULL,
 Quantity int NOT NULL CONSTRAINT DF_Product_Quantity DEFAULT(0),
 CategoryID int NOT NULL,
 SellerID int NOT NULL,
 Photo nvarchar(max) NULL,
 CreatedAt datetime NOT NULL CONSTRAINT DF_Product_CreatedAt DEFAULT(GETDATE()),
 CONSTRAINT FK_Product_Category FOREIGN KEY(CategoryID) REFERENCES dbo.Category(ID),
 CONSTRAINT FK_Product_Seller FOREIGN KEY(SellerID) REFERENCES dbo.[User](ID),
 CONSTRAINT CK_Product_Price CHECK(Price >= 0),
 CONSTRAINT CK_Product_Quantity CHECK(Quantity >= 0)
);
CREATE TABLE dbo.[Order](
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Order PRIMARY KEY,
 UserID int NOT NULL,
 [Date] datetime NOT NULL CONSTRAINT DF_Order_Date DEFAULT(GETDATE()),
 StatusID int NOT NULL,
 TotalAmount decimal(18,2) NOT NULL CONSTRAINT DF_Order_TotalAmount DEFAULT(0),
 DeliveryAddress nvarchar(max) NULL,
 CONSTRAINT FK_Order_User FOREIGN KEY(UserID) REFERENCES dbo.[User](ID),
 CONSTRAINT FK_Order_Status FOREIGN KEY(StatusID) REFERENCES dbo.OrderStatus(ID)
);
CREATE TABLE dbo.OrderItem(
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_OrderItem PRIMARY KEY,
 OrderID int NOT NULL,
 ProductID int NOT NULL,
 Quantity int NOT NULL,
 PriceAtPurchase decimal(18,2) NOT NULL,
 CONSTRAINT FK_OrderItem_Order FOREIGN KEY(OrderID) REFERENCES dbo.[Order](ID),
 CONSTRAINT FK_OrderItem_Product FOREIGN KEY(ProductID) REFERENCES dbo.Product(ID)
);
CREATE TABLE dbo.Review(
 ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Review PRIMARY KEY,
 UserID int NOT NULL,
 ProductID int NOT NULL,
 Rating int NOT NULL,
 Comment nvarchar(max) NULL,
 [Date] datetime NOT NULL CONSTRAINT DF_Review_Date DEFAULT(GETDATE()),
 CONSTRAINT FK_Review_User FOREIGN KEY(UserID) REFERENCES dbo.[User](ID),
 CONSTRAINT FK_Review_Product FOREIGN KEY(ProductID) REFERENCES dbo.Product(ID),
 CONSTRAINT CK_Review_Rating CHECK(Rating BETWEEN 1 AND 5)
);
GO
INSERT dbo.Role(Name) VALUES (N'Admin'),(N'Seller'),(N'Buyer');
INSERT dbo.OrderStatus(Name) VALUES (N'Новый'),(N'В обработке'),(N'Отправлен'),(N'Доставлен'),(N'Отменён');
/* SHA1 от Pink1234 — демонстрационные учётные записи трёх ролей. */
INSERT dbo.[User]([Login],[Password],RoleID,FIO,Email,Phone)
VALUES
(N'admin1',N'B5C0765B6152F1B83D87CA8101D35C92EC1094F1',1,N'Администратор Pink Dream',N'admin@pinkdream.local',NULL),
(N'seller1',N'B5C0765B6152F1B83D87CA8101D35C92EC1094F1',2,N'Продавец Pink Dream',N'seller@pinkdream.local',NULL),
(N'buyer1',N'B5C0765B6152F1B83D87CA8101D35C92EC1094F1',3,N'Покупатель Pink Dream',N'buyer@pinkdream.local',NULL);
/* Категории каталога — только тематика Pink Dream Market. */
INSERT dbo.Category(Name,ParentID) VALUES
(N'Куклы Monster High',NULL),
(N'Аниме-фигурки',NULL),
(N'Манхвы и комиксы',NULL),
(N'Женские пижамы',NULL),
(N'Чайные кружки и посуда',NULL),
(N'Парфюмерия',NULL),
(N'Украшения и аксессуары',NULL),
(N'Канцелярия и стикеры',NULL),
(N'Сумки и косметички',NULL);
GO
DECLARE @Seller int=(SELECT ID FROM dbo.[User] WHERE [Login]=N'seller1');
DECLARE @Dolls int=(SELECT ID FROM dbo.Category WHERE Name=N'Куклы Monster High');
DECLARE @Anime int=(SELECT ID FROM dbo.Category WHERE Name=N'Аниме-фигурки');
DECLARE @Books int=(SELECT ID FROM dbo.Category WHERE Name=N'Манхвы и комиксы');
DECLARE @Sleep int=(SELECT ID FROM dbo.Category WHERE Name=N'Женские пижамы');
DECLARE @Tea int=(SELECT ID FROM dbo.Category WHERE Name=N'Чайные кружки и посуда');
DECLARE @Scent int=(SELECT ID FROM dbo.Category WHERE Name=N'Парфюмерия');
DECLARE @Acc int=(SELECT ID FROM dbo.Category WHERE Name=N'Украшения и аксессуары');
DECLARE @Paper int=(SELECT ID FROM dbo.Category WHERE Name=N'Канцелярия и стикеры');
DECLARE @Bags int=(SELECT ID FROM dbo.Category WHERE Name=N'Сумки и косметички');

INSERT dbo.Product(Name,Description,Price,Quantity,CategoryID,SellerID,Photo)
VALUES
(N'Кукла Monster High Draculaura',N'Коллекционная кукла. Комплектацию уточняйте у продавца.',5490,8,@Dolls,@Seller,N'/res/images/draculaura.png'),
(N'Кукла Monster High Clawdeen Wolf',N'Кукла для коллекции Monster High.',5290,6,@Dolls,@Seller,N'/res/images/clawdeen.png'),
(N'Кукла Monster High Frankie Stein',N'Коллекционная кукла.',5190,5,@Dolls,@Seller,N'/res/images/frankie.png'),
(N'Кукла Monster High Cleo de Nile',N'Коллекционная кукла с тематическими аксессуарами.',5390,4,@Dolls,@Seller,N'/res/images/cleo.png'),
(N'Кукла Monster High Lagoona Blue',N'Кукла из вселенной Monster High.',4990,7,@Dolls,@Seller,N'/res/images/lagoona.png'),
(N'Набор одежды для Monster High',N'Дополнительный комплект одежды для кукол подходящего размера.',890,15,@Dolls,@Seller,N'/res/images/box.png'),
(N'Подставка для коллекционной куклы',N'Подставка для размещения куклы на полке.',490,20,@Dolls,@Seller,N'/res/images/podstavka.png'),
(N'Аниме-фигурка Nezuko Kamado',N'Декоративная фигурка персонажа.',2490,7,@Anime,@Seller,N'/res/images/nezuko.png'),
(N'Аниме-фигурка Sailor Moon',N'Коллекционная фигурка в тематическом образе.',2790,5,@Anime,@Seller,N'/res/images/sailor.png'),
(N'Аниме-фигурка Gojo Satoru',N'Фигурка для коллекционной полки.',3190,6,@Anime,@Seller,N'/res/images/gojo.png'),
(N'Аниме-фигурка Anya Forger',N'Декоративная фигурка персонажа.',1890,9,@Anime,@Seller,N'/res/images/anya.png'),
(N'Аниме-фигурка Hatsune Miku',N'Фигурка в сценическом образе.',2990,4,@Anime,@Seller,N'/res/images/miku.png'),
(N'Мини-фигурка аниме-персонажа',N'Небольшая фигурка-сюрприз.',690,20,@Anime,@Seller,N'/res/images/mini.png'),
(N'Манхва «Истинная красота»',N'Печатное издание. Уточняйте том и издательство.',990,10,@Books,@Seller,N'/res/images/beauty.png'),
(N'Манхва «Однажды я стала принцессой»',N'Фэнтези-история в печатном формате.',1390,7,@Books,@Seller,N'/res/images/isekai.png'),
(N'Манхва «Белая кровь»',N'Печатное издание. Уточняйте том.',1190,12,@Books,@Seller,N'/res/images/blood.png'),
(N'Манхва «Петля»',N'Вампирская история в печатном формате.',1090,8,@Books,@Seller,N'/res/images/olgami.png'),
(N'Манхва «Берегись этой чертовки!»',N'Фэнтези и романтика.',1290,6,@Books,@Seller,N'/res/images/chertovka.png'),
(N'Манхва «Папа, я не хочу выходить замуж»',N'Романтическое фэнтези.',1190,9,@Books,@Seller,N'/res/images/default.png'),
(N'Прозрачная закладка для манхвы',N'Декоративная закладка для книг.',190,30,@Books,@Seller,N'/res/images/default.png'),
(N'Пижама хлопковая Pink Clouds',N'Мягкий комплект для сна. Размеры уточняйте.',2490,14,@Sleep,@Seller,N'/res/images/default.jpg'),
(N'Пижама сатиновая Rose',N'Комплект из рубашки и брюк.',3290,9,@Sleep,@Seller,N'/res/images/heart.png'),
(N'Пижама с принтом сердечки',N'Комплект для дома и сна.',2190,11,@Sleep,@Seller,N'/res/images/heart.png'),
(N'Пижама Lavender Dream',N'Домашний комплект.',2690,8,@Sleep,@Seller,N'/res/images/default.png'),
(N'Пижама с принтом котиков',N'Мягкая пижама для дома.',2390,10,@Sleep,@Seller,N'/res/images/kitty.png'),
(N'Домашний халат Soft Pink',N'Лёгкий домашний халат.',2890,6,@Sleep,@Seller,N'/res/images/default.png'),
(N'Кружка керамическая Pink Heart',N'Керамическая кружка с сердечком.',690,18,@Tea,@Seller,N'/res/images/cup.png'),
(N'Чайная пара с цветочным узором',N'Чашка и блюдце.',1490,7,@Tea,@Seller,N'/res/images/cup.png'),
(N'Кружка с бантиком',N'Декоративная кружка для чая и кофе.',790,12,@Tea,@Seller,N'/res/images/cup1.png'),
(N'Стеклянная чашка с двойными стенками',N'Чашка для горячих и холодных напитков.',990,9,@Tea,@Seller,N'/res/images/cup.png'),
(N'Набор чайных ложек Rose',N'Набор из четырёх чайных ложек.',590,15,@Tea,@Seller,N'/res/images/cup1.png'),
(N'Парфюмерная вода Floral Day',N'Цветочный аромат. Объём уточняйте.',2490,5,@Scent,@Seller,N'/res/images/lemon.png'),
(N'Парфюмерная вода Vanilla Cloud',N'Ванильный аромат. Объём уточняйте.',2790,4,@Scent,@Seller,N'/res/images/Sabrina_Carpenter_Sweet_Tooth_Cherry_Baby.jpg'),
(N'Мист для тела Cherry Bloom',N'Ароматический мист для тела.',990,10,@Scent,@Seller,N'/res/images/sabrina.png'),
(N'Парфюмированный набор миниатюр',N'Набор миниатюр ароматов.',1890,6,@Scent,@Seller,N'/res/images/mini.png'),
(N'Набор заколок с бантиками',N'Декоративные заколки для волос.',390,25,@Acc,@Seller,N'/res/images/default.png'),
(N'Браслет с подвеской-сердцем',N'Аксессуар на каждый день.',590,16,@Acc,@Seller,N'/res/images/default.png'),
(N'Серьги-звёздочки',N'Серьги в форме звёзд.',690,12,@Acc,@Seller,N'/res/images/default.png'),
(N'Колье с жемчужными бусинами',N'Колье с жемчужными бусинами.',890,8,@Acc,@Seller,N'/res/images/default.png'),
(N'Набор пастельных маркеров',N'Маркеры для заметок и конспектов.',490,20,@Paper,@Seller,N'/res/images/default.png'),
(N'Стикерпак Cute Mood',N'Набор декоративных наклеек.',190,35,@Paper,@Seller,N'/res/images/default.png'),
(N'Блокнот Pink Diary',N'Блокнот для планов и заметок.',590,17,@Paper,@Seller,N'/res/images/default.png'),
(N'Планер на неделю',N'Недатированный планер.',690,13,@Paper,@Seller,N'/res/images/default.png'),
(N'Косметичка Pink Bow',N'Компактная косметичка на молнии.',790,12,@Bags,@Seller,N'/res/images/cosmetichka.png'),
(N'Сумка-шоппер с сердечками',N'Текстильная сумка для повседневных вещей.',990,10,@Bags,@Seller,N'/res/images/bag.png'),
(N'Мини-сумка Rose',N'Небольшая сумка для необходимых мелочей.',1690,5,@Bags,@Seller,N'/res/images/adidas.png'),
(N'Органайзер для косметики',N'Органайзер для хранения косметики.',1190,8,@Bags,@Seller,N'/res/images/bag.png');
GO
PRINT N'База Pink Dream Market создана. Категории и демонстрационные товары добавлены.';
SELECT C.Name AS CategoryName,COUNT(P.ID) AS ProductCount
FROM dbo.Category C LEFT JOIN dbo.Product P ON P.CategoryID=C.ID
GROUP BY C.Name ORDER BY C.Name;
GO