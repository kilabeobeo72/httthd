# Kiểm chứng demo xác thực UC-01–03 (10/11/2026)

Đây là ảnh chụp kết quả tại commit `0645a53`, trước khi thêm màn quản lý tài khoản minh họa. Số test và màn chào bên dưới là kết quả **ở thời điểm kiểm chứng**, không mô tả UI dev hiện tại. Xem [bàn giao T10](t10-user-management-ui-handoff.md) và [README frontend](../../src/frontend/README.md) cho luồng sau đăng nhập hiện nay.

## Phạm vi đã chạy

Tích hợp cục bộ migration/seed T05, API T06 và giao diện T10 trong worktree nhánh `12-t06-login-auth`. Dùng PostgreSQL 18 thử nghiệm trên máy phát triển (migration tương thích PostgreSQL 17 của Compose/CI), DB mới với Admin giả lập; không dùng dữ liệu cá nhân thật. Đây là bằng chứng kỹ thuật của bản demo, chưa thay cho nghiệm thu T13/T14 của TV5.

| Kiểm tra | Kết quả |
| --- | --- |
| `dotnet build HTTTHD.slnx --no-restore` | Thành công, 0 warning và 0 error |
| `dotnet test HTTTHD.slnx --no-restore` với `HTTTHD_TEST_POSTGRES` | 63 đạt, 0 lỗi, 0 bỏ qua |
| `dotnet ef migrations has-pending-model-changes` | Không có thay đổi model chưa được migration |
| `pnpm test`; `pnpm build` | 21 test đạt; TypeScript/Vite build thành công |
| `docker compose config --quiet`; `git diff --check` | Thành công |
| DB mới rồi khởi động API lần hai | 6 vai trò, 35 quyền, 1 Admin; không nhân bản seed |
| `GET /health` trên API chạy thật | `200 {"status":"ok"}` |

## Luồng API và trình duyệt

- Qua Vite proxy `/api`, Admin khởi tạo đăng nhập nhận phiên `restricted`; `GET /session` hợp lệ. Đổi mật khẩu trả `204`, phiên cũ trả `401`. Đăng nhập lại qua email viết hoa, có ghi nhớ, nhận phiên `normal` và cookie khoảng 7 ngày; đăng xuất `204`, phiên trả `401`.
- Trình duyệt Chrome headless mở giao diện tại `127.0.0.1:5173`, đăng nhập bằng username vào màn chào; cookie `httthd.session` là `HttpOnly`, `SameSite=Lax`. Hộp thoại đăng xuất và xác nhận hoạt động; sau đăng xuất không còn cookie. Mật khẩu sai hiển thị thông báo chung. Đăng nhập bỏ ghi nhớ tạo cookie phiên (không có hạn lưu bền); cửa sổ trình duyệt mới không có phiên.
- Test PostgreSQL kiểm tra tra cứu username/email không phân biệt hoa thường, token chỉ lưu dạng SHA-256, hạn phiên 8 giờ/7 ngày/30 phút, thu hồi mọi phiên khi đổi mật khẩu, logout lặp lại, cạnh tranh đổi mật khẩu, khóa tài khoản trước khi tạo phiên, và rollback khi audit ghi lỗi. Test frontend kiểm tra mã lỗi đổi mật khẩu và các trạng thái giao diện. Không có password/token trong localStorage hoặc sessionStorage.

## Giới hạn và việc chờ bàn giao

- Thời hạn 30 phút của phiên hạn chế và origin production cần T03.3/TV4 chốt. Demo local dùng HTTP/Development; môi trường triển khai cần HTTPS và cấu hình origin thích hợp.
- Giao diện đổi mật khẩu lần đầu có test component, luồng đổi mật khẩu có smoke API; chưa có một lượt thao tác browser hoàn chỉnh trên màn đổi mật khẩu. TV5 cần rà soát Figma và nghiệm thu T13/T14.
- T07 chưa có luồng reset/khóa tài khoản thực tế; T09.1 chưa gắn guard quyền cho API nghiệp vụ. Không kết luận toàn bộ AC-25 hay toàn bộ US đã hoàn tất.
- Đã đẩy nhánh và tạo [MR T05](https://gitlab.com/ntuancuong2005/httthd/-/merge_requests/12), [MR T06](https://gitlab.com/ntuancuong2005/httthd/-/merge_requests/13), [MR demo tích hợp](https://gitlab.com/ntuancuong2005/httthd/-/merge_requests/14) ở trạng thái nháp. MR tích hợp chứa frontend T10 để xem demo, không thay thế việc xác nhận bàn giao T10 riêng. CI GitLab và người phụ trách cần xác nhận trước khi merge `main` theo `docs/gitlab-workflow.md`.
