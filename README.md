# HTTTHD

Ứng dụng mẫu .NET 10, PostgreSQL và React cho hệ thống quản trị kinh doanh logistics. Phần US hiện có migration/seed danh tính, luồng demo UC-01–03 (đăng nhập, đổi mật khẩu, đăng xuất) và bản xem trước giao diện quản lý tài khoản T10. API hội thoại/AI Agent vẫn là luồng kỹ thuật mẫu, không phải nghiệp vụ trong [đề bài](docs/requirements/QTKD_DATH.pdf).

## Chạy demo xác thực và xem trước quản lý tài khoản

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

Mở `http://127.0.0.1:5173/`. API chạy tại `http://127.0.0.1:5000`; Vite chuyển `/api` về API cùng hostname để cookie hoạt động. Kiểm tra `http://127.0.0.1:5000/health` nếu trang không kết nối. Admin phải đổi mật khẩu sau lần đăng nhập đầu tiên, rồi đăng nhập lại. Phiên thường trong `pnpm dev` vào màn quản lý tài khoản **dữ liệu minh họa**; có nút đổi mật khẩu và đăng xuất. Có thể mở `http://127.0.0.1:5173/?preview=users` để xem riêng giao diện mà không cần đăng nhập. Bản build production vẫn vào màn chào. Mật khẩu khởi tạo cần ít nhất 8 ký tự, có chữ hoa, chữ thường và số. Không commit mật khẩu Admin hoặc `.env`.

Khi API khởi động, EF Core áp dụng migration, sau đó seed 6 vai trò, 35 quyền theo ma trận T02 và Admin đầu tiên. Nếu DB chưa có Admin và thiếu cấu hình bootstrap, API dừng và chỉ rõ trường thiếu. Khởi động lại không ghi đè mật khẩu/quyền đã chỉnh. Dùng thông tin CCCD/SĐT phù hợp với môi trường; giá trị trên chỉ dành cho demo cục bộ.

Trong môi trường `Development`, seed demo được bật mặc định và dùng mật khẩu tạm công khai `Demo1234` từ `appsettings.Development.json`. Có thể ghi đè bằng `Identity__DemoAccounts__Password` hoặc tắt bằng `Identity__DemoAccounts__Enabled=false`. Mật khẩu được băm trong DB; tài khoản hoạt động phải đổi sau lần đăng nhập đầu. Production không tạo tài khoản demo dù cấu hình này được bật.

| Username | Vai trò | Trạng thái |
| --- | --- | --- |
| `demo.sales` | Kinh doanh | Hoạt động |
| `demo.operations` | Khai thác | Hoạt động |
| `demo.accounting` | Kế toán | Hoạt động |
| `demo.legal` | Pháp chế | Hoạt động |
| `demo.bod` | Ban Giám đốc | Hoạt động |
| `demo.locked` | Kinh doanh | Đã khóa, dùng thử đăng nhập bị từ chối |

Email tương ứng có dạng `<username>@example.test`. Seed chỉ tạo username còn thiếu; chạy lại không đặt lại mật khẩu, khóa/mở khóa hay vai trò đã thay đổi. Danh sách trên giao diện T10 vẫn là bản xem trước độc lập, chưa đọc DB.

Có thể chạy API riêng trong Compose bằng cách sao chép `.env.example` thành `.env`, điền các biến `IDENTITY_ADMIN_*`, rồi chạy `docker compose up --build`; API tại `http://localhost:5080`. Compose đặt `ASPNETCORE_ENVIRONMENT=Development` và dùng mật khẩu demo mặc định `Demo1234`; có thể đổi bằng `IDENTITY_DEMO_PASSWORD` hoặc tắt seed bằng `IDENTITY_DEMO_ENABLED=false`. Không dùng mật khẩu demo công khai ngoài môi trường phát triển; không commit `.env` hay mật khẩu Admin. Sau khi Admin đã được tạo, các giá trị bootstrap không cần cung cấp trong lần khởi động tiếp theo. Frontend Vite mặc định kết nối API trực tiếp ở cổng 5000 như hướng dẫn trên.

Phiên không ghi nhớ có cookie phiên trình duyệt và hết hạn server sau 8 giờ; phiên ghi nhớ tối đa 7 ngày. Phiên hạn chế khi phải đổi mật khẩu dùng 30 phút **tạm thời** chờ T03.3 xác nhận. Đổi mật khẩu thu hồi toàn bộ phiên hiện có. Danh sách trên màn T10 là dữ liệu giả lập, không đọc `UserAccounts`; các nút tạo/reset/khóa/mở khóa chưa lưu thay đổi. API T07 và guard vai trò/quyền T09.1 chưa được triển khai. Xem [hướng dẫn frontend](src/frontend/README.md), [bàn giao T10](docs/requirements/t10-user-management-ui-handoff.md) và [kế hoạch demo xác thực](docs/requirements/t06-auth-demo-completion-plan.md).

## Kiểm thử

```powershell
dotnet build HTTTHD.slnx
dotnet test HTTTHD.slnx
cd src/frontend
pnpm test -- --maxWorkers=1
pnpm build
```

Test tích hợp PostgreSQL cần đặt `HTTTHD_TEST_POSTGRES` là connection string tới server thử nghiệm có quyền `CREATE DATABASE`; mỗi test tạo và xóa DB riêng. Nếu thiếu biến này, test PostgreSQL được đánh dấu `Skipped`; CI có PostgreSQL service. Không trỏ biến này tới production.

## Cấu trúc và phần kỹ thuật mẫu

- `src/backend/HTTTHD.Api`: API, EF Core, migration/seed danh tính, xác thực và API hội thoại/AI mẫu.
- `src/frontend`: React, TypeScript, Vite, font và CSS dùng chung, giao diện xác thực và màn quản lý tài khoản minh họa.
- `tests/backend/HTTTHD.Tests`: test backend; test frontend nằm trong `src/frontend/src`.
- `docs/requirements`, `docs/ui`, `docs/uml`: nghiệp vụ, thiết kế và sơ đồ.

AI Agent cần `Agent__ApiKey`, `Agent__Model` và tùy chọn `Agent__BaseUrl` (hoặc các biến `AGENT_*` trong `.env` của Compose). Khi chưa cấu hình, `POST /api/agent/chat` trả `503`. API hội thoại mẫu còn có `GET /api/conversations/{id}`. Development cung cấp OpenAPI tại `/openapi/v1.json`.
