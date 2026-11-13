# US-20 — kiểm thử trực tiếp giao diện và API (13/11/2026)

**Trạng thái:** Đã chạy một vòng thủ công trên môi trường demo cô lập và tái kiểm lỗi UI-01 sau sửa CSS; **chưa nghiệm thu T14.2**. Căn cứ: [AC-01–26](../requirements/us-rules-acceptance.md), [test case T13](../requirements/t13-test-plan-and-test-cases.md), [kịch bản T15.1](../requirements/t15-1-user-guide-acceptance-script.md). Kết quả chỉ xác nhận các bước đã quan sát.

## Môi trường và dữ liệu

- Vòng kiểm đầu chạy code từ `main` tại `5b4e11a7`; vòng tái kiểm lỗi form chạy trên nhánh MR !24 tại `e61ffb4`. Windows, Microsoft Edge 1284 × 705; frontend `http://127.0.0.1:5173/`, API `http://127.0.0.1:5000/`, PostgreSQL 17 trong container demo `httthd-live-demo-db` (host port 55434). Không dùng `?preview=users` vì đó là dữ liệu giả lập.
- UI thao tác bằng Computer Use trên phiên Admin đã đăng nhập. API gọi bằng PowerShell HTTP client với Origin của frontend và cookie chỉ giữ trong bộ nhớ. Không ghi mật khẩu, cookie, token, hash hoặc CCCD đầy đủ vào tài liệu.
- Fixture mới: tài khoản `qa.live13`, vai trò `QA_LIVE_13`; không thay đổi các tài khoản/vai trò demo gốc. Kết thúc ca: `qa.live13` **Locked**, vai trò vẫn có `AUDIT_VIEW` và `ROLE_VIEW`. US chưa có chức năng xóa tài khoản/vai trò nên fixture còn trong DB demo, không được mang sang DB nghiệm thu sạch.

## Kịch bản và kết quả

| ID | Ca kiểm thử | Kết quả quan sát | Đánh giá |
| --- | --- | --- | --- |
| UI-01 | Danh sách/tìm/lọc, che CCCD, bảo vệ Admin (AC-08/18/22) | Ban đầu 7 tài khoản, 6 Active/1 Locked; tìm `demo.sales` còn một dòng; lọc Locked với từ khóa này cho trạng thái rỗng; CCCD dạng `******0101`; hàng Admin chỉ xem, không có nút gán/reset/khóa. | Đạt các thao tác đã chạy; chưa thử mọi bộ lọc/phân trang. |
| UI-02 | Form tạo: bỏ trống, username có `@`, CCCD 11 số, điện thoại 9 số, mật khẩu yếu (AC-07/21) | Form hiện lỗi cho sáu trường bắt buộc; gửi dữ liệu sai hiện lỗi riêng cho username, CCCD, điện thoại và mật khẩu yếu. Không tạo hàng mới từ lần gửi sai. | Đạt về validation; lỗi bố cục BUG-UI-01 đã tái kiểm sau sửa bên dưới. |
| UI-03 | Tạo tài khoản rồi gán vai trò riêng (AC-07/13/19) | Tạo `qa.live13` thành công; danh sách tăng 7 → 8 và tài khoản chưa có vai trò. Gán `QA_LIVE_13` xong, UI hiện mã vai trò ở dòng tài khoản. | Đạt. |
| UI-04 | Tạo vai trò, chọn quyền, xác nhận hiệu lực (AC-12/14/18) | Tạo `QA_LIVE_13`; màn phân quyền có 35 quyền, nhóm US 10 quyền; lưu `AUDIT_VIEW` và `ROLE_VIEW` qua bước xác nhận. Thu hồi rồi cấp lại `ROLE_VIEW` đều báo thành công. Vai trò `ADMIN` được bảo vệ, chỉ có nút xem chi tiết. | Đạt các bước đã chạy; chưa thử API ghi lên `ADMIN`. |
| UI-05 | Khóa, mở khóa, reset mật khẩu tài khoản thử (AC-10/11) | Khóa có ô lý do và cảnh báo thu hồi phiên; trạng thái chuyển Locked. Mở khóa có lý do tùy chọn, chuyển Active. Reset báo thành công và thu hồi phiên. Sau kiểm thử đã khóa lại tài khoản. | Đạt các bước đã chạy; chưa thử bỏ lý do khóa và reset khi Locked. |
| API-01 | Health, phiên vô danh, sai Origin (AC-05/06) | `GET /health` 200; `GET /api/auth/session` không cookie 401 `SESSION_INVALID`; `POST /api/auth/login` với Origin sai 403 `CSRF_ORIGIN_INVALID`. | Đạt. |
| API-02 | Mật khẩu tạm và đổi lần đầu (AC-19/25/26) | Login tài khoản mới 200 `restricted`; `GET /api/users` 403 `SESSION_RESTRICTED`; đổi mật khẩu 204; cookie cũ 401 `SESSION_INVALID`; login bằng mật khẩu mới 200 `normal`. | Đạt. |
| API-03 | Quyền đổi ngay trên cùng cookie (AC-06/14) | Cookie của `qa.live13`: `GET /api/roles` 200 → 403 `FORBIDDEN` sau thu hồi `ROLE_VIEW` → 200 sau cấp lại. Tài khoản chỉ có hai quyền; `GET /api/users` 403 `FORBIDDEN` vì thiếu `USER_VIEW`. | Đạt. |
| API-04 | Khóa/mở/reset và phiên (AC-04/10/11/25) | Sau khóa, cùng cookie chuyển 200 → 401 `SESSION_INVALID`; login mới khi Locked 423 `ACCOUNT_LOCKED`; sau mở khóa login mới 200 `normal`. Sau reset, mật khẩu trước reset bị 401 `INVALID_CREDENTIALS`, mật khẩu tạm mới cho phiên 200 `restricted`. | Đạt các bước đã chạy; chưa đo timeout 8 giờ/7 ngày. |
| API-05 | Audit (AC-16/17) | `GET /api/audit?page=1&pageSize=100` bằng tài khoản có `AUDIT_VIEW` trả 200, 24 bản ghi tại thời điểm kiểm; có `ROLE_CREATE`, `ROLE_ASSIGN`, `PERM_ASSIGN`, `USER_LOCK`, `USER_UNLOCK`, `PASSWORD_CHANGED`, `LOGIN_SUCCEEDED` liên quan fixture. Payload không chứa mật khẩu thử dạng rõ, trường `passwordHash` hay `sessionToken`. | Một phần: chưa so đầy đủ `before/after` với DB và chưa thử 403 khi thiếu `AUDIT_VIEW`. |

