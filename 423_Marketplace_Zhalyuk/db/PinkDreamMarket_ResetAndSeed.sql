/*
    PINK DREAM MARKET — обновление каталога
    База: DB_Marketplace_ZhalyukPolina

    ВАЖНО:
    - Сделайте резервную копию БД перед запуском.
    - Скрипт удаляет старые демонстрационные товары, которые не входят в заказы.
    - Товары, уже присутствующие в OrderItem, сохраняются для целостности истории заказов:
      они переносятся в категорию "Архивные товары" и получают Quantity = 0.
    - Таблицы User, Role, Order и OrderStatus не очищаются.
    - Запускайте один раз в SSMS после выбора/создания исходной БД.
*/
USE [DB_Marketplace_ZhalyukPolina];
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @SellerID INT;

    SELECT TOP (1) @SellerID = U.ID
    FROM dbo.[User] AS U
    LEFT JOIN dbo.Role AS R ON R.ID = U.RoleID
    WHERE R.Name = N'Seller'
    ORDER BY U.ID;

    IF @SellerID IS NULL
        SELECT TOP (1) @SellerID = ID FROM dbo.[User] ORDER BY ID;

    IF @SellerID IS NULL
        THROW 50001, N'В таблице User нет пользователей. Создайте хотя бы одну учётную запись перед наполнением каталога.', 1;

    /* Категория для товаров, на которые уже ссылается история заказов. */
    IF NOT EXISTS (SELECT 1 FROM dbo.Category WHERE Name = N'Архивные товары')
        INSERT dbo.Category(Name, ParentID) VALUES (N'Архивные товары', NULL);

    DECLARE @ArchiveCategoryID INT =
        (SELECT TOP (1) ID FROM dbo.Category WHERE Name = N'Архивные товары');

    /* Сохраняем купленные товары и ссылки OrderItem на них. */
    UPDATE P
       SET P.CategoryID = @ArchiveCategoryID,
           P.Quantity = 0
    FROM dbo.Product AS P
    WHERE EXISTS (SELECT 1 FROM dbo.OrderItem AS OI WHERE OI.ProductID = P.ID);

    /* Старые товары без заказов удаляются. Отзывы удалятся каскадно по FK. */
    DELETE P
    FROM dbo.Product AS P
    WHERE NOT EXISTS (SELECT 1 FROM dbo.OrderItem AS OI WHERE OI.ProductID = P.ID);

    /* Архив не должен зависеть от старой родительской категории. */
    UPDATE dbo.Category
       SET ParentID = NULL
     WHERE ID = @ArchiveCategoryID;

    /* Удаляем ВСЕ старые категории любой глубины вложенности.
       Сначала удаляются листовые узлы, затем их родители. */
    DECLARE @DeletedCategories INT = 1;
    WHILE @DeletedCategories > 0
    BEGIN
        DELETE C
        FROM dbo.Category AS C
        WHERE C.ID <> @ArchiveCategoryID
          AND NOT EXISTS
              (SELECT 1 FROM dbo.Category AS Child WHERE Child.ParentID = C.ID);

        SET @DeletedCategories = @@ROWCOUNT;
    END;

    IF EXISTS (SELECT 1 FROM dbo.Category WHERE ID <> @ArchiveCategoryID)
        THROW 50002, N'Не удалось удалить все старые категории. Проверьте связи таблицы Category.', 1;

    /* Новые категории для девчачьего маркетплейса. */
    INSERT dbo.Category(Name, ParentID)
    SELECT V.Name, NULL
    FROM (VALUES
        (N'Куклы Monster High'),
        (N'Аниме-фигурки'),
        (N'Манхвы и комиксы'),
        (N'Женские пижамы'),
        (N'Чайные кружки и посуда'),
        (N'Парфюмерия'),
        (N'Украшения и аксессуары'),
        (N'Канцелярия и стикеры'),
        (N'Сумки и косметички')
    ) AS V(Name)
    WHERE NOT EXISTS (SELECT 1 FROM dbo.Category C WHERE C.Name = V.Name);

    DECLARE @Dolls INT = (SELECT ID FROM dbo.Category WHERE Name = N'Куклы Monster High');
    DECLARE @AnimeFigures INT = (SELECT ID FROM dbo.Category WHERE Name = N'Аниме-фигурки');
    DECLARE @Manhwa INT = (SELECT ID FROM dbo.Category WHERE Name = N'Манхвы и комиксы');
    DECLARE @Pajamas INT = (SELECT ID FROM dbo.Category WHERE Name = N'Женские пижамы');
    DECLARE @Mugs INT = (SELECT ID FROM dbo.Category WHERE Name = N'Чайные кружки и посуда');
    DECLARE @Perfume INT = (SELECT ID FROM dbo.Category WHERE Name = N'Парфюмерия');
    DECLARE @Jewelry INT = (SELECT ID FROM dbo.Category WHERE Name = N'Украшения и аксессуары');
    DECLARE @Stationery INT = (SELECT ID FROM dbo.Category WHERE Name = N'Канцелярия и стикеры');
    DECLARE @Bags INT = (SELECT ID FROM dbo.Category WHERE Name = N'Сумки и косметички');

    DECLARE @Products TABLE
    (
        Name NVARCHAR(200),
        Description NVARCHAR(MAX),
        Price DECIMAL(18,2),
        Quantity INT,
        CategoryID INT
    );

    INSERT INTO @Products(Name, Description, Price, Quantity, CategoryID)
    VALUES
    /* Monster High */
    (N'Кукла Monster High Draculaura', N'Коллекционная кукла в фирменном образе. Комплектацию уточняйте у продавца.', 5490, 8, @Dolls),
    (N'Кукла Monster High Clawdeen Wolf', N'Кукла Monster High для коллекции.', 5290, 6, @Dolls),
    (N'Кукла Monster High Frankie Stein', N'Яркий образ для коллекции Monster High.', 5190, 5, @Dolls),
    (N'Кукла Monster High Cleo de Nile', N'Коллекционная кукла с тематическими аксессуарами.', 5390, 4, @Dolls),
    (N'Кукла Monster High Lagoona Blue', N'Кукла из вселенной Monster High.', 4990, 7, @Dolls),
    (N'Набор одежды для Monster High', N'Дополнительный комплект одежды для кукол подходящего размера.', 890, 15, @Dolls),
    (N'Подставка для коллекционной куклы', N'Подставка для аккуратного размещения куклы на полке.', 490, 20, @Dolls),

    /* Anime figures */
    (N'Аниме-фигурка Nezuko Kamado', N'Декоративная фигурка персонажа в стилизованной позе. Высоту и комплектацию уточняйте у продавца.', 2490, 7, @AnimeFigures),
    (N'Аниме-фигурка Sailor Moon', N'Коллекционная фигурка в тематическом образе. Материал и высоту уточняйте у продавца.', 2790, 5, @AnimeFigures),
    (N'Аниме-фигурка Gojo Satoru', N'Фигурка для оформления коллекционной полки.', 3190, 6, @AnimeFigures),
    (N'Аниме-фигурка Anya Forger', N'Милая декоративная фигурка персонажа. Комплектацию уточняйте у продавца.', 1890, 9, @AnimeFigures),
    (N'Аниме-фигурка Hatsune Miku', N'Фигурка в ярком сценическом образе.', 2990, 4, @AnimeFigures),
    (N'Мини-фигурка аниме-персонажа', N'Небольшая фигурка-сюрприз. Конкретный персонаж зависит от варианта товара.', 690, 20, @AnimeFigures),

    /* Manhwa / comics */
    (N'Манхва «Истинная красота»', N'Печатное издание. Перед покупкой уточняйте том и издательство.', 990, 10, @Manhwa),
    (N'Манхва «Однажды я стала принцессой»', N'Фэнтези-история в печатном формате.', 1390, 7, @Manhwa),
    (N'Манхва «Поднятие уровня в одиночку»', N'Печатное издание. Уточняйте наличие нужного тома.', 1190, 12, @Manhwa),
    (N'Манхва «Любовь по контракту»', N'Романтическая история. Том и издательство уточняйте у продавца.', 1090, 8, @Manhwa),
    (N'Манхва «Берегись этой чертовки!»', N'Фэнтези и романтика в печатном формате.', 1290, 6, @Manhwa),
    (N'Манхва «Папа, я не хочу выходить замуж»', N'Романтическое фэнтези. Уточняйте том.', 1190, 9, @Manhwa),
    (N'Прозрачная закладка для манхвы', N'Декоративная закладка для книг и комиксов.', 190, 30, @Manhwa),

    /* Pajamas */
    (N'Пижама хлопковая Pink Clouds', N'Мягкий комплект для сна. Размеры уточняйте у продавца.', 2490, 14, @Pajamas),
    (N'Пижама сатиновая Rose', N'Комплект из рубашки и брюк. Уточняйте доступные размеры.', 3290, 9, @Pajamas),
    (N'Пижама с принтом сердечки', N'Уютный комплект для дома и сна.', 2190, 11, @Pajamas),
    (N'Пижама Lavender Dream', N'Домашний комплект в нежной цветовой гамме.', 2690, 8, @Pajamas),
    (N'Пижама с принтом котиков', N'Мягкая пижама для уютных вечеров.', 2390, 10, @Pajamas),
    (N'Домашний халат Soft Pink', N'Лёгкий домашний халат. Размеры уточняйте у продавца.', 2890, 6, @Pajamas),

    /* Tea mugs and tableware */
    (N'Кружка керамическая Pink Heart', N'Керамическая кружка с декором в виде сердечка.', 690, 18, @Mugs),
    (N'Чайная пара с цветочным узором', N'Чашка и блюдце для красивого чаепития.', 1490, 7, @Mugs),
    (N'Кружка с бантиком', N'Декоративная кружка для чая и кофе.', 790, 12, @Mugs),
    (N'Стеклянная чашка с двойными стенками', N'Чашка для горячих и холодных напитков.', 990, 9, @Mugs),
    (N'Набор чайных ложек Rose', N'Набор из четырёх чайных ложек.', 590, 15, @Mugs),

    /* Perfume */
    (N'Парфюмерная вода Floral Day', N'Цветочный аромат. Объём и состав проверяйте в карточке продавца.', 2490, 5, @Perfume),
    (N'Парфюмерная вода Vanilla Cloud', N'Мягкий ванильный аромат. Объём уточняйте у продавца.', 2790, 4, @Perfume),
    (N'Мист для тела Cherry Bloom', N'Ароматический мист для тела. Состав и объём указаны на упаковке.', 990, 10, @Perfume),
    (N'Парфюмированный набор миниатюр', N'Набор миниатюр ароматов. Состав набора уточняйте.', 1890, 6, @Perfume),

    /* Accessories */
    (N'Набор заколок с бантиками', N'Набор декоративных заколок для волос.', 390, 25, @Jewelry),
    (N'Браслет с подвеской-сердцем', N'Нежный аксессуар на каждый день.', 590, 16, @Jewelry),
    (N'Серьги-звёздочки', N'Лёгкие серьги в форме звёзд. Материал уточняйте.', 690, 12, @Jewelry),
    (N'Колье с жемчужными бусинами', N'Декоративное колье. Материал уточняйте у продавца.', 890, 8, @Jewelry),

    /* Stationery */
    (N'Набор пастельных маркеров', N'Набор маркеров для заметок и оформления конспектов.', 490, 20, @Stationery),
    (N'Стикерпак Cute Mood', N'Набор декоративных наклеек для ежедневника и телефона.', 190, 35, @Stationery),
    (N'Блокнот Pink Diary', N'Блокнот для планов, заметок и идей.', 590, 17, @Stationery),
    (N'Планер на неделю', N'Недатированный планер для учёбы и повседневных дел.', 690, 13, @Stationery),

    /* Bags */
    (N'Косметичка Pink Bow', N'Компактная косметичка на молнии.', 790, 12, @Bags),
    (N'Сумка-шоппер с сердечками', N'Текстильная сумка для повседневных вещей.', 990, 10, @Bags),
    (N'Мини-сумка Rose', N'Небольшая сумка для необходимых мелочей.', 1690, 5, @Bags),
    (N'Органайзер для косметики', N'Органайзер для хранения косметики и аксессуаров.', 1190, 8, @Bags);

    INSERT dbo.Product(Name, Description, Price, Quantity, CategoryID, SellerID, Photo, CreatedAt)
    SELECT P.Name, P.Description, P.Price, P.Quantity, P.CategoryID, @SellerID, NULL, GETDATE()
    FROM @Products AS P;

    COMMIT TRANSACTION;

    PRINT N'Каталог Pink Dream Market успешно обновлён.';
    PRINT N'Новые товары добавлены. Старые категории удалены; товары из истории заказов сохранены скрыто в архиве.';

    SELECT C.Name AS CategoryName, COUNT(P.ID) AS ProductCount
    FROM dbo.Category AS C
    LEFT JOIN dbo.Product AS P ON P.CategoryID = C.ID
    WHERE C.ID <> @ArchiveCategoryID
    GROUP BY C.Name
    ORDER BY C.Name;

END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
