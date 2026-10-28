# Đặc tả Use Case và Luồng nghiệp vụ chi tiết (T01.2)

- **Mã công việc:** T01.2
- **Tên công việc:** Đặc tả Use Case và luồng nghiệp vụ
- **Thuộc US:** US-20 — Quản lý người dùng và phân quyền
- **Sprint:** Sprint 1 (27/10/2026 – 28/10/2026)
- **Người thực hiện chính:** TV2 (Quy)
- **Người phối hợp / Rà soát:** TV1 (Cường — Nghiệp vụ chung), TV5 (Quỳnh — Kiểm thử & Figma)
- **Tài liệu căn cứ:**
  - `docs/requirements/QTKD_DATH.pdf` (Đề bài tổng thể hệ thống QTKD logistics, APR-01)
  - `docs/requirements/QTKD_DATH.xlsm` (Kế hoạch nhóm và phân công task)
  - `docs/requirements/us-scope.md` (Phạm vi nghiệp vụ T01.1 đã chốt)
  - Các quyết định Sprint 1: Nới lỏng định dạng email (hỗ trợ email domain công ty và gmail), Bổ sung Đổi/Đặt lại mật khẩu.
  - Quyết định T01.3: Admin ban đầu được đưa trực tiếp vào DB; US không quản lý các tài khoản Admin khác; đổi/reset mật khẩu thu hồi mọi phiên cũ; tài khoản thường mới cấp bắt buộc đổi mật khẩu ở lần đăng nhập đầu tiên; quyền đa vai trò là hợp các quyền.
  - Điểm T01.3 còn mở: có bắt buộc đổi mật khẩu sau Admin reset tài khoản thường hay không.

---

> ### 🎯 User Story cốt lõi (US-20):
> *"Là **Quản trị hệ thống**, tôi muốn **quản lý người dùng và phân quyền** để **từng người thực hiện được các chức năng phù hợp với trách nhiệm được giao**."*

### Phân định ranh giới phạm vi US-20:
1. **Chức năng Quản trị (Trọng tâm cốt lõi):** Quản trị viên khởi tạo, cập nhật, khóa/mở tài khoản, đặt lại mật khẩu, cấu hình vai trò, phân quyền chức năng và tra cứu lịch sử thay đổi để đảm bảo an toàn vận hành.
2. **Chức năng Xác thực & Định danh (Hạ tầng phụ trợ bắt buộc):** Người dùng nội bộ đăng nhập, đăng xuất và đổi mật khẩu nhằm xác lập danh tính đang thao tác trong phiên làm việc, làm căn cứ cho hệ thống nhận diện và kích hoạt đúng các quyền hạn mà Quản trị viên đã thiết lập.

---

# PHẦN 1: TỔNG QUAN VÀ BẢNG QUAN HỆ USE CASE THEO NHÓM

### 1.1. Danh mục tác nhân (Actors)

| Tác nhân (Actor) | Phân loại | Mô tả vai trò trong US-20 |
| :--- | :--- | :--- |
| **Quản trị hệ thống (System Administrator)** | Tác nhân chính (Primary) | Người quản trị toàn quyền; thực hiện toàn bộ các chức năng quản lý người dùng, vai trò, phân quyền và tra cứu nhật ký kiểm toán. |
| **Người dùng nội bộ (Authenticated User)** | Tác nhân phụ trợ | Nhân viên các phòng ban (Kinh doanh, Khai thác, Kế toán, Pháp chế, Ban Giám đốc...); thực hiện đăng nhập, đăng xuất và đổi mật khẩu để định danh vào hệ thống. |
| **Khách vãng lai (Unauthenticated User)** | Tác nhân phụ trợ | Người chưa đăng nhập; chỉ được phép truy cập màn hình đăng nhập để gửi thông tin xác thực. |
| **Hệ thống (System Engine)** | Tác nhân hỗ trợ tự động | Tự động thực thi băm mật khẩu, kiểm tra quyền hạn (401/403), thu hồi token tức thì khi khóa tài khoản và lưu vết nhật ký kiểm toán. |

---

### 1.2. Bảng tổng hợp quan hệ giữa Use Case chính và Use Case mở rộng

Hệ thống được tổ chức thành **4 nhóm chức năng** tinh gọn, khớp với các nhóm màn hình Figma (`T04.1` – `T04.4`) và API triển khai (`T06` – `T12`):

