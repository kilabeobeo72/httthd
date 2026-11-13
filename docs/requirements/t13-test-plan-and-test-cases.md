# Kế hoạch kiểm thử và bộ Test Case — T13

| Thuộc tính | Nội dung |
| --- | --- |
| Mã công việc | T13 — Viết test case và chuẩn bị dữ liệu kiểm thử |
| Phạm vi | US Quản lý người dùng và phân quyền (T01.3) |
| Người phụ trách theo kế hoạch | TV5/Quỳnh; phối hợp TV1, TV2 và nhóm triển khai |
| Phiên bản | Bản cập nhật theo source hiện tại |
| Trạng thái | T14.1 đã chạy một phần; kiểm thử PostgreSQL/tích hợp còn chờ môi trường test riêng |

## 1. Mục tiêu và phạm vi

Tài liệu xác định cách kiểm thử chức năng xác thực, quản lý tài khoản, vai trò, quyền và tra cứu audit; chuẩn bị fixture/dữ liệu kiểm thử; và truy vết các ca kiểm thử tới AC-01–AC-26. T13 chuẩn bị test case và dữ liệu, không thay thế việc thực thi kiểm thử chức năng một phần T14.1 hoặc tích hợp/kiểm thử lại T14.2.

### Trong phạm vi US

- Đăng nhập bằng username/email, phiên cookie, phiên hạn chế đổi mật khẩu, đăng xuất và hết hạn/thu hồi phiên.
- Tạo tài khoản thường; liệt kê tài khoản; reset mật khẩu; khóa/mở khóa.
- Tạo/sửa vai trò, gán/gỡ vai trò, cấp/thu hồi quyền; kiểm tra quyền hiệu lực và thay đổi quyền tức thời.
- Phân quyền endpoint, tìm kiếm audit, bảo vệ thông tin bí mật và dữ liệu cá nhân.
- Kiểm tra giao diện quản lý hiện có bằng test component và kiểm thử tích hợp với API khi môi trường T14 sẵn sàng.

### Ngoài phạm vi hoặc phụ thuộc phân hệ

- Workflow phê duyệt và người được giao xử lý ở bước hiện tại (AC-15, phụ thuộc phân hệ workflow và APR-01/APR-02).
- Quyền xem danh sách/chi tiết hồ sơ theo người phụ trách (AC-20, phụ thuộc API của từng phân hệ hồ sơ).
- Nghiệp vụ hội thoại/AI Agent trong README là luồng mẫu kỹ thuật, không phải nghiệp vụ US.
- Tự khôi phục mật khẩu qua email và sửa thông tin tài khoản không thuộc US.

## 2. Căn cứ và quy tắc kiểm thử

Đọc song song đề bài tổng thể `docs/requirements/QTKD_DATH.pdf` và nội dung (không chạy macro) của sheet `Công việc`/`Phân công` trong `docs/requirements/QTKD_DATH.xlsm`. T13 chuẩn bị ca và dữ liệu; kế hoạch nhóm đặt kiểm thử chức năng một phần ở T14.1 và tích hợp/kiểm thử lại ở T14.2.

Các tài liệu nghiệp vụ dùng để diễn giải tiêu chí:

- [us-scope.md](./us-scope.md) — phạm vi US.
- [use-cases.md](./use-cases.md) — UC-01–UC-14.
- [role-permission-matrix.md](./role-permission-matrix.md) — mã quyền, vai trò và quyền theo ngữ cảnh.
- [us-rules-acceptance.md](./us-rules-acceptance.md) — quy tắc US và AC-01–AC-26.
- [t03-3-api-contract.md](./t03-3-api-contract.md) — hợp đồng API.
- [README.md](../../README.md) — cách chạy và kiểm thử dự án.

Quy tắc chung:

1. Dùng `401` cho phiên thiếu/không hợp lệ; `403` cho phiên hợp lệ nhưng thiếu quyền hoặc là phiên hạn chế gọi chức năng thường; `423` cho tài khoản bị khóa.
2. Các thao tác ghi yêu cầu Origin hợp lệ để chống CSRF. Không thay cookie phiên bằng Bearer token trong test.
3. Mỗi test có dữ liệu độc lập, kiểm tra cả phản hồi HTTP và trạng thái sau thao tác; request bị từ chối không được tạo thay đổi một phần.
4. Phân biệt **kết quả mong đợi theo yêu cầu** với **hành vi code hiện tại**. Nếu code không đáp ứng yêu cầu, ghi `Fail`/`Blocked` và mở defect; không hạ thấp expected để khớp code.
5. Không xem test unit/component dùng mock là bằng chứng tích hợp UI–API hoặc PostgreSQL.

