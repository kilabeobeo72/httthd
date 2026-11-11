# Bàn giao hiện trạng T10: xác thực và xem trước quản lý tài khoản

Ngày 10/11/2026. Tài liệu này ghi **hiện trạng nhánh demo tích hợp**, không xác nhận T10 hay toàn bộ US đã nghiệm thu. Nguồn đối chiếu: `QTKD_DATH.pdf`, sheet `Công việc`/`Phân công` của `QTKD_DATH.xlsm`, [UC-01–05/07/08](use-cases.md), [quy tắc và tiêu chí nghiệm thu](us-rules-acceptance.md), [Figma T04.4](https://www.figma.com/design/fyAYUBnTLKRm3fB3kXkkOL/Untitled?node-id=0-1) và [Figma T04.1](https://www.figma.com/design/ZGKVyD75yJDA4nhbxzQ1nA/Untitled?node-id=0-1).

Mã xem xét ở [MR demo tích hợp !14](https://gitlab.com/ntuancuong2005/httthd/-/merge_requests/14). Các Issue nguồn đã xác minh là #8 (Figma T04.1) và #12 (API xác thực T06); MR này không phải bằng chứng hoàn thành T07/T09.1.

## Người review sẽ thấy gì

1. Chạy PostgreSQL, API và `pnpm dev` theo [README gốc](../../README.md). Mở `http://127.0.0.1:5173/` để đăng nhập. Admin bootstrap ở phiên `restricted` phải đổi mật khẩu; sau đó đăng nhập lại để có phiên `normal`.
2. Mọi phiên `normal` trong **môi trường dev** mở thẳng màn quản lý tài khoản. Thanh đầu trang hiện tên phiên và cho đổi mật khẩu/đăng xuất. `GET /api/auth/session` hiện chỉ trả `kind` và `displayName`, chưa trả quyền hay vai trò; màn này vì thế là demo UI, **không phải phân hệ quản trị đã được bảo vệ bằng `USER_VIEW`**.
3. Có thể mở `http://127.0.0.1:5173/?preview=users` để review giao diện riêng mà **không cần đăng nhập**. Route này chỉ tồn tại trong dev và chỉ có dữ liệu giả lập. Bản build production vẫn mở màn chào sau đăng nhập.

## Phạm vi đã có và còn thiếu

| Hạng mục | Hiện trạng |
| --- | --- |
| Xác thực UC-01–03 | Gọi API T06 thật qua Vite proxy: đăng nhập, ghi nhớ phiên, bắt buộc/tự đổi mật khẩu, kiểm tra phiên và đăng xuất. |
| Danh sách UC-04 | 13 bản ghi hư cấu trong bộ nhớ, tìm theo họ tên/username/email/CCCD/SĐT, lọc trạng thái/vai trò, 10 hàng/trang; CCCD chỉ hiện bốn số cuối theo dạng `******1234`. Có trạng thái trống, tải và lỗi minh họa. |
| Tạo UC-05 | Hộp thoại gồm định danh, liên hệ, mật khẩu ban đầu và checkbox chọn nhiều vai trò không gồm `ADMIN`; nút xác nhận bị vô hiệu hóa. |
| Khóa/mở khóa UC-07, reset UC-08 | Hộp thoại mô tả lý do khóa, thu hồi phiên, reset mở khóa và buộc đổi mật khẩu; kết quả thành công/lỗi chỉ là trạng thái minh họa, không ghi DB. Tài khoản Admin trong bảng không có nút reset/khóa. |
| Sửa thông tin tài khoản | Không có theo `US-ACC-02`; kế hoạch T04.1/T10 ban đầu có nhắc “sửa” nhưng quy tắc đã chốt loại thao tác này khỏi US. |
| API/quyền tài khoản | T07 chưa có API danh sách/tạo/reset/khóa/mở khóa; T09.1 chưa có guard `USER_VIEW`/quyền thao tác; T08 chưa có API gán vai trò. Chưa thể coi màn xem trước là chức năng quản lý thật. |

Mã chính: [AuthApp](../../src/frontend/src/features/auth/AuthApp.tsx), [màn xem trước](../../src/frontend/src/features/users-preview/UserManagementPreview.tsx), [dữ liệu minh họa](../../src/frontend/src/features/users-preview/usersPreviewData.ts) và [hướng dẫn frontend](../../src/frontend/README.md). Font/CSS chung nằm trong `src/frontend/src/shared/styles/`.

## Bằng chứng và bước tiếp theo

- Tại nhánh demo tích hợp ngày 10/11/2026: `pnpm test -- --maxWorkers=1` đạt **29/29**, `pnpm build` thành công. Test xác nhận chuyển từ login/phiên khôi phục sang preview, luồng bắt buộc đổi mật khẩu, đổi mật khẩu/đăng xuất và dọn trạng thái khi phiên hết hạn; test preview xác nhận lọc/phân trang, che CCCD và thao tác Admin bị chặn trong UI.
- Ảnh chụp Chrome headless ở 1440px và 390px đã được kiểm tra bằng **phản hồi phiên giả lập**; không có tràn ngang toàn trang. Bằng chứng API/PostgreSQL thực cho UC-01–03 ở [báo cáo T06](t06-auth-demo-verification.md), được ghi trước khi thêm màn xem trước.
- Khi T07/T09.1/T08 có hợp đồng và endpoint, cần thay dữ liệu giả lập bằng API, áp dụng quyền trên cả server và client, kiểm tra lỗi/loading thật, bật thao tác ghi kèm audit, rồi chạy nghiệm thu T13/T14. T03.3 còn cần chốt thời hạn phiên `restricted` và cấu hình origin production. Không tự đóng Issue T10/T07/T09.1 chỉ dựa trên bản demo này.
