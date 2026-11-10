# HTTTHD

Ứng dụng mẫu .NET 10, PostgreSQL và React cho hệ thống quản trị kinh doanh logistics. Phần US hiện có migration/seed danh tính và luồng demo UC-01–03 (đăng nhập, đổi mật khẩu, đăng xuất). API hội thoại/AI Agent vẫn là luồng kỹ thuật mẫu, không phải nghiệp vụ trong [đề bài](docs/requirements/QTKD_DATH.pdf).

## Chạy demo xác thực trên máy phát triển

Cần .NET SDK 10, Docker và pnpm. Từ thư mục gốc:

```powershell
docker compose up -d db
$env:Identity__BootstrapAdmin__UserName = "admin"
$env:Identity__BootstrapAdmin__Email = "admin@example.com"
$env:Identity__BootstrapAdmin__FullName = "Quản trị hệ thống"
$env:Identity__BootstrapAdmin__CitizenId = "123456789012"
$env:Identity__BootstrapAdmin__PhoneNumber = "0123456789"
$env:Identity__BootstrapAdmin__Password = Read-Host "Mật khẩu Admin ban đầu"
dotnet run --project src/backend/HTTTHD.Api --launch-profile http
```

Trong terminal khác:

```powershell
cd src/frontend
pnpm install --frozen-lockfile
pnpm dev
```

Mở `http://127.0.0.1:5173/`. API chạy tại `http://127.0.0.1:5000`; Vite chuyển `/api` về API cùng hostname để cookie hoạt động. Kiểm tra `http://127.0.0.1:5000/health` nếu trang không kết nối. Admin phải đổi mật khẩu sau lần đăng nhập đầu tiên, rồi đăng nhập lại. Mật khẩu khởi tạo cần ít nhất 8 ký tự, có chữ hoa, chữ thường và số. Không commit mật khẩu hoặc `.env`.

Khi API khởi động, EF Core áp dụng migration, sau đó seed 6 vai trò, 35 quyền theo ma trận T02 và Admin đầu tiên. Nếu DB chưa có Admin và thiếu cấu hình bootstrap, API dừng và chỉ rõ trường thiếu. Khởi động lại không ghi đè mật khẩu/quyền đã chỉnh. Dùng thông tin CCCD/SĐT phù hợp với môi trường; giá trị trên chỉ dành cho demo cục bộ.

Có thể chạy API riêng trong Compose bằng cách sao chép `.env.example` thành `.env`, điền các biến `IDENTITY_ADMIN_*`, rồi chạy `docker compose up --build`; API tại `http://localhost:5080`. Compose là cấu hình phát triển qua HTTP và đặt `ASPNETCORE_ENVIRONMENT=Development`. Frontend Vite mặc định kết nối API chạy trực tiếp ở cổng 5000 như hướng dẫn trên.

Phiên không ghi nhớ có cookie phiên trình duyệt và hết hạn server sau 8 giờ; phiên ghi nhớ tối đa 7 ngày. Phiên hạn chế khi phải đổi mật khẩu dùng 30 phút **tạm thời** chờ T03.3 xác nhận. Đổi mật khẩu thu hồi toàn bộ phiên hiện có. Reset/khóa tài khoản của T07 và guard vai trò/quyền của T09.1 chưa thuộc demo này. Xem [hướng dẫn frontend](src/frontend/README.md) và [kế hoạch hoàn thiện](docs/requirements/t06-auth-demo-completion-plan.md).

## Kiểm thử

```powershell
dotnet build HTTTHD.slnx
dotnet test HTTTHD.slnx
cd src/frontend
pnpm test
pnpm build
```

Test tích hợp PostgreSQL cần đặt `HTTTHD_TEST_POSTGRES` là connection string tới server thử nghiệm có quyền `CREATE DATABASE`; mỗi test tạo và xóa DB riêng. Nếu thiếu biến này, test PostgreSQL được đánh dấu `Skipped`; CI có PostgreSQL service. Không trỏ biến này tới production.

## Cấu trúc và phần kỹ thuật mẫu

- `src/backend/HTTTHD.Api`: API, EF Core, migration/seed danh tính, xác thực và API hội thoại/AI mẫu.
- `src/frontend`: React, TypeScript, Vite, font và CSS dùng chung, giao diện xác thực.
- `tests/backend/HTTTHD.Tests`: test backend; test frontend nằm trong `src/frontend/src`.
- `docs/requirements`, `docs/ui`, `docs/uml`: nghiệp vụ, thiết kế và sơ đồ.

AI Agent cần `Agent__ApiKey`, `Agent__Model` và tùy chọn `Agent__BaseUrl` (hoặc các biến `AGENT_*` trong `.env` của Compose). Khi chưa cấu hình, `POST /api/agent/chat` trả `503`. API hội thoại mẫu còn có `GET /api/conversations/{id}`. Development cung cấp OpenAPI tại `/openapi/v1.json`.