## 3. Môi trường và công cụ

| Lớp | Công cụ / cách chạy | Điều kiện và giới hạn |
| --- | --- | --- |
| Backend | .NET 10, xUnit v2/VSTest; `dotnet test HTTTHD.slnx` | Bao gồm test unit và HTTP TestServer. |
| PostgreSQL integration | Test backend với `HTTTHD_TEST_POSTGRES` | Cần PostgreSQL thử nghiệm và quyền `CREATE DATABASE`; mỗi test tạo/xóa database riêng. CI có PostgreSQL service. Không trỏ vào production hay database dùng chung. Không có biến thì test liên quan bị `Skipped`, không được tính là pass. |
| Frontend | React/Vite, Vitest, Testing Library; từ `src/frontend`: `pnpm test -- --maxWorkers=1` | Test component hiện chủ yếu mock gateway; không chứng minh API/backend thực. |
| Frontend build | Từ `src/frontend`: `pnpm build` | Kiểm tra TypeScript và build production, không phải test chức năng. |
| Tích hợp thủ công | API và giao diện cục bộ theo README | Cần PostgreSQL, cấu hình Admin cục bộ và cùng hostname cho frontend/API để cookie hoạt động. Chỉ dùng fixture thử nghiệm. |

Test phải ghi commit SHA, môi trường, phiên bản SDK/runtime, cấu hình PostgreSQL đã/không có, lệnh, thời điểm và kết quả. Không lưu mật khẩu thật, cookie phiên, token hoặc CCCD/SĐT thật trong log hay báo cáo.

## 4. Hợp đồng hiện tại cần dùng trong test

### 4.1 Xác thực

Cookie xác thực là `httthd.session`; response đăng nhập/session có `kind`, `displayName`, `permissions`. Giao diện không gửi Bearer token.

| Method / route | Body / điều kiện | Kết quả chính |
| --- | --- | --- |
| `POST /api/auth/login` | `{ identifier, password, rememberSession }`; Origin hợp lệ | `200`; lỗi `400 INVALID_INPUT`, `401 INVALID_CREDENTIALS`, `423 ACCOUNT_LOCKED`, `403 CSRF_ORIGIN_INVALID`. Thành công đặt cookie. |
| `GET /api/auth/session` | Cookie phiên | `200`; `401 SESSION_INVALID`; `423 ACCOUNT_LOCKED`. |
| `POST /api/auth/change-password` | `{ currentPassword, newPassword }`; Origin hợp lệ | `204` và xóa cookie hiện tại; lỗi `400 INVALID_INPUT`, `INVALID_CURRENT_PASSWORD`, `WEAK_PASSWORD`, `PASSWORD_UNCHANGED`; `401 SESSION_INVALID`, `423 ACCOUNT_LOCKED`, `403 CSRF_ORIGIN_INVALID`. |
| `POST /api/auth/logout` | Cookie phiên; Origin hợp lệ | `204`, thu hồi phiên hiện tại và xóa cookie; `403 CSRF_ORIGIN_INVALID` nếu Origin không hợp lệ. |

Phiên thường không ghi nhớ hết hạn sau tối đa 8 giờ từ lúc đăng nhập; phiên ghi nhớ tối đa 7 ngày tuyệt đối, không trượt theo hoạt động. Đổi/reset mật khẩu hoặc khóa tài khoản thu hồi các phiên đã cấp. Đăng xuất thu hồi phiên hiện tại. Phiên bắt buộc đổi mật khẩu là phiên hạn chế, không được duy trì sau khi đóng/mở trình duyệt. Thời lượng 30 phút của phiên hạn chế là giá trị cấu hình tạm thời trong README, không chốt thành tiêu chí nghiệp vụ độc lập.

### 4.2 Tài khoản

| Method / route | Quyền | Hợp đồng hiện tại |
| --- | --- | --- |
| `GET /api/users?page&pageSize&search&status&role` | `USER_VIEW` | `200`, danh sách có phân trang/lọc. |
| `POST /api/users` | `USER_CREATE` | Body `userName,email,fullName,citizenId,phoneNumber,password`; thành công `201`. Tạo tài khoản không đồng thời gán vai trò. |
| `POST /api/users/{id}/reset-password` | `USER_RESET_PASSWORD` | Body `{ newPassword }`; thành công `204`. |
| `POST /api/users/{id}/lock` | `USER_LOCK` | Body `{ reason }`; thành công `204`. |
| `POST /api/users/{id}/unlock` | `USER_LOCK` | Body lý do tùy chọn; thành công `204`. |

