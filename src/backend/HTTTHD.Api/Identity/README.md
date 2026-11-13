# US: tài khoản và phân quyền — trạng thái backend

`Program.cs` hiện áp dụng migration EF Core khi khởi động, seed sáu vai trò, 35 quyền và Admin đầu tiên; sau đó đăng ký `EfAuthStore`, `AuthService` và các endpoint xác thực. Đây là phần demo UC-01–03, chưa phải toàn bộ US quản lý tài khoản và phân quyền. Xem [README gốc](../../../../README.md) để cấu hình PostgreSQL và Admin bootstrap.

| Phần | Trạng thái hiện tại |
| --- | --- |
| `Authentication/` | Đăng nhập bằng username/email, kiểm tra phiên, đổi mật khẩu, đăng xuất qua cookie; có adapter PostgreSQL và test liên quan. |
| `Identity/Data/` và `Data/Migrations/` | Entity/seed danh tính, phiên, vai trò/quyền, audit và các migration EF Core. |
| T07 quản lý tài khoản | `Accounts/`: `GET/POST /api/users`, `POST /api/users/{id}/reset-password`, `/lock`, `/unlock`; chưa chạy build/test, cần CI xác nhận. |
| T08 vai trò và quyền | Đã seed vai trò/quyền nền; chưa có API quản lý và gán/gỡ vai trò. |
| T09.1 kiểm tra quyền | `Authorization/`: `RequirePermission("...")` kiểm tra Origin, phiên, quyền đọc từ DB mỗi request; chưa chạy build/test. |
| T12.1 audit | T07 ghi `USER_CREATE`, `USER_RESET_PASSWORD`, `USER_LOCK`, `USER_UNLOCK` cùng giao dịch; T12.2 `Audit/`: `GET /api/audit` (`AUDIT_VIEW`) tra cứu có lọc và phân trang; chưa chạy build/test. |

Các route đang chạy là `POST /api/auth/login`, `GET /api/auth/session`, `POST /api/auth/change-password` và `POST /api/auth/logout`. Cookie phiên là `HttpOnly`, `SameSite=Lax`; phiên thường hết hạn tuyệt đối sau 8 giờ hoặc 7 ngày nếu chọn ghi nhớ. Phiên hạn chế dùng 30 phút **tạm thời**, còn chờ T03.3 chốt. Hợp đồng chi tiết xem [đề xuất T06](../../../../docs/requirements/t06-auth-contract-proposal.md) và [bàn giao T06/T09](../../../../docs/requirements/t06-t09-auth-handoff.md).

Frontend `pnpm dev` hiển thị màn quản lý tài khoản **dữ liệu minh họa** sau khi đăng nhập phiên thường. Màn này chưa dùng API quản lý tài khoản và chưa xác nhận quyền `USER_VIEW`; [bàn giao T10](../../../../docs/requirements/t10-user-management-ui-handoff.md) ghi rõ phần còn chờ T07/T09.1. Test backend đặt trong `tests/backend/HTTTHD.Tests/Identity/`.
