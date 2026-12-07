# GAM106 – Guild Management Back-End API (Đề thi thử 2 – Phiên bản 2)

Backend Web API quản lý hệ thống bang hội theo đề **GAM106 – Đề thi thử 2**.

- .NET 8, ASP.NET Core Web API, EF Core 8, Pomelo.EntityFrameworkCore.MySql, MySQL >= 8.0.16, JWT (cookie HttpOnly), Swagger / OpenAPI.

## Yêu cầu hệ thống

- .NET SDK 8
- MySQL Server **8.0.16 trở lên** (khuyến nghị 8.0.x; bản dùng thử tại máy: 26.10.0)

## Cài đặt

1. Cài đặt MySQL, tạo schema `GuildDb`.
2. Copy `appsettings.example.json` thành `appsettings.Local.json`, điền `Server`, `Port`, `User`, `Password`, `Database` và `Jwt:Key`.
   - `appsettings.Local.json` nằm trong `.gitignore` – không commit mật khẩu thật.
   - Hoặc dùng biến môi trường: `ConnectionStrings__DefaultConnection`, `Jwt__Key`.
3. Cài EF tools (nếu dùng tay): `dotnet tool install dotnet-ef --version 8.0.11`

## Migration / Seed

- App tự chạy `Database.Migrate()` rồi `SeedData` khi khởi động.
- Không dùng `EnsureCreated`.

## Chạy

```bash
dotnet run
```

Swagger: `http://localhost:5008/swagger` (Swagger UI dùng cookie sau login tự gửi).

## Tài khoản mẫu

| Tài khoản | Username | Vai trò |
|---|---|---|
| Admin | `admin` | Admin |
| Leader | `player01` | Leader |
| Officer | `player02` | Officer |
| Member | `player03` | Member |
| Chưa có bang | `player07` | Player |

Mật khẩu mặc định mọi tài khoản: **`Abc@123`**.

## API chính

| Method | Đường dẫn | Quyền |
|---|---|---|
| POST | `/api/auth/register` | Anonymous |
| POST | `/api/auth/login` | Anonymous |
| POST | `/api/auth/logout` | Authenticated |
| POST | `/api/auth/change-password` | Authenticated |
| GET | `/api/players/me` | Authenticated |
| GET | `/api/guilds` | Authenticated |
| POST | `/api/guilds` | Player |
| PUT | `/api/guilds/my` | Leader |
| DELETE | `/api/guilds/my` | Leader |
| GET | `/api/guild-members/me/members` | GuildMember |
| POST | `/api/guild-members/donate` | GuildMember |
| POST | `/api/guild-members/leave` | GuildMember |
| DELETE | `/api/guild-members/{playerId}` | OfficerOrLeader |
| PUT | `/api/guild-members/{playerId}/rank` | Leader |
| POST | `/api/guild-members/transfer-leader` | Leader |
| POST | `/api/join-requests` | Player |
| GET | `/api/join-requests/my` | Authenticated |
| GET | `/api/join-requests/pending` | OfficerOrLeader |
| POST | `/api/join-requests/{requestId}/accept` | OfficerOrLeader |
| POST | `/api/join-requests/{requestId}/reject` | OfficerOrLeader |
| POST | `/api/join-requests/{requestId}/cancel` | Authenticated |
| GET | `/api/admin/players` | Admin |
| POST | `/api/admin/players/{playerId}/lock` | Admin |
| POST | `/api/admin/players/{playerId}/unlock` | Admin |

## Kiểm thử nhanh

1. `POST /api/auth/register` (username 4-20 ký tự, `[A-Za-z0-9]`, password >= 6).
2. `POST /api/auth/login` → nhận cookie `auth_token` (HttpOnly, SameSite=Lax, Secure=SameAsRequest).
3. Dùng cookie của trình duyệt cho các request sau (Swagger UI gửi tự động).

## Quyết định thiết kế

### Xóa Guild (mục 3.6)

- `JoinRequest.GuildId` nullable, FK `OnDelete(DeleteBehavior.SetNull)`.
- Đơn Pending chuyển `Status = Rejected` + ghi `HandledAt` trước khi xóa Guild.

### Thu hồi token (mục 11.5)

- Đăng xuất: lưu `jti` vào bộ nhớ (singleton in-memory), mỗi request kiểm tra.
- Đổi mật khẩu: security stamp = SHA-256 của `PasswordHash`; token cũ vô hiệu khi stamp khác.

### Phân quyền

- Dùng `[Authorize]` trên từng controller + policy `AdminOnly`, `PlayerOnly`, `GuildMember`, `OfficerOrLeader`, `LeaderOnly`.
- `PlayerOnly` mở cho cả Admin (để service trả về đúng lỗi `Admin không được tham gia bang hội`); nghiệp vụ vẫn chặn Admin.

### Collation

- Username, GuildName dùng `utf8mb4_0900_as_ci` (không phân biệt hoa thường, phân biệt dấu nếu cần).
- Đã chọn `as_ci` cho GuildName để tên như `"Rồng"` và `"rong"` không bị coi là trùng.

### Phân trang

- `page` mặc định 1, `pageSize` mặc định 10, `pageSize > 20` cắt về 20, `page < 1` dùng 1.

## Hạn chế đã biết

- Danh sách jti thu hồi nằm trong bộ nhớ; khởi động lại server mất danh sách này.
- Token hết hạn sau 60 phút; đổi mật khẩu cấp lại cookie phiên mới.

## Bản quyền / GitHub

- Không tự push, không tự set repo Public. Người dùng tự quyết định.
- Đề yêu cầu repo Public; chỉ chấm các commit trước hạn nộp.
