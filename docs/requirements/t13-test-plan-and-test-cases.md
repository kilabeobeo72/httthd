# Kế hoạch kiểm thử và Bộ kịch bản Test Case chuẩn (Task T13)

- **Mã công việc:** T13 — Viết test case và chuẩn bị dữ liệu kiểm thử
- **Thuộc US:** US — Quản lý người dùng và phân quyền (US-20)
- **Sprint:** Sprint 2
- **Người thực hiện chính:** TV5
- **Người phối hợp / rà soát:** TV2 (Quy), TV1 (Cường)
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
2. Kiểm tra độ tin cậy và bảo mật của cơ chế xác thực (Authentication), phân quyền (Authorization - RBAC), phiên làm việc (Session/Token) và tính toàn vẹn của dữ liệu nhật ký (Audit Log).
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
- **Phân vùng tương đương (Equivalence Partitioning) & Phân tích giá trị biên (Boundary Value Analysis):** Áp dụng cho độ dài CCCD (12 số), Số điện thoại (10 số), định dạng Email, độ mạnh mật khẩu (>= 8 ký tự, gồm chữ hoa, chữ thường, chữ số).
- **Kiểm thử bảo mật & Phân quyền (Security & Access Control Testing):** Kiểm thử ma trận quyền RBAC, kiểm tra token giả mạo, token hết hạn, token bị thu hồi sau khi đổi mật khẩu/khóa tài khoản, và chặn truy cập trái phép.

## 1.4. Môi trường & Công cụ kiểm thử
- **Hệ thống Backend:** .NET 10 Web API, PostgreSQL 17 database.
- **Công cụ kiểm thử API:** Postman / REST Client / cURL.
- **Công cụ kiểm thử tự động:** xUnit, WebApplicationFactory, FluentAssertions.
- **Công cụ kiểm tra CSDL:** DBeaver / pgAdmin / psql CLI.

## 1.5. Tiêu chí Đạt / Không đạt (Pass / Fail Criteria)
- **Đạt (Pass):** Mã trạng thái HTTP trả về khớp với thiết kế (`200 OK`, `201 Created`, `400 Bad Request`, `401 Unauthorized`, `403 Forbidden`, `404 Not Found`, `409 Conflict`), nội dung dữ liệu trả về và dữ liệu cập nhật trong DB/Audit khớp 100% với kỳ vọng.
- **Không đạt (Fail):** Phát sinh mã lỗi 500 Unhandled Exception, sai mã HTTP, dữ liệu cập nhật thiếu tính toàn vẹn, bảo mật bị lộ (lộ mật khẩu/hash trong API/Audit), hoặc vi phạm quy tắc phân quyền.

---

# PHẦN 2: BỘ DỮ LIỆU KIỂM THỬ CHUẨN (STANDARD TEST DATA SETS)

### Bảng 2.1: Danh sách tài khoản mẫu khởi tạo (Pre-seeded Test Accounts)

| Tên đăng nhập | Email | Mật khẩu mẫu | Trạng thái | Yêu cầu đổi MK (`require_pwd_change`) | Vai trò gán | Mục đích kiểm thử |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `sysadmin` | `admin@translog.vn` | `Admin@123456` | `Active` | `false` | `ADMIN` | Quản trị viên hệ thống có sẵn từ DB seed, có toàn quyền US. |
| `sales_lead` | `ha.nguyen@translog.vn` | `HaNguyen@123` | `Active` | `false` | `SALES` | Tài khoản kinh doanh hoạt động bình thường. |
| `ops_staff` | `dung.tran@translog.vn` | `DungTran@123` | `Active` | `false` | `OPERATION` | Tài khoản khai thác hoạt động bình thường. |
| `acct_user` | `lan.mai@translog.vn` | `LanMai@1234` | `Active` | `false` | `ACCOUNTANT` | Tài khoản kế toán hoạt động bình thường. |
| `legal_user` | `minh.pham@translog.vn` | `MinhPham@123` | `Active` | `false` | `LEGAL` | Tài khoản pháp chế hoạt động bình thường. |
| `locked_user` | `khoa.test@translog.vn` | `KhoaTest@123` | `Locked` | `false` | `SALES` | Tài khoản bị khóa (lý do: *Tạm nghỉ việc*), kiểm tra từ chối đăng nhập & API. |
| `newbie_user` | `tan.le@translog.vn` | `TempPass@123` | `Active` | `true` | `SALES` | Tài khoản mới tạo/vừa reset, bắt buộc phải đổi mật khẩu ở lần đăng nhập tiếp theo. |
| `multi_role_user`| `nam.vu@translog.vn` | `NamVu@12345` | `Active` | `false` | `SALES`, `OPERATION` | Tài khoản được gán nhiều vai trò, kiểm tra hợp quyền. |
| `no_role_user` | `khong.vai@translog.vn` | `KhongVai@123`| `Active` | `false` | *(Trống)* | Tài khoản nội bộ chưa gán vai trò, kiểm tra quyền nền `AUTH_CHANGE_PASSWORD`. |

---

### Bảng 2.2: Dữ liệu kiểm tra hợp lệ và ranh giới (Validation & Boundary Test Data)

