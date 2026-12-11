# GAM106 – Assignment: Hệ thống Back-End Web API cho Game Minecraft

- **Môn học:** GAM106 – Lập trình Game Back-End (FPT Polytechnic)
- **Sinh viên thực hiện:** Vũ Khánh Tùng
- **MSSV:** PH67272
- **Link Swagger UI Online (Y4 – MonsterASP):** http://ph67272-minecraft-api.runasp.net/swagger/index.html
- **Link Health Check Online:** http://ph67272-minecraft-api.runasp.net/api/Minecraft/health
- **Công nghệ:** ASP.NET Core 8 Web API, Entity Framework Core 8 (**Database First**), Microsoft SQL Server, Swashbuckle Swagger (XML Docs), JWT Bearer Authentication & `PasswordHasher<Account>` (PBKDF2).

---

## 1. Cấu trúc thư mục dự án

```text
GAM106-Minecraft-ASM-PH67272/
├── Database/
│   ├── Minecraft_PH67272.sql           # Script tạo DB MinecraftGameDB + 13 bảng + dữ liệu mẫu (SQL Server local)
│   └── Minecraft_PH67272_Hosting.sql   # Script tạo 13 bảng + dữ liệu mẫu cho Shared Hosting (MonsterASP/IIS)
├── Docs/
│   ├── GAM106_asm_ERD.jpg              # Sơ đồ ERD Level 1
│   └── LDQH_Level2_13Tables_PH67272.png # Lược đồ quan hệ ERD Level 2 (chuẩn hóa 3NF, đủ 13 bảng)
└── MinecraftAPI/
    ├── MinecraftAPI.sln
    └── MinecraftAPI/
        ├── Controllers/MinecraftController.cs
        ├── Data/MinecraftDbContext.cs  # EF Core 8 Database First (tiêm ConnectionString qua DI)
        ├── DTO/                        # BuyItemDTO, ItemCreateDTO, LoginDTO, UpdatePasswordDTO
        ├── Models/                     # 13 Entity classes + ResponseApi
        ├── Properties/PublishProfiles/FolderProfile.pubxml
        ├── Program.cs
        └── appsettings.json
```

---

## 2. Thiết kế Cơ sở dữ liệu (Y1 & Y2)

Cơ sở dữ liệu `MinecraftGameDB` được chuẩn hóa đến **3NF** với **13 bảng** (mỗi bảng có đầy đủ khóa chính, khóa ngoại, `UNIQUE`, `CHECK` và tối thiểu 5 bản ghi mẫu):

1. `Account` (6 bản ghi) – tài khoản & tên nhân vật (`email` kiểm tra định dạng `%@%.%`, `password VARCHAR(255)` lưu bản băm PBKDF2)
2. `Mode` (5 bản ghi) – chế độ chơi (`Sinh tồn`, `Sáng tạo`, `Phiêu lưu`, `Khán giả`, `Siêu khó`)
3. `Play` (7 bản ghi) – phiên chơi/thế giới theo chế độ (`exp >= 0`, `hunger` và `health` trong `[0..20]`)
4. `Resource` (6 bản ghi) – danh mục tài nguyên khai thác
5. `PlayResource` (6 bản ghi) – số lượng tài nguyên từng world
6. `Item` (12 bản ghi) – vật phẩm cửa hàng & phương tiện (`Vũ khí`, `Trang phục`, `Công cụ`, `Vật phẩm đặc biệt`, `Phương tiện`)
7. `Recipe` (5 bản ghi) – công thức chế tạo
8. `RecipeDetail` (6 bản ghi) – nguyên liệu cho từng công thức
9. `Craft` (5 bản ghi) – lịch sử chế tạo
10. `Inventory` (6 bản ghi) – kho đồ của từng world
11. `Quest` (5 bản ghi) – danh sách nhiệm vụ thưởng 1 item & exp
12. `DoQuest` (5 bản ghi) – trạng thái làm nhiệm vụ
13. `Transactions` (10 bản ghi) – lịch sử mua từng item/phương tiện

---

## 3. Danh sách API đã triển khai (Y3 & Slide 5/8)

