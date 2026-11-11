# HTTTHD

Bộ khung dự án Web API trung tính, dùng .NET 10/C#, PostgreSQL và AI Agent. `HTTTHD` chỉ là tên thư mục; mô hình hội thoại là luồng mẫu để kiểm tra hệ thống từ đầu đến cuối.

## Cấu trúc

- `src/backend/HTTTHD.Api`: API .NET, dịch vụ hội thoại mẫu, client AI và EF Core. Khung `Identity/` dành cho US quản lý người dùng và phân quyền.
- `src/frontend`: khung giao diện cho đăng nhập, người dùng, vai trò và phân quyền; chưa chọn framework.
- `tests/backend/HTTTHD.Tests`: kiểm thử backend. `tests/frontend` là chỗ dành cho kiểm thử giao diện khi khởi tạo frontend.
- `docs/uml`: use case, class diagram, sequence diagram bằng PlantUML.
- `docs/ui`: nguyên tắc UI và prototype trong Figma.
- `.gitlab-ci.yml`: pipeline build và test trên GitLab.

## Chạy nhanh

Yêu cầu: .NET SDK 10 và Docker. Từ thư mục gốc:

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

API chạy tại `http://localhost:5000`. Migration PostgreSQL được áp dụng khi ứng dụng khởi động, sau đó seed 6 vai trò, 35 quyền theo ma trận T02 và Admin đầu tiên. Mật khẩu Admin phải có ít nhất 8 ký tự, chữ hoa, chữ thường và số; Admin phải đổi mật khẩu khi đăng nhập lần đầu. Nếu DB chưa có Admin khởi tạo mà cấu hình thiếu, ứng dụng dừng với lỗi nêu tên trường cần bổ sung. Seed chạy lại không đổi mật khẩu hoặc quyền đã chỉnh.

Trong môi trường `Development`, seed demo được bật mặc định và dùng mật khẩu tạm công khai `Demo1234` từ `appsettings.Development.json`. Có thể ghi đè bằng `Identity__DemoAccounts__Password` hoặc tắt bằng `Identity__DemoAccounts__Enabled=false`. Mật khẩu được băm trong DB; tài khoản hoạt động phải đổi sau lần đăng nhập đầu. Production không tạo tài khoản demo dù cấu hình này được bật.

| Username | Vai trò | Trạng thái |
| --- | --- | --- |
| `demo.sales` | Kinh doanh | Hoạt động |
| `demo.operations` | Khai thác | Hoạt động |
| `demo.accounting` | Kế toán | Hoạt động |
| `demo.legal` | Pháp chế | Hoạt động |
| `demo.bod` | Ban Giám đốc | Hoạt động |
| `demo.locked` | Kinh doanh | Đã khóa, dùng thử đăng nhập bị từ chối |

Email tương ứng có dạng `<username>@example.test`. Seed chỉ tạo username còn thiếu; chạy lại không đặt lại mật khẩu, khóa/mở khóa hay gán vai trò đã thay đổi. Các tài khoản này là dữ liệu mẫu của DB; danh sách trên giao diện T10 hiện vẫn là bản xem trước độc lập, chưa đọc DB.

Để chạy cả API trong Docker, sao chép `.env.example` thành `.env`, điền sáu biến `IDENTITY_ADMIN_*` rồi chạy `docker compose up --build`; API ở `http://localhost:5080`. Compose Development cũng dùng mật khẩu demo mặc định `Demo1234`; có thể đổi bằng `IDENTITY_DEMO_PASSWORD` hoặc tắt seed bằng `IDENTITY_DEMO_ENABLED=false`. Không dùng mật khẩu demo công khai ngoài môi trường phát triển; không commit `.env` hay mật khẩu Admin. Sau khi Admin đã được tạo, các giá trị bootstrap không cần cung cấp trong lần khởi động tiếp theo.

Hai migration US `AddIdentitySchema` và `AddAuditTarget` thêm bảng `UserAccounts`, `Roles`, `Permissions`, `UserRoles`, `RolePermissions`, `AuthSessions`, `AuditRecords` cùng định danh đích audit; bảng hội thoại mẫu vẫn được giữ. Chỉ dùng dữ liệu Admin thật ở môi trường phù hợp, không dùng CCCD/SĐT mẫu trên production.

### Cấu hình AI Agent

Đặt các biến môi trường `Agent__ApiKey`, `Agent__Model` và tùy chọn `Agent__BaseUrl` cho ứng dụng .NET. Với Docker Compose, sao chép `.env.example` thành `.env` rồi điền `AGENT_API_KEY`, `AGENT_MODEL`, `AGENT_BASE_URL`. Không đưa `.env` hoặc khóa API vào Git.

Agent gọi giao diện `POST /chat/completions` tương thích OpenAI. Nếu chưa cấu hình khóa hoặc model, API trả HTTP 503 để báo rõ Agent chưa sẵn sàng.

### Thử API

```powershell
Invoke-RestMethod http://localhost:5000/health
$result = Invoke-RestMethod http://localhost:5000/api/agent/chat -Method Post -ContentType 'application/json' -Body '{"message":"Xin chào"}'
$result
Invoke-RestMethod "http://localhost:5000/api/conversations/$($result.conversationId)"
```

Gửi `conversationId` cùng `message` ở lần gọi tiếp theo để dùng lịch sử cũ. Nội dung tin nhắn tối đa 4000 ký tự. Trong môi trường Development, OpenAPI JSON tại `/openapi/v1.json`.

## Kiểm thử và GitLab

```powershell
dotnet test HTTTHD.slnx
dotnet build HTTTHD.slnx
```

Kiểm thử seed trên PostgreSQL cần một server cho phép tạo database tạm. Đặt `HTTTHD_TEST_POSTGRES` thành connection string tới server thử nghiệm (user có quyền `CREATE DATABASE`) trước khi chạy `dotnet test`; test tự tạo và xóa database riêng. Nếu biến chưa có, các test tích hợp PostgreSQL được đánh dấu `Skipped`; CI đã cấu hình service PostgreSQL để chạy đầy đủ. Không trỏ biến này tới server production.

Repository Git đã được khởi tạo trong thư mục này. Tạo project trên GitLab, thêm remote rồi push khi bạn có URL:

```powershell
git remote add origin <gitlab-project-url>
git push -u origin main
```

CI chạy restore, build và test. Chưa có bước deploy vì chưa có môi trường đích.

## Phát triển tiếp

Thay mô hình hội thoại mẫu bằng thực thể nghiệp vụ khi phạm vi sản phẩm được chốt. Thêm xác thực/phân quyền, quản lý secret, giới hạn truy cập API và quan sát hệ thống trước khi triển khai thật. Thiết kế màn hình theo [nguyên tắc Figma](docs/ui/figma-guidelines.md).
