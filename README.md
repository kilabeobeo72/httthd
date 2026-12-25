# HTTTHD

Ứng dụng .NET 10, PostgreSQL và React cho hệ thống quản trị kinh doanh logistics theo [đề bài tổng thể](docs/requirements/QTKD_DATH.pdf).

## Phạm vi đã triển khai

| Phân hệ | Trạng thái hiện tại | Tài liệu tham chiếu |
| --- | --- | --- |
| **US-20** Quản lý người dùng, vai trò, quyền, audit đọc | Migration/seed, xác thực phiên cookie, API và UI quản lý tài khoản/vai trò/quyền, API tra cứu audit. | [Hợp đồng API US-20](docs/requirements/t03-3-api-contract.md), [Kịch bản T15.1](docs/requirements/t15-1-user-guide-acceptance-script.md) |
| **US-01 & US-03** Khách hàng, hợp đồng Draft & tệp PDF | API, UI và kiểm thử quản lý khách hàng, hợp đồng nháp, tải/thay/xóa PDF. | [US-01](docs/requirements/us01-customer-management.md), [US-03](docs/requirements/us03-contract-draft.md) |
| **F1 & F11 (phần ghi)** Workflow phê duyệt, Audit & Outbox | Cấu hình loại hồ sơ/phiên bản quy trình, trình duyệt snapshot, inbox, duyệt/từ chối/yêu cầu sửa, đổi assignee, tải tệp lịch sử, `AuditWriter` trong transaction, `OutboxMessages` + `WorkflowOutboxWorker` (`IWorkflowEventConsumer`). | [Thiết kế F1/F11](docs/requirements/f1-workflow-audit-design.md), [Sequence F1/F11](docs/uml/f1-approval-workflow-sequence.puml) |
| **F6** Bảng thanh toán & xử lý sai sót | Hợp đồng nguồn `IBillingSource`, bộ tính `decimal`, đối soát có lý do, trình duyệt F1, hồ sơ điều chỉnh thay thế/yêu cầu hủy sau duyệt và UI tương ứng. Dùng nguồn bảng giá, phụ lục và sản lượng từ gói A/B; có tùy chọn nguồn mẫu riêng cho `Development`. | [Thiết kế F6](docs/requirements/f6-payments-design.md), [Sequence F6](docs/uml/f6-payment-lifecycle-sequence.puml) |
| **F2/F3** Vòng đời hợp đồng và phụ lục | Tạo bản sửa sau từ chối, kích hoạt/hết hạn tự động, duyệt phụ lục và yêu cầu hủy bằng F1, tra điều khoản theo ngày. | [Thiết kế Gói A](docs/requirements/f2-f3-contract-lifecycle-design.md), [Kịch bản nghiệm thu](tests/manual/f2-f3-test-cases.md) |
| **F12** Trợ lý tra cứu tiến độ (AI Agent nghiệp vụ) | API `GET /api/business-assistant/context`, `POST /api/business-assistant/ask` và UI chỉ đọc theo phạm vi quyền hiện hành cho Hợp đồng & Bảng thanh toán, chống bịa nguồn, giới hạn ngữ cảnh 12.000 ký tự. | [Thiết kế F12](docs/requirements/f12-business-assistant-design.md), [Sequence F12](docs/uml/f12-business-assistant-sequence.puml) |

- **Bàn giao liên gói cho A, B, C, D:** xem [Hợp đồng tích hợp giai đoạn đầu](docs/requirements/phase1-integration-handoff.md) và bộ sơ đồ UML mới tại [Use Case](docs/uml/f1-f6-f12-use-cases.puml) / [Class](docs/uml/f1-f6-f11-domain-classes.puml).
- API hội thoại `/api/agent/chat` và `GET /api/conversations/{id}` vẫn là luồng kỹ thuật mẫu để kiểm tra kết nối AI; luồng nghiệp vụ AI nằm ở `/api/business-assistant/*`.

## Chạy cục bộ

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

