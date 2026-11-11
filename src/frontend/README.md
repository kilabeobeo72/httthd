# Giao diện xác thực và xem trước quản lý tài khoản

React, TypeScript và Vite triển khai UC-01–03: đăng nhập, ghi nhớ phiên, đổi mật khẩu lần đầu và tự đổi mật khẩu. Màn quản lý tài khoản theo UC-04/05/07/08 hiện là bản xem trước T10, chưa nối API tài khoản. Màn đăng nhập bám [Figma T04.4](https://www.figma.com/design/fyAYUBnTLKRm3fB3kXkkOL/Untitled?node-id=0-1). Font Inter được đóng gói bằng `@fontsource/inter`, gồm tiếng Việt. Font, màu và khoảng cách dùng chung ở `src/shared/styles/`; icon và ô mật khẩu ở `src/shared/ui/`.

## Chạy demo

Khởi động PostgreSQL và API theo [README gốc](../../README.md), sau đó từ `src/frontend`:

```powershell
pnpm install --frozen-lockfile
pnpm dev
```

Mở `http://127.0.0.1:5173/`. Vite chuyển `/api` tới `http://127.0.0.1:5000`; dùng đúng hostname `127.0.0.1` để cookie hoạt động. Client gửi cookie bằng `credentials: include`, không lưu mật khẩu hoặc token trong local storage. Sau khi Admin bootstrap đăng nhập lần đầu, giao diện yêu cầu đổi mật khẩu; phiên cũ bị thu hồi và người dùng đăng nhập lại. Trong môi trường `pnpm dev`, phiên thường sau đăng nhập mở màn quản lý tài khoản minh họa; vẫn có thể đổi mật khẩu và đăng xuất từ thanh trên cùng. Bản build production giữ màn chào hiện tại cho tới khi API T07 và kiểm tra quyền T09.1 sẵn sàng.

### Xem trước màn quản lý người dùng

Mở `http://127.0.0.1:5173/?preview=users` khi đang chạy `pnpm dev` để xem độc lập **không qua đăng nhập**, hoặc đăng nhập tại `/` để xem màn này cùng phiên demo. Trang bám [Figma T04.1](https://www.figma.com/design/ZGKVyD75yJDA4nhbxzQ1nA/Untitled?node-id=0-1) và trình bày danh sách, tìm kiếm/lọc, phân trang, cùng các hộp thoại tạo, khóa/mở khóa và đặt lại mật khẩu. Mục “Trạng thái minh họa” cho phép xem trạng thái tải, lỗi tải và kết quả thao tác. Dữ liệu trên trang hoàn toàn giả lập; không lấy `UserAccounts` từ DB và các nút xác nhận thay đổi bị vô hiệu hóa. API T07 và guard quyền T09.1 cần hoàn thành trước khi nối các thao tác thực tế. Xem [bàn giao T10](../../docs/requirements/t10-user-management-ui-handoff.md) để biết phạm vi và phần chưa triển khai.

## Kiểm thử frontend

```powershell
pnpm test -- --maxWorkers=1
pnpm build
```

## Hợp đồng API demo

| Chức năng | API | Kết quả |
| --- | --- | --- |
| Kiểm tra phiên | `GET /api/auth/session` | `200` với `{ kind: "normal" | "restricted", displayName }`; `401` nếu không hợp lệ |
| Đăng nhập | `POST /api/auth/login` | `{ identifier, password, rememberSession }`, trả phiên và cookie |
| Đổi mật khẩu | `POST /api/auth/change-password` | `{ currentPassword, newPassword }`, thành công `204` và thu hồi mọi phiên |
| Đăng xuất | `POST /api/auth/logout` | `204`, gọi lại vẫn `204` |

Phiên thường không ghi nhớ có cookie phiên trình duyệt và thời hạn server 8 giờ; phiên ghi nhớ tối đa 7 ngày. Phiên hạn chế khi phải đổi mật khẩu không được ghi nhớ, hiện dùng thời hạn tạm 30 phút chờ T03.3 chốt. Cookie `HttpOnly` và `SameSite=Lax`; frontend không tự gia hạn phiên.

Màn tự đổi mật khẩu dùng cùng hộp thoại đổi lần đầu vì Figma chưa có frame riêng; TV5 cần rà soát. Giá trị pixel từ Figma Inspect chưa xác minh trực tiếp do quyền truy cập file.
