-- ============================================================================
-- GAM106 - LẬP TRÌNH GAME BACK-END - ASSIGNMENT (MINECRAFT)
-- Sinh viên: Vũ Khánh Tùng - MSSV: PH67272
-- Y2: Cài đặt CSDL vật lý trên Microsoft SQL Server (13 bảng, >= 5 bản ghi/bảng)
-- ============================================================================

USE master;
GO

IF EXISTS (SELECT name FROM sys.databases WHERE name = N'MinecraftGameDB')
BEGIN
    ALTER DATABASE MinecraftGameDB SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE MinecraftGameDB;
END
GO

CREATE DATABASE MinecraftGameDB;
GO

USE MinecraftGameDB;
GO

-- 1. Bảng Account (Tài khoản & nhân vật người chơi)
-- Lưu ý: password VARCHAR(255) hỗ trợ lưu chuỗi băm PasswordHasher (PBKDF2) khi đổi mật khẩu
CREATE TABLE Account (
    uId INT IDENTITY(1,1) PRIMARY KEY,
    email VARCHAR(50) NOT NULL UNIQUE CHECK (email LIKE '%@%.%'),
    password VARCHAR(255) NOT NULL CHECK (LEN(password) >= 6),
    charName NVARCHAR(50) NOT NULL UNIQUE
);
GO

-- 2. Bảng Mode (Chế độ chơi: Sinh tồn, Sáng tạo, Phiêu lưu, Khán giả, ...)
CREATE TABLE Mode (
    mId INT IDENTITY(1,1) PRIMARY KEY,
    mName NVARCHAR(50) NOT NULL UNIQUE
);
GO

-- 3. Bảng Play (Phiên/thế giới chơi của người chơi theo từng chế độ)
CREATE TABLE Play (
    pId INT IDENTITY(1,1) PRIMARY KEY,
    uID INT NOT NULL,
    mID INT NOT NULL,
    worldName NVARCHAR(50) NOT NULL,
    [time] DATE DEFAULT CAST(GETDATE() AS DATE),
    exp INT NOT NULL DEFAULT 0 CHECK (exp >= 0),
    hunger FLOAT NOT NULL DEFAULT 20 CHECK (hunger >= 0 AND hunger <= 20),
    health FLOAT NOT NULL DEFAULT 20 CHECK (health >= 0 AND health <= 20),
    CONSTRAINT FK_Play_Account FOREIGN KEY (uID) REFERENCES Account(uId),
    CONSTRAINT FK_Play_Mode FOREIGN KEY (mID) REFERENCES Mode(mId)
);
GO

-- 4. Bảng Resource (Các loại tài nguyên trong game)
CREATE TABLE Resource (
    rId INT IDENTITY(1,1) PRIMARY KEY,
    rName NVARCHAR(50) NOT NULL UNIQUE,
    rImg VARCHAR(255)
);
GO

-- 5. Bảng PlayResource (Tài nguyên mà người chơi thu thập được trong mỗi world)
CREATE TABLE PlayResource (
    prId INT IDENTITY(1,1) PRIMARY KEY,
    pID INT NOT NULL,
    rID INT NOT NULL,
    quantity INT NOT NULL DEFAULT 0 CHECK (quantity >= 0),
    CONSTRAINT FK_PlayResource_Play FOREIGN KEY (pID) REFERENCES Play(pId),
    CONSTRAINT FK_PlayResource_Resource FOREIGN KEY (rID) REFERENCES Resource(rId),
    CONSTRAINT UQ_PlayResource UNIQUE (pID, rID)
);
GO

-- 6. Bảng Item (Cửa hàng vật phẩm & phương tiện)
CREATE TABLE Item (
    iId INT IDENTITY(1,1) PRIMARY KEY,
    iName NVARCHAR(50) NOT NULL UNIQUE,
    iImg NVARCHAR(255),
    iPrice INT NOT NULL DEFAULT 0 CHECK (iPrice >= 0),
    iKind NVARCHAR(30) NOT NULL CHECK (iKind IN (N'Vũ khí', N'Trang phục', N'Công cụ', N'Vật phẩm đặc biệt', N'Phương tiện'))
);
GO

-- 7. Bảng Recipe (Công thức chế tạo item)
CREATE TABLE Recipe (
    rcId INT IDENTITY(1,1) PRIMARY KEY,
    rcName NVARCHAR(100) NOT NULL,
    iID INT NOT NULL,
    CONSTRAINT FK_Recipe_Item FOREIGN KEY (iID) REFERENCES Item(iId)
);
GO