| Trường thông tin | Dữ liệu hợp lệ mẫu | Dữ liệu không hợp lệ / Ranh giới mẫu | Quy tắc kiểm tra liên quan |
| :--- | :--- | :--- | :--- |
| **Username** | `hoang.nam`, `staff_01` (chữ, số, dấu chấm/gạch dưới, 3–50 ký tự) | Chứa khoảng trắng (`hoang nam`), ký tự đặc biệt (`hoang@nam`), rỗng `""`, đã tồn tại trong DB | `US-ACC-01`, `US-ACC-03` |
| **Email** | `staff@translog.vn`, `user.test@gmail.com` | `abc`, `test@`, `@translog.vn`, `test@translog`, đã tồn tại trong DB | `US-ACC-01`, `US-ACC-03` |
| **CCCD** | `001098012345` (đúng 12 chữ số) | `001098` (< 12 số), `00109801234567` (> 12 số), `00109801234a` (chứa chữ), đã tồn tại | `US-ACC-01`, `US-ACC-03` |
| **Số điện thoại** | `0912345678` (đúng 10 chữ số, bắt đầu bằng 0) | `091234567` (9 số), `091234567890` (12 số), `091234567a`, `1912345678` (không bắt đầu bằng 0), đã tồn tại | `US-ACC-01`, `US-ACC-03` |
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
| **Input Data** | - `username`: `"sales_lead"`<br>- `password`: `"HaNguyen@123"` |
| **Expected Output** | 1. Hệ thống xác thực thành công, trả về HTTP `200 OK`.<br>2. Trả về access token/phiên làm việc hợp lệ kèm thông tin tài khoản hiện hành (`userId`, `username`, `fullName`, danh sách vai trò `["SALES"]`).<br>3. `requirePasswordChange = false`, chuyển hướng người dùng vào trang chủ/dashboard nghiệp vụ. |
| **Test steps** | 1. Mở trang Đăng nhập hệ thống.<br>2. Nhập Tên đăng nhập: `"sales_lead"`.<br>3. Nhập Mật khẩu: `"HaNguyen@123"`.<br>4. Nhấn nút "Đăng nhập".<br>5. Kiểm tra phản hồi từ hệ thống và giao diện hiển thị. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-AUTH-02** |
| **Test case name** | Đăng nhập thành công bằng Địa chỉ Email hợp lệ |
| **Description** | Kiểm tra người dùng có thể đăng nhập bằng email doanh nghiệp hoặc email cá nhân hợp lệ thay cho username (`US-AUTH-01`, `US-ACC-01`). |
| **Related Use case** | `UC-01` Đăng nhập |
| **Input Data** | - `username`: `"ha.nguyen@translog.vn"`<br>- `password`: `"HaNguyen@123"` |
| **Expected Output** | 1. Hệ thống xác thực thành công, trả về HTTP `200 OK`.<br>2. Cấp phiên làm việc và định danh đúng tài khoản của `ha.nguyen@translog.vn` tương tự như đăng nhập bằng username. |
| **Test steps** | 1. Mở trang Đăng nhập.<br>2. Nhập Email vào ô định danh: `"ha.nguyen@translog.vn"`.<br>3. Nhập Mật khẩu: `"HaNguyen@123"`.<br>4. Nhấn nút "Đăng nhập".<br>5. Kiểm tra kết quả đăng nhập thành công. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-AUTH-03** |
| **Test case name** | Đăng nhập thất bại do sai mật khẩu hoặc định danh không tồn tại |
| **Description** | Kiểm tra hệ thống từ chối đăng nhập khi sai thông tin và hiển thị thông báo lỗi chung, không để lộ thông tin tài khoản có tồn tại hay không (`US-AUTH-01`). |
| **Related Use case** | `UC-01` Đăng nhập |
| **Input Data** | - Ca 3a: `username`: `"sales_lead"`, `password`: `"SaiMatKhau@999"`<br>- Ca 3b: `username`: `"khong_ton_tai"`, `password`: `"Admin@123456"` |
| **Expected Output** | 1. Hệ thống từ chối đăng nhập, trả về HTTP `401 Unauthorized`.<br>2. Không cấp bất kỳ token/phiên làm việc nào.<br>3. Hiển thị thông báo bảo mật chung: *"Tên đăng nhập/email hoặc mật khẩu không chính xác"*. |
| **Test steps** | 1. Mở trang Đăng nhập.<br>2. Nhập thông tin đăng nhập sai theo Ca 3a (hoặc Ca 3b).<br>3. Nhấn "Đăng nhập".<br>4. Quan sát mã phản hồi HTTP và thông báo lỗi trên giao diện. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-AUTH-04** |
| **Test case name** | Đăng nhập thất bại do tài khoản đang bị khóa (`Locked`) |
| **Description** | Kiểm tra hệ thống từ chối đăng nhập dù nhập đúng mật khẩu nếu tài khoản đang ở trạng thái `Locked` (`US-AUTH-01`, `AC-04`). |
| **Related Use case** | `UC-01` Đăng nhập |
| **Input Data** | - `username`: `"locked_user"`<br>- `password`: `"KhoaTest@123"` |
| **Expected Output** | 1. Hệ thống từ chối đăng nhập, trả về HTTP `403 Forbidden` hoặc `401 Unauthorized` (theo mã lỗi `ACCOUNT_LOCKED`).<br>2. Không cấp token phiên làm việc.<br>3. Thông báo hiển thị: *"Tài khoản của bạn đã bị khóa. Vui lòng liên hệ Quản trị viên"*. |
| **Test steps** | 1. Mở trang Đăng nhập.<br>2. Nhập Username của tài khoản đang bị khóa: `"locked_user"`.<br>3. Nhập mật khẩu đúng: `"KhoaTest@123"`.<br>4. Nhấn "Đăng nhập".<br>5. Xác nhận hệ thống chặn đăng nhập và thông báo lý do tài khoản bị khóa. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-AUTH-05** |
| **Test case name** | Đăng nhập tài khoản yêu cầu đổi mật khẩu lần đầu (`require_password_change = true`) |
| **Description** | Kiểm tra tài khoản mới được cấp hoặc vừa được Admin reset mật khẩu chỉ được cấp phiên hạn chế, bắt buộc phải đổi mật khẩu trước khi vào hệ thống (`US-PWD-03`, `AC-03`, `AC-19`). |
| **Related Use case** | `UC-01` Đăng nhập |
| **Input Data** | - `username`: `"newbie_user"`<br>- `password`: `"TempPass@123"` |
| **Expected Output** | 1. Hệ thống xác thực thành công nhưng trả về cờ `requirePasswordChange = true`.<br>2. Token được cấp là phiên làm việc hạn chế (Restricted Session) chỉ có quyền gọi API đổi mật khẩu (`AUTH_CHANGE_PASSWORD`) và đăng xuất.<br>3. Giao diện tự động chuyển hướng người dùng đến màn hình "Bắt buộc đổi mật khẩu lần đầu", không cho phép truy cập Menu khác. |
| **Test steps** | 1. Mở trang Đăng nhập.<br>2. Nhập thông tin tài khoản mới tạo: `"newbie_user"` / `"TempPass@123"`.<br>3. Nhấn "Đăng nhập".<br>4. Kiểm tra dữ liệu token và quan sát hệ thống tự động khóa luồng điều hướng sang màn hình Đổi mật khẩu. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-AUTH-06** |
| **Test case name** | Tự đổi mật khẩu cá nhân thành công và thu hồi toàn bộ phiên làm việc cũ |
| **Description** | Kiểm tra người dùng tự đổi mật khẩu thành công khi nhập đúng mật khẩu hiện tại và mật khẩu mới đạt chuẩn; kiểm tra hiệu lực thu hồi tất cả các phiên làm việc trước đó (`US-PWD-01`, `US-PWD-02`, `US-PWD-05`, `AC-09`, `AC-21`). |
| **Related Use case** | `UC-03` Tự đổi mật khẩu |
| **Input Data** | - Phiên đăng nhập của tài khoản `sales_lead`<br>- `currentPassword`: `"HaNguyen@123"`<br>- `newPassword`: `"HaNguyen@New2026"`<br>- `confirmPassword`: `"HaNguyen@New2026"` |
| **Expected Output** | 1. Hệ thống đổi mật khẩu thành công, trả về HTTP `200 OK`.<br>2. Mật khẩu mới được băm bảo mật (Argon2id/BCrypt) trong DB, cờ `requirePasswordChange` chuyển về `false`.<br>3. Toàn bộ phiên đăng nhập cũ bị thu hồi ngay lập tức (các request cũ dùng token cũ đều nhận `401 Unauthorized`).<br>4. Hệ thống ghi 01 bản ghi Audit Log về sự kiện đổi mật khẩu (không chứa mật khẩu/hash).<br>5. Yêu cầu người dùng đăng nhập lại bằng mật khẩu mới `"HaNguyen@New2026"`. |
| **Test steps** | 1. Đăng nhập tài khoản `sales_lead` trên 2 trình duyệt A và B (mô phỏng 2 phiên song song).<br>2. Tại trình duyệt A, vào chức năng "Đổi mật khẩu".<br>3. Nhập mật khẩu hiện tại và mật khẩu mới đạt chuẩn theo Input Data.<br>4. Nhấn "Xác nhận đổi mật khẩu".<br>5. Quan sát thông báo đổi thành công tại trình duyệt A.<br>6. Chuyển sang trình duyệt B, thực hiện một thao tác bất kỳ (F5 hoặc gọi API) -> Kiểm tra bị đẩy ra màn hình đăng nhập (`401`).<br>7. Đăng nhập lại bằng mật khẩu mới `"HaNguyen@New2026"` thành công. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-AUTH-07** |
| **Test case name** | Đổi mật khẩu thất bại do mật khẩu mới không đạt chuẩn chính sách |
| **Description** | Kiểm tra hệ thống từ chối đổi mật khẩu khi mật khẩu mới dưới 8 ký tự, hoặc thiếu chữ hoa, chữ thường, chữ số (`US-PWD-05`, `AC-09`). |
| **Related Use case** | `UC-03` Tự đổi mật khẩu |
| **Input Data** | - Phiên đăng nhập hợp lệ.<br>- `currentPassword`: `"HaNguyen@123"`<br>- `newPassword`: `"hanguyen123"` (thiếu chữ in hoa)<br>- `confirmPassword`: `"hanguyen123"` |
| **Expected Output** | 1. Hệ thống từ chối cập nhật, trả về HTTP `400 Bad Request`.<br>2. Mật khẩu cũ không thay đổi, các phiên đăng nhập hiện tại không bị thu hồi.<br>3. Hiển thị thông báo lỗi chi tiết: *"Mật khẩu phải có tối thiểu 8 ký tự, bao gồm chữ hoa, chữ thường và chữ số"*. |
| **Test steps** | 1. Vào màn hình Đổi mật khẩu.<br>2. Nhập mật khẩu hiện tại chính xác.<br>3. Nhập mật khẩu mới không đạt chuẩn: `"hanguyen123"`.<br>4. Nhấn "Xác nhận đổi mật khẩu".<br>5. Kiểm tra thông báo lỗi validation và xác nhận mật khẩu cũ vẫn còn hiệu lực. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-AUTH-08** |
| **Test case name** | Đăng xuất người dùng (`UC-02`) và vô hiệu hóa phiên làm việc |
| **Description** | Kiểm tra sau khi người dùng chủ động đăng xuất, token/phiên làm việc đó không thể tái sử dụng để gọi API bảo vệ (`US-AUTH-02`, `AC-05`). |
| **Related Use case** | `UC-02` Đăng xuất |
| **Input Data** | - Access token của tài khoản đang đăng nhập hợp lệ. |
| **Expected Output** | 1. Hệ thống xác nhận đăng xuất thành công, trả về HTTP `200 OK`.<br>2. Token hiện tại bị vô hiệu hóa trong hệ thống/blacklist cache.<br>3. Dùng lại token vừa đăng xuất gửi request đến bất kỳ API nào đều bị từ chối với HTTP `401 Unauthorized`. |
| **Test steps** | 1. Đăng nhập vào hệ thống và lấy Access Token.<br>2. Gửi request `POST /api/auth/logout`.<br>3. Nhận phản hồi đăng xuất thành công.<br>4. Gửi tiếp request `GET /api/users/me` kèm token vừa đăng xuất.<br>5. Kiểm tra hệ thống trả về HTTP `401 Unauthorized`. |