Các lỗi đáng kiểm tra: `400 INVALID_INPUT`, `409 DUPLICATE_FIELD`/`ACCOUNT_STATE_CONFLICT`, `403 TARGET_NOT_ALLOWED`, `404 USER_NOT_FOUND`, `401` phiên không hợp lệ, `423` tài khoản khóa. Tên đăng nhập không chứa `@`; email không bị giới hạn domain Gmail; tên đăng nhập/email/CCCD/SĐT phải duy nhất. Mật khẩu tối thiểu 8 ký tự, có chữ hoa, chữ thường và chữ số. Không có endpoint sửa thông tin tài khoản.

### 4.3 Vai trò, quyền và audit

| Method / route | Quyền | Hợp đồng hiện tại |
| --- | --- | --- |
| `GET /api/roles` | Một trong `ROLE_VIEW`, `ROLE_ASSIGN` | `200`. |
| `GET /api/roles/{id}` | `ROLE_VIEW` | `200`; `404 NOT_FOUND`. |
| `POST /api/roles` | `ROLE_MANAGE` | Body `{ code, name, description }`; thành công `201`. |
| `PUT /api/roles/{id}` | `ROLE_MANAGE` | Body `{ name, description }`; thành công `200`; code không cập nhật qua route này. |
| `PUT /api/roles/{id}/permissions` | `PERM_ASSIGN` | Body `{ permissions: [...] }`; thành công `204`. |
| `GET /api/permissions` | `ROLE_VIEW` | `200`. |
| `PUT /api/users/{id}/roles` | `ROLE_ASSIGN` | Body `{ roles: [...] }`; thành công `204`. |
| `GET /api/audit?page&pageSize&actor&target&action&from&to` | `AUDIT_VIEW` | `200`; query sai trả `400 INVALID_INPUT`. |

Role code được chuẩn hóa chữ hoa và phải phù hợp `[A-Z0-9_]{2,50}`. Vai trò `ADMIN`, tài khoản bootstrap Admin và tự gán vai trò bị bảo vệ theo quy tắc hiện hành. Quyền của nhiều vai trò là hợp; backend kiểm tra quyền hiện hành trên request, nên cấp/thu hồi phải có hiệu lực ở request kế tiếp. Audit trả `id,occurredAtUtc,action,actorAccountId,actorUserName,targetType,targetId,targetAccountId,targetUserName,before,after,reason`; không có trường `ipAddress`. Các action liên quan gồm `USER_CREATE`, `USER_RESET_PASSWORD`, `USER_LOCK`, `USER_UNLOCK`, `PASSWORD_CHANGED`, `ROLE_CREATE`, `ROLE_UPDATE`, `ROLE_ASSIGN`, `PERM_ASSIGN`.

## 5. Fixture và quản lý dữ liệu

Mỗi bộ test dùng fixture tách biệt; tối thiểu chuẩn bị:

| Fixture | Mục đích |
| --- | --- |
| `AdminA` hoạt động | Thao tác quản trị được cấp quyền; được khởi tạo theo cấu hình test, không giả định mật khẩu cố định. |
| `UserA` hoạt động, `UserB` hoạt động | Đối tượng tạo/reset/khóa/gán vai trò; có email domain ngoài Gmail để kiểm tra hợp lệ. |
| `LockedUser` | Xác nhận không đăng nhập/gọi API sau khi khóa. |
| `RoleA`, `RoleB` | Tập quyền khác nhau, dùng kiểm tra hợp quyền và thu hồi từng vai trò. |
| `NoPermissionUser` | Đã đăng nhập nhưng thiếu quyền để phân biệt `403` với `401`. |
| Tài khoản bắt buộc đổi mật khẩu | Kiểm tra restricted session và luồng đổi mật khẩu đầu tiên. |
| Audit records | Tạo bằng các thao tác trong test, tránh phụ thuộc vào log seed/cũ. |

Dùng CCCD/SĐT giả hợp lệ và duy nhất cho từng test. Tạo resource qua fixture/API/service phù hợp; dọn database sau test. Không phụ thuộc vào tài khoản demo `demo.sales`/`Demo1234` để làm chứng cứ nghiệm thu vì seed chỉ dành cho môi trường Development và trạng thái có thể đã đổi. Bootstrap Admin dùng cấu hình cục bộ/CI; không ghi mật khẩu vào tài liệu.

## 6. Danh mục Test Case