-- 8. Bảng RecipeDetail (Chi tiết nguyên liệu cần cho từng công thức)
CREATE TABLE RecipeDetail (
    rdId INT IDENTITY(1,1) PRIMARY KEY,
    rID INT NOT NULL,
    rcId INT NOT NULL,
    quantity INT NOT NULL DEFAULT 1 CHECK (quantity > 0),
    CONSTRAINT FK_RecipeDetail_Resource FOREIGN KEY (rID) REFERENCES Resource(rId),
    CONSTRAINT FK_RecipeDetail_Recipe FOREIGN KEY (rcId) REFERENCES Recipe(rcId)
);
GO

-- 9. Bảng Craft (Lịch sử chế tạo vật phẩm của người chơi)
CREATE TABLE Craft (
    cId INT IDENTITY(1,1) PRIMARY KEY,
    pID INT NOT NULL,
    rcID INT NOT NULL,
    [time] DATETIME NOT NULL DEFAULT GETDATE(),
    CONSTRAINT FK_Craft_Play FOREIGN KEY (pID) REFERENCES Play(pId),
    CONSTRAINT FK_Craft_Recipe FOREIGN KEY (rcID) REFERENCES Recipe(rcId)
);
GO

-- 10. Bảng Inventory (Kho đồ của người chơi trong từng world)
CREATE TABLE Inventory (
    inId INT IDENTITY(1,1) PRIMARY KEY,
    pID INT NOT NULL,
    iID INT NOT NULL,
    quantity INT NOT NULL DEFAULT 0 CHECK (quantity >= 0),
    CONSTRAINT FK_Inventory_Play FOREIGN KEY (pID) REFERENCES Play(pId),
    CONSTRAINT FK_Inventory_Item FOREIGN KEY (iID) REFERENCES Item(iId),
    CONSTRAINT UQ_Inventory UNIQUE (pID, iID)
);
GO

-- 11. Bảng Quest (Nhiệm vụ trong game - mỗi nhiệm vụ thưởng 1 item và exp)
CREATE TABLE Quest (
    qId INT IDENTITY(1,1) PRIMARY KEY,
    qName NVARCHAR(100) NOT NULL UNIQUE,
    exp INT NOT NULL DEFAULT 0 CHECK (exp >= 0),
    iId INT NOT NULL,
    mId INT NOT NULL,
    CONSTRAINT FK_Quest_Item FOREIGN KEY (iId) REFERENCES Item(iId),
    CONSTRAINT FK_Quest_Mode FOREIGN KEY (mId) REFERENCES Mode(mId)
);
GO

-- 12. Bảng DoQuest (Tiến trình thực hiện nhiệm vụ của người chơi)
CREATE TABLE DoQuest (
    dqId INT IDENTITY(1,1) PRIMARY KEY,
    status BIT NOT NULL DEFAULT 0,
    [time] DATE NOT NULL DEFAULT CAST(GETDATE() AS DATE),
    qId INT NOT NULL,
    pId INT NOT NULL,
    CONSTRAINT FK_DoQuest_Quest FOREIGN KEY (qId) REFERENCES Quest(qId),
    CONSTRAINT FK_DoQuest_Play FOREIGN KEY (pId) REFERENCES Play(pId)
);
GO

-- 13. Bảng Transactions (Giao dịch mua item và phương tiện - mỗi lần mua 1 món)
CREATE TABLE Transactions (
    tId INT IDENTITY(1,1) PRIMARY KEY,
    iId INT NOT NULL,
    pId INT NOT NULL,
    [time] DATETIME NOT NULL DEFAULT GETDATE(),
    [value] INT NOT NULL CHECK ([value] >= 0),
    CONSTRAINT FK_Transactions_Item FOREIGN KEY (iId) REFERENCES Item(iId),
    CONSTRAINT FK_Transactions_Play FOREIGN KEY (pId) REFERENCES Play(pId)
);
GO

-- ============================================================================
-- NHẬP DỮ LIỆU MẪU (ÍT NHẤT 5 BẢN GHI CHO MỖI BẢNG)
-- ============================================================================