---

## NHÓM 2: QUẢN LÝ TÀI KHOẢN NGƯỜI DÙNG (ACCOUNT MANAGEMENT)

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-ACC-01** |
| **Test case name** | Admin xem danh sách và tìm kiếm người dùng (`UC-04`) |
| **Description** | Kiểm tra tài khoản có quyền `USER_VIEW` (Admin) có thể tra cứu, phân trang, lọc người dùng; bảo đảm trường CCCD được che một phần và không lộ mật khẩu/hash (`US-ACC-02`, `AC-06`). |
| **Related Use case** | `UC-04` Xem danh sách và tìm kiếm người dùng |
| **Input Data** | - Phiên đăng nhập của tài khoản `sysadmin` (có quyền `USER_VIEW`).<br>- Tham số tìm kiếm: `keyword = "Nguyen"`, `status = "Active"`, `pageIndex = 1`, `pageSize = 10`. |
| **Expected Output** | 1. Hệ thống trả về danh sách phân trang với mã HTTP `200 OK`.<br>2. Danh sách kết quả chứa các trường: `userId`, `username`, `fullName`, `email`, `phoneNumber`, `status`, `maskedCccd` (ví dụ: `"001098******"`), danh sách vai trò.<br>3. Tuyệt đối không xuất hiện các trường nhạy cảm: `password`, `passwordHash`, `tempPassword`. |
| **Test steps** | 1. Đăng nhập bằng tài khoản Admin `sysadmin`.<br>2. Truy cập phân hệ "Quản lý người dùng".<br>3. Nhập từ khóa tìm kiếm: `"Nguyen"`, chọn lọc trạng thái `"Active"`.<br>4. Nhấn "Tìm kiếm".<br>5. Kiểm tra kết quả trả về, định dạng che số CCCD và kiểm tra payload không chứa trường mật khẩu. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-ACC-02** |
| **Test case name** | Tạo tài khoản thường mới thành công với đầy đủ dữ liệu chuẩn (`UC-05`) |
| **Description** | Kiểm tra Admin tạo tài khoản nhân viên mới với đầy đủ thông tin định danh hợp lệ, tài khoản sinh ra ở trạng thái `Active`, cờ `requirePasswordChange = true` và được ghi audit log (`US-ACC-01`, `US-ACC-02`, `US-PWD-03`, `US-AUDIT-01`, `AC-07`, `AC-16`). |
| **Related Use case** | `UC-05` Tạo tài khoản |
| **Input Data** | - `username`: `"duc.tran"`<br>- `fullName`: `"Trần Anh Đức"`<br>- `email`: `"duc.tran@translog.vn"`<br>- `phoneNumber`: `"0987654321"` (đủ 10 số)<br>- `cccd`: `"025095001234"` (đủ 12 số)<br>- `tempPassword`: `"KhoiTao@2026"`<br>- `roles`: `["OPERATION"]` |
| **Expected Output** | 1. Hệ thống tạo tài khoản thành công, trả về HTTP `201 Created`.<br>2. Bản ghi trong DB: `status = "Active"`, `require_password_change = true`, mật khẩu tạm được băm.<br>3. Vai trò `OPERATION` được gán chính xác.<br>4. Ghi nhận 01 bản ghi Audit Log: hành động `USER_CREATE`, ghi nhận người tạo (`sysadmin`), đối tượng (`duc.tran`), không lưu mật khẩu rõ trong audit.<br>5. Tài khoản mới có thể đăng nhập bằng mật khẩu tạm và được chuyển vào luồng đổi mật khẩu bắt buộc. |
| **Test steps** | 1. Đăng nhập bằng `sysadmin`.<br>2. Vào màn hình Quản lý người dùng -> Chọn "Thêm người dùng".<br>3. Điền đầy đủ thông tin theo Input Data.<br>4. Nhấn nút "Tạo tài khoản".<br>5. Xác nhận hệ thống thông báo tạo thành công.<br>6. Kiểm tra DB và Audit Log.<br>7. Đăng nhập thử bằng tài khoản `"duc.tran"` / `"KhoiTao@2026"` để kiểm chứng luồng đổi mật khẩu lần đầu. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-ACC-03** |
| **Test case name** | Tạo tài khoản thất bại do vi phạm tính duy nhất (Username, Email, CCCD, SĐT) |
| **Description** | Kiểm tra hệ thống từ chối tạo tài khoản khi một trong các trường định danh duy nhất bị trùng lặp với tài khoản đã có trong hệ thống (`US-ACC-03`, `AC-08`). |
| **Related Use case** | `UC-05` Tạo tài khoản |
| **Input Data** | Tạo tài khoản với: <br>- Ca 3a: Trùng `username`: `"sales_lead"`<br>- Ca 3b: Trùng `email`: `"ha.nguyen@translog.vn"`<br>- Ca 3c: Trùng `cccd`: `"001098012345"`<br>- Ca 3d: Trùng `phoneNumber`: `"0912345678"` |
| **Expected Output** | 1. Hệ thống từ chối tạo tài khoản, trả về HTTP `409 Conflict` (hoặc `400 Bad Request`).<br>2. Không có bản ghi tài khoản mới nào được lưu vào DB.<br>3. Báo lỗi chỉ rõ trường bị trùng lặp (ví dụ: *"Email đã được sử dụng bởi một tài khoản khác"*). |
| **Test steps** | 1. Mở form "Thêm người dùng".<br>2. Nhập thông tin với email trùng của `sales_lead` (`ha.nguyen@translog.vn`).<br>3. Nhấn "Tạo tài khoản".<br>4. Kiểm tra mã lỗi trả về và thông báo hiển thị trên giao diện. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-ACC-04** |
| **Test case name** | Ngăn chặn tạo tài khoản Admin hoặc gán vai trò `ADMIN` qua phân hệ US |
| **Description** | Kiểm tra hệ thống từ chối yêu cầu tạo tài khoản có vai trò `ADMIN` từ giao diện US (tài khoản Admin ban đầu chỉ được sinh từ seed script hệ thống) (`US-ADMIN-01`, `AC-18`). |
| **Related Use case** | `UC-05` Tạo tài khoản |
| **Input Data** | Dữ liệu tạo tài khoản hợp lệ, nhưng trường vai trò chọn: `roles = ["ADMIN"]`. |
| **Expected Output** | 1. Hệ thống từ chối xử lý, trả về HTTP `400 Bad Request` hoặc `403 Forbidden`.<br>2. Thông báo lỗi: *"Không được phép cấp vai trò Quản trị viên hệ thống (ADMIN) qua chức năng này"*. |
| **Test steps** | 1. Mở form Thêm người dùng (hoặc gửi payload API trực tiếp).<br>2. Đính kèm vai trò `["ADMIN"]`.<br>3. Gửi yêu cầu tạo tài khoản.<br>4. Xác nhận hệ thống từ chối và chặn tạo người dùng Admin thứ hai. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-ACC-05** |
| **Test case name** | Khóa tài khoản thường (`UC-07`) kèm lý do và thu hồi phiên làm việc tức thì |
| **Description** | Kiểm tra Admin khóa tài khoản nhân viên đang hoạt động, yêu cầu bắt buộc nhập lý do, hệ thống chuyển trạng thái sang `Locked` và thu hồi tức thì toàn bộ phiên làm việc đang chạy (`US-ACC-02`, `US-PERM-01`, `US-AUDIT-01`, `AC-11`). |
| **Related Use case** | `UC-07` Khóa và mở khóa tài khoản |
| **Input Data** | - Tài khoản đích: `"ops_staff"` (đang `Active` và đang có phiên làm việc).<br>- `reason`: `"Nghi vấn vi phạm chính sách bảo mật thông tin vận tải"`. |
| **Expected Output** | 1. Hệ thống xử lý thành công, trả về HTTP `200 OK`.<br>2. Trạng thái tài khoản trong DB chuyển sang `Locked`.<br>3. Toàn bộ phiên làm việc của `"ops_staff"` bị thu hồi ngay lập tức; request tiếp theo của tài khoản này bị từ chối với HTTP `403 Forbidden` / `401 Unauthorized`.<br>4. Ghi 01 bản ghi Audit Log lưu lý do khóa, người thực hiện (`sysadmin`), thời điểm khóa. |
| **Test steps** | 1. Đăng nhập `ops_staff` trên trình duyệt A.<br>2. Đăng nhập Admin `sysadmin` trên trình duyệt B.<br>3. Trên trình duyệt B, vào Quản lý người dùng -> Chọn tài khoản `ops_staff` -> Nhấn "Khóa tài khoản".<br>4. Nhập lý do khóa -> Nhấn "Xác nhận khóa".<br>5. Quan sát trạng thái chuyển sang `Locked`.<br>6. Quay lại trình duyệt A của `ops_staff`, thực hiện gửi 1 request nghiệp vụ -> Kiểm tra request bị từ chối ngay lập tức (`US-PERM-01`). |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-ACC-06** |
| **Test case name** | Mở khóa tài khoản thường đang `Locked` (`UC-07`) |
| **Description** | Kiểm tra Admin mở khóa tài khoản đang bị khóa; tài khoản chuyển về `Active` và cho phép đăng nhập mới, nhưng không phục hồi lại các phiên làm việc cũ đã bị hủy (`US-ACC-02`, `US-PERM-01`, `AC-11`). |
| **Related Use case** | `UC-07` Khóa và mở khóa tài khoản |
| **Input Data** | - Tài khoản đích: `"locked_user"` (đang `Locked`).<br>- Thao tác: Mở khóa (Unlock). |
| **Expected Output** | 1. Hệ thống cập nhật thành công, trả về HTTP `200 OK`.<br>2. Trạng thái tài khoản chuyển thành `Active`.<br>3. Ghi nhận Audit Log hành động mở khóa.<br>4. Tài khoản `locked_user` có thể đăng nhập mới thành công vào hệ thống. |
| **Test steps** | 1. Đăng nhập bằng Admin `sysadmin`.<br>2. Tìm kiếm tài khoản `"locked_user"`.<br>3. Nhấn "Mở khóa tài khoản" -> Xác nhận.<br>4. Kiểm tra trạng thái hiển thị đổi sang `Active`.<br>5. Mở tab ẩn danh, tiến hành đăng nhập bằng `"locked_user"` / `"KhoaTest@123"` -> Đăng nhập thành công. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-ACC-07** |
| **Test case name** | Admin đặt lại mật khẩu (Reset Password) cho tài khoản thường (`UC-08`) |
| **Description** | Kiểm tra Admin cấp mật khẩu tạm mới cho người dùng; hệ thống băm mật khẩu, bật cờ bắt buộc đổi mật khẩu, thu hồi toàn bộ phiên cũ và ghi nhật ký (`US-PWD-01`, `US-PWD-03`, `US-PWD-04`, `AC-10`). |
| **Related Use case** | `UC-08` Đặt lại mật khẩu |
| **Input Data** | - Tài khoản đích: `"sales_lead"` (đang `Active`).<br>- `tempPassword`: `"ResetMatKhau@2026"`. |
| **Expected Output** | 1. Hệ thống đặt lại mật khẩu thành công, trả về HTTP `200 OK`.<br>2. Mật khẩu tạm được băm và lưu vào DB; cờ `require_password_change` bật thành `true`.<br>3. Mọi phiên làm việc cũ của `"sales_lead"` bị thu hồi.<br>4. Ghi Audit Log hành động `USER_RESET_PASSWORD` (tuyệt đối không ghi mật khẩu tạm vào audit log).<br>5. Người dùng đăng nhập bằng mật khẩu tạm sẽ bị buộc đổi mật khẩu ngay. |
| **Test steps** | 1. Admin truy cập danh sách người dùng -> Chọn `"sales_lead"` -> Chọn "Đặt lại mật khẩu".<br>2. Nhập mật khẩu tạm đạt chuẩn: `"ResetMatKhau@2026"`.<br>3. Nhấn "Xác nhận đặt lại".<br>4. Kiểm tra bản ghi Audit Log không lộ mật khẩu.<br>5. Đăng nhập bằng `"sales_lead"` / `"ResetMatKhau@2026"` -> Xác nhận hệ thống đưa vào màn hình bắt buộc đổi mật khẩu. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-ACC-08** |
| **Test case name** | Admin reset mật khẩu cho tài khoản đang `Locked` (Đồng thời mở khóa sang `Active`) |
| **Description** | Kiểm tra nghiệp vụ đặc biệt đã chốt: Khi Admin reset mật khẩu cho một tài khoản đang `Locked`, hệ thống đồng thời mở khóa tài khoản sang `Active`, thu hồi phiên cũ và bật cờ đổi mật khẩu (`US-PWD-03`, quyết định ngày 30/10/2026, `AC-10`). |
| **Related Use case** | `UC-08` Đặt lại mật khẩu |
| **Input Data** | - Tài khoản đích: `"locked_user"` (trạng thái hiện tại: `Locked`).<br>- `tempPassword`: `"MoKhoaVaReset@2026"`. |
| **Expected Output** | 1. Hệ thống hiển thị cảnh báo: *"Đặt lại mật khẩu sẽ đồng thời mở khóa tài khoản này. Bạn có muốn tiếp tục?"*.<br>2. Khi xác nhận: Trả về HTTP `200 OK`.<br>3. Trạng thái tài khoản chuyển từ `Locked` sang `Active`.<br>4. `require_password_change = true`, toàn bộ phiên cũ bị hủy.<br>5. Ghi Audit Log ghi nhận sự kiện reset mật khẩu và chuyển trạng thái mở khóa. |
| **Test steps** | 1. Admin vào chi tiết tài khoản `"locked_user"` (đang `Locked`).<br>2. Nhấn "Đặt lại mật khẩu".<br>3. Quan sát cảnh báo về việc đồng thời mở khóa tài khoản.<br>4. Nhập mật khẩu tạm và nhấn Xác nhận.<br>5. Kiểm tra trạng thái tài khoản chuyển thành `Active`.<br>6. Đăng nhập thử với mật khẩu tạm -> Đăng nhập thành công và yêu cầu đổi mật khẩu. |