`Expected` trong bảng dưới là kết quả cần kiểm tra theo quy tắc/AC, không phải khẳng định rằng code hiện tại đã vượt qua. Khi thực thi, ghi kết quả và bằng chứng theo mẫu tại mục 8.

### 6.1 Xác thực và phiên

| ID | Tiền điều kiện / thao tác | Kết quả mong đợi | AC |
| --- | --- | --- | --- |
| `TC-AUTH-01` | Đăng nhập `UserA` bằng username và mật khẩu đúng; lặp lại bằng email đúng. | Cả hai lần xác định cùng tài khoản, trả `200`, đặt cookie; response có quyền hiệu lực. | AC-01, AC-02 |
| `TC-AUTH-02` | Đăng nhập với username/email không tồn tại hoặc mật khẩu sai. | Không cấp cookie/phiên; trả `401 INVALID_CREDENTIALS`, không tiết lộ trường nào sai. | AC-03 |
| `TC-AUTH-03` | Đăng nhập `LockedUser` bằng thông tin đúng; thử gọi endpoint được bảo vệ. | Không đăng nhập được; trả `423 ACCOUNT_LOCKED`, không truy cập nghiệp vụ. | AC-04 |
| `TC-AUTH-04` | Gọi endpoint cần xác thực khi thiếu cookie, cookie sai/hết hạn; gọi endpoint thường bằng restricted session. | Phiên thiếu/sai trả `401`; restricted session gọi chức năng thường trả `403 SESSION_RESTRICTED`; không phát sinh thay đổi. | AC-05 |
| `TC-AUTH-05` | Để trống `rememberSession`, đăng nhập và thử lại sau khi đóng/mở trình duyệt; kiểm tra thời hạn khi giữ trình duyệt mở. | Không tự phục hồi qua lần mở mới; phiên hết hạn tối đa 8 giờ từ login, hoạt động không kéo dài hạn. | AC-23 |
| `TC-AUTH-06` | Chọn `rememberSession`, đóng/mở trình duyệt trước và sau mốc 7 ngày kể từ login. | Phiên tiếp tục hợp lệ trước hạn; hết hạn từ mốc 7 ngày, không gia hạn theo hoạt động. | AC-24 |
| `TC-AUTH-07` | Từ hai phiên khác nhau lần lượt đăng xuất, đổi mật khẩu, Admin reset mật khẩu, khóa tài khoản; thử lại phiên cũ. Sau mở khóa thử lại. | Logout chỉ thu hồi phiên hiện tại; đổi/reset/khóa thu hồi mọi phiên. Mở khóa không phục hồi phiên cũ; request cũ bị từ chối. | AC-09, AC-10, AC-11, AC-25 |
| `TC-AUTH-08` | Tài khoản phải đổi mật khẩu đăng nhập với `rememberSession=true`; đóng/mở trình duyệt rồi đổi mật khẩu hợp lệ. | Chỉ nhận restricted session; phiên không tự khôi phục sau đóng/mở. Sau đổi mật khẩu phải đăng nhập lại và tự chọn ghi nhớ nếu cần. | AC-19, AC-26 |
| `TC-AUTH-09` | Gửi request POST không có Origin/Origin không được phép tới login, logout và change-password. | Trả `403 CSRF_ORIGIN_INVALID`; không cấp phiên hoặc thay đổi mật khẩu/trạng thái phiên. | AC-05, AC-09 |

### 6.2 Quản lý tài khoản và mật khẩu