## Lỗi BUG-UI-01 — nút form tạo tài khoản bị khuất

**Ưu tiên ban đầu:** P1, chặn thao tác chuột tại kích thước đã thử. **Trạng thái:** đã sửa trên nhánh MR !24 và tái kiểm một viewport; chờ TV4 Kiên rà code, TV5 Quỳnh chạy lại sau merge.

1. Mở Edge zoom 100%, cửa sổ 1284 × 705; đăng nhập Admin.
2. Vào **Quản lý người dùng → Thêm tài khoản mới**.
3. Phần dưới của form, gồm ghi chú và hai nút **Hủy/Tạo tài khoản**, nằm ngoài vùng nhìn thấy; lỗi validation làm form dài hơn. Dùng wheel tại giữa nội dung hộp thoại cũng làm danh sách nền di chuyển, còn nội dung hộp thoại không cuộn.
4. Giảm zoom đến 67% thì nút mới nhìn thấy và có thể bấm bằng chuột. Đã quan sát lại ở zoom 100% sau các ca khác.

**Kỳ vọng:** Hộp thoại nằm trong viewport; nội dung cuộn được; footer luôn tiếp cận được kể cả khi hiện lỗi, và keyboard focus không mắc kẹt. Phần CSS liên quan nằm ở `src/frontend/src/features/users-preview/usersPreview.css` (`.user-preview-backdrop`, `.user-preview-dialog`, `.user-preview-dialog__body`, `.user-preview-dialog__footer`).

**Nguyên nhân sau điều tra:** modal preview đặt body/footer trực tiếp trong section flex, còn form thật bọc chúng trong một thẻ `<form>`. Thẻ form không có bố cục flex/giới hạn chiều cao, khiến nội dung vượt section và bị cắt bởi `overflow: hidden`. Bản sửa cho form dùng flex column với `min-height: 0`, body cuộn và footer không co; chặn scroll chaining trên lớp modal.

**Tái kiểm sau sửa bằng Computer Use tại commit `e61ffb4`:** Edge 1284 × 705, zoom 100%; mở form tạo tài khoản thấy ngay cả hai nút ở footer; wheel trong phần body đưa được đến ghi chú cuối form mà danh sách nền đứng yên. Gửi form rỗng làm hiện đủ sáu lỗi, footer vẫn hiển thị và bấm được. Đóng form bằng **Hủy**; không tạo dữ liệu mới ở vòng tái kiểm. Chưa kiểm mobile/keyboard, vì vậy chưa coi T14.2 hoàn tất.

## Giới hạn và vòng kiểm tiếp theo

- Chưa so từng frame Figma với UI; chưa chạy ma trận viewport/mobile, keyboard và screen reader. Test chỉ dùng một kích thước Edge desktop. Edge có nhắc lưu/cập nhật mật khẩu; đã bỏ qua, không coi là lỗi ứng dụng.
- Chưa kiểm thử lỗi trùng định danh, `ADMIN`/self mutation, phân trang/lọc đặc biệt, audit `before/after` với DB, thiếu `AUDIT_VIEW`, reset khi Locked, logout hai phiên, timeout 8 giờ/7 ngày, fault injection/rollback. [Kết quả hồi quy cũ](us20-regression-results.md) là bằng chứng ở commit cũ, cần chạy lại trên commit cuối.
- AC-15 (người phụ trách bước duyệt) và AC-20 (phạm vi hồ sơ) cần phân hệ workflow/hồ sơ; chưa thể kết luận bằng màn US này. Hội thoại/AI trong README chỉ là luồng mẫu kỹ thuật.
- TV5 ghi lần chạy lại và bằng chứng sau sửa; TV2 xác nhận quy tắc nghiệp vụ; TV1 chốt nghiệm thu. Danh sách việc tiếp theo ở [US-20 — việc cần cập nhật](us20-follow-up-2026-11-13.md).