---

## NHÓM 3: QUẢN LÝ VAI TRÒ VÀ CẤU HÌNH PHÂN QUYỀN (ROLES & PERMISSIONS)

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-ROLE-01** |
| **Test case name** | Xem danh mục vai trò hệ thống và danh sách quyền chi tiết (`UC-09`) |
| **Description** | Kiểm tra hiển thị đầy đủ 6 vai trò nền tảng (`ADMIN`, `SALES`, `OPERATION`, `ACCOUNTANT`, `LEGAL`, `DIRECTOR`) và các vai trò tùy biến kèm theo danh sách quyền trực thuộc (`US-ROLE-01`, `AC-12`). |
| **Related Use case** | `UC-09` Xem danh mục vai trò |
| **Input Data** | Phiên đăng nhập Admin có quyền `ROLE_VIEW`. |
| **Expected Output** | 1. Hệ thống trả về HTTP `200 OK`.<br>2. Danh sách vai trò hiển thị đủ 6 vai trò gốc và mô tả.<br>3. Khi chọn một vai trò cụ thể, danh sách các quyền chức năng gắn với vai trò đó được liệt kê chính xác theo ma trận T02. |
| **Test steps** | 1. Đăng nhập bằng `sysadmin`.<br>2. Vào phân hệ "Quản lý vai trò & Phân quyền".<br>3. Kiểm tra danh sách hiển thị các vai trò.<br>4. Chọn vai trò "Kinh doanh" (SALES) -> Kiểm tra các quyền hiển thị: `CUSTOMER_VIEW`, `CUSTOMER_MANAGE`, `CONTRACT_VIEW`, `CONTRACT_CREATE`,... |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-ROLE-02** |
| **Test case name** | Tạo vai trò tùy biến mới thành công (`UC-13`) |
| **Description** | Kiểm tra Admin tạo thêm một vai trò mới với mã duy nhất, tên và mô tả hợp lệ (`US-ROLE-01`, `US-AUDIT-01`, `AC-12`, `AC-16`). |
| **Related Use case** | `UC-13` Tạo vai trò mới |
| **Input Data** | - `roleCode`: `"CUSTOMS_BROKER"`<br>- `roleName`: `"Nhân viên Khai báo Hải quan"`<br>- `description`: `"Phụ trách mở tờ khai và thông quan hàng hóa logistics"` |
| **Expected Output** | 1. Hệ thống tạo vai trò thành công, trả về HTTP `201 Created`.<br>2. Vai trò mới xuất hiện trong danh mục vai trò hệ thống (ban đầu chưa có quyền).<br>3. Ghi 01 bản ghi Audit Log về sự kiện tạo vai trò mới. |
| **Test steps** | 1. Vào màn hình Quản lý vai trò -> Chọn "Tạo vai trò mới".<br>2. Nhập `roleCode`, `roleName`, `description` theo Input Data.<br>3. Nhấn "Lưu vai trò".<br>4. Kiểm tra vai trò mới xuất hiện trong danh sách và kiểm tra Audit Log. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-ROLE-03** |
| **Test case name** | Cập nhật thông tin vai trò (`UC-14`) và kiểm tra tính bất biến của Mã vai trò |
| **Description** | Kiểm tra cho phép chỉnh sửa Tên vai trò và Mô tả; không cho phép sửa Mã định danh vai trò (`roleCode`) (`US-ROLE-01`, `AC-12`). |
| **Related Use case** | `UC-14` Cập nhật thông tin vai trò |
| **Input Data** | - Sửa vai trò `"CUSTOMS_BROKER"`.<br>- `roleName`: `"Chuyên viên Khai báo Hải quan & C/O"` (đã sửa).<br>- `description`: `"Mô tả cập nhật 2026"`.<br>- Cố tình gửi thay đổi `roleCode`: `"NEW_BROKER"`. |
| **Expected Output** | 1. Hệ thống lưu thành công Tên và Mô tả mới, trả về HTTP `200 OK`.<br>2. Trường `roleCode` vẫn giữ nguyên là `"CUSTOMS_BROKER"`, không bị thay đổi.<br>3. Ghi Audit Log lưu giá trị Before/After của `roleName` và `description`. |
| **Test steps** | 1. Chọn vai trò `"CUSTOMS_BROKER"` -> Nhấn "Chỉnh sửa".<br>2. Thay đổi Tên vai trò và Mô tả.<br>3. Nhấn "Lưu thay đổi".<br>4. Xác nhận dữ liệu hiển thị cập nhật và mã vai trò không đổi. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-ROLE-04** |
| **Test case name** | Gán và gỡ vai trò cho người dùng thường (`UC-11`) |
| **Description** | Kiểm tra gán thêm vai trò hoặc gỡ vai trò đối với tài khoản nhân viên; kiểm tra hệ thống cập nhật tức thì quyền hạn ở request tiếp theo (`US-ROLE-01`, `US-ROLE-02`, `US-PERM-01`, `AC-13`). |
| **Related Use case** | `UC-11` Gán và gỡ vai trò cho người dùng |
| **Input Data** | - Tài khoản đích: `"ops_staff"` (đang có vai trò `["OPERATION"]`).<br>- Gán thêm vai trò: `["SALES"]`. |
| **Expected Output** | 1. Hệ thống lưu thành công, trả về HTTP `200 OK`.<br>2. Tài khoản `"ops_staff"` hiện có 2 vai trò: `OPERATION` và `SALES`.<br>3. Ghi Audit Log danh sách vai trò trước và sau khi gán.<br>4. Quyền của `"ops_staff"` ở request tiếp theo được mở rộng thêm các quyền của phân hệ `SALES` (ví dụ: `CUSTOMER_MANAGE`, `CONTRACT_CREATE`) mà không cần đăng nhập lại. |
| **Test steps** | 1. Vào chi tiết tài khoản `"ops_staff"`.<br>2. Chọn tab "Phân vai trò".<br>3. Tích chọn thêm vai trò "Kinh doanh" (SALES).<br>4. Nhấn "Lưu cấu hình vai trò".<br>5. Kiểm tra thông báo lưu thành công và kiểm tra Audit Log.<br>6. Gọi API `CONTRACT_CREATE` từ phiên của `ops_staff` -> Request được chấp nhận thành công. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-ROLE-05** |
| **Test case name** | Cấu hình cấp / thu hồi quyền chức năng cho một vai trò (`UC-10`) |
| **Description** | Kiểm tra Admin thêm hoặc bớt danh mục quyền chức năng của một vai trò; kiểm tra hiệu lực áp dụng tức thì cho tất cả người dùng đang nắm giữ vai trò đó (`US-PERM-01`, `AC-14`). |
| **Related Use case** | `UC-10` Cấu hình quyền cho vai trò |
| **Input Data** | - Chọn vai trò `"SALES"`.<br>- Thao tác: Cấp thêm quyền `CUSTOMER_MANAGE` (nếu chưa có) hoặc thu hồi quyền `CONTRACT_CANCEL`. |
| **Expected Output** | 1. Hệ thống cập nhật bảng quyền của vai trò thành công, trả về HTTP `200 OK`.<br>2. Ghi Audit Log chi tiết danh sách quyền thêm vào (`addedPermissions`) và quyền bị thu hồi (`removedPermissions`).<br>3. Người dùng thuộc vai trò này khi thực hiện hành vi vừa bị thu hồi ở request tiếp theo sẽ nhận ngay HTTP `403 Forbidden`. |
| **Test steps** | 1. Vào Quản lý vai trò -> Chọn vai trò "SALES" -> Chọn "Cấu hình quyền".<br>2. Bỏ chọn quyền `CONTRACT_CANCEL`.<br>3. Nhấn "Lưu cấu hình quyền" và xác nhận popup.<br>4. Kiểm tra thông báo thành công.<br>5. Dùng token của người dùng có vai trò `SALES` gọi API hủy hợp đồng (`CONTRACT_CANCEL`) -> Kiểm tra hệ thống trả về HTTP `403 Forbidden` ngay lập tức. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-ROLE-06** |
| **Test case name** | Ngăn chặn thu hồi quyền quản trị tối cao của Admin ban đầu (`UC-10`) |
| **Description** | Kiểm tra hệ thống từ chối các thao tác cấu hình quyền làm mất khả năng quản trị tài khoản và phân quyền của Admin ban đầu (`US-ADMIN-01`, `AC-14`, `AC-18`). |
| **Related Use case** | `UC-10` Cấu hình quyền cho vai trò |
| **Input Data** | Chọn vai trò `"ADMIN"` -> Cố tình thu hồi các quyền cốt lõi: `USER_VIEW`, `USER_CREATE`, `PERM_ASSIGN`, `ROLE_ASSIGN`. |
| **Expected Output** | 1. Hệ thống từ chối xử lý, trả về HTTP `400 Bad Request`.<br>2. Giữ nguyên tập quyền hiện tại của vai trò `ADMIN`, không lưu thay đổi vào DB.<br>3. Thông báo lỗi: *"Không được phép thu hồi các quyền quản trị cốt lõi của vai trò Quản trị viên"*. |
| **Test steps** | 1. Chọn vai trò "ADMIN" -> Mở màn hình cấu hình quyền.<br>2. Bỏ chọn quyền `PERM_ASSIGN` và `USER_CREATE`.<br>3. Nhấn "Lưu cấu hình".<br>4. Quan sát hệ thống báo lỗi bảo vệ quyền Admin và không cho phép thực hiện. |

