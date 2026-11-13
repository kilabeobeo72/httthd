# HTTTHD

Ứng dụng mẫu .NET 10, PostgreSQL và React cho hệ thống quản trị kinh doanh logistics. Phần US hiện có migration/seed danh tính, xác thực, API và giao diện quản lý tài khoản, vai trò, quyền cùng API tra cứu audit. API hội thoại/AI Agent vẫn là luồng kỹ thuật mẫu, không phải nghiệp vụ trong [đề bài](docs/requirements/QTKD_DATH.pdf).

## Chạy US quản lý tài khoản và phân quyền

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

Mở `http://127.0.0.1:5173/`. API chạy tại `http://127.0.0.1:5000`; Vite chuyển `/api` về API cùng hostname để cookie hoạt động. Kiểm tra `http://127.0.0.1:5000/health` nếu trang không kết nối. Admin phải đổi mật khẩu sau lần đăng nhập đầu tiên, rồi đăng nhập lại. Phiên thường mở giao diện quản lý tài khoản/vai trò theo quyền hiện có và dùng API thật. `?preview=users` là bản minh họa độc lập, chỉ có trong Development và không cần đăng nhập. Mật khẩu khởi tạo cần ít nhất 8 ký tự, có chữ hoa, chữ thường và số. Không commit mật khẩu Admin hoặc `.env`.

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

Email tương ứng có dạng `<username>@example.test`. Seed chỉ tạo username còn thiếu; chạy lại không đặt lại mật khẩu, khóa/mở khóa hay vai trò đã thay đổi. Giao diện chính đọc dữ liệu từ DB qua API; bản xem trước `?preview=users` vẫn dùng dữ liệu minh họa.

Có thể chạy API riêng trong Compose bằng cách sao chép `.env.example` thành `.env`, điền các biến `IDENTITY_ADMIN_*`, rồi chạy `docker compose up --build`; API tại `http://localhost:5080`. Compose đặt `ASPNETCORE_ENVIRONMENT=Development` và dùng mật khẩu demo mặc định `Demo1234`; có thể đổi bằng `IDENTITY_DEMO_PASSWORD` hoặc tắt seed bằng `IDENTITY_DEMO_ENABLED=false`. Không dùng mật khẩu demo công khai ngoài môi trường phát triển; không commit `.env` hay mật khẩu Admin. Sau khi Admin đã được tạo, các giá trị bootstrap không cần cung cấp trong lần khởi động tiếp theo. Frontend Vite mặc định kết nối API trực tiếp ở cổng 5000 như hướng dẫn trên.

Phiên không ghi nhớ có cookie phiên trình duyệt và hết hạn server sau 8 giờ; phiên ghi nhớ tối đa 7 ngày. Phiên hạn chế khi phải đổi mật khẩu dùng 30 phút theo quyết định US-20 ngày 13/11/2026. Đổi mật khẩu thu hồi toàn bộ phiên hiện có. Backend kiểm tra quyền từ DB trên từng request; giao diện lấy quyền hiệu lực từ phản hồi phiên để hiển thị thao tác phù hợp. Xem [hướng dẫn frontend](src/frontend/README.md) và [hợp đồng API](docs/requirements/t03-3-api-contract.md).

Để rà soát US-20, dùng [bộ ca T13](docs/requirements/t13-test-plan-and-test-cases.md), [kịch bản nghiệm thu T15.1](docs/requirements/t15-1-user-guide-acceptance-script.md), [kết quả từng phần](docs/qa/us20-partial-results.md) và [ma trận hồi quy](docs/qa/us20-regression-results.md). Hai bảng kết quả ghi rõ phần tự động đã chạy và phần UI/Figma hoặc tích hợp còn chờ; không coi chúng là biên bản nghiệm thu cuối. `AC-15`/`AC-20` cần kiểm thử tại các phân hệ workflow/hồ sơ khi triển khai. API tra cứu audit có sẵn nhưng frontend hiện chưa có màn audit riêng.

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
- `src/frontend`: React, TypeScript, Vite, font và CSS dùng chung, giao diện xác thực, quản lý tài khoản/vai trò và bản xem trước riêng.
- `tests/backend/HTTTHD.Tests`: test backend; test frontend nằm trong `src/frontend/src`.
- `docs/requirements`, `docs/ui`, `docs/uml`: nghiệp vụ, thiết kế và sơ đồ.

AI Agent cần `Agent__ApiKey`, `Agent__Model` và tùy chọn `Agent__BaseUrl` (hoặc các biến `AGENT_*` trong `.env` của Compose). Khi chưa cấu hình, `POST /api/agent/chat` trả `503`. API hội thoại mẫu còn có `GET /api/conversations/{id}`. Development cung cấp OpenAPI tại `/openapi/v1.json`.