| Yêu cầu | Method & Endpoint | Chức năng |
|---|---|---|
| **Y3.1** | `GET /api/Minecraft/resources` | Lấy toàn bộ danh sách tài nguyên trong game |
| **Y3.2** | `GET /api/Minecraft/players-by-mode/{modeName}` | Lấy danh sách người chơi theo chế độ chơi (VD: `Sinh tồn`) |
| **Y3.3** | `GET /api/Minecraft/weapons-over-100` | Lấy tất cả vũ khí có giá trị `> 100` EXP |
| **Y3.4** | `GET /api/Minecraft/affordable-items/{userId}` | Lấy các item người chơi có thể mua theo EXP hiện tại (hỗ trợ `?playId=`) |
| **Y3.5** | `GET /api/Minecraft/diamond-items-under-500` | Lấy các item có tên chứa `kim cương` và giá `< 500` EXP |
| **Y3.6** | `GET /api/Minecraft/transactions/{userId}` | Lịch sử giao dịch mua item & phương tiện sắp xếp tăng dần theo thời gian |
| **Y3.7** | `POST /api/Minecraft/items` & `GET /api/Minecraft/items/{id}` | Thêm mới item (trả `201 Created` kèm `Location` header chuẩn REST) |
| **Y3.8** | `PUT /api/Minecraft/players/{userId}/password` | Đổi mật khẩu người chơi (xác thực mật khẩu cũ + băm PBKDF2 bằng `PasswordHasher`) |
| **Y3.9** | `GET /api/Minecraft/top-purchased-items` | Thống kê các item được mua nhiều nhất (xử lý đồng hạng + full ranking) |
| **Y3.10** | `GET /api/Minecraft/players-purchase-count` | Danh sách tất cả người chơi và số lần mua hàng (bao gồm người có `0` giao dịch) |
| **JWT** | `POST /api/Minecraft/login` | Đăng nhập & cấp JWT Bearer Token (HS256) |
| **JWT** | `POST /api/Minecraft/buy` (`[Authorize]`) | Mua item/phương tiện có Transaction trừ EXP, cập nhật Inventory & Transactions |
| **Health** | `GET /api/Minecraft/health` | Kiểm tra trạng thái sống & kết nối SQL Server sau khi deploy |

---

## 4. Hướng dẫn chạy cục bộ (Local)

1. Mở SQL Server Management Studio (SSMS) hoặc chạy `sqlcmd` với file `Database/Minecraft_PH67272.sql` để tạo CSDL `MinecraftGameDB`.
2. Kiểm tra chuỗi kết nối `ConnectionStrings:DefaultConnection` trong `MinecraftAPI/MinecraftAPI/appsettings.json`.
3. Chạy project bằng Visual Studio 2022 hoặc CLI:
   ```bash
   cd MinecraftAPI/MinecraftAPI
   dotnet run
   ```
4. Mở Swagger UI tại `/swagger/index.html` để kiểm thử toàn bộ 14 API.

---

## 5. Triển khai Online trên Windows Hosting / IIS (Y4 – MonsterASP)

- **Website live:** `http://ph67272-minecraft-api.runasp.net/` (tự động chuyển hướng sang `/swagger/index.html`)
- **Swagger UI:** http://ph67272-minecraft-api.runasp.net/swagger/index.html
- **Health Check:** http://ph67272-minecraft-api.runasp.net/api/Minecraft/health (`200 OK` – `database: ok`, `accounts: 6`, `items: 12`, `resources: 6`, `transactions: 10`)
- **Database Hosting:** SQL Server riêng `db86918.databaseasp.net` (`db86918`), khởi tạo từ `Database/Minecraft_PH67272_Hosting.sql` (đủ 13 bảng & dữ liệu mẫu).
- **Quy trình Publish & Deploy:**
  - Cấu hình sẵn Publish Profile `Properties/PublishProfiles/FolderProfile.pubxml` (Release, `net8.0`, `win-x86`) và `web.config` với `hostingModel="outofprocess"`.
  - Kết nối **Git Deploy** trực tiếp từ repository GitHub này lên MonsterASP (`site116622`), bảo vệ file `appsettings.json` chứa chuỗi kết nối production riêng trên server (không đẩy mật khẩu CSDL lên GitHub công khai).