---

## NHÓM 4: KIỂM SOÁT PHÂN QUYỀN THỰC THI (AUTHORIZATION & RBAC ENFORCEMENT)

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-SEC-01** |
| **Test case name** | Gọi API yêu cầu xác thực khi chưa đăng nhập / không gửi token |
| **Description** | Kiểm tra cơ chế Middleware kiểm soát truy cập từ chối mọi request không có Access Token hợp lệ (`US-AUTH-02`, `AC-05`). |
| **Related Use case** | Toàn bộ các API được bảo vệ (Protected Endpoints) |
| **Input Data** | Gửi request `GET /api/users` hoặc `GET /api/roles` mà không đính kèm header `Authorization: Bearer <token>`. |
| **Expected Output** | 1. Hệ thống chặn request ngay tại middleware xác thực.<br>2. Trả về HTTP `401 Unauthorized`.<br>3. Không trả về dữ liệu nội bộ. |
| **Test steps** | 1. Dùng Postman tạo request `GET http://localhost:5000/api/users`.<br>2. Bỏ trống Authorization header.<br>3. Gửi request.<br>4. Kiểm tra Status Code là `401 Unauthorized`. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-SEC-02** |
| **Test case name** | Gọi API khi đã đăng nhập nhưng thiếu quyền chức năng (`403 Forbidden`) |
| **Description** | Kiểm tra cơ chế kiểm tra quyền từ chối người dùng hợp lệ nếu vai trò của họ không sở hữu quyền thực hiện API đó (`US-AUTH-02`, `AC-15`). |
| **Related Use case** | `UC-05` Tạo tài khoản / `UC-10` Cấu hình quyền |
| **Input Data** | - Phiên đăng nhập hợp lệ của tài khoản `sales_lead` (chỉ có vai trò `SALES`).<br>- Gửi request tạo người dùng: `POST /api/users` (API này yêu cầu quyền `USER_CREATE`). |
| **Expected Output** | 1. Hệ thống từ chối thực thi yêu cầu.<br>2. Trả về mã HTTP `403 Forbidden`.<br>3. Trả về chi tiết mã lỗi: `PERMISSION_DENIED`, nêu rõ thiếu quyền `USER_CREATE`.<br>4. Dữ liệu hệ thống không bị thay đổi. |
| **Test steps** | 1. Đăng nhập tài khoản `sales_lead` lấy token.<br>2. Gửi request `POST /api/users` kèm payload tạo người dùng và đính kèm token trên.<br>3. Quan sát kết quả trả về.<br>4. Xác nhận mã HTTP là `403 Forbidden`. |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-SEC-03** |
| **Test case name** | Tổng hợp quyền hiệu lực cho tài khoản có nhiều vai trò (Hợp các quyền) |
| **Description** | Kiểm tra tài khoản được gán nhiều vai trò sẽ sở hữu tập quyền là hợp (Union) của tất cả các quyền thuộc các vai trò đó (`US-ROLE-02`, `AC-13`). |
| **Related Use case** | `UC-11` Gán vai trò / Các luồng nghiệp vụ |
| **Input Data** | - Tài khoản `multi_role_user` sở hữu đồng thời 2 vai trò: `SALES` (có quyền `CUSTOMER_MANAGE`) và `OPERATION` (có quyền `DISPATCH_PLAN_CREATE`). |
| **Expected Output** | 1. Tài khoản thực hiện thành công các thao tác của phân hệ Kinh doanh (`CUSTOMER_MANAGE` -> `200 OK`).<br>2. Tài khoản thực hiện thành công các thao tác của phân hệ Khai thác (`DISPATCH_PLAN_CREATE` -> `200 OK`).<br>3. Tài khoản bị từ chối khi thực hiện các quyền của Kế toán (ví dụ: `PAYMENT_APPROVE` -> `403 Forbidden`). |
| **Test steps** | 1. Đăng nhập bằng `multi_role_user`.<br>2. Gửi request tạo khách hàng -> Chấp nhận (`200 OK`).<br>3. Gửi request lập kế hoạch điều xe -> Chấp nhận (`200 OK`).<br>4. Gửi request duyệt thanh toán -> Bị từ chối (`403 Forbidden`). |