-- 1. Account (6 người chơi)
INSERT INTO Account (email, password, charName) VALUES
('steve@minecraft.vn', 'Steve123@', N'Steve'),
('alex@minecraft.vn', 'Alex123@', N'Alex'),
('tungvk@fpt.edu.vn', 'Tung123@', N'KhanhTung'),
('minh@minecraft.vn', 'Minh123@', N'MinhCraft'),
('linh@minecraft.vn', 'Linh123@', N'LinhBuilder'),
('newbie@minecraft.vn', 'Newbie123@', N'TanThu');
GO

-- 2. Mode (5 chế độ chơi)
INSERT INTO Mode (mName) VALUES
(N'Sinh tồn'),
(N'Sáng tạo'),
(N'Phiêu lưu'),
(N'Khán giả'),
(N'Siêu khó');
GO

-- 3. Play (7 bản ghi chơi ở các world & chế độ khác nhau)
INSERT INTO Play (uID, mID, worldName, [time], exp, hunger, health) VALUES
(1, 1, N'Thế giới Sinh tồn 01', '2026-11-01', 520, 18.5, 20.0),
(2, 1, N'Đảo Hoang Sinh Tồn',   '2026-11-03', 320, 15.0, 17.5),
(3, 1, N'Vương Quốc Kim Cương', '2026-11-05', 850, 20.0, 20.0),
(3, 2, N'Thành Phố Sáng Tạo',   '2026-11-06', 1200, 20.0, 20.0),
(4, 3, N'Hầm Ngục Cổ Đại',      '2026-11-08', 240, 14.0, 16.0),
(5, 2, N'Lâu Đài Trên Mây',     '2026-11-10', 460, 20.0, 20.0),
(6, 4, N'Quan Sát Thế Giới',    '2026-11-12', 90,  20.0, 20.0);
GO

-- 4. Resource (6 loại tài nguyên)
INSERT INTO Resource (rName, rImg) VALUES
(N'Gỗ sồi',         '/images/resources/oak_wood.png'),
(N'Đá cuội',        '/images/resources/cobblestone.png'),
(N'Quặng sắt',      '/images/resources/iron_ore.png'),
(N'Quặng vàng',     '/images/resources/gold_ore.png'),
(N'Quặng kim cương','/images/resources/diamond_ore.png'),
(N'Than đá',        '/images/resources/coal.png');
GO

-- 5. PlayResource (6 bản ghi)
INSERT INTO PlayResource (pID, rID, quantity) VALUES
(1, 1, 64),
(1, 2, 128),
(1, 5, 12),
(2, 1, 45),
(3, 3, 40),
(3, 5, 25);
GO

-- 6. Item (12 bản ghi: Vũ khí, Công cụ, Trang phục, Vật phẩm đặc biệt, Phương tiện)
INSERT INTO Item (iName, iImg, iPrice, iKind) VALUES
(N'Kiếm gỗ',                      '/images/items/wooden_sword.png',     50,  N'Vũ khí'),
(N'Kiếm sắt',                     '/images/items/iron_sword.png',       150, N'Vũ khí'),
(N'Kiếm kim cương',               '/images/items/diamond_sword.png',    350, N'Vũ khí'),
(N'Cung tên lửa',                 '/images/items/flame_bow.png',        220, N'Vũ khí'),
(N'Rìu chiến Netherite',          '/images/items/netherite_axe.png',    600, N'Vũ khí'),
(N'Cuốc kim cương',               '/images/items/diamond_pickaxe.png',  300, N'Công cụ'),
(N'Giáp kim cương',               '/images/items/diamond_armor.png',    450, N'Trang phục'),
(N'Bộ giáp kim cương tối thượng', '/images/items/ultimate_diamond.png', 750, N'Trang phục'),
(N'Ngọc Ender',                   '/images/items/ender_pearl.png',      180, N'Vật phẩm đặc biệt'),
(N'Ngựa chiến',                   '/images/items/war_horse.png',        250, N'Phương tiện'),
(N'Thuyền gỗ',                    '/images/items/oak_boat.png',         80,  N'Phương tiện'),
(N'Minecart tốc độ',              '/images/items/minecart.png',         200, N'Phương tiện');
GO

-- 7. Recipe (5 công thức chế tạo)
INSERT INTO Recipe (rcName, iID) VALUES
(N'Chế tạo Kiếm gỗ',         1),
(N'Chế tạo Kiếm sắt',        2),
(N'Chế tạo Kiếm kim cương',  3),
(N'Chế tạo Cuốc kim cương',  6),
(N'Chế tạo Thuyền gỗ',       11);
GO

