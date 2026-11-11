# T06 → T03.3/T09.1/T07 và frontend: bàn giao interface xác thực

**Trạng thái 10/11/2026:** Bản bàn giao để TV3/TV4/TV5 rà soát. T06 đã có code và test host trên nhánh `12-t06-login-auth`; chưa có `IAuthStore` PostgreSQL của T05 và chưa map endpoint vào `Program.cs`. Không coi đây là nghiệm thu T06 hay T09.1. [Đề xuất hợp đồng HTTP](t06-auth-contract-proposal.md) là nguồn đường dẫn/payload/lỗi hiện tại, chờ T03.3 chốt.

## T06 cung cấp gì

| Thành phần | Interface/giá trị bàn giao | Bên dùng |
| --- | --- | --- |
| `AuthService.GetSessionAsync(token, ct)` | `SessionOutcome`: `Valid`, `Invalid`, `Locked`; `Valid` mang `AuthSessionView` | T09.1, endpoint auth |
| `AuthSessionView` | `AccountId`, `SessionId`, `Kind`, `DisplayName`, `Remembered`, `ExpiresAtUtc` | T09.1 dùng ID/kind; frontend chỉ nhận `kind`/`displayName` |
| `NormalSessionFilter` | `401` thiếu/hết hạn/thu hồi; `423` Locked; `403 SESSION_RESTRICTED` khi chưa đổi mật khẩu. Đặt view trong `HttpContext.Items[typeof(AuthSessionView)]` khi hợp lệ | Endpoint quản lý của T07/T08 và guard T09.1 |
| `IAuthStore` | `FindAccountByUserNameAsync` hoặc `FindAccountByEmailAsync`; tìm session bằng **hash token**; tạo phiên và đổi mật khẩu/thu hồi/audit cần transaction | T05 adapter; T07 reset/khóa phải thu hồi mọi phiên |
| `AuthCookie`/`AuthCors` | Cookie `httthd.session`, `HttpOnly`, path `/api`, `SameSite=Lax`; origin allowlist `Auth:AllowedOrigins`; POST kiểm tra Origin | T03.3/TV4/Program khi nối DB |

`AuthService` chỉ xác thực account và giới hạn phiên `restricted`. **T09.1 phải đọc trạng thái account và hợp quyền từ DB ở mỗi request**; không dùng quyền tại login hoặc dữ liệu cookie làm nguồn quyền cố định. `Locked` phủ quyết toàn bộ. T07 khi khóa/reset phải thu hồi mọi phiên trong cùng transaction; mở khóa không hồi sinh phiên đã thu hồi.

## Các quyết định cần nhập vào T03.3

| Nội dung | Đã chốt / đề xuất |
| --- | --- |
| Định danh login | **Đã chốt:** username không chứa `@`; input có `@` chỉ tra email, input khác chỉ tra username. T05/T07 thêm validation/unique tương ứng. **Đề xuất:** trim và so khớp không phân biệt hoa/thường; TV3 xác nhận canonicalization/index. |
| Thời hạn | **Đã chốt:** phiên thường không nhớ 8 giờ tuyệt đối, có nhớ 7 ngày tuyệt đối, không trượt. `restricted` không nhớ; code test hiện cấu hình 30 phút, cần T03.3 chốt. |
| Logout | **T06 đã triển khai theo đề xuất:** POST Origin hợp lệ luôn trả `204` và xóa cookie, kể cả thiếu/hết hạn/đã thu hồi; server không tạo phiên mới. T03.3 cần xác nhận. |
| Lỗi/cookie/origin | Đối chiếu các mã trong `t06-auth-contract-proposal.md`, origin frontend dev/production, SameSite khi khác site và cách cấu hình reverse proxy HTTPS. |

## Điểm frontend cần TV4 đối chiếu

Gateway ở worktree frontend dùng đúng bốn route và gửi cookie với `credentials: 'include'`. `401` và `423` đã được phân biệt, nhưng `400 INVALID_CURRENT_PASSWORD`, `WEAK_PASSWORD`, `PASSWORD_UNCHANGED` hiện đều hiển thị lỗi chung; cần map `code` sang lỗi của form đổi mật khẩu sau khi T03.3 chốt. Frontend cần dùng cùng site hoặc proxy `/api` khi cookie `SameSite=Lax`; chỉ bật CORS allowlist không đủ cho cross-site cookie. T06 chưa sửa file frontend vì đây là phần TV4 đang phát triển trong worktree riêng.

## Điều kiện để tích hợp thật

1. TV3 bàn giao schema T05 có account, session hash/expiry/revocation, audit và hash format Admin seed; T03.3 được chốt.
2. `EfAuthStore` recheck trạng thái account, hash và session trong transaction. Login chỉ tạo session/audit khi account vẫn hợp lệ; đổi mật khẩu đổi hash, tắt cờ, thu hồi mọi phiên, ghi audit an toàn cùng transaction.
3. T06 đăng ký service, CORS và endpoint vào `Program.cs`; test PostgreSQL kiểm tra AC-01–05/09/17/19/21/23–26, gồm request cạnh tranh và rollback.
4. TV5 xác nhận browser đóng/mở phiên, 8 giờ/7 ngày, logout, đổi mật khẩu và trạng thái `Locked`; TV3 xác nhận guard quyền T09.1. Chỉ sau đó mới xét đóng Issue T06.