---

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-SEC-04** |
| **Test case name** | Phiên hạn chế (`require_password_change = true`) cố tình gọi API nghiệp vụ |
| **Description** | Kiểm tra người dùng chưa hoàn thành việc đổi mật khẩu lần đầu không thể gọi các API chức năng khác kể cả khi đã đăng nhập (`US-PWD-03`, `AC-03`, `AC-19`). |
| **Related Use case** | `UC-01` Đăng nhập / Toàn bộ API nghiệp vụ |
| **Input Data** | - Dùng Access Token của tài khoản `newbie_user` (chưa đổi mật khẩu, token mang cờ restricted).<br>- Gửi request `GET /api/customers` hoặc `GET /api/users/me`. |
| **Expected Output** | 1. Hệ thống phát hiện phiên hạn chế.<br>2. Trả về HTTP `403 Forbidden` (hoặc mã lỗi `PASSWORD_CHANGE_REQUIRED`).<br>3. Chặn hoàn toàn quyền đọc/ghi dữ liệu nghiệp vụ cho đến khi đổi mật khẩu thành công. |
| **Test steps** | 1. Đăng nhập tài khoản `newbie_user` lấy token tạm.<br>2. Dùng token đó gửi request `GET /api/customers`.<br>3. Kiểm tra hệ thống chặn truy cập và báo lỗi yêu cầu đổi mật khẩu trước. |