| Nhóm chức năng | Mã UC | Tên Use Case | Tác nhân chính | Mối quan hệ UML (`<<extend>>`) | Mục đích & Điểm mở rộng (Extension Point) |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **Nhóm 1: Xác thực & Định danh** | **UC-01** | **Đăng nhập hệ thống** *(Base UC)* | Khách vãng lai | Bị `<<extend>>` bởi **UC-03** | Xác thực danh tính bằng Username/Email. Mở rộng sang UC-03 khi tài khoản có cờ bắt buộc đổi mật khẩu lần đầu. |
| | **UC-02** | **Đăng xuất hệ thống** | Người dùng nội bộ | Độc lập | Thu hồi token và hủy phiên làm việc an toàn. |
| | **UC-03** | **Đổi mật khẩu cá nhân** | Người dùng nội bộ | `<<extend>>` **UC-01** | Người dùng chủ động đổi mật khẩu định kỳ HOẶC bị bắt buộc đổi ngay sau khi đăng nhập từ UC-01. |
| **Nhóm 2: Quản lý tài khoản người dùng** | **UC-04** | **Xem danh sách và tìm kiếm người dùng** *(Base UC)* | Quản trị hệ thống | Bị `<<extend>>` bởi **UC-05, 06, 07, 08** | Màn hình trung tâm: Phân trang, tìm kiếm, lọc. Là điểm xuất phát kích hoạt các thao tác quản trị người dùng. |
| | **UC-05** | **Thêm mới tài khoản người dùng** | Quản trị hệ thống | `<<extend>>` **UC-04** | Mở rộng từ UC-04 khi nhấn "Thêm tài khoản mới"; tạo tài khoản với đầy đủ thông tin định danh và băm mật khẩu. |
| | **UC-06** | **Cập nhật thông tin tài khoản** | Quản trị hệ thống | `<<extend>>` **UC-04** | Mở rộng từ UC-04 khi nhấn "Chỉnh sửa"; cập nhật họ tên, SĐT, email; bảo toàn tính bất biến của Username và CCCD. |
| | **UC-07** | **Khóa / Mở khóa tài khoản** | Quản trị hệ thống | `<<extend>>` **UC-04** | Mở rộng từ UC-04 khi nhấn "Khóa/Mở"; bắt buộc nhập lý do khóa và kích hoạt thu hồi token/ngắt phiên tức thì. |
| | **UC-08** | **Đặt lại (Reset) mật khẩu người dùng** | Quản trị hệ thống | `<<extend>>` **UC-04** | Mở rộng từ UC-04 khi nhấn "Reset mật khẩu"; cấp mật khẩu tạm và gắn cờ yêu cầu đổi mật khẩu ở lần đăng nhập tới. |
| **Nhóm 3: Quản lý vai trò & Phân quyền** | **UC-09** | **Xem danh mục vai trò hệ thống** *(Base UC)* | Quản trị hệ thống | Độc lập | Xem 6 vai trò gốc (`ADMIN`, `SALES`, `OPERATIONS`, `ACCOUNTING`, `LEGAL`, `BOD`) cùng danh mục quyền tương ứng. |
| | **UC-10** | **Cấu hình cấp / thu hồi quyền cho vai trò** | Quản trị hệ thống | Độc lập | Điều chỉnh danh mục quyền của vai trò, có hiệu lực ngay với phiên đang hoạt động. |
| | **UC-11** | **Gán / Gỡ vai trò cho người dùng** | Quản trị hệ thống | Độc lập | Gán một hoặc nhiều vai trò không phải `ADMIN` cho tài khoản thường; quyền có hiệu lực tức thì. |
| | **UC-13** | **Tạo vai trò** | Quản trị hệ thống | Độc lập | Tạo vai trò mới để nhóm quyền theo trách nhiệm công việc. |
| | **UC-14** | **Cập nhật vai trò** | Quản trị hệ thống | Độc lập | Sửa thông tin vai trò; không thay đổi mã định danh của vai trò. |
| **Nhóm 4: Nhật ký kiểm toán** | **UC-12** | **Tra cứu nhật ký thay đổi tài khoản và phân quyền** | Quản trị hệ thống | Độc lập | Xem lịch sử biến động, lọc theo thời gian/hành động, xem dữ liệu trước/sau (Before/After) dạng bất biến (Append-Only). |

---

# PHẦN 2: ĐẶC TẢ CHI TIẾT TỪNG USE CASE LẺ

---

## NHÓM 1: XÁC THỰC & ĐỊNH DANH NGƯỜI DÙNG

### UC-01: Đăng nhập hệ thống

- **Mã Use Case:** `UC-01`
- **Tên Use Case:** Đăng nhập hệ thống
- **Tác nhân chính:** Khách vãng lai (Người chưa đăng nhập)
- **Tác nhân hỗ trợ:** Hệ thống (Security Engine)
- **Mối quan hệ Use Case:** Bị `<<extend>>` bởi **UC-03: Đổi mật khẩu cá nhân** *(Điểm mở rộng: Khi tài khoản xác thực thành công nhưng đang có cờ `require_password_change = true`)*.
- **Mục tiêu:** Xác thực danh tính của nhân viên vào hệ thống, nạp các quyền hạn tương ứng với vai trò được giao.
- **Tiền điều kiện:** Người dùng mở màn hình Đăng nhập của ứng dụng.
- **Hậu điều kiện:** Cấp Access Token/Session hợp lệ, chuyển hướng vào màn hình làm việc phù hợp.

#### Luồng sự kiện chính (Basic Flow)
1. Người dùng truy cập trang Đăng nhập.
2. Hệ thống hiển thị form đăng nhập gồm: Ô nhập Tên đăng nhập / Email, Ô nhập Mật khẩu (có nút ẩn/hiện), Nút "Đăng nhập".
3. Người dùng nhập Tên đăng nhập và Mật khẩu, sau đó nhấn "Đăng nhập".
4. Hệ thống kiểm tra dữ liệu không được để trống.
5. Hệ thống tìm kiếm tài khoản theo Tên đăng nhập trong CSDL.
6. Hệ thống thực hiện băm mật khẩu nhập vào và đối soát với mật khẩu đã mã hóa lưu trong CSDL. Mật khẩu trùng khớp hoàn toàn.
7. Hệ thống kiểm tra trạng thái tài khoản: Tài khoản đang ở trạng thái Hoạt động (`Active`).
8. Hệ thống kiểm tra cờ đổi mật khẩu: `require_password_change = false`.
9. Hệ thống tính toán hợp nhất quyền (Union of permissions) từ toàn bộ các vai trò mà tài khoản đang nắm giữ.
10. Hệ thống tạo phiên làm việc chứa định danh tài khoản, ghi nhận nhật ký đăng nhập và chuyển hướng vào màn hình chính. Mỗi yêu cầu cần quyền phải kiểm tra quyền hiện hành theo BR-PERM-02; không dùng danh sách quyền tại thời điểm đăng nhập làm nguồn quyền cố định cho cả phiên.

#### Luồng thay thế (Alternative Flows)
- **3a. Đăng nhập bằng Email:**
  - Tại bước 3, người dùng nhập địa chỉ Email thay vì Tên đăng nhập (chấp nhận email domain công ty logistics như `@abclogistics.vn` hoặc `@gmail.com`).
  - Tại bước 5, hệ thống tìm kiếm tài khoản theo trường Email duy nhất. Các bước tiếp theo diễn ra bình thường.

#### Luồng ngoại lệ (Exception Flows)
- **4a. Để trống thông tin:**
  - Hệ thống hiển thị cảnh báo đỏ tại trường tương ứng: *"Vui lòng nhập tên đăng nhập/email"*, *"Vui lòng nhập mật khẩu"*, không gửi yêu cầu về máy chủ.
