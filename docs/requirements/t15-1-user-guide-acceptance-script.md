# T15.1 — hướng dẫn sử dụng và kịch bản nghiệm thu US-20

**Trạng thái:** Bản nháp đã đối chiếu route/guard với `main` tại `c10980c` ngày 24/11/2026 và merge trong MR !26; [pipeline `main` #3107610286](https://gitlab.com/ntuancuong2005/httthd/-/pipelines/3107610286) đạt tại `63b08f59`. Chờ TV2/TV5 rà soát và chạy thử đủ 12 bước trên bản merge cuối. Không dùng bản nháp này làm biên bản nghiệm thu. Căn cứ: [Use Case](use-cases.md), [AC-01–AC-26](us-rules-acceptance.md), [ma trận quyền](role-permission-matrix.md), [hợp đồng API](t03-3-api-contract.md), [test case T13](t13-test-plan-and-test-cases.md) và [sổ bằng chứng](../qa/us20-closeout-2026-11-24.md).

## Chuẩn bị môi trường demo cô lập

1. Dùng PostgreSQL test, API và frontend theo [README](../../README.md). Chỉ bootstrap một Admin từ biến môi trường; mật khẩu do người chạy nhập, không ghi vào repo hoặc ảnh. Trong Development, tài khoản demo được seed nếu bật; các tài khoản này phải đổi mật khẩu tạm ở lần đăng nhập đầu. Trên DB test trống, seed tạo 6 vai trò và 35 quyền; chạy lại seed không ghi đè dữ liệu đã thay đổi.
2. Mở frontend tại cùng hostname với API/proxy (`http://127.0.0.1:5173/` khi dev). Đăng nhập Admin bootstrap lần đầu: đây là phiên `restricted` 30 phút, không ghi nhớ. Đổi mật khẩu ban đầu (`204`), để phiên cũ bị thu hồi, rồi đăng nhập lại bằng mật khẩu mới để có phiên thường. Dùng profile trình duyệt riêng cho Admin và nhân viên; mở công cụ Network để quan sát HTTP nhưng không chụp giá trị cookie/mật khẩu.
3. Khi Admin đã có phiên thường, tạo một tài khoản thường bằng UI hoặc API, xác nhận `201`, `Active`, `requiresPasswordChange=true`, chưa có vai trò. Sau đó gán vai trò riêng; thao tác này cần `ROLE_ASSIGN`. Dùng dữ liệu định danh giả, duy nhất theo lần chạy.

## Kịch bản người dùng

| Bước | Người và quyền | Thao tác | Kết quả cần đối chiếu | UC / AC |
| --- | --- | --- | --- | --- |
| 1 | Admin đã hoàn tất đổi mật khẩu bootstrap | Đăng nhập lại bằng username hoặc email, để trống hoặc chọn “Ghi nhớ” | `POST /api/auth/login` trả `200 {kind:"normal",displayName,permissions}` và cookie `httthd.session`; giao diện mở theo quyền. Không có token trong body/local storage. Không ghi nhớ: cookie phiên, server 8 giờ; ghi nhớ: cookie có hạn 7 ngày. | UC-01; AC-01,02,23,24 |
| 2 | Tài khoản mới/chưa đổi mật khẩu | Đăng nhập bằng mật khẩu tạm, kể cả khi chọn ghi nhớ; thử mở trang quản lý | Phiên `restricted`, chỉ hiện luồng đổi mật khẩu; API US bảo vệ trả `403 SESSION_RESTRICTED`. Cookie không ghi nhớ. Đổi mật khẩu `204`, cookie cũ hết hiệu lực; đăng nhập lại bằng mật khẩu mới. | UC-01,03; AC-19,26 |
| 3 | Admin có `USER_VIEW` | Vào “Người dùng”, tìm theo tên/username/email/CCCD/SĐT, lọc trạng thái/vai trò, đổi trang | `GET /api/users` trả danh sách phân trang; UI che CCCD, có trạng thái tải/rỗng/lỗi; Admin hiển thị chỉ xem, không có nút sửa/khóa/reset. API không trả bí mật. | UC-04; AC-08,18,22 |
| 4 | Admin có `USER_CREATE` | Thêm tài khoản thường với định danh hợp lệ và mật khẩu tạm mạnh | `201`, hàng mới `Active`, bắt buộc đổi mật khẩu, không tự gán vai trò; audit `USER_CREATE`. Bỏ trường/sai định dạng: `400 INVALID_INPUT`; trùng: `409 DUPLICATE_FIELD`; DB/audit không đổi khi lỗi. | UC-05; AC-07,08,16,19,21 |
| 5 | Admin có `ROLE_ASSIGN` | Tại dòng tài khoản thường, gán hai vai trò rồi gỡ một | `PUT /api/users/{id}/roles` trả `204`; phiên đang dùng nhận hợp quyền ở request kế tiếp, quyền chỉ có ở vai trò bị gỡ biến mất. Audit `ROLE_ASSIGN`. Không thể gán `ADMIN` hay tác động Admin/chính mình. | UC-11; AC-13,18 |
| 6 | Admin có `ROLE_VIEW`, `ROLE_MANAGE`, `PERM_ASSIGN` | Xem 6 vai trò gốc/35 quyền, tạo vai trò riêng, sửa tên/mô tả, cấp rồi thu hồi `ROLE_VIEW` cho vai trò thử | API tạo `201`, sửa `200`, cấp/thu hồi `204`; mã vai trò bất biến, `ADMIN` không thể cấu hình; cùng cookie của người giữ vai trò chuyển `403 → 200 → 403` ở `GET /api/roles`; audit `ROLE_CREATE`, `ROLE_UPDATE`, `PERM_ASSIGN`. | UC-09,10,13,14; AC-12,14,18 |
| 7 | Admin có `USER_LOCK` | Khóa tài khoản thường với lý do; dùng cookie cũ gọi API; mở khóa | Khóa/mở `204`, audit có actor, target, lý do khóa, thời điểm; cookie cũ `401 SESSION_INVALID` ngay sau khóa và vẫn `401` sau mở khóa; đăng nhập mới được sau mở. Thiếu lý do khóa `400`, không đổi DB. | UC-07; AC-04,11,25 |
| 8 | Admin có `USER_RESET_PASSWORD` | Reset mật khẩu tài khoản đang `Active` rồi một tài khoản `Locked` | `204`; mật khẩu tạm mới được băm, `requiresPasswordChange=true`; nếu đang khóa thì chuyển `Active`; mọi cookie cũ `401`; audit `USER_RESET_PASSWORD` không lộ bí mật. Mật khẩu yếu `400` và không đổi DB. | UC-08; AC-10,16,17,21,25 |
| 9 | Người dùng thường | Tự đổi mật khẩu bằng mật khẩu hiện tại, thử lại hai phiên cũ và mật khẩu cũ | `204`, tất cả cookie cũ `401`, mật khẩu cũ không đăng nhập được, mật khẩu mới dùng được; audit `PASSWORD_CHANGED` không chứa bí mật. | UC-03; AC-09,17,25 |
| 10 | Admin có `AUDIT_VIEW` | Gọi `GET /api/audit` với bộ lọc thời gian, actor, target, action | Danh sách phân trang chỉ đọc, `before/after` đúng sự kiện, không mật khẩu/hash/token. Frontend hiện chưa có màn audit; nghiệm thu API trực tiếp. | UC-12; AC-16,17 |
| 11 | Người không có quyền / chưa đăng nhập | Mở UI hoặc gọi trực tiếp API quản lý | UI chỉ hiện thao tác được phép; API không cookie trả `401 SESSION_INVALID`, còn phiên nhưng thiếu quyền trả `403 FORBIDDEN`; request ghi sai Origin trả `403 CSRF_ORIGIN_INVALID`; DB/audit nghiệp vụ không đổi. | UC-04,09; AC-05,06,08 |
| 12 | Người dùng đang đăng nhập | Đăng xuất ở profile A, giữ profile B | Logout `204`; cookie A cũ `401`, cookie B vẫn hợp lệ; gọi logout lặp lại vẫn `204`. | UC-02; AC-05,25 |

## Ghi kết quả nghiệm thu

Với mỗi bước, TV5 ghi môi trường, commit, fixture giả, thời điểm, HTTP/body đã loại bỏ bí mật, DB/audit trước–sau, ảnh desktop/mobile và kết quả thực vào [kết quả hồi quy](../qa/us20-regression-results.md). TV2 xác nhận quy tắc nghiệp vụ và TV1 chốt biên bản. Ca lỗi phải có mã lỗi, bước tái hiện và kết quả chạy lại sau sửa.

`AC-15` (assignee bước duyệt) và `AC-20` (phạm vi hồ sơ) cần kiểm thử tại phân hệ workflow/hồ sơ khi tích hợp; quyền chức năng trong US không đủ để kết luận hai AC đạt. API hội thoại/AI trong README là luồng mẫu kỹ thuật, không thuộc kịch bản này.