-- 8. RecipeDetail (6 chi tiết công thức)
INSERT INTO RecipeDetail (rID, rcId, quantity) VALUES
(1, 1, 3),
(3, 2, 2),
(1, 2, 1),
(5, 3, 2),
(5, 4, 3),
(1, 5, 5);
GO

-- 9. Craft (5 lịch sử chế tạo)
INSERT INTO Craft (pID, rcID, [time]) VALUES
(1, 1, '2026-11-02 10:15:00'),
(1, 3, '2026-11-04 14:20:00'),
(2, 2, '2026-11-05 09:00:00'),
(3, 4, '2026-11-07 19:30:00'),
(4, 5, '2026-11-09 16:45:00');
GO

-- 10. Inventory (6 bản ghi kho đồ)
INSERT INTO Inventory (pID, iID, quantity) VALUES
(1, 3, 1),
(1, 10, 1),
(2, 2, 1),
(3, 3, 1),
(3, 6, 1),
(5, 11, 2);
GO

-- 11. Quest (5 nhiệm vụ)
INSERT INTO Quest (qName, exp, iId, mId) VALUES
(N'Chặt gỗ ngày đầu tiên',     100, 1,  1),
(N'Khai thác kim cương đầu',   300, 6,  1),
(N'Tiêu diệt 10 Zombie đêm',   250, 2,  1),
(N'Khám phá Hầm ngục Cổ đại',  400, 9,  3),
(N'Xây dựng căn cứ kiên cố',   200, 11, 2);
GO

-- 12. DoQuest (5 bản ghi thực hiện nhiệm vụ)
INSERT INTO DoQuest (status, [time], qId, pId) VALUES
(1, '2026-11-01', 1, 1),
(1, '2026-11-03', 2, 1),
(1, '2026-11-04', 3, 2),
(1, '2026-11-06', 2, 3),
(0, '2026-11-09', 4, 5);
GO

-- 13. Transactions (10 giao dịch mua item & phương tiện theo thời gian)
-- Lưu ý: Account 6 (TanThu) chưa mua hàng lần nào để kiểm chứng Y3.10 (0 lần)
INSERT INTO Transactions (iId, pId, [time], [value]) VALUES
(11, 1, '2026-11-02 08:30:00', 80),   -- Steve mua Thuyền gỗ (Phương tiện)
(3,  1, '2026-11-04 15:10:00', 350),  -- Steve mua Kiếm kim cương (Vũ khí)
(10, 1, '2026-11-06 20:00:00', 250),  -- Steve mua Ngựa chiến (Phương tiện)
(2,  2, '2026-11-05 11:20:00', 150),  -- Alex mua Kiếm sắt
(3,  2, '2026-11-08 18:45:00', 350),  -- Alex mua Kiếm kim cương
(3,  3, '2026-11-07 09:15:00', 350),  -- KhanhTung mua Kiếm kim cương
(6,  3, '2026-11-08 10:30:00', 300),  -- KhanhTung mua Cuốc kim cương
(12, 3, '2026-11-10 21:00:00', 200),  -- KhanhTung mua Minecart tốc độ (Phương tiện)
(3,  5, '2026-11-11 13:00:00', 350),  -- MinhCraft mua Kiếm kim cương
(10, 6, '2026-11-12 17:40:00', 250);  -- LinhBuilder mua Ngựa chiến
GO

-- Kiểm tra nhanh số lượng bản ghi các bảng
SELECT 'Account' AS TableName, COUNT(*) AS RowsCount FROM Account
UNION ALL SELECT 'Mode', COUNT(*) FROM Mode
UNION ALL SELECT 'Play', COUNT(*) FROM Play
UNION ALL SELECT 'Resource', COUNT(*) FROM Resource
UNION ALL SELECT 'PlayResource', COUNT(*) FROM PlayResource
UNION ALL SELECT 'Item', COUNT(*) FROM Item
UNION ALL SELECT 'Recipe', COUNT(*) FROM Recipe
UNION ALL SELECT 'RecipeDetail', COUNT(*) FROM RecipeDetail
UNION ALL SELECT 'Craft', COUNT(*) FROM Craft
UNION ALL SELECT 'Inventory', COUNT(*) FROM Inventory
UNION ALL SELECT 'Quest', COUNT(*) FROM Quest
UNION ALL SELECT 'DoQuest', COUNT(*) FROM DoQuest
UNION ALL SELECT 'Transactions', COUNT(*) FROM Transactions;
GO