Mở `http://127.0.0.1:5173/`. API chạy tại `http://127.0.0.1:5000`; Vite chuyển `/api` về API cùng hostname để cookie hoạt động. Kiểm tra `http://127.0.0.1:5000/health` nếu trang không kết nối. Admin phải đổi mật khẩu sau lần đăng nhập đầu tiên, rồi đăng nhập lại. Giao diện hiển thị các phân hệ theo quyền hiệu lực hiện hành (`Khách hàng`, `Hợp đồng`, `Bảng thanh toán`, `Trợ lý tiến độ`, `Người dùng`, `Vai trò`, `Cấu hình phê duyệt`, `Việc cần duyệt`). `?preview=users` là bản minh họa độc lập, chỉ có trong Development và không cần đăng nhập. Mật khẩu khởi tạo cần ít nhất 8 ký tự, có chữ hoa, chữ thường và số. Không commit mật khẩu Admin hoặc `.env`.

### Migration, seed và tài khoản demo

Khi API khởi động, EF Core tự áp dụng toàn bộ migration (danh tính, khách hàng, hợp đồng/tệp, workflow/outbox, bảng thanh toán), sau đó seed 6 vai trò, 36 quyền theo ma trận T02 và Admin đầu tiên. Nếu DB chưa có Admin và thiếu cấu hình bootstrap, API dừng và chỉ rõ trường thiếu. Khởi động lại không ghi đè mật khẩu/quyền đã chỉnh. Dùng thông tin CCCD/SĐT phù hợp với môi trường; giá trị trên chỉ dành cho demo cục bộ.

Trong môi trường `Development`, seed demo được bật mặc định và dùng mật khẩu tạm công khai `Demo1234` từ `appsettings.Development.json`. Có thể ghi đè bằng `Identity__DemoAccounts__Password` hoặc tắt bằng `Identity__DemoAccounts__Enabled=false`. Mật khẩu được băm trong DB; tài khoản hoạt động phải đổi sau lần đăng nhập đầu. Production không tạo tài khoản demo dù cấu hình này được bật.

| Username | Vai trò | Trạng thái |
| --- | --- | --- |
| `demo.sales` | Kinh doanh | Hoạt động |
| `demo.operations` | Khai thác | Hoạt động |
| `demo.accounting` | Kế toán | Hoạt động |
| `demo.legal` | Pháp chế | Hoạt động |
| `demo.bod` | Ban Giám đốc | Hoạt động |
| `demo.locked` | Kinh doanh | Đã khóa, dùng thử đăng nhập bị từ chối |

Email tương ứng có dạng `<username>@example.test`. Seed chỉ tạo username còn thiếu; chạy lại không đặt lại mật khẩu, khóa/mở khóa hay vai trò đã thay đổi.

### Chạy thử F6 (Bảng thanh toán) và F12 (Trợ lý tiến độ) trong Development

- **F4–F6** dùng [bảng giá và sản lượng](docs/requirements/package-b-rules-acceptance.md) thật theo mặc định. Quản trị viên xuất bản quy trình duyệt bảng giá. Chủ hợp đồng giao từng nhân viên nhập sản lượng và cần quyền Kế toán để lập thanh toán. Để demo luồng lập/đối soát/duyệt bảng thanh toán trên trình duyệt ở môi trường `Development`, bật adapter mẫu trước khi chạy API:
  ```powershell
  $env:Payments__SampleBillingSource__Enabled = "true"
  ```
  Tùy chọn này chỉ có hiệu lực trong `Development`. Theo `PAY-01`, chủ hợp đồng có quyền `PAYMENT_CREATE` lập bảng thanh toán trên hợp đồng `Active`. Có thể gán thêm vai trò Kế toán cho tài khoản lập hợp đồng để demo. Sau khi duyệt và đến ngày hiệu lực, tác vụ vòng đời chuyển trạng thái trong chu kỳ tối đa 30 giây khi API đang chạy bình thường.