| ID | Tiền điều kiện / thao tác | Kết quả mong đợi | AC |
| --- | --- | --- | --- |
| `TC-USER-01` | Admin tạo tài khoản với từng trường bắt buộc bị thiếu, username chứa `@`, email sai định dạng, hoặc email hợp lệ không phải Gmail. | Input không hợp lệ trả `400` và không tạo tài khoản; email hợp lệ domain ngoài Gmail được chấp nhận. | AC-07 |
| `TC-USER-02` | Tạo tài khoản trùng lần lượt username, email, CCCD, SĐT; tạo tài khoản với các giá trị giả hợp lệ duy nhất. | Trùng trả `409 DUPLICATE_FIELD` kèm field tương ứng, không tạo thêm record; tạo mới trả `201`. | AC-07 |
| `TC-USER-03` | Tạo tài khoản thường rồi đăng nhập bằng mật khẩu tạm được cấp. | Tài khoản phải đổi mật khẩu trước chức năng thường; đổi xong, mật khẩu cũ không dùng được và phiên cũ bị thu hồi. Không có email khôi phục tự động. | AC-08, AC-19 |
| `TC-USER-04` | Dùng mật khẩu dưới 8 ký tự hoặc lần lượt thiếu chữ hoa/chữ thường/chữ số khi tạo, reset, tự đổi mật khẩu. | Từng trường hợp trả `400` (`WEAK_PASSWORD` hoặc lỗi validation tương ứng); không đổi mật khẩu, cờ bắt buộc đổi, trạng thái hoặc phiên đang hợp lệ. | AC-07, AC-21 |
| `TC-USER-05` | Đổi mật khẩu với mật khẩu hiện tại sai, mật khẩu mới giống mật khẩu hiện tại, hoặc input rỗng. | Trả đúng lỗi `INVALID_CURRENT_PASSWORD`, `PASSWORD_UNCHANGED` hoặc `INVALID_INPUT`; dữ liệu và các phiên khác không bị đổi. | AC-09, AC-21 |
| `TC-USER-06` | Admin reset mật khẩu tài khoản `Active` và `Locked`, lần lượt thử mật khẩu đạt/không đạt chuẩn. | Reset hợp lệ `204`; `Locked` chuyển `Active`, `Active` vẫn `Active`; các phiên cũ bị thu hồi; lần đăng nhập mới buộc đổi mật khẩu. Reset không hợp lệ không tạo thay đổi một phần. | AC-10, AC-21 |
| `TC-USER-07` | Admin khóa UserA đang có phiên, thử request tiếp theo; mở khóa và thử login mới cùng phiên cũ. Thử khóa chính mình/bootstrap Admin/tài khoản không được phép. | Khóa `204`, request cũ bị chặn (`423`); mở khóa `204`, login mới được phép nhưng phiên cũ không hồi sinh. Đối tượng bị bảo vệ trả `403 TARGET_NOT_ALLOWED` hoặc lỗi hợp đồng tương ứng, không thay đổi trạng thái. | AC-08, AC-11, AC-18 |
| `TC-USER-08` | Liệt kê tài khoản với mặc định, page/pageSize/search/status/role hợp lệ và biên ngoài hợp đồng. | Chỉ người có `USER_VIEW` đọc được; trang/lọc ổn định, dữ liệu không rò rỉ ngoài các trường được phép. | AC-05, AC-06 |
| `TC-USER-09` | Kiểm tra danh sách và UI với CCCD test; kiểm tra JSON API và response tạo user. | UI chỉ hiển thị CCCD đã che theo yêu cầu; API không trả CCCD dạng rõ hoặc thông tin nhạy cảm ngoài hợp đồng. So sánh thực tế với GAP-01 tại mục 7. | AC-07, AC-16 |
| `TC-USER-10` | Thử tìm thao tác cập nhật thông tin tài khoản; gửi request trực tiếp tới route sửa nếu có. | UI không cung cấp thao tác; API không cho phép sửa qua US, dữ liệu không thay đổi. | AC-22 |

### 6.3 Vai trò, phân quyền và chặn truy cập

