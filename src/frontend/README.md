# Giao diện xác thực, tài khoản và phân quyền

React, TypeScript và Vite triển khai đăng nhập, đổi mật khẩu, quản lý tài khoản và vai trò/quyền. Giao diện chính kết nối API thật; bản xem trước tài khoản vẫn có ở `?preview=users` trong Development. Màn đăng nhập bám [Figma T04.4](https://www.figma.com/design/fyAYUBnTLKRm3fB3kXkkOL/Untitled?node-id=0-1). Font Inter được đóng gói bằng `@fontsource/inter`, gồm tiếng Việt. Font, màu và khoảng cách dùng chung ở `src/shared/styles/`; icon và ô mật khẩu ở `src/shared/ui/`.

## Chạy demo

Khởi động PostgreSQL và API theo [README gốc](../../README.md), sau đó từ `src/frontend`:

```powershell
pnpm install --frozen-lockfile
pnpm dev
```

Mở `http://127.0.0.1:5173/`. Vite chuyển `/api` tới `http://127.0.0.1:5000`; dùng đúng hostname `127.0.0.1` để cookie hoạt động. Client gửi cookie bằng `credentials: include`, không lưu mật khẩu hoặc token trong local storage. Sau khi Admin bootstrap đăng nhập lần đầu, giao diện yêu cầu đổi mật khẩu; phiên cũ bị thu hồi và người dùng đăng nhập lại. Phiên thường dùng quyền hiệu lực từ API phiên để mở màn quản lý tài khoản hoặc vai trò và chỉ hiện thao tác được phép. API kiểm tra quyền lại trên từng request.

### Xem trước màn quản lý người dùng

Mở `http://127.0.0.1:5173/?preview=users` khi đang chạy `pnpm dev` để xem độc lập **không qua đăng nhập**. Trang bám [Figma T04.1](https://www.figma.com/design/ZGKVyD75yJDA4nhbxzQ1nA/Untitled?node-id=0-1) và trình bày các trạng thái minh họa; dữ liệu giả lập và các nút xác nhận thay đổi bị vô hiệu hóa. Đăng nhập tại `/` để dùng giao diện thật với dữ liệu từ API.

## Kiểm thử frontend

```powershell
pnpm test -- --maxWorkers=1
pnpm build
```

## Hợp đồng API demo

| Chức năng | API | Kết quả |
| --- | --- | --- |
| Kiểm tra phiên | `GET /api/auth/session` | `200` với `{ kind: "normal" | "restricted", displayName, permissions: string[] }`; `401` nếu không hợp lệ |
| Đăng nhập | `POST /api/auth/login` | `{ identifier, password, rememberSession }`, trả phiên và cookie |
| Đổi mật khẩu | `POST /api/auth/change-password` | `{ currentPassword, newPassword }`, thành công `204` và thu hồi mọi phiên |
| Đăng xuất | `POST /api/auth/logout` | `204`, gọi lại vẫn `204` |

Phiên thường không ghi nhớ có cookie phiên trình duyệt và thời hạn server 8 giờ; phiên ghi nhớ tối đa 7 ngày. Phiên hạn chế khi phải đổi mật khẩu không được ghi nhớ, dùng thời hạn 30 phút theo quyết định US-20 ngày 13/11/2026. Cookie `HttpOnly` và `SameSite=Lax`; frontend không tự gia hạn phiên.

Màn tự đổi mật khẩu dùng cùng hộp thoại đổi lần đầu vì Figma chưa có frame riêng; TV5 cần rà soát. Giá trị pixel từ Figma Inspect chưa xác minh trực tiếp do quyền truy cập file.

Kịch bản UI và API thật để nghiệm thu nằm trong [T15.1](../../docs/requirements/t15-1-user-guide-acceptance-script.md). Link T04.2/T04.3 cho vai trò và phân quyền đã được ghi ở [hướng dẫn Figma/UI](../../docs/ui/figma-guidelines.md) từ bình luận bàn giao của TV5; phần đối chiếu trực quan và Figma Inspect vẫn chờ TV5/TV2. Giao diện hiện chỉ có tab tài khoản và vai trò/quyền; tra cứu audit cần gọi `GET /api/audit` trực tiếp.