- **6a. Sai thông tin đăng nhập:**
  - Không tìm thấy username/email hoặc mật khẩu không khớp: Hệ thống hiển thị thông báo lỗi chung: *"Tên đăng nhập/email hoặc mật khẩu không chính xác"*.
  - *Quy tắc bảo mật:* Không báo chi tiết là sai tên đăng nhập hay sai mật khẩu.
- **7a. Tài khoản đang bị khóa (`Locked`):**
  - Mật khẩu đúng nhưng trạng thái là `Locked`: Hệ thống từ chối đăng nhập và thông báo: *"Tài khoản của bạn đã bị khóa. Vui lòng liên hệ Quản trị hệ thống để được hỗ trợ."*
- **8a. Bắt buộc đổi mật khẩu ở lần đăng nhập đầu tiên (`<<extend>> UC-03`):**
  - Nếu `require_password_change = true` (do tài khoản mới tạo hoặc vừa được Admin reset mật khẩu): Hệ thống tạm cấp phiên hạn chế và chuyển hướng ngay lập tức sang **UC-03: Đổi mật khẩu cá nhân**. Người dùng không thể vào hệ thống nếu chưa đổi mật khẩu mới.

---

### UC-02: Đăng xuất hệ thống

- **Mã Use Case:** `UC-02`
- **Tên Use Case:** Đăng xuất hệ thống
- **Tác nhân chính:** Người dùng nội bộ
- **Tác nhân hỗ trợ:** Hệ thống
- **Mục tiêu:** Kết thúc phiên làm việc hiện tại, vô hiệu hóa token để đảm bảo an toàn.
- **Tiền điều kiện:** Người dùng đang trong phiên đăng nhập hợp lệ.
- **Hậu điều kiện:** Token bị đưa vào danh sách thu hồi, client xóa sạch dữ liệu phiên, chuyển hướng về trang đăng nhập.

#### Luồng sự kiện chính (Basic Flow)
1. Người dùng nhấn nút "Đăng xuất" trên thanh điều hướng.
2. Hệ thống hiển thị hộp thoại xác nhận.
3. Người dùng bấm "Xác nhận".
4. Hệ thống server đưa token hiện tại vào danh sách thu hồi (Token Blacklist / Invalidation Cache).
5. Client xóa token khỏi bộ nhớ trình duyệt.
6. Hệ thống chuyển hướng người dùng về trang Đăng nhập kèm thông báo đăng xuất thành công.

---

### UC-03: Đổi mật khẩu cá nhân

- **Mã Use Case:** `UC-03`
- **Tên Use Case:** Đổi mật khẩu cá nhân
- **Tác nhân chính:** Người dùng nội bộ
- **Tác nhân hỗ trợ:** Hệ thống
- **Mối quan hệ Use Case:** `<<extend>>` **UC-01: Đăng nhập hệ thống** *(Kích hoạt khi cờ `require_password_change = true`)*.
- **Mục tiêu:** Cho phép người dùng tự đổi mật khẩu mới để bảo mật hoặc bắt buộc đổi mật khẩu sau khi được cấp mới/reset.
- **Tiền điều kiện:** Người dùng đang đăng nhập hợp lệ HOẶC đang trong phiên đăng nhập tạm thời từ UC-01.
- **Hậu điều kiện:** Mật khẩu mới được băm và lưu vào CSDL; cờ `require_password_change` chuyển thành `false`; tự động ghi nhận nhật ký kiểm toán.

#### Luồng sự kiện chính (Basic Flow)
1. Người dùng truy cập form "Đổi mật khẩu" (hoặc được hệ thống chuyển hướng tự động từ UC-01).
2. Hệ thống hiển thị form gồm: Mật khẩu hiện tại, Mật khẩu mới, Xác nhận mật khẩu mới.
3. Người dùng nhập đầy đủ thông tin và nhấn "Lưu thay đổi".
4. Hệ thống kiểm tra hợp lệ dữ liệu:
   - Các trường không được để trống.
   - Mật khẩu hiện tại phải khớp với mật khẩu đang lưu trữ.
   - Mật khẩu mới phải khác mật khẩu hiện tại.
   - Mật khẩu mới thỏa mãn độ mạnh: tối thiểu 8 ký tự, gồm chữ hoa, chữ thường và chữ số.
   - Xác nhận mật khẩu mới phải khớp hoàn toàn với Mật khẩu mới.
5. Hệ thống băm mật khẩu mới bằng thuật toán an toàn (Bcrypt/Argon2/PBKDF2) và cập nhật vào CSDL.
6. Hệ thống cập nhật cờ `require_password_change = false`.
7. Hệ thống tự động ghi nhật ký kiểm toán hành động `USER_PASSWORD_CHANGE`.
8. Hệ thống vô hiệu hóa các phiên đã cấp trước khi đổi mật khẩu, gồm phiên hiện tại hoặc phiên tạm; thông báo thành công và yêu cầu đăng nhập lại bằng mật khẩu mới.

#### Luồng ngoại lệ (Exception Flows)
- **4a. Sai mật khẩu hiện tại:** Báo lỗi: *"Mật khẩu hiện tại không chính xác"*.
- **4b. Mật khẩu mới không đạt chuẩn hoặc trùng mật khẩu cũ:** Báo lỗi: *"Mật khẩu mới phải có ít nhất 8 ký tự, gồm chữ hoa, chữ thường, chữ số và không được trùng với mật khẩu cũ"*.
- **4c. Xác nhận mật khẩu không khớp:** Báo lỗi: *"Xác nhận mật khẩu mới không trùng khớp"*.

---

## NHÓM 2: QUẢN LÝ TÀI KHOẢN NGƯỜI DÙNG (ADMIN)

### UC-04: Xem danh sách và tìm kiếm người dùng (Base Use Case)

- **Mã Use Case:** `UC-04`
- **Tên Use Case:** Xem danh sách và tìm kiếm người dùng
- **Tác nhân chính:** Quản trị hệ thống
- **Tác nhân hỗ trợ:** Hệ thống
- **Mối quan hệ Use Case:** Màn hình trung tâm, là Use Case cơ sở bị `<<extend>>` bởi **UC-05, UC-06, UC-07, UC-08**.
- **Mục tiêu:** Cung cấp giao diện tra cứu, tìm kiếm và phân trang danh sách tài khoản người dùng nội bộ.
- **Tiền điều kiện:** Quản trị viên đã đăng nhập và tài khoản có quyền `USER_VIEW`.
- **Hậu điều kiện:** Bảng danh sách người dùng được hiển thị đúng tiêu chuẩn lọc/tìm kiếm.