| ID | Tiền điều kiện / thao tác | Kết quả mong đợi | AC |
| --- | --- | --- | --- |
| `TC-PERM-01` | Gọi API account/role/permission/audit khi chưa xác thực; lặp với user đã xác thực nhưng thiếu quyền. | Request thiếu phiên trả `401`; thiếu quyền trả `403`; mọi trường hợp từ chối không ghi dữ liệu. | AC-05, AC-06, AC-08 |
| `TC-PERM-02` | Admin tạo role code hợp lệ; thử code sai định dạng, trùng, khác chữ hoa/thường, sửa code qua PUT. | Code được chuẩn hóa uppercase; input sai trả `400`, trùng trả `409`; PUT chỉ cập nhật name/description, không đổi code. | AC-12 |
| `TC-PERM-03` | Thử tạo/sửa role `ADMIN`, gán `ADMIN`, gán role cho chính mình hoặc gán role cho bootstrap Admin. | Thao tác bị từ chối theo hợp đồng (`403 TARGET_NOT_ALLOWED`/lỗi tương ứng); role và membership được bảo vệ không đổi. | AC-18 |
| `TC-PERM-04` | Admin tạo/sửa role, user thiếu `ROLE_MANAGE` thực hiện cùng request. | Admin thành công (`201`/`200`) và thay đổi được lưu; user thiếu quyền nhận `403`, dữ liệu không đổi. | AC-06, AC-12 |
| `TC-PERM-05` | Gán RoleA và RoleB cho UserA, gọi endpoint chỉ từng vai trò cho phép; gỡ một role và thử lại. | Quyền hiệu lực là hợp của hai role; request sau khi gỡ chỉ mất quyền không còn được cấp. | AC-13 |
| `TC-PERM-06` | Cấp rồi thu hồi permission cho role mà UserA đang có; gọi route được bảo vệ trước/sau từng thay đổi. | Thay đổi có hiệu lực ở request kế tiếp, không cần đăng nhập lại; thu hồi quyền dẫn tới `403`. | AC-14 |
| `TC-PERM-07` | Kiểm tra matrix quyền cho route: `/api/users` (`USER_VIEW`), tạo (`USER_CREATE`), reset (`USER_RESET_PASSWORD`), lock/unlock (`USER_LOCK`); role list (`ROLE_VIEW` hoặc `ROLE_ASSIGN`), role detail/permissions (`ROLE_VIEW`), create/update (`ROLE_MANAGE`), assign permissions (`PERM_ASSIGN`), assign user roles (`ROLE_ASSIGN`), audit (`AUDIT_VIEW`). | Chỉ permission tương ứng mới cho phép; `GET /api/roles` chấp nhận một trong hai quyền được nêu; không dùng quyền frontend làm cơ chế bảo vệ thay backend. | AC-05, AC-06, AC-08, AC-12, AC-13, AC-14 |
| `TC-PERM-08` | Gọi API hồ sơ workflow bằng người có quyền chức năng nhưng không phải assignee bước hiện tại; lặp bằng assignee đúng và trạng thái bước không hợp lệ. | Chỉ assignee đúng bước được xử lý; không duyệt nhảy bước hoặc duyệt lại; US permission không tự cấp quyền trên hồ sơ. Chờ tích hợp workflow để thực thi. | AC-15 |
| `TC-PERM-09` | Gọi danh sách/chi tiết hồ sơ bằng Admin, người phụ trách và người không phụ trách. | Admin xem được; người nghiệp vụ chỉ xem hồ sơ được giao; người khác không thấy record trong list và không mở được detail. Chờ API hồ sơ tương ứng. | AC-20 |

### 6.4 Audit

| ID | Tiền điều kiện / thao tác | Kết quả mong đợi | AC |
| --- | --- | --- | --- |
| `TC-AUDIT-01` | Thực hiện create/reset/lock/unlock user; create/update role; assign/unassign role và permission; tự đổi password. | Có audit tương ứng, truy được actor, timestamp, target, action và before/after/reason theo thao tác; lịch sử giữ nguyên sau khi dữ liệu hiện tại đổi. | AC-08, AC-11, AC-12, AC-13, AC-14, AC-16 |
| `TC-AUDIT-02` | Query audit theo actor, target, action, from/to; kết hợp filter, phân trang và thời gian không hợp lệ/đảo ngược. | Filter trả đúng record; page/pageSize hợp lệ; query sai trả `400 INVALID_INPUT` với field lỗi; chỉ `AUDIT_VIEW` được phép. | AC-16 |
| `TC-AUDIT-03` | Tìm nội dung mật khẩu cũ/mới, mật khẩu tạm, hash hoặc token trong audit của đổi/reset mật khẩu và response tra cứu. | Không có bí mật trong `before`, `after`, `reason`, response hay log được kiểm tra; không kỳ vọng trường `ipAddress` vì chưa có trong DTO hiện tại. | AC-17 |

### 6.5 Giao diện và kiểm thử xuyên lớp

| ID | Tiền điều kiện / thao tác | Kết quả mong đợi | AC |
| --- | --- | --- | --- |
| `TC-UI-01` | Chạy component tests cho đăng nhập, danh sách/tạo user, role/permission và trạng thái lỗi. | Hiển thị đúng hành động theo quyền, loading/error/empty state, validation và dữ liệu trả về; ghi rõ test nào mock gateway. | AC-01–AC-14, AC-22–AC-26 |
| `TC-UI-02` | Đăng nhập qua UI thật với username/email; tạo user, gán role, khóa/mở khóa, reset và tra audit qua API/PostgreSQL test. | Cookie/Origin/API/UI phối hợp đúng; dữ liệu lưu và quyền hiệu lực đồng nhất; không dùng preview mode làm chứng cứ tích hợp. | AC-01–AC-14, AC-16–AC-19 |
| `TC-UI-03` | Thực hiện luồng kiểm tra các phiên và thao tác đã được yêu cầu ở TC-AUTH-05–08 trên trình duyệt thật. | Kết quả đúng mốc tuyệt đối 8 giờ/7 ngày và thu hồi phiên; nếu không thể chờ thời gian thực, dùng clock injection/test hỗ trợ và ghi rõ phương pháp, không suy luận từ UI mock. | AC-23–AC-26 |

