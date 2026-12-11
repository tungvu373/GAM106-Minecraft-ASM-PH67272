# GAM106 - Assignment Game Minecraft (PH67272)

- Sinh viên: Vũ Khánh Tùng
- MSSV: PH67272
- Môn học: Lập trình Game Back-End (GAM106)
- Link API Online (Swagger UI): http://ph67272-minecraft-api.runasp.net/swagger/index.html

## Cấu trúc thư mục

- `Database/Minecraft_PH67272.sql`: Script tạo cơ sở dữ liệu `MinecraftGameDB` (13 bảng và dữ liệu mẫu) cho SQL Server local.
- `Database/Minecraft_PH67272_Hosting.sql`: Script tạo bảng và dữ liệu mẫu cho SQL Server trên hosting.
- `Docs/GAM106_asm_ERD.jpg`: Sơ đồ quan hệ ERD Level 1.
- `Docs/LDQH_Level2_13Tables_PH67272.png`: Lược đồ quan hệ ERD Level 2 (13 bảng).
- `MinecraftAPI/`: Project ASP.NET Core 8 Web API sử dụng EF Core Database First, Swagger và JWT Bearer.

## Danh sách API chính

- `GET /api/Minecraft/resources`: Lấy danh sách tài nguyên trong game.
- `GET /api/Minecraft/players-by-mode/{modeName}`: Lấy danh sách người chơi theo chế độ chơi.
- `GET /api/Minecraft/weapons-over-100`: Lấy các vũ khí có giá trị trên 100 điểm kinh nghiệm.
- `GET /api/Minecraft/affordable-items/{userId}`: Lấy danh sách item người chơi có thể mua theo điểm kinh nghiệm hiện tại.
- `GET /api/Minecraft/diamond-items-under-500`: Lấy các item có tên chứa `kim cương` và giá trị dưới 500 điểm kinh nghiệm.
- `GET /api/Minecraft/transactions/{userId}`: Lấy lịch sử giao dịch mua item và phương tiện của người chơi sắp xếp theo thời gian.
- `POST /api/Minecraft/items`: Thêm mới một item vào cửa hàng.
- `GET /api/Minecraft/items/{id}`: Lấy thông tin chi tiết một item theo mã.
- `PUT /api/Minecraft/players/{userId}/password`: Cập nhật mật khẩu của người chơi.
- `GET /api/Minecraft/top-purchased-items`: Lấy danh sách các item được mua nhiều nhất.
- `GET /api/Minecraft/players-purchase-count`: Lấy danh sách tất cả người chơi và số lần mua hàng.
- `POST /api/Minecraft/login`: Đăng nhập và cấp JWT Token.
- `POST /api/Minecraft/buy`: Mua item hoặc phương tiện (yêu cầu JWT Bearer).
- `GET /api/Minecraft/health`: Kiểm tra trạng thái API và kết nối SQL Server.

## Cách chạy trên máy cục bộ

1. Chạy file `Database/Minecraft_PH67272.sql` trên SQL Server để tạo database `MinecraftGameDB`.
2. Kiểm tra chuỗi kết nối `DefaultConnection` trong `MinecraftAPI/MinecraftAPI/appsettings.json`.
3. Mở `MinecraftAPI/MinecraftAPI.sln` bằng Visual Studio 2022 hoặc chạy lệnh:
   ```bash
   cd MinecraftAPI/MinecraftAPI
   dotnet run
   ```
4. Truy cập `/swagger/index.html` để kiểm thử các API.