- **F12 Trợ lý tiến độ:** Cần cấu hình `Agent__ApiKey`, `Agent__Model` và tùy chọn `Agent__BaseUrl` (hoặc `AGENT_*` trong `.env` của Compose). Khi chưa cấu hình, `POST /api/business-assistant/ask` (và `/api/agent/chat`) trả `503`, giao diện báo rõ trạng thái và cho thử lại.

### Chạy bằng Docker Compose

Sao chép `.env.example` thành `.env`, điền các biến `IDENTITY_ADMIN_*` (tùy chọn `PAYMENTS_SAMPLE_BILLING_ENABLED=true` cho demo F6 cục bộ và `AGENT_*` cho AI), rồi chạy `docker compose up --build`; API tại `http://localhost:5080`. Compose đặt `ASPNETCORE_ENVIRONMENT=Development` và dùng mật khẩu demo mặc định `Demo1234`; có thể đổi bằng `IDENTITY_DEMO_PASSWORD` hoặc tắt seed bằng `IDENTITY_DEMO_ENABLED=false`. Không dùng mật khẩu demo công khai ngoài môi trường phát triển; không commit `.env` hay mật khẩu Admin. Sau khi Admin đã được tạo, các giá trị bootstrap không cần cung cấp trong lần khởi động tiếp theo. Frontend Vite mặc định kết nối API trực tiếp ở cổng 5000 như hướng dẫn trên.

### Phiên làm việc và phân quyền

Phiên không ghi nhớ có cookie phiên trình duyệt và hết hạn server sau 8 giờ; phiên ghi nhớ tối đa 7 ngày. Phiên hạn chế khi phải đổi mật khẩu dùng 30 phút theo quyết định US-20 ngày 13/11/2026. Đổi mật khẩu thu hồi toàn bộ phiên hiện có. Backend kiểm tra quyền từ DB trên từng request; giao diện lấy quyền hiệu lực từ phản hồi phiên để hiển thị thao tác phù hợp. Xem [hướng dẫn frontend](src/frontend/README.md) và [hợp đồng API US-20](docs/requirements/t03-3-api-contract.md).

Để rà soát US-20, dùng [bộ ca T13](docs/requirements/t13-test-plan-and-test-cases.md), [kịch bản nghiệm thu T15.1](docs/requirements/t15-1-user-guide-acceptance-script.md), [kết quả từng phần](docs/qa/us20-partial-results.md) và [ma trận hồi quy](docs/qa/us20-regression-results.md). API tra cứu audit có sẵn nhưng màn hình tra cứu tổng hợp F11 thuộc phạm vi gói D.

## Kiểm thử

```powershell
dotnet build HTTTHD.slnx
dotnet test HTTTHD.slnx
cd src/frontend
pnpm test -- --maxWorkers=1
pnpm build
```

Test tích hợp PostgreSQL cần đặt `HTTTHD_TEST_POSTGRES` là connection string tới server thử nghiệm có quyền `CREATE DATABASE`; mỗi test tạo và xóa DB riêng. Nếu thiếu biến này, test PostgreSQL được đánh dấu `Skipped`; CI có PostgreSQL service. Không trỏ biến này tới production.

## Cấu trúc thư mục

- `src/backend/HTTTHD.Api`: API .NET 10, EF Core, migration/seed danh tính, xác thực, khách hàng, hợp đồng/tệp, workflow/outbox, bảng thanh toán, trợ lý tiến độ và API hội thoại/AI mẫu.
- `src/frontend`: React, TypeScript, Vite, giao diện xác thực, người dùng/vai trò, khách hàng, hợp đồng, cấu hình/duyệt workflow, bảng thanh toán và trợ lý tiến độ.
- `tests/backend/HTTTHD.Tests`: unit test và integration test PostgreSQL cho tất cả phân hệ; test frontend nằm cùng thư mục feature trong `src/frontend/src`.
- `docs/requirements`, `docs/ui`, `docs/uml`, `docs/qa`: đặc tả nghiệp vụ, hợp đồng tích hợp liên gói, thiết kế UI, sơ đồ PlantUML và hồ sơ kiểm thử.

Development cung cấp OpenAPI tại `/openapi/v1.json`.