#### Luồng sự kiện chính (Basic Flow)
1. Quản trị viên chọn mục "Quản lý người dùng" trên thanh điều hướng.
2. Hệ thống kiểm tra quyền `USER_VIEW`. Nếu hợp lệ, hệ thống truy vấn CSDL.
3. Hệ thống hiển thị bảng danh sách tài khoản:
   - Thanh công cụ: Ô tìm kiếm từ khóa, Bộ lọc Trạng thái (`Active`/`Locked`), Bộ lọc Vai trò, Nút "Thêm tài khoản mới".
   - Bảng dữ liệu: Tên đăng nhập, Họ và tên, Email, Số điện thoại, CCCD (ẩn một phần số dạng `******1234`), Danh sách vai trò, Trạng thái, Cột thao tác (Sửa, Khóa/Mở, Reset mật khẩu).
   - Thanh phân trang: Mặc định 10 dòng/trang.
4. Quản trị viên nhập từ khóa tìm kiếm (họ tên, username, email, CCCD, SĐT) hoặc chọn điều kiện lọc.
5. Hệ thống lọc dữ liệu và làm mới bảng hiển thị tương ứng.

#### Luồng ngoại lệ (Exception Flows)
- **2a. Không đủ quyền:** Nếu tài khoản không có quyền `USER_VIEW`, hệ thống chặn truy cập và trả về mã lỗi `403 Forbidden`.

---

### UC-05: Thêm mới tài khoản người dùng

- **Mã Use Case:** `UC-05`
- **Tên Use Case:** Thêm mới tài khoản người dùng
- **Tác nhân chính:** Quản trị hệ thống
- **Tác nhân hỗ trợ:** Hệ thống
- **Mối quan hệ Use Case:** `<<extend>>` **UC-04: Xem danh sách và tìm kiếm người dùng** *(Điểm mở rộng: Khi Quản trị viên nhấn nút "Thêm tài khoản mới")*.
- **Mục tiêu:** Khởi tạo tài khoản nhân viên mới với đầy đủ thông tin định danh và băm mật khẩu bảo mật.
- **Tiền điều kiện:** Quản trị viên đang ở màn hình UC-04 và có quyền `USER_CREATE`.
- **Hậu điều kiện:** Tài khoản mới được lưu vào CSDL ở trạng thái `Active`, gán vai trò ban đầu, tự động ghi nhật ký kiểm toán.

#### Luồng sự kiện chính (Basic Flow)
1. Quản trị viên nhấn nút "Thêm tài khoản mới" trên giao diện UC-04.
2. Hệ thống kiểm tra quyền `USER_CREATE` và mở modal form Tạo tài khoản gồm:
   - Tên đăng nhập `*`
   - Họ và tên `*`
   - Căn cước công dân (CCCD) `*`
   - Số điện thoại `*`
   - Địa chỉ Email `*`
   - Mật khẩu khởi tạo `*`
   - Chọn vai trò ban đầu, không gồm `ADMIN` (danh sách checkbox)
   - Thông báo bắt buộc đổi mật khẩu ở lần đăng nhập đầu tiên theo BR-ACC-05.
3. Quản trị viên nhập đầy đủ dữ liệu và nhấn "Lưu".
4. Hệ thống kiểm tra định dạng dữ liệu (Validation Rules):
   - CCCD: Đúng 12 ký tự số.
   - Số điện thoại: 10 chữ số hợp lệ của Việt Nam.
   - Email: Địa chỉ email hợp lệ chuẩn RFC 5322 (chấp nhận domain công ty như `@abclogistics.vn` hoặc `@gmail.com`).
   - Tên đăng nhập: 4–30 ký tự (chữ, số, gạch dưới, không dấu cách).
   - Mật khẩu khởi tạo: Thỏa cùng chính sách độ mạnh với mật khẩu người dùng tự đặt ở UC-03.
5. Hệ thống kiểm tra tính duy nhất trên toàn hệ thống: Tên đăng nhập, CCCD, Email, Số điện thoại chưa từng tồn tại trên CSDL.
6. Hệ thống thực hiện băm mật khẩu khởi tạo bằng thuật toán an toàn (Bcrypt/Argon2/PBKDF2).
7. Hệ thống lưu tài khoản vào CSDL với trạng thái `Active`, gắn cờ `require_password_change = true`, gán vai trò được chọn.
8. Hệ thống tự động ghi nhật ký kiểm toán hành động `USER_CREATE`.
9. Hệ thống đóng modal, thông báo thành công và cập nhật lại bảng danh sách ở UC-04.

#### Luồng ngoại lệ (Exception Flows)
- **4a. Sai định dạng dữ liệu:** Hệ thống hiển thị cảnh báo đỏ tại trường tương ứng: *"CCCD phải đúng 12 chữ số"*, *"Email không đúng định dạng"*, *"Số điện thoại không hợp lệ"*.
- **5a. Trùng lặp dữ liệu định danh:** Hệ thống báo lỗi cụ thể:
  - Trùng Username: *"Tên đăng nhập đã tồn tại trong hệ thống"*.
  - Trùng CCCD: *"Số CCCD này đã được đăng ký cho một tài khoản khác"*.
  - Trùng Email: *"Địa chỉ Email này đã được sử dụng"*.
  - Trùng Số điện thoại: *"Số điện thoại này đã được sử dụng"*.
- **7a. Tạo tài khoản Admin:** Nếu yêu cầu tạo tài khoản mang vai trò `ADMIN`, hệ thống từ chối; Admin ban đầu được đưa trực tiếp vào DB theo quyết định T01.3.

---

### UC-06: Cập nhật thông tin tài khoản