---

## NHÓM 5: NHẬT KÝ KIỂM TOÁN VÀ TRUY VẾT (AUDIT LOGGING)

| Trường thông tin | Nội dung chi tiết |
| :--- | :--- |
| **Test case ID** | **TC-AUD-01** |
| **Test case name** | Tra cứu nhật ký kiểm toán (`UC-12`) và xác minh tính bảo mật thông tin |
| **Description** | Kiểm tra Admin có thể lọc và xem lịch sử biến động dữ liệu; kiểm tra dữ liệu nhật ký không chứa mật khẩu rõ, mật khẩu tạm, hash hay token bí mật (`US-AUDIT-01`, `AC-16`, `AC-17`). |
| **Related Use case** | `UC-12` Tra cứu nhật ký |
| **Input Data** | - Phiên đăng nhập Admin có quyền `AUDIT_VIEW`.<br>- Lọc nhật ký các hành động: `USER_CREATE`, `USER_RESET_PASSWORD`, `USER_LOCK`, `PERM_ASSIGN`. |
| **Expected Output** | 1. Hệ thống trả về danh sách nhật ký, mã HTTP `200 OK`.<br>2. Mỗi bản ghi có đầy đủ: `auditId`, `action`, `actorUsername`, `targetType`, `targetId`, `timestamp`, `ipAddress`, `reason` (nếu có), `changes` (Before/After JSON).<br>3. Trong các bản ghi `USER_CREATE` và `USER_RESET_PASSWORD`: Trường mật khẩu tuyệt đối không hiển thị ở dạng chuỗi rõ, không chứa hash hoặc token (chỉ ghi nhận metadata: `{"password": "[UPDATED]"}`).<br>4. Không có nút hoặc API cho phép sửa hoặc xóa bản ghi nhật ký (Append-Only). |
| **Test steps** | 1. Đăng nhập bằng `sysadmin`.<br>2. Truy cập phân hệ "Nhật ký kiểm toán" (Audit Logs).<br>3. Lọc sự kiện vừa thực hiện ở các test case trước (Reset mật khẩu, khóa tài khoản).<br>4. Mở xem chi tiết đối tượng Before/After.<br>5. Kiểm tra tính đầy đủ của thông tin và xác nhận không có bất kỳ thông tin nhạy cảm nào bị lộ. |

