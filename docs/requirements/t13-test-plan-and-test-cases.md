# Kế hoạch kiểm thử và Bộ kịch bản Test Case chuẩn (Task T13)

- **Mã công việc:** T13 — Viết test case và chuẩn bị dữ liệu kiểm thử
- **Thuộc US:** US — Quản lý người dùng và phân quyền (US-20)
- **Sprint:** Sprint 2
- **Người thực hiện chính:** TV5
- **Người phối hợp / rà soát:** TV2 (Quy), TV1 (Cường)
- **Trạng thái 24/11/2026:** Đã rà lại ca với [T03.3](t03-3-api-contract.md) ở mã nền `c10980c`; tài liệu đã merge trong MR !26, [pipeline `main` #3107610286](https://gitlab.com/ntuancuong2005/httthd/-/pipelines/3107610286) đạt tại `63b08f59`. Đây là bộ ca/kỳ vọng, không phải kết quả chạy đủ ma trận. TV2/TV1 chưa xác nhận bản cuối. Kết quả thực và điều kiện còn thiếu ghi trong [sổ bằng chứng](../qa/us20-closeout-2026-11-24.md).
- **Căn cứ tài liệu:**
  - `docs/requirements/QTKD_DATH.pdf` (Đề bài tổng thể hệ thống QTKD logistics)
  - `docs/requirements/QTKD_DATH.xlsm` (Kế hoạch nhóm cho US)
  - `docs/requirements/us-scope.md` (Phạm vi nghiệp vụ T01.1)
  - `docs/requirements/use-cases.md` (Đặc tả Use Case T01.2)
  - `docs/requirements/us-rules-acceptance.md` (Quy tắc nghiệp vụ và Tiêu chí nghiệm thu T01.3)
  - `docs/requirements/role-permission-matrix.md` (Ma trận vai trò và phân quyền T02)
  - `docs/requirements/t03-auth-account-traceability.md` & `t03-role-audit-traceability.md` (Hợp đồng API & truy vết T03.1/T03.3)

---

# PHẦN 1: KẾ HOẠCH KIỂM THỬ (TEST PLAN)

## 1.1. Mục tiêu kiểm thử
1. Đảm bảo toàn bộ các quy tắc nghiệp vụ (`US-ACC-*`, `US-AUTH-*`, `US-PWD-*`, `US-ADMIN-*`, `US-ROLE-*`, `US-PERM-*`, `US-AUDIT-*`) được xác thực chính xác.
2. Kiểm tra xác thực, phân quyền RBAC, phiên cookie `httthd.session` và tính toàn vẹn của nhật ký audit.
3. Đảm bảo đáp ứng đầy đủ tiêu chí nghiệm thu của Task T13: *Có test case đăng nhập thành công, sai thông tin, tài khoản khóa, truy cập khi chưa đăng nhập, dữ liệu sai, thiếu quyền và đổi quyền; mỗi ca có đầu vào và kết quả mong đợi*.

## 1.2. Phạm vi kiểm thử
- **Trong phạm vi (In-Scope):**
  - Xác thực người dùng: Đăng nhập (username/email), đăng xuất, phiên hạn chế đổi mật khẩu lần đầu.
  - Quản lý mật khẩu: Tự đổi mật khẩu, Admin reset mật khẩu, kiểm tra chính sách mật khẩu mạnh, thu hồi phiên làm việc cũ.
  - Quản lý tài khoản: Xem danh sách, tìm kiếm, tạo tài khoản thường, khóa có lý do và mở khóa tài khoản (không có chức năng sửa thông tin tài khoản qua US).
  - Quản lý vai trò & phân quyền: Xem danh mục vai trò, tạo/sửa vai trò, gán/gỡ vai trò, cấp/thu hồi quyền theo vai trò.
  - Cơ chế kiểm soát quyền (RBAC): Quyền hợp nhất từ nhiều vai trò, hiệu lực tức thì ở request kế tiếp, từ chối khi chưa đăng nhập (`401`) hoặc thiếu quyền (`403`).
  - Kiểm toán: Ghi vết đầy đủ mọi thay đổi tài khoản, vai trò, quyền mà không lưu vết mật khẩu dạng rõ, hash hay token bí mật.
- **Ngoài phạm vi (Out-of-Scope):**
  - Nghiệp vụ chuyên sâu của các phân hệ khác (Khách hàng, Hợp đồng, Bảng giá, BTT, Duyệt hồ sơ APR-01) ngoài việc xác thực và phân quyền truy cập.

## 1.3. Phương pháp & Kỹ thuật kiểm thử
- **Kiểm thử hộp đen (Black-box Testing):** Dựa trên đặc tả Use Case, User Story, hợp đồng API và tiêu chí nghiệm thu.
- **Phân vùng tương đương và giá trị biên:** CCCD 12 chữ số, điện thoại 10 chữ số, email hợp lệ tối đa 254 ký tự, tên đăng nhập 1–100 ký tự không chứa khoảng trắng hoặc `@`, mật khẩu ít nhất 8 ký tự gồm chữ hoa, chữ thường và chữ số.
- **Bảo mật và phân quyền:** Kiểm tra cookie thiếu/giả mạo/hết hạn/bị thu hồi, Origin của request ghi, ma trận RBAC và thay đổi quyền có hiệu lực ở request kế tiếp.

## 1.4. Môi trường & Công cụ kiểm thử
- **Hệ thống Backend:** .NET 10 Web API, PostgreSQL 17 database.
- **Công cụ kiểm thử API:** Postman / REST Client / cURL.
- **Công cụ kiểm thử tự động:** xUnit, ASP.NET Core TestHost (`UseTestServer`), Vitest và React Testing Library.
- **Công cụ kiểm tra CSDL:** DBeaver / pgAdmin / psql CLI.

## 1.5. Tiêu chí Đạt / Không đạt (Pass / Fail Criteria)
- **Đạt (Pass):** HTTP và mã lỗi khớp [hợp đồng API](t03-3-api-contract.md), gồm `204` cho thao tác không trả body và `423 ACCOUNT_LOCKED` khi guard nhận diện tài khoản khóa; payload, DB, phiên và audit khớp kỳ vọng.
- **Không đạt (Fail):** Phát sinh mã lỗi 500 Unhandled Exception, sai mã HTTP, dữ liệu cập nhật thiếu tính toàn vẹn, bảo mật bị lộ (lộ mật khẩu/hash trong API/Audit), hoặc vi phạm quy tắc phân quyền.

---

# PHẦN 2: BỘ DỮ LIỆU KIỂM THỬ CHUẨN (STANDARD TEST DATA SETS)

### Bảng 2.1: Fixture tài khoản cần tự tạo trong DB kiểm thử cô lập

Đây là fixture đề xuất, **không phải dữ liệu seed sẵn**. Chỉ bootstrap một Admin qua cấu hình môi trường kiểm thử; lấy username/email/mật khẩu Admin từ cấu hình đó, không mặc định là `sysadmin`. Tạo các tài khoản còn lại bằng API hoặc test harness, đổi mật khẩu lần đầu để tạo phiên thường, rồi gán vai trò riêng bằng `PUT /api/users/{id}/roles`. Khóa `locked_user` sau khi tạo. Dùng định danh duy nhất theo lần chạy; dọn DB kiểm thử hoặc rollback sau mỗi ca. Không ghi credential thật vào repo.

| Tên đăng nhập | Email | Mật khẩu mẫu | Trạng thái | Yêu cầu đổi MK (`require_pwd_change`) | Vai trò gán | Mục đích kiểm thử |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `sysadmin` | `admin@translog.vn` | *Lấy từ cấu hình bootstrap test* | `Active` | *Theo cấu hình bootstrap* | `ADMIN` | Tên mẫu cho Admin bootstrap; phải xác nhận giá trị thực trong môi trường test. |
| `sales_lead` | `ha.nguyen@translog.vn` | `HaNguyen@123` | `Active` | `false` | `SALES` | Tài khoản kinh doanh hoạt động bình thường. |
| `ops_staff` | `dung.tran@translog.vn` | `DungTran@123` | `Active` | `false` | `OPERATIONS` | Tài khoản khai thác hoạt động bình thường. |
| `acct_user` | `lan.mai@translog.vn` | `LanMai@1234` | `Active` | `false` | `ACCOUNTING` | Tài khoản kế toán hoạt động bình thường. |
| `legal_user` | `minh.pham@translog.vn` | `MinhPham@123` | `Active` | `false` | `LEGAL` | Tài khoản pháp chế hoạt động bình thường. |
| `locked_user` | `khoa.test@translog.vn` | `KhoaTest@123` | `Locked` | `false` | `SALES` | Tài khoản bị khóa (lý do: *Tạm nghỉ việc*), kiểm tra từ chối đăng nhập & API. |
| `newbie_user` | `tan.le@translog.vn` | `TempPass@123` | `Active` | `true` | `SALES` | Tài khoản mới tạo/vừa reset, bắt buộc phải đổi mật khẩu ở lần đăng nhập tiếp theo. |
| `multi_role_user`| `nam.vu@translog.vn` | `NamVu@12345` | `Active` | `false` | `SALES`, `OPERATIONS` | Tài khoản được gán nhiều vai trò, kiểm tra hợp quyền. |
| `no_role_user` | `khong.vai@translog.vn` | `KhongVai@123`| `Active` | `false` | *(Trống)* | Tài khoản nội bộ chưa gán vai trò, kiểm tra quyền nền `AUTH_CHANGE_PASSWORD`. |

---

### Bảng 2.2: Dữ liệu kiểm tra hợp lệ và ranh giới (Validation & Boundary Test Data)

| Trường thông tin | Dữ liệu hợp lệ mẫu | Dữ liệu không hợp lệ / Ranh giới mẫu | Quy tắc kiểm tra liên quan |
| :--- | :--- | :--- | :--- |
| **Username** | `hoang_nam`, `hoang.nam`, `abc` (1–100 ký tự, không chứa khoảng trắng hoặc `@`) | rỗng, chuỗi 101 ký tự, `hoang nam`, `hoang@nam`, trùng DB | `US-ACC-01`, `US-ACC-03` |
| **Email** | `staff@translog.vn`, `user.test@gmail.com` | `abc`, `test@`, `@translog.vn`, `test@translog`, đã tồn tại trong DB | `US-ACC-01`, `US-ACC-03` |
| **CCCD** | `001098012345` (đúng 12 chữ số) | `001098` (< 12 số), `00109801234567` (> 12 số), `00109801234a` (chứa chữ), đã tồn tại | `US-ACC-01`, `US-ACC-03` |
| **Số điện thoại** | `0912345678` (đúng 10 chữ số) | `091234567` (9 số), `091234567890` (12 số), `091234567a`, đã tồn tại | `US-ACC-01`, `US-ACC-03` |
| **Mật khẩu** | `MatKhau@123`, `Pass_word99` (>= 8 ký tự, có chữ HOA, chữ thường, chữ số) | `1234567` (< 8 ký tự), `matkhau123` (thiếu HOA), `MATKHAU123` (thiếu thường), `MatKhauABC` (thiếu số) | `US-PWD-05` |
| **Mã vai trò** | `WAREHOUSE_LEAD`, `LOGISTICS_DISPATCHER` (chữ in hoa, số, gạch dưới) | Chứa dấu cách (`WAREHOUSE LEAD`), chữ thường, rỗng, trùng lặp mã đã có | `US-ROLE-01` |

---

# PHẦN 3: BỘ KỊCH BẢN TEST CASE CHI TIẾT (TEST CASES SPECIFICATION)

---

## NHÓM 1: XÁC THỰC VÀ QUẢN LÝ PHIÊN (AUTHENTICATION & SESSION)

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-AUTH-01** |
| **Test case name** | Đăng nhập thành công bằng Tên đăng nhập (Username) hợp lệ |
| **Description** | Kiểm tra người dùng đăng nhập hệ thống bằng username và mật khẩu chính xác khi tài khoản đang ở trạng thái `Active` và không yêu cầu đổi mật khẩu. |
| **Related Use case** | `UC-01` Đăng nhập |
| **Input Data** | `POST /api/auth/login` body `{ "identifier": "sales_lead", "password": "HaNguyen@123", "rememberSession": false }`; tài khoản fixture đã hoàn tất đổi mật khẩu lần đầu. |
| **Expected Output** | `200 {kind:"normal", displayName, permissions}` và `Set-Cookie: httthd.session` dạng cookie phiên `HttpOnly`, `SameSite=Lax`, `Path=/api`; không trả token hoặc `userId` trong body. Gọi `GET /api/auth/session` bằng cookie đó vẫn được phiên thường. UI vào trang US tương ứng với quyền. |
| **Test steps** | 1. Mở trang Đăng nhập hệ thống.<br>2. Nhập Tên đăng nhập: `"sales_lead"`.<br>3. Nhập Mật khẩu: `"HaNguyen@123"`.<br>4. Nhấn nút "Đăng nhập".<br>5. Kiểm tra phản hồi từ hệ thống và giao diện hiển thị. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-AUTH-02** |
| **Test case name** | Đăng nhập thành công bằng Địa chỉ Email hợp lệ |
| **Description** | Kiểm tra người dùng có thể đăng nhập bằng email doanh nghiệp hoặc email cá nhân hợp lệ thay cho username (`US-AUTH-01`, `US-ACC-01`). |
| **Related Use case** | `UC-01` Đăng nhập |
| **Input Data** | Ca (a): `ha.nguyen@translog.vn` / `HaNguyen@123`; ca (b): fixture tài khoản đang Active có email `user.test@gmail.com` và mật khẩu hợp lệ. |
| **Expected Output** | Cả hai ca trả `200` và `{kind, displayName, permissions}` tương đương khi đăng nhập bằng username của cùng tài khoản; mỗi lần có cookie phiên mới. Không giới hạn email vào domain doanh nghiệp. |
| **Test steps** | Tạo riêng fixture Gmail; lần lượt đăng nhập bằng username và email qua body `identifier`, đối chiếu response và `GET /api/auth/session` của từng cookie. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-AUTH-03** |
| **Test case name** | Đăng nhập thất bại do sai mật khẩu hoặc định danh không tồn tại |
| **Description** | Kiểm tra hệ thống từ chối đăng nhập khi sai thông tin và hiển thị thông báo lỗi chung, không để lộ thông tin tài khoản có tồn tại hay không (`US-AUTH-01`). |
| **Related Use case** | `UC-01` Đăng nhập |
| **Input Data** | - Ca 3a: `username`: `"sales_lead"`, `password`: `"SaiMatKhau@999"`<br>- Ca 3b: `username`: `"khong_ton_tai"`, `password`: `"Admin@123456"` |
| **Expected Output** | `401 INVALID_CREDENTIALS`, không cấp cookie phiên; UI hiển thị thông báo chung, không tiết lộ trường nào sai. |
| **Test steps** | 1. Mở trang Đăng nhập.<br>2. Nhập thông tin đăng nhập sai theo Ca 3a (hoặc Ca 3b).<br>3. Nhấn "Đăng nhập".<br>4. Quan sát mã phản hồi HTTP và thông báo lỗi trên giao diện. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-AUTH-04** |
| **Test case name** | Đăng nhập thất bại do tài khoản đang bị khóa (`Locked`) |
| **Description** | Kiểm tra hệ thống từ chối đăng nhập dù nhập đúng mật khẩu nếu tài khoản đang ở trạng thái `Locked` (`US-AUTH-01`, `AC-04`). |
| **Related Use case** | `UC-01` Đăng nhập |
| **Input Data** | - `username`: `"locked_user"`<br>- `password`: `"KhoaTest@123"` |
| **Expected Output** | `423 ACCOUNT_LOCKED`, không cấp cookie phiên; UI báo tài khoản bị khóa. |
| **Test steps** | 1. Mở trang Đăng nhập.<br>2. Nhập Username của tài khoản đang bị khóa: `"locked_user"`.<br>3. Nhập mật khẩu đúng: `"KhoaTest@123"`.<br>4. Nhấn "Đăng nhập".<br>5. Xác nhận hệ thống chặn đăng nhập và thông báo lý do tài khoản bị khóa. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-AUTH-05** |
| **Test case name** | Đăng nhập tài khoản yêu cầu đổi mật khẩu lần đầu (`require_password_change = true`) |
| **Description** | Kiểm tra tài khoản mới được cấp hoặc vừa được Admin reset mật khẩu chỉ được cấp phiên hạn chế, bắt buộc phải đổi mật khẩu trước khi vào hệ thống (`US-PWD-03`, `AC-19`). |
| **Related Use case** | `UC-01` Đăng nhập |
| **Input Data** | - `username`: `"newbie_user"`<br>- `password`: `"TempPass@123"` |
| **Expected Output** | Đăng nhập trả `200 {kind:"restricted", displayName, permissions:[]}`; `GET /api/users` bằng cookie đó trả `403 SESSION_RESTRICTED`. Đổi mật khẩu trả `204`, thu hồi cookie cũ. Đăng nhập lại bằng mật khẩu mới trả `kind:"normal"`; mật khẩu tạm cũ bị từ chối. |
| **Test steps** | 1. Đăng nhập `newbie_user`, lưu cookie hạn chế.<br>2. Gọi `GET /api/users` và `POST /api/auth/change-password` với Origin hợp lệ.<br>3. Dùng cookie cũ gọi lại `GET /api/auth/session`, chờ `401 SESSION_INVALID`.<br>4. Đăng nhập bằng mật khẩu mới; đối chiếu `kind` và quyền; thử mật khẩu cũ. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-AUTH-06** |
| **Test case name** | Tự đổi mật khẩu cá nhân thành công và thu hồi toàn bộ phiên làm việc cũ |
| **Description** | Kiểm tra người dùng tự đổi mật khẩu thành công khi nhập đúng mật khẩu hiện tại và mật khẩu mới đạt chuẩn; kiểm tra hiệu lực thu hồi tất cả các phiên làm việc trước đó (`US-PWD-01`, `US-PWD-02`, `US-PWD-05`, `AC-09`). |
| **Related Use case** | `UC-03` Tự đổi mật khẩu |
| **Input Data** | - Phiên đăng nhập của tài khoản `sales_lead`<br>- `currentPassword`: `"HaNguyen@123"`<br>- `newPassword`: `"HaNguyen@New2026"`<br>- `confirmPassword`: `"HaNguyen@New2026"` |
| **Expected Output** | `POST /api/auth/change-password` với `{currentPassword,newPassword}` và Origin hợp lệ trả `204`; hash DB đổi, `requiresPasswordChange=false`, mọi cookie cũ bị thu hồi (`401 SESSION_INVALID`); audit `PASSWORD_CHANGED` không chứa mật khẩu/hash/token; mật khẩu mới dùng được, cũ bị từ chối. `confirmPassword` chỉ là kiểm tra ở form. |
| **Test steps** | 1. Đăng nhập `sales_lead` trên hai trình duyệt A/B.<br>2. Tại A, đổi sang mật khẩu mới theo Input Data.<br>3. Dùng phiên cũ ở A/B gọi API bảo vệ và kiểm tra `401`.<br>4. Thử đăng nhập bằng mật khẩu cũ, kiểm tra bị từ chối; đăng nhập bằng mật khẩu mới phải thành công.<br>5. Kiểm tra audit không chứa bí mật. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-AUTH-07** |
| **Test case name** | Đổi mật khẩu thất bại do mật khẩu mới không đạt chuẩn chính sách |
| **Description** | Kiểm tra hệ thống từ chối đổi mật khẩu khi mật khẩu mới dưới 8 ký tự, hoặc thiếu chữ hoa, chữ thường, chữ số (`US-PWD-05`, `AC-09`). |
| **Related Use case** | `UC-03` Tự đổi mật khẩu |
| **Input Data** | Phiên hợp lệ của `sales_lead`, `currentPassword = "HaNguyen@123"`; chạy riêng từng `newPassword` và `confirmPassword` giống nhau: (a) `"Aa12345"` (7 ký tự); (b) `"hanguyen123"` (thiếu hoa); (c) `"HANGUYEN123"` (thiếu thường); (d) `"HaNguyenABC"` (thiếu số). |
| **Expected Output** | Mỗi ca trả lỗi validation `400 Bad Request` chỉ rõ điều kiện vi phạm; mật khẩu hiện hành, `require_password_change`, trạng thái tài khoản và mọi phiên hợp lệ giữ nguyên; không có audit đổi mật khẩu thành công. |
| **Test steps** | 1. Với từng ca (a)–(d), dựng lại fixture ban đầu và tạo phiên hợp lệ.<br>2. Gửi yêu cầu đổi mật khẩu với giá trị tương ứng.<br>3. Kiểm tra lỗi và so sánh DB/phiên/audit trước–sau; đăng nhập bằng mật khẩu cũ vẫn thành công. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-AUTH-08** |
| **Test case name** | Đăng xuất người dùng (`UC-02`) và vô hiệu hóa phiên làm việc |
| **Description** | Kiểm tra sau đăng xuất cookie phiên đó không thể tái sử dụng (`US-AUTH-02`, `AC-05`). |
| **Related Use case** | `UC-02` Đăng xuất |
| **Input Data** | Hai cookie `httthd.session` hợp lệ A/B của cùng tài khoản. |
| **Expected Output** | `204`, xóa cookie và thu hồi đúng phiên hiện tại trong DB; `GET /api/auth/session` bằng cookie cũ trả `401 SESSION_INVALID`; phiên thứ hai của cùng tài khoản vẫn hợp lệ. Đăng xuất lặp lại an toàn. |
| **Test steps** | 1. Đăng nhập hai phiên A/B, giữ cookie riêng.<br>2. Gọi `POST /api/auth/logout` bằng A với Origin hợp lệ.<br>3. Gọi `GET /api/auth/session` bằng cookie cũ A rồi B; đối chiếu `401`/`200`.<br>4. Gọi logout lại bằng A; chờ `204`. |

---

## NHÓM 2: QUẢN LÝ TÀI KHOẢN NGƯỜI DÙNG (ACCOUNT MANAGEMENT)

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-ACC-01** |
| **Test case name** | Admin xem danh sách và tìm kiếm người dùng (`UC-04`) |
| **Description** | Kiểm tra tài khoản có quyền `USER_VIEW` (Admin) có thể tra cứu, phân trang, lọc người dùng; bảo đảm trường CCCD được che một phần và không lộ mật khẩu/hash (`US-ACC-02`). |
| **Related Use case** | `UC-04` Xem danh sách và tìm kiếm người dùng |
| **Input Data** | Cookie phiên thường có `USER_VIEW`; `GET /api/users?search=Nguyen&status=active&page=1&pageSize=10`. |
| **Expected Output** | `200 {items,page,pageSize,totalCount}`; mỗi item có `id,userName,email,fullName,citizenId,phoneNumber,status,requiresPasswordChange,isAdmin,roles,createdAtUtc`. API hiện trả CCCD đầy đủ cho người có `USER_VIEW`; không kỳ vọng `maskedCccd` khi hợp đồng chưa quy định. Không có mật khẩu/hash/token. |
| **Test steps** | Đăng nhập tài khoản có `USER_VIEW`, gọi API và UI danh sách, đối chiếu phân trang/lọc với DB, kiểm tra không lộ trường bí mật. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-ACC-02** |
| **Test case name** | Tạo tài khoản thường mới thành công với đầy đủ dữ liệu chuẩn (`UC-05`) |
| **Description** | Kiểm tra Admin tạo tài khoản nhân viên mới với đầy đủ thông tin định danh hợp lệ, tài khoản sinh ra ở trạng thái `Active`, cờ `requirePasswordChange = true` và được ghi audit log (`US-ACC-01`, `US-ACC-02`, `US-PWD-03`, `US-AUDIT-01`, `AC-08`, `AC-16`, `AC-19`). |
| **Related Use case** | `UC-05` Tạo tài khoản |
| **Input Data** | `POST /api/users` body `{userName:"duc_tran",fullName:"Trần Anh Đức",email:"duc.tran@translog.vn",phoneNumber:"0987654321",citizenId:"025095001234",password:"KhoiTao@2026"}` với Origin hợp lệ. Gán `OPERATIONS` ở ca `TC-ROLE-04` riêng. |
| **Expected Output** | `201` với tài khoản vừa tạo; DB `Active`, `requiresPasswordChange=true`, hash mật khẩu, chưa gán vai trò; audit `USER_CREATE` không chứa bí mật. Đăng nhập bằng mật khẩu tạm cho phiên hạn chế. Nếu người thao tác có `ROLE_ASSIGN`, gán vai trò sau bằng `PUT /api/users/{id}/roles`. |
| **Test steps** | 1. Đăng nhập bằng `sysadmin`.<br>2. Vào màn hình Quản lý người dùng -> Chọn "Thêm người dùng".<br>3. Điền đầy đủ thông tin theo Input Data.<br>4. Nhấn nút "Tạo tài khoản".<br>5. Xác nhận hệ thống thông báo tạo thành công.<br>6. Kiểm tra DB và Audit Log.<br>7. Đăng nhập thử bằng tài khoản `"duc_tran"` / `"KhoiTao@2026"` để kiểm chứng luồng đổi mật khẩu lần đầu. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-ACC-03** |
| **Test case name** | Tạo tài khoản thất bại do vi phạm tính duy nhất (Username, Email, CCCD, SĐT) |
| **Description** | Kiểm tra hệ thống từ chối tạo tài khoản khi một trong các trường định danh duy nhất bị trùng lặp với tài khoản đã có trong hệ thống (`US-ACC-03`, `AC-07`). |
| **Related Use case** | `UC-05` Tạo tài khoản |
| **Input Data** | Fixture đã có `sales_lead` và một tài khoản tương đương `TC-ACC-02` (`citizenId = "025095001234"`, `phoneNumber = "0987654321"`). Tạo tài khoản mới lần lượt trùng `userName`, `email`, `citizenId`, `phoneNumber`. |
| **Expected Output** | `409 DUPLICATE_FIELD` với `fields` chứa tên trường bị trùng và mã `DUPLICATE`; không tạo tài khoản hoặc audit thành công. |
| **Test steps** | 1. Với từng Ca 3a–3d, bắt đầu từ payload hợp lệ riêng và chỉ thay trường đang kiểm tra.<br>2. Gửi yêu cầu tạo tài khoản.<br>3. Kiểm tra mã lỗi, tên trường bị trùng và xác nhận không có tài khoản mới trong DB. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-ACC-09** |
| **Test case name** | Từ chối tạo tài khoản thiếu trường bắt buộc hoặc sai định dạng (`AC-07`) |
| **Related Use case** | `UC-05` Tạo tài khoản |
| **Input Data** | Từ body `TC-ACC-02`, dùng định danh mới cho mỗi ca: (a) bỏ lần lượt `userName`, `fullName`, `email`, `phoneNumber`, `citizenId`, `password`; (b) email `abc`, `test@`, `@translog.vn`; (c) CCCD 6/14 ký tự hoặc chứa chữ; (d) điện thoại 9/12 ký tự hoặc chứa chữ; (e) `userName` rỗng, 101 ký tự, chứa khoảng trắng hoặc `@`. Đối chứng `abc`, `hoang.nam`, `1912345678` và email `user.test@domain.vn` là hợp lệ nếu không trùng. |
| **Expected Output** | Mỗi biến thể không hợp lệ trả `400 INVALID_INPUT` với `fields` chỉ rõ trường; không tạo tài khoản, gán vai trò, audit thành công hay phiên. Các đối chứng hợp lệ trả `201` nếu định danh duy nhất, gồm email ngoài domain doanh nghiệp. |
| **Test steps** | Gửi riêng từng payload qua API và form; đối chiếu mã lỗi, trường báo lỗi, số bản ghi tài khoản/vai trò/audit trước và sau mỗi lần. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-ACC-10** |
| **Test case name** | Từ chối tạo tài khoản với mật khẩu khởi tạo yếu (`AC-07`, `AC-21`) |
| **Related Use case** | `UC-05` Tạo tài khoản |
| **Input Data** | Từ body hợp lệ của `TC-ACC-02`, dùng định danh mới mỗi ca; thay `password` lần lượt bằng `"Aa12345"` (7 ký tự), `"matkhau123"` (thiếu hoa), `"MATKHAU123"` (thiếu thường), `"MatKhauABC"` (thiếu số). |
| **Expected Output** | Mỗi ca trả lỗi validation `400 Bad Request` chỉ rõ điều kiện vi phạm; không tạo tài khoản, không gán vai trò, không bật cờ đổi mật khẩu, không tạo phiên hoặc audit thành công. |
| **Test steps** | Gửi từng ca qua API và form; đối chiếu số bản ghi tài khoản/vai trò/audit trước–sau mỗi lần. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-ACC-04** |
| **Test case name** | Ngăn chặn tạo tài khoản Admin hoặc gán vai trò `ADMIN` qua phân hệ US |
| **Description** | Kiểm tra Admin ban đầu từ seed và ranh giới không cho tạo/quản lý Admin khác hoặc gán/gỡ vai trò `ADMIN` qua US (`US-ADMIN-01`, `AC-18`). |
| **Related Use case** | `UC-05` Tạo tài khoản |
| **Input Data** | Admin bootstrap; thử gửi thêm trường `roles:["ADMIN"]` trong body tạo (không thuộc contract), gán/gỡ `ADMIN` qua `PUT /api/users/{id}/roles`, khóa/reset Admin bootstrap. Kiểm tra tài khoản mới không nhận vai trò qua trường ngoài hợp đồng. |
| **Expected Output** | Admin bootstrap có mật khẩu băm, đăng nhập và tự đổi mật khẩu được. `POST /api/users` không nhận `roles` theo hợp đồng: trường thừa không cấp `ADMIN`, tài khoản vẫn là thường nếu body hợp lệ; API gán `ADMIN` trả `403 TARGET_NOT_ALLOWED`. Khóa/reset Admin bootstrap cũng trả `403 TARGET_NOT_ALLOWED`, không đổi DB/phiên/audit thành công. UI không cho thao tác trên dòng Admin. |
| **Test steps** | 1. Kiểm tra Admin seed và đăng nhập.<br>2. Gửi riêng từng thao tác trái quy tắc bằng phiên Admin, đối chiếu lỗi và DB/audit không đổi.<br>3. Kiểm tra Admin ban đầu vẫn tự đổi mật khẩu qua UC-03. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-ACC-05** |
| **Test case name** | Khóa tài khoản thường (`UC-07`) kèm lý do và thu hồi phiên làm việc tức thì |
| **Description** | Kiểm tra Admin khóa tài khoản nhân viên đang hoạt động, yêu cầu bắt buộc nhập lý do, hệ thống chuyển trạng thái sang `Locked` và thu hồi tức thì toàn bộ phiên làm việc đang chạy (`US-ACC-02`, `US-PERM-01`, `US-AUDIT-01`, `AC-11`). |
| **Related Use case** | `UC-07` Khóa và mở khóa tài khoản |
| **Input Data** | Tài khoản `ops_staff` đang `Active` và có phiên; lần (a) Admin gửi khóa với `reason` rỗng, lần (b) gửi `reason = "Nghi vấn vi phạm chính sách bảo mật thông tin vận tải"`. |
| **Expected Output** | (a) `400 INVALID_INPUT`, `fields.reason=REQUIRED`, DB/phiên/audit không đổi. (b) `204`, trạng thái `Locked`, mọi phiên cũ bị thu hồi; request kế tiếp bằng cookie cũ `401 SESSION_INVALID`. Audit `USER_LOCK` lưu lý do, người thao tác, thời điểm. |
| **Test steps** | 1. Ghi trạng thái DB và giữ cookie phiên của `ops_staff`.<br>2. Thử khóa không lý do; đối chiếu DB/phiên/audit.<br>3. Khóa với lý do hợp lệ; dùng cùng cookie gọi API bảo vệ ngay.<br>4. Kiểm tra audit và giữ cookie cũ cho `TC-ACC-06`. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-ACC-06** |
| **Test case name** | Mở khóa tài khoản thường đang `Locked` (`UC-07`) |
| **Description** | Kiểm tra Admin mở khóa tài khoản đang bị khóa; tài khoản chuyển về `Active` và cho phép đăng nhập mới, nhưng không phục hồi lại các phiên làm việc cũ đã bị hủy (`US-ACC-02`, `US-PERM-01`, `AC-11`). |
| **Related Use case** | `UC-07` Khóa và mở khóa tài khoản |
| **Input Data** | Tài khoản `ops_staff` đã khóa ở `TC-ACC-05` và cookie cũ đã bị thu hồi; Admin thực hiện mở khóa. Có thể dựng fixture tương đương để chạy độc lập. |
| **Expected Output** | Mở khóa trả `204`, trạng thái thành `Active`, có audit `USER_UNLOCK`; cookie từ trước lúc khóa vẫn `401 SESSION_INVALID`; đăng nhập mới thành công. Lý do mở khóa là tùy chọn, tối đa 500 ký tự nếu có, theo quyết định đã chốt ngày 13/11/2026 trong T03.3. |
| **Test steps** | 1. Admin mở khóa `ops_staff` và kiểm tra DB/audit.<br>2. Dùng lại cookie đã giữ từ trước khi khóa gọi API bảo vệ, kiểm tra `401`.<br>3. Đăng nhập mới bằng `"ops_staff"` / `"DungTran@123"`, kiểm tra thành công và có phiên mới. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-ACC-07** |
| **Test case name** | Admin đặt lại mật khẩu (Reset Password) cho tài khoản thường (`UC-08`) |
| **Description** | Kiểm tra Admin cấp mật khẩu tạm mới cho người dùng; hệ thống băm mật khẩu, bật cờ bắt buộc đổi mật khẩu, thu hồi toàn bộ phiên cũ và ghi nhật ký (`US-PWD-01`, `US-PWD-03`, `US-PWD-04`, `AC-10`). |
| **Related Use case** | `UC-08` Đặt lại mật khẩu |
| **Input Data** | Tài khoản `sales_lead` đang `Active`; `POST /api/users/{id}/reset-password` body `{newPassword:"ResetMatKhau@2026"}`. |
| **Expected Output** | `204`; mật khẩu tạm được băm, `requiresPasswordChange=true`, mọi cookie cũ bị thu hồi; mật khẩu cũ bị từ chối; audit `USER_RESET_PASSWORD` không chứa bí mật; đăng nhập bằng mật khẩu tạm vào phiên hạn chế. Không có email khôi phục tự động trong luồng US. |
| **Test steps** | 1. Giữ cookie cũ, trạng thái DB và audit của `sales_lead`.<br>2. Admin reset với body `{newPassword:"ResetMatKhau@2026"}`.<br>3. Xác nhận cookie cũ `401`, mật khẩu cũ bị từ chối, mật khẩu tạm cho phiên hạn chế.<br>4. Kiểm tra audit không lộ bí mật; US hiện không có luồng email khôi phục. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-ACC-08** |
| **Test case name** | Admin reset mật khẩu cho tài khoản đang `Locked` (Đồng thời mở khóa sang `Active`) |
| **Description** | Kiểm tra nghiệp vụ đặc biệt đã chốt: Khi Admin reset mật khẩu cho một tài khoản đang `Locked`, hệ thống đồng thời mở khóa tài khoản sang `Active`, thu hồi phiên cũ và bật cờ đổi mật khẩu (`US-PWD-03`, quyết định ngày 30/10/2026, `AC-10`). |
| **Related Use case** | `UC-08` Đặt lại mật khẩu |
| **Input Data** | Tài khoản `locked_user` đang `Locked`; reset body `{newPassword:"MoKhoaVaReset@2026"}`. |
| **Expected Output** | UI cảnh báo reset đồng thời mở khóa; khi xác nhận API trả `204`, DB chuyển `Active`, `requiresPasswordChange=true`, thu hồi mọi phiên cũ; audit `USER_RESET_PASSWORD` ghi trạng thái trước/sau, không lộ bí mật. |
| **Test steps** | 1. Admin tìm dòng `locked_user` (đang `Locked`) trong danh sách tài khoản.<br>2. Chọn nút "Đặt lại mật khẩu" trên dòng đó.<br>3. Quan sát cảnh báo về việc đồng thời mở khóa tài khoản.<br>4. Nhập mật khẩu tạm và nhấn Xác nhận.<br>5. Kiểm tra trạng thái tài khoản chuyển thành `Active`.<br>6. Đăng nhập thử với mật khẩu tạm -> Đăng nhập thành công và yêu cầu đổi mật khẩu. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-ACC-11** |
| **Test case name** | Từ chối reset với mật khẩu tạm yếu (`AC-21`) |
| **Related Use case** | `UC-08` Đặt lại mật khẩu |
| **Input Data** | Tài khoản `locked_user` và phiên/trạng thái trước reset; Admin thử riêng từng `newPassword`: `"Aa12345"`, `"matkhau123"`, `"MATKHAU123"`, `"MatKhauABC"`. |
| **Expected Output** | Mỗi ca trả `400 Bad Request`; mật khẩu cũ, cờ `require_password_change`, trạng thái `Locked`, phiên và audit giữ nguyên; không có email khôi phục tự động. |
| **Test steps** | Với mỗi ca, dựng lại fixture `Locked`, gửi reset và so sánh DB/phiên/audit trước–sau; mật khẩu cũ vẫn giữ hiệu lực xác thực sau khi mở khóa bằng một fixture riêng. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-ACC-12** |
| **Test case name** | Reset lỗi phải hoàn tác toàn bộ thay đổi (`AC-10`) |
| **Related Use case** | `UC-08` Đặt lại mật khẩu |
| **Input Data** | Tài khoản `locked_user`, mật khẩu tạm hợp lệ `"MoKhoaVaReset@2026"`; trong môi trường kiểm thử, gây lỗi có kiểm soát ở bước lưu reset trước khi giao dịch hoàn tất. |
| **Expected Output** | Yêu cầu báo lỗi; hash mật khẩu, `require_password_change`, trạng thái `Locked`, phiên hợp lệ và audit đều giống trước yêu cầu; không gửi email tự động. Không có trạng thái reset/mở khóa từng phần. |
| **Test steps** | Chụp DB/phiên/audit trước; bật điểm gây lỗi có kiểm soát của test harness; gửi reset; so sánh toàn bộ trạng thái sau lỗi, rồi tắt điểm gây lỗi và dọn fixture. Luồng US không có outbox/email khôi phục. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-ACC-13** |
| **Test case name** | US không cho sửa thông tin tài khoản (`AC-22`) |
| **Related Use case** | `UC-04` Xem tài khoản; ranh giới `US-ACC-02` |
| **Input Data** | Admin mở chi tiết tài khoản thường `sales_lead`; thử thay `fullName`, `email`, `phoneNumber` bằng `PUT/PATCH /api/users/{id}`. Đây là các route không được ánh xạ trong T03.3. |
| **Expected Output** | UI không có thao tác sửa thông tin tài khoản; API của US không xử lý cập nhật (`404` hoặc `405` theo hợp đồng), dữ liệu định danh và audit giữ nguyên. Các thao tác khóa/mở/reset vẫn là luồng riêng. |
| **Test steps** | 1. Ghi lại thông tin tài khoản trong DB.<br>2. Kiểm tra UI không có lệnh sửa.<br>3. Gửi trực tiếp `PUT/PATCH /api/users/{id}` bằng Admin.<br>4. Xác nhận route không xử lý cập nhật và DB/audit không đổi. |

---

## NHÓM 3: QUẢN LÝ VAI TRÒ VÀ CẤU HÌNH PHÂN QUYỀN (ROLES & PERMISSIONS)

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-ROLE-01** |
| **Test case name** | Xem danh mục vai trò hệ thống và danh sách quyền chi tiết (`UC-09`) |
| **Description** | Kiểm tra hiển thị đầy đủ 6 vai trò nền tảng (`ADMIN`, `SALES`, `OPERATIONS`, `ACCOUNTING`, `LEGAL`, `BOD`) và các vai trò tùy biến kèm theo danh sách quyền trực thuộc (`US-ROLE-01`, `AC-12`). |
| **Related Use case** | `UC-09` Xem danh mục vai trò |
| **Input Data** | Phiên đăng nhập Admin có quyền `ROLE_VIEW`. |
| **Expected Output** | 1. Hệ thống trả về HTTP `200 OK`.<br>2. Danh sách vai trò hiển thị đủ 6 vai trò gốc và mô tả.<br>3. Khi chọn một vai trò cụ thể, danh sách các quyền chức năng gắn với vai trò đó được liệt kê chính xác theo ma trận T02. |
| **Test steps** | Đăng nhập bằng tài khoản có `ROLE_VIEW`, mở màn hình vai trò và `GET /api/roles`; đối chiếu 6 vai trò gốc, chọn `SALES`, gọi `GET /api/roles/{id}` và so quyền với ma trận T02. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-ROLE-02** |
| **Test case name** | Tạo vai trò tùy biến mới thành công (`UC-13`) |
| **Description** | Kiểm tra Admin tạo thêm một vai trò mới với mã duy nhất, tên và mô tả hợp lệ (`US-ROLE-01`, `US-AUDIT-01`, `AC-12`, `AC-16`). |
| **Related Use case** | `UC-13` Tạo vai trò mới |
| **Input Data** | `POST /api/roles` body `{code:"CUSTOMS_BROKER",name:"Nhân viên Khai báo Hải quan",description:"Phụ trách thông quan"}`. |
| **Expected Output** | 1. Hệ thống tạo vai trò thành công, trả về HTTP `201 Created`.<br>2. Vai trò mới xuất hiện trong danh mục vai trò hệ thống (ban đầu chưa có quyền).<br>3. Ghi 01 bản ghi Audit Log về sự kiện tạo vai trò mới. |
| **Test steps** | Mở màn hình vai trò, nhập `code`, `name`, `description`, lưu; kiểm tra `201`, danh sách vai trò và audit `ROLE_CREATE`. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-ROLE-03** |
| **Test case name** | Cập nhật thông tin vai trò (`UC-14`) và kiểm tra tính bất biến của Mã vai trò |
| **Description** | Kiểm tra cho phép chỉnh sửa Tên vai trò và Mô tả; không cho phép sửa Mã định danh vai trò (`roleCode`) (`US-ROLE-01`, `AC-12`). |
| **Related Use case** | `UC-14` Cập nhật thông tin vai trò |
| **Input Data** | `PUT /api/roles/{id}` body `{name:"Chuyên viên Khai báo Hải quan & C/O",description:"Mô tả cập nhật 2026"}`; thử thêm `code:"NEW_BROKER"` ngoài contract trong ca riêng. |
| **Expected Output** | `200` với `name`, `description` mới; `code` bất biến trong DB/response; audit `ROLE_UPDATE` có Before/After tên và mô tả. |
| **Test steps** | 1. Chọn vai trò `"CUSTOMS_BROKER"` -> Nhấn "Chỉnh sửa".<br>2. Thay đổi Tên vai trò và Mô tả.<br>3. Nhấn "Lưu thay đổi".<br>4. Xác nhận dữ liệu hiển thị cập nhật và mã vai trò không đổi. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-ROLE-04** |
| **Test case name** | Gán và gỡ vai trò cho người dùng thường (`UC-11`) |
| **Description** | Kiểm tra gán thêm vai trò hoặc gỡ vai trò đối với tài khoản nhân viên; kiểm tra hệ thống cập nhật tức thì quyền hạn ở request tiếp theo (`US-ROLE-01`, `US-ROLE-02`, `US-PERM-01`, `AC-13`). |
| **Related Use case** | `UC-11` Gán và gỡ vai trò cho người dùng |
| **Input Data** | Fixture độc lập: `no_role_user` đang đăng nhập; Admin tạo vai trò thử `QA_ROLE_VIEW` và cấp cho vai trò này đúng quyền `ROLE_VIEW`. Gán lần lượt `SALES` và `QA_ROLE_VIEW` cho tài khoản, sau đó gỡ riêng `QA_ROLE_VIEW`. |
| **Expected Output** | Trước khi gán, `GET /api/roles` bị `403`. Sau khi gán hai vai trò, danh sách vai trò là `[SALES, QA_ROLE_VIEW]`; quyền hiệu lực là hợp hai tập quyền và request kế tiếp `GET /api/roles` được phép. Ngay sau khi gỡ `QA_ROLE_VIEW`, tài khoản vẫn có `SALES` nhưng request kế tiếp tới cùng endpoint bị `403`, không cần đăng nhập lại. Audit ghi cả lần gán và gỡ với giá trị trước/sau. |
| **Test steps** | 1. Chuẩn bị vai trò `QA_ROLE_VIEW` trong fixture và giữ nguyên phiên của `no_role_user`.<br>2. Gọi `GET /api/roles` trước khi gán để thấy `403`.<br>3. Admin gán `SALES` và `QA_ROLE_VIEW`; dùng cùng phiên gọi lại để thấy thành công.<br>4. Admin gỡ `QA_ROLE_VIEW`; gọi lại bằng cùng phiên để thấy `403`, kiểm tra `SALES` còn gán và audit đủ hai thay đổi.<br>5. Dọn vai trò/fixture sau test. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-ROLE-05** |
| **Test case name** | Cấu hình cấp / thu hồi quyền chức năng cho một vai trò (`UC-10`) |
| **Description** | Kiểm tra Admin thêm hoặc bớt danh mục quyền chức năng của một vai trò; kiểm tra hiệu lực áp dụng tức thì cho tất cả người dùng đang nắm giữ vai trò đó (`US-PERM-01`, `AC-14`). |
| **Related Use case** | `UC-10` Cấu hình quyền cho vai trò |
| **Input Data** | Fixture độc lập: vai trò thử `QA_ROLE_VIEW` ban đầu không có quyền `ROLE_VIEW`; `no_role_user` chỉ giữ vai trò này và đang đăng nhập. Admin cấp `ROLE_VIEW` cho vai trò, sau đó thu hồi chính `ROLE_VIEW`. |
| **Expected Output** | Cùng cookie `no_role_user`: `GET /api/roles` trả `403 FORBIDDEN` trước khi cấp, `200` ngay sau khi cấp, `403 FORBIDDEN` ngay sau khi thu hồi. Không cần đăng nhập lại. Audit `PERM_ASSIGN` có `before/after` là tập mã quyền đúng; quyền cuối cùng về fixture ban đầu. |
| **Test steps** | 1. Dùng phiên hiện có gọi `GET /api/roles` và ghi `403`.<br>2. Admin cấp `ROLE_VIEW` cho `QA_ROLE_VIEW`, xác nhận lưu; gọi lại bằng cùng phiên và kiểm tra được phép.<br>3. Admin thu hồi `ROLE_VIEW` khỏi cùng vai trò; gọi lần nữa bằng cùng phiên và kiểm tra `403`.<br>4. So sánh DB/audit trước–sau từng bước, dọn fixture. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-ROLE-06** |
| **Test case name** | Ngăn chặn thu hồi quyền quản trị tối cao của Admin ban đầu (`UC-10`) |
| **Description** | Kiểm tra hệ thống từ chối các thao tác cấu hình quyền làm mất khả năng quản trị tài khoản và phân quyền của Admin ban đầu (`US-ADMIN-01`, `AC-14`, `AC-18`). |
| **Related Use case** | `UC-10` Cấu hình quyền cho vai trò |
| **Input Data** | Chọn vai trò `"ADMIN"` -> Cố tình thu hồi các quyền cốt lõi: `USER_VIEW`, `USER_CREATE`, `PERM_ASSIGN`, `ROLE_ASSIGN`. |
| **Expected Output** | `403 TARGET_NOT_ALLOWED`; tập quyền `ADMIN`, DB và audit không đổi. UI không cho chỉnh vai trò `ADMIN`. |
| **Test steps** | 1. Chọn vai trò `ADMIN` trên UI, xác nhận chỉ có "Xem chi tiết", không có nút cấu hình/chỉnh sửa.<br>2. Bằng phiên Admin thử trực tiếp `PUT /api/roles/{adminRoleId}/permissions` với tập quyền bỏ `PERM_ASSIGN` và `USER_CREATE`.<br>3. Đối chiếu `403 TARGET_NOT_ALLOWED`, tập quyền `ADMIN` và số bản ghi audit trước/sau không đổi. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-ROLE-07** |
| **Test case name** | Phân biệt body thiếu, `null` và mảng rỗng khi thay vai trò/quyền |
| **Related Use case** | `UC-10`, `UC-11`; `AC-13`, `AC-14`, `AC-21` |
| **Input Data** | Trên DB thử riêng, tài khoản thường đã có vai trò thử và vai trò thử đã có `ROLE_VIEW`. Gửi lần lượt `{}`, `{"roles":null}`, `{"roles":[null]}`, rồi `{"roles":[]}` tới `PUT /api/users/{id}/roles`; lặp tương tự với `permissions` ở `PUT /api/roles/{id}/permissions`. Dùng tài khoản quản trị đủ `ROLE_ASSIGN`/`PERM_ASSIGN`. |
| **Expected Output** | Ba body đầu mỗi nhóm trả `400 INVALID_INPUT` với `fields.roles` hoặc `fields.permissions`; tập đang gán và số bản ghi audit không đổi. Body `[]` trả `204`, xóa tập được phép thao tác và ghi audit trước/sau đúng; quyền của người đang đăng nhập đổi ở request kế tiếp. Không chạm `ADMIN`. |
| **Test steps** | 1. Ghi tập vai trò/quyền, audit và cookie trước ca.<br>2. Gửi riêng từng body lỗi, so HTTP, `fields`, DB/audit sau từng lần.<br>3. Gửi `[]`, đối chiếu DB/audit và gọi API bảo vệ bằng cookie cũ.<br>4. Tạo lại fixture khi chuyển từ nhóm vai trò sang nhóm quyền. |

---

## NHÓM 4: KIỂM SOÁT PHÂN QUYỀN THỰC THI (AUTHORIZATION & RBAC ENFORCEMENT)

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-SEC-01** |
| **Test case name** | Gọi API yêu cầu xác thực khi chưa đăng nhập / không gửi cookie |
| **Description** | Kiểm tra guard phiên từ chối request không có cookie hợp lệ (`US-AUTH-02`, `AC-05`). |
| **Related Use case** | Toàn bộ các API được bảo vệ (Protected Endpoints) |
| **Input Data** | `GET /api/users` hoặc `GET /api/roles` không gửi cookie `httthd.session`; lặp với cookie giả mạo và cookie đã thu hồi. |
| **Expected Output** | `401 SESSION_INVALID` tại guard phiên; không trả dữ liệu nội bộ, DB/audit nghiệp vụ không đổi. |
| **Test steps** | Gửi từng request trực tiếp không cookie, cookie giả mạo, cookie bị thu hồi; đối chiếu HTTP, body và DB/audit. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-SEC-02** |
| **Test case name** | Gọi API khi đã đăng nhập nhưng thiếu quyền chức năng (`403 Forbidden`) |
| **Description** | Kiểm tra cơ chế kiểm tra quyền từ chối người dùng hợp lệ nếu vai trò của họ không sở hữu quyền thực hiện API đó (`US-AUTH-02`, `AC-06`, `AC-08`). |
| **Related Use case** | `UC-05` Tạo tài khoản / `UC-10` Cấu hình quyền |
| **Input Data** | Phiên hợp lệ của `sales_lead` (chỉ có `SALES`); lần lượt gửi payload hợp lệ tới các thao tác tạo, reset, khóa/mở khóa tài khoản thường (`USER_CREATE`, `USER_RESET_PASSWORD`, `USER_LOCK`) và tạo vai trò (`ROLE_MANAGE`). Đối chứng: Admin gửi cùng các yêu cầu với fixture độc lập. |
| **Expected Output** | Mỗi thao tác của `sales_lead` nhận `403 Forbidden`, không đổi dữ liệu/phiên/audit thành công. Admin thực hiện được cùng các thao tác với tài khoản thường, có audit tương ứng. Mã lỗi phản ánh thiếu quyền theo hợp đồng API đã chốt. |
| **Test steps** | 1. Chuẩn bị dữ liệu hợp lệ riêng cho từng thao tác.<br>2. Gửi từng request bằng phiên `sales_lead`, kiểm tra `403` và trạng thái không đổi.<br>3. Gửi cùng thao tác bằng `sysadmin`, kiểm tra kết quả thành công và audit.<br>4. Dọn fixture giữa các ca để không gây ảnh hưởng chéo. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-SEC-03** |
| **Test case name** | Tổng hợp quyền hiệu lực cho tài khoản có nhiều vai trò (Hợp các quyền) |
| **Description** | Kiểm tra tài khoản được gán nhiều vai trò sẽ sở hữu tập quyền là hợp (Union) của tất cả các quyền thuộc các vai trò đó (`US-ROLE-02`, `AC-13`). |
| **Related Use case** | `UC-11` Gán vai trò / Các luồng nghiệp vụ |
| **Input Data** | Tài khoản `multi_role_user` có `SALES` (`CONTRACT_CREATE`) và `OPERATIONS` (`VOLUME_INPUT`), không có `ACCOUNTING` (`PAYMENT_CREATE`); dùng fixture hồ sơ hợp lệ và endpoint bảo vệ tương ứng khi các phân hệ tích hợp sẵn sàng. |
| **Expected Output** | Tập quyền hiệu lực chứa `CONTRACT_CREATE` và `VOLUME_INPUT`, không chứa `PAYMENT_CREATE`, đúng ma trận T02. Khi endpoint tích hợp sẵn: request hợp lệ cho hai quyền đầu được phép; request yêu cầu `PAYMENT_CREATE` bị `403` và không đổi dữ liệu. Điều kiện phụ trách hồ sơ được thỏa riêng trong fixture để không che kết quả RBAC. |
| **Test steps** | 1. Kiểm tra quyền hiệu lực của `multi_role_user`.<br>2. Khi có endpoint tích hợp, gửi từng request tương ứng với `CONTRACT_CREATE`, `VOLUME_INPUT`, `PAYMENT_CREATE` và đối chiếu trạng thái/DB.<br>3. Ghi nhận chưa chạy nếu endpoint của phân hệ khác chưa được bàn giao; không báo ca đạt chỉ từ ma trận tĩnh. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-SEC-04** |
| **Test case name** | Phiên hạn chế (`require_password_change = true`) cố tình gọi API nghiệp vụ |
| **Description** | Kiểm tra người dùng chưa hoàn thành việc đổi mật khẩu lần đầu không thể gọi các API chức năng khác kể cả khi đã đăng nhập (`US-PWD-03`, `AC-19`). |
| **Related Use case** | `UC-01` Đăng nhập / Toàn bộ API nghiệp vụ |
| **Input Data** | Cookie `httthd.session` của `newbie_user` đang `kind:"restricted"`; gọi `GET /api/users` và `GET /api/roles`. |
| **Expected Output** | Cả hai trả `403 SESSION_RESTRICTED`; không đọc/ghi dữ liệu quản lý. `GET /api/auth/session`, `POST /api/auth/change-password` và logout vẫn dùng được. API ngoài US cần kiểm thử riêng sau khi ranh giới bảo vệ được chốt. |
| **Test steps** | Đăng nhập `newbie_user`; giữ cùng cookie để gọi hai API US được bảo vệ, session, đổi mật khẩu và logout trên fixture riêng; đối chiếu HTTP/body/DB. |

---

## NHÓM 5: NHẬT KÝ KIỂM TOÁN VÀ TRUY VẾT (AUDIT LOGGING)

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-AUD-01** |
| **Test case name** | Tra cứu nhật ký kiểm toán (`UC-12`) và xác minh tính bảo mật thông tin |
| **Description** | Kiểm tra Admin có thể lọc và xem lịch sử biến động dữ liệu; kiểm tra dữ liệu nhật ký không chứa mật khẩu rõ, mật khẩu tạm, hash hay token bí mật (`US-AUDIT-01`, `AC-16`, `AC-17`). |
| **Related Use case** | `UC-12` Tra cứu nhật ký |
| **Input Data** | - Phiên đăng nhập Admin có quyền `AUDIT_VIEW`.<br>- Lọc nhật ký các hành động: `USER_CREATE`, `USER_RESET_PASSWORD`, `USER_LOCK`, `PERM_ASSIGN`. |
| **Expected Output** | `GET /api/audit` trả `200 {items,page,pageSize,totalCount}`; item gồm `id,occurredAtUtc,action,actorAccountId,actorUserName,targetType,targetId,targetAccountId,targetUserName,before,after,reason`. Không kỳ vọng `ipAddress` hay `changes` vì API hiện không trả các trường đó. `USER_CREATE`/`USER_RESET_PASSWORD` không có mật khẩu, hash hoặc token trong audit. Không có API US sửa/xóa audit. |
| **Test steps** | 1. Đăng nhập bằng tài khoản có `AUDIT_VIEW`.<br>2. Gọi trực tiếp `GET /api/audit?action=USER_RESET_PASSWORD` và bộ lọc actor/target/time; frontend hiện chưa có màn audit riêng.<br>3. Đối chiếu bản ghi `before/after` với DB và kiểm tra không lộ bí mật.<br>4. Thử bằng phiên thiếu `AUDIT_VIEW`, chờ `403 FORBIDDEN`. |

---

# PHẦN 4: PHIÊN GHI NHỚ VÀ PHIÊN HẠN CHẾ (AC-23–AC-26)

Mỗi ca dùng DB PostgreSQL kiểm thử riêng, `TimeProvider` điều khiển được cho mốc thời gian và hai cookie jar độc lập A/B. `POST` phải gửi Origin hợp lệ; response không được đưa giá trị cookie vào log. Sau ca, xóa DB hoặc rollback toàn bộ fixture, gồm tài khoản, vai trò, phiên và audit. Test đóng/mở trình duyệt cần chạy thủ công với profile tạm; test HTTP chỉ xác nhận thuộc tính cookie và hết hạn phía server, không thay thế quan sát trình duyệt.

| Case | Input và thao tác | HTTP/UI/DB/audit mong đợi | Cách chạy |
| --- | --- | --- | --- |
| `TC-SESSION-01` (`AC-23`) | Tài khoản phiên thường; login với `rememberSession:false`. Lưu `Set-Cookie`, đóng và mở lại profile trình duyệt; trong test service gọi session ngay trước/sau `t0+8h`. | Cookie không có `Expires`/`Max-Age`; trình duyệt mới không tự gửi lại cookie. Khi trình duyệt còn mở, trước 8h `GET /api/auth/session` trả `200`, từ mốc 8h trả `401 SESSION_INVALID`; DB `ExpiresAtUtc=t0+8h`; không có audit thay đổi nghiệp vụ do request bị từ chối. | Tự động: `AuthPostgresIntegrationTests`, `AuthEndpointTests`; thủ công: đóng/mở profile tạm. |
| `TC-SESSION-02` (`AC-24`) | Phiên thường; login với `rememberSession:true`; đóng/mở profile trước 7 ngày; kiểm tra trước/sau `t0+7d` bằng đồng hồ test. | Cookie `HttpOnly`, `SameSite=Lax`, `Path=/api`, có `Expires`/`Max-Age`; profile mở lại còn phiên trước hạn. Trước 7 ngày `200`, từ mốc 7 ngày `401 SESSION_INVALID` kể cả khi đã gọi API giữa kỳ; DB có hạn tuyệt đối `t0+7d`. | Tự động: auth integration/endpoint; thủ công: profile tạm. |
| `TC-SESSION-03` (`AC-25`) | Hai phiên A/B ghi nhớ của một tài khoản; logout A, rồi login lại; trên fixture độc lập lần lượt tự đổi mật khẩu, Admin reset, Admin khóa, Admin mở khóa. Giữ nguyên cookie trước mỗi thao tác. | Logout `204` chỉ thu hồi A, B vẫn `200`; đổi/reset/khóa thu hồi mọi phiên cũ, request tiếp theo `401 SESSION_INVALID`; mở khóa không hồi sinh cookie cũ; audit đúng hành động và không chứa bí mật. Kiểm tra DB phiên, tài khoản và audit sau từng bước. | Tự động: auth/account integration; thủ công: UI hai profile. |
| `TC-SESSION-04` (`AC-26`) | Tài khoản mới `requiresPasswordChange=true`; login bằng mật khẩu tạm với `rememberSession:true`, đóng/mở profile tạm, gọi API US bảo vệ; đổi mật khẩu và login mới với `rememberSession:false`. | Response đầu `kind:"restricted", permissions:[]`; cookie vẫn là phiên trình duyệt, không có `Expires`/`Max-Age`; DB `Remembered=false`, hạn 30 phút theo cấu hình hiện hành. API US trả `403 SESSION_RESTRICTED`; sau đổi mật khẩu cookie cũ `401`, login mới là phiên thường không ghi nhớ trừ khi chọn lại. Audit đổi mật khẩu không chứa bí mật. | Tự động: auth integration/endpoint; thủ công: profile tạm. |

# PHẦN 5: MA TRẬN TRUY VẾT TEST CASE VỚI TIÊU CHÍ NGHIỆM THU (TRACEABILITY MATRIX)

Ma trận dưới đây ánh xạ **ca đã viết**, không phải kết quả chạy kiểm thử. `AC-15` và `AC-20` là tiêu chí tích hợp workflow/hồ sơ; cần test của phân hệ tương ứng khi API và dữ liệu assignee/phụ trách được bàn giao, nên chưa đánh dấu bao phủ bởi ca US.

| Tiêu chí nghiệm thu (AC) | Mã quy tắc nghiệp vụ | Test Case ID bao phủ | Kết quả mong đợi tóm tắt |
| :--- | :--- | :--- | :--- |
| **AC-01** | `US-AUTH-01` | `TC-AUTH-01` | Đăng nhập thành công bằng Username, cấp phiên hợp lệ. |
| **AC-02** | `US-ACC-01`, `US-AUTH-01` | `TC-AUTH-02` | Đăng nhập thành công bằng Email (doanh nghiệp / Gmail). |
| **AC-03** | `US-AUTH-01` | `TC-AUTH-03` | Sai định danh hoặc mật khẩu không tạo phiên, không tiết lộ thành phần sai. |
| **AC-04** | `US-AUTH-01`, `US-AUTH-02` | `TC-AUTH-04`, `TC-ACC-05` | Tài khoản khóa không đăng nhập và phiên cũ không vào API bảo vệ. |
| **AC-05** | `US-AUTH-02` | `TC-SEC-01`, `TC-AUTH-08` | Thiếu/không hợp lệ phiên trả `401`, không đổi dữ liệu. |
| **AC-06** | `US-AUTH-02` | `TC-SEC-02` | Có phiên nhưng thiếu quyền trả `403`, không đổi dữ liệu. |
| **AC-07** | `US-ACC-01`, `US-ACC-03`, `US-PWD-05` | `TC-ACC-03`, `TC-ACC-09`, `TC-ACC-10` | Thiếu trường, sai định dạng, trùng định danh hoặc mật khẩu yếu đều bị từ chối; email hợp lệ ngoài Gmail được chấp nhận. |
| **AC-08** | `US-ACC-02`, `US-AUTH-02`, `US-AUDIT-01` | `TC-SEC-02`, `TC-ACC-02`, `TC-ACC-05`–`TC-ACC-08` | Người thiếu quyền bị từ chối; Admin thao tác với tài khoản thường thành công và có audit. |
| **AC-09** | `US-PWD-01`, `US-PWD-02` | `TC-AUTH-06` | Đổi mật khẩu thu hồi phiên cũ, từ chối mật khẩu cũ, nhận mật khẩu mới và không lộ bí mật. |
| **AC-10** | `US-PWD-01`–`US-PWD-05`, `US-AUDIT-01` | `TC-ACC-07`, `TC-ACC-08`, `TC-ACC-12` | Reset Active/Locked, không gửi email tự động; lỗi reset hoàn tác toàn bộ. |
| **AC-11** | `US-ACC-02`, `US-PERM-01`, `US-AUDIT-01` | `TC-ACC-05`, `TC-ACC-06` | Khóa cần lý do và chặn phiên ngay; mở khóa chỉ cho đăng nhập mới. |
| **AC-12** | `US-ROLE-01`, `US-AUDIT-01` | `TC-ROLE-01`–`TC-ROLE-03`, `TC-SEC-02` | Admin xem/tạo/sửa vai trò có audit; người thiếu quyền bị từ chối. |
| **AC-13** | `US-ROLE-01`, `US-ROLE-02`, `US-PERM-01` | `TC-ROLE-04`; `TC-SEC-03` khi tích hợp | Gán hai vai trò rồi gỡ một; quyền chỉ đến từ vai trò đã gỡ mất ở request kế tiếp. |
| **AC-14** | `US-PERM-01` | `TC-ROLE-05` | Cấp rồi thu hồi cùng quyền với người giữ vai trò đang đăng nhập; hiệu lực ở request kế tiếp. |
| **AC-15** | `US-PERM-02` | *Chờ test tích hợp workflow* | Người có `APPROVAL_ACTION` nhưng không phải assignee bước hiện tại không được duyệt; hồ sơ/bước không đổi. |
| **AC-16** | `US-AUDIT-01` | `TC-ACC-02`, `TC-ACC-05`–`TC-ACC-08`, `TC-ROLE-02`–`TC-ROLE-05`, `TC-AUD-01` | Audit lưu người, thời điểm, đối tượng, thay đổi của thao tác tài khoản/vai trò/quyền. |
| **AC-17** | `US-AUDIT-01` | `TC-AUD-01` | Audit mật khẩu không chứa chuỗi rõ, hash hay token. |
| **AC-18** | `US-ADMIN-01` | `TC-ACC-04`, `TC-ROLE-06` | Admin seed đăng nhập/tự đổi mật khẩu được; US không tạo/quản lý Admin khác hoặc gán `ADMIN`. |
| **AC-19** | `US-PWD-03`, `US-PWD-02` | `TC-ACC-02`, `TC-AUTH-05`, `TC-SEC-04` | Tài khoản mới chỉ vào luồng đổi mật khẩu rồi mới dùng chức năng khác. |
| **AC-20** | `US-VIEW-01` | *Chờ test tích hợp hồ sơ* | Admin thấy hồ sơ; người phụ trách chỉ thấy hồ sơ được giao; người khác không thấy danh sách/chi tiết. |
| **AC-21** | `US-PWD-05` | `TC-AUTH-07`, `TC-ACC-10`, `TC-ACC-11` | Từng biến thể mật khẩu yếu bị từ chối; mật khẩu/cờ/trạng thái/phiên giữ nguyên. |
| **AC-22** | `US-ACC-02` | `TC-ACC-13` | UI không có sửa tài khoản và API trực tiếp không cập nhật thông tin. |
| **AC-23** | `US-AUTH-03` | `TC-SESSION-01` | Phiên trình duyệt 8 giờ, đóng/mở không khôi phục. |
| **AC-24** | `US-AUTH-03` | `TC-SESSION-02` | Ghi nhớ 7 ngày tuyệt đối, đóng/mở còn phiên trước hạn. |
| **AC-25** | `US-AUTH-03`, `US-PWD-02` | `TC-SESSION-03` | Logout một phiên; đổi/reset/khóa thu hồi mọi phiên; mở khóa không hồi sinh phiên. |
| **AC-26** | `US-AUTH-03`, `US-PWD-03` | `TC-SESSION-04` | Ghi nhớ không áp dụng cho phiên hạn chế. |

## Nơi lưu kết quả và chủ sở hữu

| Nhóm ca | Tự động / thủ công | Nơi ghi kết quả thực chạy |
| --- | --- | --- |
| `TC-AUTH-*`, `TC-ACC-*`, `TC-ROLE-*`, `TC-SEC-*`, `TC-AUD-*` | HTTP/PostgreSQL tự động và UI thủ công theo từng ca | `tests/backend/HTTTHD.Tests/Identity/`, `src/frontend/src/features/`; `docs/qa/us20-partial-results.md` |
| `TC-SESSION-01`–`04` | HTTP/PostgreSQL tự động; đóng/mở profile thủ công | `AuthPostgresIntegrationTests`, `AuthEndpointTests`; `docs/qa/us20-regression-results.md` |
| `AC-15` | Kiểm thử tích hợp workflow do chủ phân hệ workflow thực hiện | Chưa có kết quả trong US; không đánh dấu pass bằng test quyền đơn thuần |
| `AC-20` | Kiểm thử tích hợp hồ sơ do chủ phân hệ hồ sơ thực hiện | Chưa có kết quả trong US; không đánh dấu pass bằng test quyền đơn thuần |