- **Mã Use Case:** `UC-06`
- **Tên Use Case:** Cập nhật thông tin tài khoản
- **Tác nhân chính:** Quản trị hệ thống
- **Tác nhân hỗ trợ:** Hệ thống
- **Mối quan hệ Use Case:** `<<extend>>` **UC-04: Xem danh sách và tìm kiếm người dùng** *(Điểm mở rộng: Khi Quản trị viên nhấn nút "Chỉnh sửa" tại một dòng tài khoản)*.
- **Mục tiêu:** Cập nhật thông tin nhân thân (Họ tên, SĐT, Email); đảm bảo tính bất biến của Username và CCCD.
- **Tiền điều kiện:** Quản trị viên có quyền `USER_UPDATE`; tài khoản đích không phải Admin.
- **Hậu điều kiện:** Dữ liệu mới được lưu vào CSDL, tự động ghi vết thay đổi Before/After vào nhật ký kiểm toán.

#### Luồng sự kiện chính (Basic Flow)
1. Quản trị viên nhấn nút "Chỉnh sửa" tại dòng tài khoản trên UC-04.
2. Hệ thống kiểm tra quyền `USER_UPDATE` và mở form Chỉnh sửa nạp sẵn dữ liệu cũ:
   - Tên đăng nhập: Chỉ đọc (`read-only`), không được phép sửa.
   - CCCD: Chỉ đọc (`read-only`), không được phép sửa.
   - Họ và tên: Cho phép sửa.
   - Số điện thoại: Cho phép sửa.
   - Email: Cho phép sửa.
3. Quản trị viên sửa đổi thông tin mong muốn và nhấn "Lưu thay đổi".
4. Hệ thống kiểm tra tính hợp lệ và kiểm tra trùng lặp Email/SĐT (nếu có thay đổi, phải đảm bảo không trùng với tài khoản khác).
5. Hệ thống cập nhật dữ liệu mới vào CSDL.
6. Hệ thống tự động ghi nhật ký kiểm toán hành động `USER_UPDATE` (lưu vết giá trị cũ và mới).
7. Hệ thống thông báo thành công và làm mới bảng dữ liệu UC-04.

#### Luồng ngoại lệ (Exception Flows)
- **4a. Trùng Email hoặc Số điện thoại:** Báo lỗi: *"Địa chỉ Email hoặc Số điện thoại mới đã được sử dụng bởi một tài khoản khác"*.

---

### UC-07: Khóa / Mở khóa tài khoản

- **Mã Use Case:** `UC-07`
- **Tên Use Case:** Khóa / Mở khóa tài khoản
- **Tác nhân chính:** Quản trị hệ thống
- **Tác nhân hỗ trợ:** Hệ thống
- **Mối quan hệ Use Case:** `<<extend>>` **UC-04: Xem danh sách và tìm kiếm người dùng** *(Điểm mở rộng: Khi Quản trị viên nhấn nút "Khóa" hoặc "Mở khóa")*.
- **Mục tiêu:** Đình chỉ tạm thời hoạt động của tài khoản (bắt buộc nhập lý do, ngắt phiên tức thì) hoặc khôi phục quyền truy cập.
- **Tiền điều kiện:** Quản trị viên có quyền `USER_LOCK`; tài khoản đích không phải Admin.
- **Hậu điều kiện:** Trạng thái tài khoản chuyển thành `Locked` hoặc `Active`. Nếu Khóa: mọi phiên/token hiện tại của người dùng bị ngắt ngay lập tức.

#### Luồng sự kiện chính (Basic Flow)
1. Quản trị viên nhấn nút "Khóa tài khoản" (hoặc "Mở khóa") tại dòng tài khoản trên UC-04.
2. Hệ thống kiểm tra quyền `USER_LOCK`.
3. Hệ thống kiểm tra quy tắc an toàn: Không cho phép Quản trị viên tự khóa tài khoản của chính mình.
4. Hệ thống hiển thị hộp thoại xác nhận:
   - Nếu Khóa: Bắt buộc Quản trị viên nhập **Lý do khóa** (tối thiểu 10 ký tự). Cảnh báo: *"Tài khoản sẽ bị ngắt kết nối ngay lập tức khỏi hệ thống"*.
   - Nếu Mở khóa: Hiển thị thông báo xác nhận mở khóa tài khoản.
5. Quản trị viên nhập lý do và bấm "Xác nhận".
6. Hệ thống cập nhật trạng thái tài khoản sang `Locked` (hoặc `Active`).
7. **Cơ chế thu hồi phiên tức thì (Real-time Invalidation):** Nếu là thao tác Khóa, hệ thống gửi thông điệp đưa token của tài khoản bị khóa vào danh sách thu hồi (Token Blacklist / Invalidation Cache). Mọi request tiếp theo của người dùng này từ client/mobile sẽ bị từ chối với mã lỗi `401 Unauthorized`.
8. Hệ thống tự động ghi nhật ký kiểm toán hành động `USER_LOCK` hoặc `USER_UNLOCK` kèm lý do.
9. Hệ thống thông báo thành công và cập nhật trạng thái hiển thị trên UC-04.

#### Luồng ngoại lệ (Exception Flows)
- **3a. Tự khóa tài khoản Admin của chính mình:** Hệ thống chặn và báo lỗi: *"Bạn không thể tự khóa tài khoản của chính mình để tránh mất quyền quản trị hệ thống"*.
- **3b. Khóa/mở tài khoản Admin khác:** Hệ thống từ chối vì US không quản lý tài khoản Admin.
- **5a. Bỏ trống lý do khóa:** Hệ thống báo lỗi: *"Vui lòng nhập lý do khóa tài khoản (tối thiểu 10 ký tự)"*.

---

### UC-08: Đặt lại (Reset) mật khẩu người dùng

