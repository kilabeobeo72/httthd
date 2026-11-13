# US: tài khoản và phân quyền — trạng thái backend

`Program.cs` áp dụng migration EF Core khi khởi động, seed sáu vai trò, 35 quyền và Admin đầu tiên; sau đó đăng ký xác thực, quản lý tài khoản, vai trò/quyền và tra cứu audit. Xem [README gốc](../../../../README.md) để cấu hình PostgreSQL và Admin bootstrap.

| Phần | Trạng thái hiện tại |
| --- | --- |
| `Authentication/` | Đăng nhập bằng username/email, kiểm tra phiên, đổi mật khẩu, đăng xuất qua cookie; có adapter PostgreSQL và test liên quan. |
| `Identity/Data/` và `Data/Migrations/` | Entity/seed danh tính, phiên, vai trò/quyền, audit và các migration EF Core. |
| T07 quản lý tài khoản | `Accounts/`: `GET/POST /api/users`, `POST /api/users/{id}/reset-password`, `/lock`, `/unlock`. |
| T08 vai trò và quyền | `Roles/`: xem, tạo, sửa vai trò; xem quyền; gán/gỡ vai trò và cấp/thu hồi quyền theo vai trò. |
| T09.1 kiểm tra quyền | `Authorization/`: `RequirePermission("...")` kiểm tra Origin, phiên, quyền đọc từ DB mỗi request. |
| T12.1/T12.2 audit | Thay đổi tài khoản/vai trò/quyền ghi audit cùng giao dịch; `GET /api/audit` (`AUDIT_VIEW`) tra cứu có lọc và phân trang. |

Các route đang chạy là `POST /api/auth/login`, `GET /api/auth/session`, `POST /api/auth/change-password` và `POST /api/auth/logout`. Cookie phiên là `HttpOnly`, `SameSite=Lax`; phiên thường hết hạn tuyệt đối sau 8 giờ hoặc 7 ngày nếu chọn ghi nhớ. Phiên hạn chế dùng 30 phút **tạm thời**, còn chờ T03.3 chốt. Hợp đồng chi tiết xem [đề xuất T06](../../../../docs/requirements/t06-auth-contract-proposal.md) và [bàn giao T06/T09](../../../../docs/requirements/t06-t09-auth-handoff.md).

Frontend `/` dùng API thật theo quyền hiệu lực trong phản hồi phiên; `?preview=users` trong Development là bản xem trước dữ liệu minh họa. Test backend đặt trong `tests/backend/HTTTHD.Tests/Identity/`.