## 7. Khoảng cách yêu cầu/code và phụ thuộc

| Mã | Phát hiện | Tác động tới test/kế hoạch xử lý |
| --- | --- | --- |
| `GAP-01` | `AccountAdminService.ToItem` hiện chiếu `CitizenId` nguyên dạng vào `UserListItem`; yêu cầu/UI cần dữ liệu CCCD được che. Frontend che khi hiển thị nhưng điều đó không bảo vệ API response. | `TC-USER-09` phải giữ expected không lộ CCCD dạng rõ. Ghi nhận là fail/defect nếu API vẫn trả CCCD nguyên dạng; cần sửa projection/hợp đồng trước khi nghiệm thu. Không đổi expected thành tên thuộc tính giả `maskedCccd`. |
| `DEP-01` | AC-15 cần workflow, assignee và trạng thái bước; US hiện chỉ quản lý quyền chức năng. | Đánh dấu `Blocked/External` cho tới khi endpoint workflow và fixture sẵn sàng; không đánh pass bằng test permission đơn lẻ. |
| `DEP-02` | AC-20 cần các API danh sách/chi tiết hồ sơ và dữ liệu phân công của từng phân hệ. | Đánh dấu `Blocked/External`; tích hợp ở T14.2 với owner phân hệ, không suy diễn từ API user/role. |
| `LIMIT-01` | PostgreSQL integration tests bị skip khi không có `HTTTHD_TEST_POSTGRES`; component tests dùng mock không xác nhận hợp đồng xuyên lớp. | Báo số `Skipped` riêng; không tuyên bố đủ nghiệm thu tích hợp nếu thiếu PostgreSQL run. |
| `LIMIT-02` | DTO audit hiện không có `ipAddress`; source AC tập trung actor/time/target/before-after/reason. | Không đưa `ipAddress` thành expected của test nếu chưa có quyết định nghiệp vụ và cập nhật hợp đồng. |
| `LIMIT-03` | Thời lượng phiên restricted 30 phút được README ghi là tạm thời chờ T03.3 xác nhận. | Chỉ kiểm tra không persistent/không dùng chức năng thường theo AC; xác nhận TTL chính thức trước khi đưa thành ngưỡng nghiệm thu. |

## 8. Truy vết AC-01–AC-26

| AC | Ca kiểm thử chính | Trạng thái đặc tả |
| --- | --- | --- |
| AC-01 | TC-AUTH-01 | Đã có expected; chờ T14 |
| AC-02 | TC-AUTH-01 | Đã có expected; chờ T14 |
| AC-03 | TC-AUTH-02 | Đã có expected; chờ T14 |
| AC-04 | TC-AUTH-03 | Đã có expected; chờ T14 |
| AC-05 | TC-AUTH-04, TC-AUTH-09, TC-PERM-01, TC-PERM-07 | Đã có expected; chờ T14 |
| AC-06 | TC-PERM-01, TC-PERM-04, TC-PERM-07 | Đã có expected; chờ T14 |
| AC-07 | TC-USER-01, TC-USER-02, TC-USER-04, TC-USER-09 | Đã có expected; TC-USER-09 có GAP-01 |
| AC-08 | TC-USER-03, TC-USER-07, TC-PERM-01, TC-PERM-07 | Đã có expected; chờ T14 |
| AC-09 | TC-AUTH-07, TC-AUTH-09, TC-USER-05 | Đã có expected; chờ T14 |
| AC-10 | TC-AUTH-07, TC-USER-06 | Đã có expected; chờ T14 |
| AC-11 | TC-AUTH-07, TC-USER-07, TC-AUDIT-01 | Đã có expected; chờ T14 |
| AC-12 | TC-PERM-02, TC-PERM-04, TC-PERM-07, TC-AUDIT-01 | Đã có expected; chờ T14 |
| AC-13 | TC-PERM-05, TC-PERM-07, TC-AUDIT-01 | Đã có expected; chờ T14 |
| AC-14 | TC-PERM-06, TC-PERM-07, TC-AUDIT-01 | Đã có expected; chờ T14 |
| AC-15 | TC-PERM-08 | Chờ tích hợp workflow (DEP-01) |
| AC-16 | TC-AUDIT-01, TC-AUDIT-02, TC-USER-09 | Đã có expected; chờ T14 |
| AC-17 | TC-AUDIT-03 | Đã có expected; chờ T14 |
| AC-18 | TC-USER-07, TC-PERM-03 | Đã có expected; chờ T14 |
| AC-19 | TC-AUTH-08, TC-USER-03 | Đã có expected; chờ T14 |
| AC-20 | TC-PERM-09 | Chờ tích hợp API hồ sơ (DEP-02) |
| AC-21 | TC-USER-04, TC-USER-05, TC-USER-06 | Đã có expected; chờ T14 |
| AC-22 | TC-USER-10 | Đã có expected; chờ T14 |
| AC-23 | TC-AUTH-05, TC-UI-03 | Đã có expected; chờ kiểm thử phiên |
| AC-24 | TC-AUTH-06, TC-UI-03 | Đã có expected; chờ kiểm thử phiên |
| AC-25 | TC-AUTH-07 | Đã có expected; chờ T14 |
| AC-26 | TC-AUTH-08, TC-UI-03 | Đã có expected; chờ T14 |