---

# PHẦN 4: MA TRẬN TRUY VẾT TEST CASE VỚI TIÊU CHÍ NGHIỆM THU (TRACEABILITY MATRIX)

| Tiêu chí nghiệm thu (AC) | Mã quy tắc nghiệp vụ | Test Case ID bao phủ | Kết quả mong đợi tóm tắt |
| :--- | :--- | :--- | :--- |
| **AC-01** | `US-AUTH-01` | `TC-AUTH-01` | Đăng nhập thành công bằng Username, cấp phiên hợp lệ. |
| **AC-02** | `US-ACC-01`, `US-AUTH-01` | `TC-AUTH-02` | Đăng nhập thành công bằng Email (doanh nghiệp / Gmail). |
| **AC-03** | `US-PWD-03`, `US-AUTH-01` | `TC-AUTH-05`, `TC-SEC-04` | Tài khoản mới/reset nhận phiên hạn chế, buộc đổi mật khẩu. |
| **AC-04** | `US-AUTH-01`, `US-PERM-01` | `TC-AUTH-04`, `TC-ACC-05` | Tài khoản bị khóa từ chối đăng nhập; request kế tiếp bị chặn ngay. |
| **AC-05** | `US-AUTH-02` | `TC-AUTH-08`, `TC-SEC-01` | Đăng xuất hủy phiên; không có token bị từ chối `401 Unauthorized`. |
| **AC-06** | `US-ACC-02` | `TC-ACC-01` | Danh sách/tìm kiếm người dùng phân trang, che số CCCD, không lộ mật khẩu. |
| **AC-07** | `US-ACC-01`, `US-ACC-02` | `TC-ACC-02` | Tạo tài khoản thường thành công, mật khẩu tạm băm, `require_pwd_change=true`. |
| **AC-08** | `US-ACC-03` | `TC-ACC-03` | Từ chối tạo tài khoản trùng username, email, CCCD, số điện thoại. |
| **AC-09** | `US-PWD-01`, `US-PWD-05` | `TC-AUTH-06`, `TC-AUTH-07` | Đổi mật khẩu thành công thu hồi phiên cũ; từ chối mật khẩu mới yếu. |
| **AC-10** | `US-PWD-03`, `US-PWD-04` | `TC-ACC-07`, `TC-ACC-08` | Admin reset mật khẩu; tài khoản Locked đồng thời được mở khóa sang Active. |
| **AC-11** | `US-ACC-02`, `US-PERM-01` | `TC-ACC-05`, `TC-ACC-06` | Khóa cần lý do và có hiệu lực ngay; mở khóa cho phép đăng nhập mới. |
| **AC-12** | `US-ROLE-01` | `TC-ROLE-01`, `TC-ROLE-02`, `TC-ROLE-03` | Xem danh mục vai trò; tạo/sửa vai trò tùy biến; mã vai trò bất biến. |
| **AC-13** | `US-ROLE-01`, `US-ROLE-02` | `TC-ROLE-04`, `TC-SEC-03` | Gán nhiều vai trò; quyền là hợp các vai trò, hiệu lực tức thì. |
| **AC-14** | `US-PERM-01`, `US-ADMIN-01` | `TC-ROLE-05`, `TC-ROLE-06` | Cấu hình cấp/thu hồi quyền vai trò; ngăn chặn tước quyền cốt lõi của Admin. |
| **AC-15** | `US-AUTH-02` | `TC-SEC-02` | Từ chối `403 Forbidden` khi người dùng thiếu quyền chức năng. |
| **AC-16** | `US-AUDIT-01` | `TC-ACC-02`, `TC-ACC-05`, `TC-AUD-01` | Ghi vết mọi biến động tài khoản, vai trò, quyền với đầy đủ ngữ cảnh. |
| **AC-17** | `US-AUDIT-01` | `TC-AUD-01` | Nhật ký không chứa mật khẩu rõ, mật khẩu tạm, hash hay token bí mật. |
| **AC-18** | `US-ADMIN-01` | `TC-ACC-04`, `TC-ROLE-06` | Admin ban đầu từ seed; US không tạo/khóa/reset Admin khác hoặc cấp quyền `ADMIN`. |
| **AC-19** | `US-PWD-03` | `TC-AUTH-05`, `TC-SEC-04` | Phiên hạn chế chỉ được gọi đổi mật khẩu và đăng xuất. |
| **AC-21** | `US-PWD-02` | `TC-AUTH-06`, `TC-ACC-07` | Đổi hoặc reset mật khẩu thu hồi tất cả phiên cũ của tài khoản. |
| **AC-22** | `US-ACC-02` | `TC-ACC-01` | US không cung cấp chức năng sửa thông tin tài khoản (ngoài khóa/mở/reset). |

