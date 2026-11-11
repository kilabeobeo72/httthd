# T06 — Đề xuất hợp đồng API xác thực cho T03.3

**Người đề xuất:** TV1/Cường. **Trạng thái:** Đề xuất để TV3 (phụ trách T03.3), TV4 (frontend) và TV5 (test) rà soát; chưa phải hợp đồng API đã chốt. Căn cứ: UC-01–03, `US-AUTH-01–03`, `US-PWD-01–05`, `AC-01–05/09/17/19/21/23–26` và gateway frontend đang phát triển.

## Bốn endpoint

| Method + path | Input | Thành công | Lỗi đề xuất |
| --- | --- | --- | --- |
| `POST /api/auth/login` | `{identifier, password, rememberSession}` | `200` `{kind, displayName}` và cookie phiên | `400 INVALID_INPUT`; `401 INVALID_CREDENTIALS` dùng chung cho định danh/mật khẩu sai; `423 ACCOUNT_LOCKED` chỉ sau khi mật khẩu đúng |
| `GET /api/auth/session` | Cookie phiên | `200` `{kind, displayName}` | `401 SESSION_INVALID` nếu thiếu/hết hạn/thu hồi; `423 ACCOUNT_LOCKED` nếu tài khoản vừa bị khóa |
| `POST /api/auth/change-password` | Cookie + `{currentPassword,newPassword}` | `204`, thu hồi mọi phiên và xóa cookie hiện tại | `400 INVALID_CURRENT_PASSWORD`, `WEAK_PASSWORD` hoặc `PASSWORD_UNCHANGED`; `401 SESSION_INVALID`; `423 ACCOUNT_LOCKED` |
| `POST /api/auth/logout` | Cookie phiên nếu có | `204`, thu hồi phiên hiện tại nếu còn, luôn xóa cookie; lặp lại an toàn | `403 CSRF_ORIGIN_INVALID` nếu Origin không hợp lệ |

`kind` là `normal` hoặc `restricted`. `restricted` được phép gọi `GET /api/auth/session`, đổi mật khẩu và đăng xuất; API quản lý khác phải từ chối. `displayName` dùng để chào người dùng. Mã lỗi trả JSON `{code: string, message: string}`; không trả password, hash, token, quyền hay chi tiết định danh nào sai.

## Phiên và cookie

- Server tạo token ngẫu nhiên bằng nguồn mật mã; chỉ lưu hash token trong storage. Cookie đề xuất tên `httthd.session`, `HttpOnly`, `Path=/api`, `SameSite=Lax`; `Secure` bắt buộc trên HTTPS và môi trường production. Không ghi token vào localStorage hoặc JSON.
- `rememberSession=true` chỉ có hiệu lực với phiên `normal`: cookie persistent, `Max-Age` tối đa 7 ngày; record server hết hạn **đúng 7 ngày từ login**, không gia hạn do hoạt động. `rememberSession=false` hoặc phiên `restricted`: session cookie không có `Max-Age`/`Expires`; đóng/mở browser không phục hồi.
- Thời hạn phía server cho phiên **không** ghi nhớ là **8 giờ tuyệt đối** từ login theo quyết định người dùng ngày 10/11/2026. Trong code T06 trước T05, giá trị này được truyền qua cấu hình vào service, không phụ thuộc schema.
- Theo quyết định người dùng ngày 10/11/2026, username không chứa `@`. Login trim khoảng trắng; chuỗi có `@` chỉ tra email, chuỗi khác chỉ tra username. Đề xuất hai lookup không phân biệt hoa/thường và ràng buộc unique tương ứng trong T05; TV3 chốt chi tiết canonicalization/index trước adapter. T07 từ chối tạo username chứa `@`.
- Đổi mật khẩu thu hồi mọi phiên của tài khoản; logout chỉ thu hồi phiên hiện tại. Reset/khóa từ T07 cũng phải thu hồi mọi phiên. Mở khóa không phục hồi phiên cũ. Mỗi lần đọc session kiểm tra hạn, thu hồi và trạng thái tài khoản; T09.1 đọc quyền hiệu lực hiện tại, không dựa vào quyền tại login.
- Các request `POST` dùng cookie cần chống CSRF. Đề xuất kiểm tra `Origin` khớp origin ứng dụng hoặc allowlist cấu hình; frontend ở origin khác cần cấu hình allowlist/CORS có `credentials`, không dùng wildcard. TV3/TV4 chốt cùng T03.3.
- Response của các route auth có `Cache-Control: no-store`. Origin ngoài ứng dụng được liệt kê tường minh trong `Auth:AllowedOrigins`; preflight CORS chỉ cho `GET`/`POST` và gửi cookie khi origin được phép.
- Với `SameSite=Lax`, frontend dev nên proxy `/api` qua cùng origin hoặc dùng cùng hostname/site cho hai cổng. Nếu triển khai frontend/API khác site, T03.3 phải chốt HTTPS và cookie `SameSite=None; Secure` trước khi tích hợp; CORS allowlist riêng không làm trình duyệt gửi được cookie cross-site.

## Ranh giới T06 và bàn giao T09.1

T06 cung cấp kết quả phiên gồm `AccountId`, `SessionId`, `Kind`, `DisplayName` và thời điểm hết hạn để T09.1 xác định actor. T06 chỉ xác thực và giới hạn phiên `restricted`; T09.1 kiểm tra quyền theo vai trò hiện hành ở từng request. Lưu trữ session, giao dịch đổi mật khẩu/thu hồi phiên/audit phải dùng adapter của schema T05 sau khi T05 bàn giao. Trong đợt code đầu, fake store chỉ được đăng ký trong test host.

## Điểm cần xác nhận khi nhập T03.3

1. Thời hạn server của phiên `restricted` (đề xuất 30 phút); phiên không ghi nhớ đã chốt 8 giờ.
2. Mã HTTP và `code` cho Locked, sai mật khẩu hiện tại, phiên bị thu hồi; frontend đang xử lý `401` và `423`. Logout idempotent `204` đã được T06 triển khai theo kế hoạch, cần T03.3 xác nhận.
3. Cookie name/path, origin cho frontend dev/production và cách chống CSRF.
4. Payload xác nhận đổi mật khẩu trên frontend hiện không chứa `confirmPassword`; UI tự kiểm tra xác nhận trước khi gọi API. Server vẫn kiểm tra chính sách mật khẩu mới.
