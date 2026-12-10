/* Настройка ролей и демонстрационных аккаунтов для существующей БД.
   Скрипт не удаляет пользователей и товары. Если найдены старые demo_admin/demo_seller, их логины переименовываются в admin1/seller1, чтобы сохранить связи с товарами.
   Пароль демонстрационных аккаунтов: Pink1234.
*/
USE [DB_Marketplace_ZhalyukPolina];
GO
SET NOCOUNT ON;
IF OBJECT_ID(N'dbo.Role', N'U') IS NULL OR OBJECT_ID(N'dbo.[User]', N'U') IS NULL
    THROW 50001, N'Не найдены таблицы Role и User. Сначала проверьте структуру базы данных.', 1;
IF NOT EXISTS (SELECT 1 FROM dbo.Role WHERE Name=N'Admin') INSERT dbo.Role(Name) VALUES(N'Admin');
IF NOT EXISTS (SELECT 1 FROM dbo.Role WHERE Name=N'Seller') INSERT dbo.Role(Name) VALUES(N'Seller');
IF NOT EXISTS (SELECT 1 FROM dbo.Role WHERE Name=N'Buyer') INSERT dbo.Role(Name) VALUES(N'Buyer');
DECLARE @AdminRole int=(SELECT TOP 1 ID FROM dbo.Role WHERE Name=N'Admin' ORDER BY ID);
DECLARE @SellerRole int=(SELECT TOP 1 ID FROM dbo.Role WHERE Name=N'Seller' ORDER BY ID);
DECLARE @BuyerRole int=(SELECT TOP 1 ID FROM dbo.Role WHERE Name=N'Buyer' ORDER BY ID);
IF NOT EXISTS (SELECT 1 FROM dbo.[User] WHERE [Login]=N'admin1') AND EXISTS (SELECT 1 FROM dbo.[User] WHERE [Login]=N'demo_admin')
 UPDATE dbo.[User] SET [Login]=N'admin1' WHERE [Login]=N'demo_admin';
IF NOT EXISTS (SELECT 1 FROM dbo.[User] WHERE [Login]=N'admin1')
 INSERT dbo.[User]([Login],[Password],RoleID,FIO,Email,Phone)
 VALUES(N'admin1',N'B5C0765B6152F1B83D87CA8101D35C92EC1094F1',@AdminRole,N'Администратор Pink Dream',N'admin@pinkdream.local',NULL);
IF NOT EXISTS (SELECT 1 FROM dbo.[User] WHERE [Login]=N'seller1') AND EXISTS (SELECT 1 FROM dbo.[User] WHERE [Login]=N'demo_seller')
 UPDATE dbo.[User] SET [Login]=N'seller1' WHERE [Login]=N'demo_seller';
IF NOT EXISTS (SELECT 1 FROM dbo.[User] WHERE [Login]=N'seller1')
 INSERT dbo.[User]([Login],[Password],RoleID,FIO,Email,Phone)
 VALUES(N'seller1',N'B5C0765B6152F1B83D87CA8101D35C92EC1094F1',@SellerRole,N'Продавец Pink Dream',N'seller@pinkdream.local',NULL);
IF NOT EXISTS (SELECT 1 FROM dbo.[User] WHERE [Login]=N'buyer1')
 INSERT dbo.[User]([Login],[Password],RoleID,FIO,Email,Phone)
 VALUES(N'buyer1',N'B5C0765B6152F1B83D87CA8101D35C92EC1094F1',@BuyerRole,N'Покупатель Pink Dream',N'buyer@pinkdream.local',NULL);
PRINT N'Готово: роли проверены, отсутствующие аккаунты admin1, seller1 и buyer1 добавлены.';
GO