- **Mã Use Case:** `UC-08`
- **Tên Use Case:** Đặt lại mật khẩu người dùng
- **Tác nhân chính:** Quản trị hệ thống
- **Tác nhân hỗ trợ:** Hệ thống
- **Mối quan hệ Use Case:** `<<extend>>` **UC-04: Xem danh sách và tìm kiếm người dùng** *(Điểm mở rộng: Khi Quản trị viên nhấn nút "Reset mật khẩu")*.
- **Mục tiêu:** Giúp Quản trị viên xử lý trường hợp nhân sự quên mật khẩu hoặc kẹt tài khoản; cấp mật khẩu mới tạm thời. Chính sách đổi mật khẩu bắt buộc ở lần đăng nhập tới đang chờ T01.3 chốt.
- **Tiền điều kiện:** Quản trị viên có quyền `USER_RESET_PASSWORD`; tài khoản đích không phải Admin.
- **Hậu điều kiện:** Mật khẩu tạm thời được băm và lưu vào CSDL; cờ `require_password_change` theo chính sách T01.3; mọi phiên cũ bị thu hồi; tự động ghi nhật ký kiểm toán.

#### Luồng sự kiện chính (Basic Flow)
1. Quản trị viên nhấn nút "Đặt lại mật khẩu" tại dòng tài khoản trên UC-04.
2. Hệ thống kiểm tra quyền `USER_RESET_PASSWORD` và hiển thị popup "Đặt lại mật khẩu":
   - Quản trị viên có thể nhập mật khẩu mới tạm thời HOẶC nhấn nút "Tạo mật khẩu ngẫu nhiên".
   - Hiển thị chính sách đổi mật khẩu ở lần đăng nhập tiếp theo theo BR-ACC-05 (đang đề xuất bắt buộc, chờ T01.3 chốt).
3. Quản trị viên nhấn "Xác nhận đặt lại".
4. Hệ thống băm mật khẩu mới bằng thuật toán an toàn và lưu vào CSDL.
5. Hệ thống cập nhật cờ `require_password_change` theo chính sách được chốt ở T01.3.
6. Hệ thống tự động ghi nhật ký kiểm toán hành động `USER_PASSWORD_RESET`.
7. Hệ thống vô hiệu hóa các phiên đã cấp cho tài khoản trước khi reset mật khẩu. Hệ thống hiển thị thông báo thành công và cung cấp mật khẩu tạm thời để Quản trị viên bàn giao cho nhân sự.

---

## NHÓM 3: QUẢN LÝ VAI TRÒ & PHÂN QUYỀN (ADMIN)

### UC-09: Xem danh mục vai trò hệ thống (Base Use Case)

- **Mã Use Case:** `UC-09`
- **Tên Use Case:** Xem danh mục vai trò hệ thống
- **Tác nhân chính:** Quản trị hệ thống
- **Tác nhân hỗ trợ:** Hệ thống
- **Mục tiêu:** Cung cấp cho Quản trị viên cái nhìn tổng thể về các vai trò trong doanh nghiệp và danh mục quyền chức năng thuộc về từng vai trò.
- **Tiền điều kiện:** Quản trị viên đã đăng nhập và có quyền `ROLE_VIEW`.
- **Hậu điều kiện:** Danh sách vai trò và quyền hạn được hiển thị rõ ràng.

#### Luồng sự kiện chính (Basic Flow)
1. Quản trị viên chọn mục "Quản lý vai trò & quyền" trên thanh điều hướng.
2. Hệ thống kiểm tra quyền `ROLE_VIEW`.
3. Hệ thống hiển thị danh sách 6 vai trò hệ thống cốt lõi:
   - `ADMIN`: Quản trị hệ thống
   - `SALES`: Bộ phận Kinh doanh
   - `OPERATIONS`: Bộ phận Khai thác
   - `ACCOUNTING`: Bộ phận Kế toán
   - `LEGAL`: Bộ phận Pháp chế
   - `BOD`: Ban Giám đốc
   Và các vai trò tùy biến nếu có.
4. Khi Quản trị viên chọn một vai trò cụ thể, hệ thống hiển thị chi tiết danh mục các quyền chức năng (Permissions) đang gắn với vai trò đó.
5. Nếu có quyền `ROLE_MANAGE`, Quản trị viên có thể chuyển sang UC-13 để tạo hoặc UC-14 để sửa thông tin vai trò.

---

### UC-10: Cấu hình cấp / thu hồi quyền cho vai trò

- **Mã Use Case:** `UC-10`
- **Tên Use Case:** Cấu hình cấp / thu hồi quyền cho vai trò
- **Tác nhân chính:** Quản trị hệ thống
- **Tác nhân hỗ trợ:** Hệ thống
- **Mục tiêu:** Quản trị viên cấp thêm hoặc thu hồi bớt quyền chức năng của một vai trò; đảm bảo thay đổi có hiệu lực ngay lập tức đối với tất cả người dùng thuộc vai trò đó.
- **Tiền điều kiện:** Quản trị viên có quyền `PERM_ASSIGN`.
- **Hậu điều kiện:** Bảng liên kết quyền của vai trò được cập nhật; xóa cache quyền tức thì; tự động ghi nhật ký kiểm toán.

#### Luồng sự kiện chính (Basic Flow)
1. Tại màn hình chi tiết vai trò, Quản trị viên chọn "Cấu hình phân quyền".
2. Hệ thống kiểm tra quyền `PERM_ASSIGN`.
3. Hệ thống hiển thị cây danh mục quyền chức năng có checkbox (nhóm theo: Tài khoản, Vai trò, Khách hàng, Hợp đồng, Bảng giá, Sản lượng, Bảng thanh toán, Phê duyệt).
4. Quản trị viên tích chọn để cấp thêm quyền, hoặc bỏ tích để thu hồi quyền.
5. Quản trị viên nhấn nút "Lưu phân quyền".
6. Hệ thống hiển thị cảnh báo: *"Thay đổi quyền sẽ có hiệu lực tức thì đối với mọi người dùng đang giữ vai trò này. Bạn có chắc chắn muốn lưu?"*.
7. Quản trị viên chọn "Xác nhận".
8. Hệ thống kiểm tra thay đổi không làm mất toàn bộ khả năng quản trị tài khoản và phân quyền của các Admin đang hoạt động, rồi cập nhật bảng liên kết `Role_Permissions` trong CSDL.
9. Hệ thống làm mất hiệu lực dữ liệu quyền cũ của toàn bộ người dùng đang nắm giữ vai trò này. Ở request tiếp theo, việc kiểm tra quyền dùng tập quyền hiện hành, kể cả với phiên đang hoạt động; cách đồng bộ cache/token được chốt trong thiết kế xác thực và API.
10. Hệ thống tự động ghi nhật ký kiểm toán hành động `PERM_UPDATE_FOR_ROLE` (ghi vết danh sách quyền thêm vào/bị gỡ bỏ).
11. Hệ thống thông báo cập nhật quyền thành công.