## 9. Quy trình thực thi và ghi nhận

1. Chốt commit cần kiểm thử; tạo database/fixture thử nghiệm riêng; xác nhận không dùng production/shared DB.
2. Chạy backend tests. Ghi tổng `Passed`, `Failed`, `Skipped`; nếu có skip PostgreSQL, chạy lại trong môi trường có `HTTTHD_TEST_POSTGRES` trước khi kết luận về persistence/integration.
3. Chạy frontend tests và build. Tách số test component dùng mock khỏi kết quả xuyên lớp.
4. Thực thi TC theo thứ tự: auth/session → account/password → roles/permissions → audit → UI/integration. Thực thi AC-15/20 khi phụ thuộc phân hệ sẵn sàng.
5. Mỗi lỗi phải ghi request/fixture đã khử dữ liệu nhạy cảm, expected, actual, log/evidence, commit và defect ID. Không đính kèm password, cookie, token, CCCD/SĐT thật.
6. Sau khi sửa lỗi, chạy lại ca lỗi và regression liên quan; ghi rõ lần chạy lại. Không đánh dấu task T13/T14 hoặc AC hoàn thành chỉ dựa trên việc đã viết test.

### Mẫu kết quả cho từng Test Case

| Trường | Giá trị cần ghi |
| --- | --- |
| Test Case ID / AC |  |
| Commit SHA / môi trường |  |
| Fixture (đã ẩn dữ liệu nhạy cảm) |  |
| Bước thực hiện / request |  |
| Expected |  |
| Actual / evidence |  |
| Kết quả | Not Run / Pass / Fail / Blocked |
| Defect ID / ghi chú |  |

### Kết quả chạy T14.1 một phần — 2026-11-13, commit `db2ac39`

| Lệnh / kiểm tra | Kết quả | Giới hạn |
| --- | --- | --- |
| `dotnet test HTTTHD.slnx` | **Pass** — 76 passed, 0 failed, 34 skipped (110 total). | `HTTTHD_TEST_POSTGRES` không được cấu hình nên 34 test PostgreSQL bị skip; không xác nhận persistence/migration/transaction/audit end-to-end. |
| `pnpm test -- --maxWorkers=1` trong `src/frontend` | **Pass** — 65 tests, 10 test files. | Frontend component tests chủ yếu mock gateway; không xác nhận UI–API integration. |
| `pnpm build` trong `src/frontend` | **Pass** — TypeScript và production build thành công. | Build không phải kiểm thử chức năng. |
| Kiểm tra API/UI và phạm vi route | **Có phát hiện cần xử lý** — API user projection hiện trả CCCD nguyên dạng; UI chỉ che khi render. Không thấy API nghiệp vụ workflow/hồ sơ trong backend hiện tại. | Đây là rà soát source, không thay thế test runtime. |
| PostgreSQL/browser end-to-end | **Chưa chạy**. Docker daemon không khả dụng; không dùng PostgreSQL local chưa xác nhận là test-only. | T14.1 chưa đủ điều kiện kết luận hoàn tất; T14.2 và AC-15/20 còn phụ thuộc. |

Kết quả trên là lượt chạy thực tế trong phiên này. Backend unit/service và HTTP TestServer tests đã chạy; test PostgreSQL skip không được tính là pass. Trước khi nghiệm thu cần chạy lại với database PostgreSQL disposable có quyền `CREATE DATABASE`, xử lý GAP-01 và kiểm thử xuyên lớp; AC-15/20 phải chờ API/phân hệ phụ thuộc.