#### Luồng ngoại lệ (Exception Flows)
- **8a. Mất quyền quản trị cuối cùng:** Từ chối cập nhật và giữ nguyên tập quyền hiện tại.

---

### UC-11: Gán / Gỡ vai trò cho người dùng

- **Mã Use Case:** `UC-11`
- **Tên Use Case:** Gán / Gỡ vai trò cho người dùng
- **Tác nhân chính:** Quản trị hệ thống
- **Tác nhân hỗ trợ:** Hệ thống
- **Mục tiêu:** Thiết lập một hoặc nhiều vai trò không phải `ADMIN` cho tài khoản thường; bảo đảm hiệu lực tức thì.
- **Tiền điều kiện:** Quản trị viên có quyền `ROLE_ASSIGN`.
- **Hậu điều kiện:** Bảng liên kết `User_Roles` được cập nhật; danh sách quyền hợp nhất của người dùng thay đổi ngay lập tức; tự động ghi nhật ký kiểm toán.

#### Luồng sự kiện chính (Basic Flow)
1. Tại màn hình Quản lý người dùng hoặc tại chi tiết tài khoản, Quản trị viên chọn thao tác "Gán vai trò".
2. Hệ thống kiểm tra quyền `ROLE_ASSIGN`.
3. Hệ thống hiển thị danh sách các vai trò được phép gán, không gồm `ADMIN`, dưới dạng multi-select checkbox.
4. Quản trị viên tích chọn một hoặc nhiều vai trò cần gán (hoặc bỏ tích vai trò cần gỡ).
5. Quản trị viên nhấn "Lưu gán vai trò".
6. Hệ thống kiểm tra tài khoản đích không phải Admin và yêu cầu không gán/gỡ vai trò `ADMIN`.
7. Hệ thống cập nhật bảng liên kết `User_Roles` trong CSDL.
8. Hệ thống làm mất hiệu lực dữ liệu quyền cũ của tài khoản này để request tiếp theo kiểm tra quyền hiện hành.
9. Hệ thống tự động ghi nhật ký kiểm toán hành động `ROLE_ASSIGN_TO_USER` (ghi rõ các vai trò được thêm và gỡ).
10. Hệ thống thông báo thành công.

#### Luồng ngoại lệ (Exception Flows)
- **6a. Tài khoản hoặc vai trò Admin:** Hệ thống từ chối yêu cầu quản lý tài khoản Admin hoặc gán/gỡ vai trò `ADMIN` qua US.

---

### UC-13: Tạo vai trò

- **Mã Use Case:** `UC-13`
- **Tác nhân chính:** Quản trị hệ thống
- **Mục tiêu:** Tạo vai trò tùy biến để quản lý quyền theo vai trò như phạm vi T01.1.
- **Tiền điều kiện:** Quản trị viên đã đăng nhập và có quyền `ROLE_MANAGE`.
- **Hậu điều kiện:** Vai trò mới có mã định danh, tên, mô tả và chưa được cấp quyền cho đến khi Admin thực hiện UC-10; thao tác được ghi nhật ký kiểm toán.

#### Luồng sự kiện chính (Basic Flow)
1. Quản trị viên mở danh mục vai trò ở UC-09 và chọn "Tạo vai trò".
2. Hệ thống kiểm tra quyền `ROLE_MANAGE` và hiển thị biểu mẫu mã vai trò, tên và mô tả.
3. Quản trị viên nhập thông tin và xác nhận.
4. Hệ thống kiểm tra các trường bắt buộc và mã vai trò chưa tồn tại.
5. Hệ thống lưu vai trò, ghi nhật ký `ROLE_CREATE` với người thực hiện và thông tin vai trò, rồi hiển thị vai trò mới trong danh mục.

#### Luồng ngoại lệ (Exception Flows)
- **2a. Thiếu quyền:** Từ chối thao tác với `403 Forbidden`.
- **4a. Thiếu thông tin hoặc trùng mã:** Không lưu; báo trường cần sửa và cho phép nhập lại.

---

### UC-14: Cập nhật vai trò

- **Mã Use Case:** `UC-14`
- **Tác nhân chính:** Quản trị hệ thống
- **Mục tiêu:** Cập nhật tên và mô tả vai trò mà không thay đổi mã định danh; việc cấp/thu hồi quyền thực hiện ở UC-10.
- **Tiền điều kiện:** Quản trị viên đã đăng nhập và có quyền `ROLE_MANAGE`.
- **Hậu điều kiện:** Thông tin vai trò được cập nhật và thay đổi trước/sau được ghi nhật ký kiểm toán.

#### Luồng sự kiện chính (Basic Flow)
1. Quản trị viên chọn một vai trò trong UC-09 và chọn "Chỉnh sửa".
2. Hệ thống kiểm tra quyền `ROLE_MANAGE`, hiển thị mã vai trò chỉ đọc cùng tên và mô tả hiện tại.
3. Quản trị viên sửa thông tin và xác nhận.
4. Hệ thống kiểm tra các trường bắt buộc rồi lưu thay đổi.
5. Hệ thống ghi nhật ký `ROLE_UPDATE` và hiển thị thông tin mới.

#### Luồng ngoại lệ (Exception Flows)
- **2a. Thiếu quyền:** Từ chối thao tác với `403 Forbidden`.
- **4a. Thiếu thông tin hoặc vai trò không còn tồn tại:** Không lưu; thông báo lý do để Quản trị viên kiểm tra lại.

---

## NHÓM 4: NHẬT KÝ KIỂM TOÁN (ADMIN)

### UC-12: Tra cứu nhật ký thay đổi tài khoản và phân quyền

- **Mã Use Case:** `UC-12`
- **Tên Use Case:** Tra cứu nhật ký thay đổi tài khoản và phân quyền
- **Tác nhân chính:** Quản trị hệ thống
- **Tác nhân hỗ trợ:** Hệ thống
- **Mục tiêu:** Cho phép Quản trị viên tra cứu, tìm kiếm, đối soát lịch sử mọi biến động phát sinh đối với tài khoản, vai trò, quyền và mật khẩu trong toàn hệ thống.
- **Tiền điều kiện:** Quản trị viên đã đăng nhập và có quyền `AUDIT_VIEW`.
- **Hậu điều kiện:** Bảng dữ liệu nhật ký được hiển thị chính xác, bảo đảm tính bất biến (Append-Only, không thể sửa/xóa).

#### Luồng sự kiện chính (Basic Flow)
1. Quản trị viên chọn mục "Nhật ký kiểm toán / Audit Log" trên thanh điều hướng.
2. Hệ thống kiểm tra quyền `AUDIT_VIEW`.
3. Hệ thống truy vấn kho dữ liệu kiểm toán và hiển thị bảng nhật ký gồm:
   - Thời điểm thực hiện (Timestamp)
   - Người thực hiện (Username, Họ tên)
   - Loại hành động (Tạo tài khoản, Sửa tài khoản, Khóa, Mở khóa, Đổi mật khẩu, Reset mật khẩu, Gán vai trò, Thu hồi quyền)
   - Đối tượng bị tác động (Tên tài khoản hoặc Tên vai trò)
   - Tóm tắt nội dung thay đổi
4. Quản trị viên có thể:
   - Lọc theo khoảng thời gian (Từ ngày – Đến ngày).
   - Lọc theo loại hành động.
   - Tìm kiếm theo người thực hiện hoặc đối tượng bị tác động.
5. Khi Quản trị viên nhấn vào một dòng bản ghi, hệ thống hiển thị chi tiết:
   - Toàn bộ thông tin ngữ cảnh.
   - Bảng so sánh dữ liệu Trước (Before) và Sau (After) dạng JSON/bảng so sánh.
   - Lý do thao tác (đặc biệt là lý do khóa tài khoản).
   - Với đổi/reset mật khẩu, chỉ hiển thị loại hành động và metadata; không ghi hoặc hiển thị mật khẩu cũ/mới, mật khẩu tạm, hash hay token trong Before/After.
6. Quản trị viên xem thông tin đối soát và đóng cửa sổ.

---

## 3. Hệ thống Quy tắc nghiệp vụ nền tảng (Business Rules)

| Mã quy tắc | Tên quy tắc nghiệp vụ | Chi tiết ràng buộc kỹ thuật |
| :--- | :--- | :--- |
| **BR-ACC-01** | **Thông tin định danh bắt buộc** | Tạo tài khoản bắt buộc phải có đủ: Tên đăng nhập, Mật khẩu khởi tạo, Họ và tên, CCCD, Số điện thoại và Email. |
| **BR-ACC-02** | **Tính duy nhất tuyệt đối** | Tên đăng nhập, CCCD (12 chữ số), Số điện thoại (10 chữ số) và Email là duy nhất trên toàn hệ thống; không được trùng lặp giữa hai tài khoản bất kỳ. |
| **BR-ACC-03** | **Định dạng Email linh hoạt (B2B)** | Chấp nhận mọi địa chỉ email hợp lệ theo chuẩn RFC 5322 (bao gồm cả email domain doanh nghiệp như `@abclogistics.vn` và `@gmail.com` khi demo/kiểm thử). |
| **BR-ACC-04** | **Bảo mật mật khẩu** | Mật khẩu không bao giờ được lưu trữ dưới dạng văn bản rõ; bắt buộc băm bằng thuật toán bảo mật cao có muối (Salted Hash: Bcrypt / Argon2 / PBKDF2). |
| **BR-ACC-05** | **Đổi mật khẩu sau cấp mới/reset** | Tài khoản thường mới tạo luôn mang `require_password_change = true` và phải đổi mật khẩu ở lần đăng nhập đầu tiên. Sau Admin reset, việc bắt buộc đổi mật khẩu vẫn chờ T01.3 chốt; UC-01 chỉ áp dụng luồng này khi cờ thực tế là `true`. |
| **BR-ACC-06** | **Admin ban đầu** | Tài khoản Admin ban đầu được đưa trực tiếp vào DB với mật khẩu băm. US không tạo, sửa, khóa, reset mật khẩu hoặc gán/gỡ vai trò `ADMIN` cho tài khoản Admin; Admin được tự đổi mật khẩu. Thay đổi quyền theo vai trò không được làm mất toàn bộ khả năng quản trị của Admin ban đầu. |
| **BR-PERM-01** | **Tổng hợp quyền đa vai trò (Union)** | Một tài khoản có thể có nhiều vai trò. Danh sách quyền có hiệu lực bằng hợp (Union) của tất cả quyền thuộc các vai trò được gán. |
| **BR-PERM-02** | **Hiệu lực phân quyền tức thì** | Mọi thay đổi về Khóa tài khoản, Gán/gỡ vai trò hoặc Cấp/thu hồi quyền phải có hiệu lực ngay lập tức đối với các request tiếp theo, không đợi phiên đăng nhập tự hết hạn. |
| **BR-PERM-03** | **Phân biệt quyền chức năng và APR-01** | Phân hệ US-20 chỉ quản lý và cấp phát **Quyền chức năng** (ví dụ: quyền duyệt hồ sơ `APPROVAL_ACTION`). Để được duyệt một hồ sơ cụ thể trong nghiệp vụ, người dùng bắt buộc phải thỏa mãn thêm điều kiện **Assignee của bước hiện tại** theo quy tắc `APR-01`. |
| **BR-AUDIT-01** | **Bắt buộc ghi vết kiểm toán (Append-Only)** | Bảng nhật ký kiểm toán chỉ cho phép ghi mới (`INSERT`) và đọc (`SELECT`). Nghiêm cấm hoàn toàn các thao tác sửa (`UPDATE`) hoặc xóa (`DELETE`), kể cả đối với Quản trị viên cấp cao. Không ghi mật khẩu, mật khẩu tạm, hash hoặc token trong dữ liệu trước/sau. |
