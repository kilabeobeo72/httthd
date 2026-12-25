# Ma trận Vai trò và Quyền hạn (T02)

**Quyết định Gói A ngày 25/12/2026.** Kinh doanh phụ trách cần `CONTRACT_CREATE` để tạo bản sửa từ hợp đồng bị từ chối, `ANNEX_CREATE` để lập/gửi phụ lục và `CONTRACT_CANCEL` để lập/gửi yêu cầu hủy. Bước duyệt yêu cầu hủy thuộc Ban Giám đốc được giao trong F1. Quyền xem theo chủ hồ sơ, Admin hoặc lịch sử được giao của chính hồ sơ. Xem [thiết kế F2/F3](f2-f3-contract-lifecycle-design.md#quyết-định-triển-khai).

- **Mã công việc:** T02
- **Tên công việc:** Lập ma trận vai trò và quyền
- **Thuộc US:** US — Quản lý người dùng và phân quyền
- **Sprint:** Sprint 1 (27/10/2026 – 28/10/2026)
- **Người thực hiện chính:** TV2 (Quy)
- **Người phối hợp / Rà soát:** TV1 (Cường)
- **Tài liệu căn cứ:**
  - `docs/requirements/QTKD_DATH.pdf` (Đề bài tổng thể hệ thống QTKD logistics, mục 2, 4, quy tắc CTR, PRC, PAY, APR-01)
  - `docs/requirements/QTKD_DATH.xlsm` (Kế hoạch phân công Sprint 1, 2, 3)
  - `docs/requirements/us-scope.md` (Phạm vi nghiệp vụ T01.1 đã chốt, ghi chú WS2)
  - `docs/requirements/use-cases.md` (Đặc tả Use Case của US ở task T01.2)

---

> ### Mục tiêu của tài liệu:
> 1. Thiết lập bảng danh mục quyền chức năng chuẩn hóa và phân bổ quyền cho **6 vai trò nền tảng** trong doanh nghiệp logistics.
> 2. Định nghĩa quy tắc **tổng hợp quyền khi một tài khoản có nhiều vai trò** và cơ chế **hiệu lực tức thì**.
> 3. Làm rõ ranh giới cốt lõi giữa **Quyền chức năng (Functional Permission)** của US và **Quyền theo ngữ cảnh quy trình (Contextual Workflow Authorization - APR-01, WS2)**.

---

# PHẦN 1: DANH MỤC QUYỀN CHỨC NĂNG CHUẨN HÓA (PERMISSION DICTIONARY)

Các mã quyền chức năng được đặt theo quy ước `MODULE_ACTION`. Cách lưu và kiểm tra quyền hiện hành được chốt cùng thiết kế xác thực/API, bảo đảm thay đổi quyền có hiệu lực với phiên đang hoạt động theo T01.1:

### 1.1. Nhóm quyền Phân hệ Quản lý người dùng và Phân quyền (US)
*(Nhóm quyền thuộc phạm vi phát triển trực tiếp của US)*

| Mã quyền (Permission Code) | Tên quyền chức năng | Mô tả chi tiết |
| :--- | :--- | :--- |
| `AUTH_CHANGE_PASSWORD` | Đổi mật khẩu cá nhân | Cho phép người dùng đang đăng nhập tự đổi mật khẩu của chính mình. |
| `USER_VIEW` | Xem danh sách người dùng | Xem danh sách phân trang, tìm kiếm, lọc và xem thông tin cơ bản của tài khoản người dùng nội bộ. |
| `USER_CREATE` | Thêm mới tài khoản | Tạo tài khoản thường với đầy đủ thông tin định danh (CCCD 12 số, SĐT 10 số, email hợp lệ, username, mật khẩu khởi tạo); bắt buộc đổi mật khẩu ở lần đăng nhập đầu tiên; không tạo Admin qua US. |
| `USER_RESET_PASSWORD` | Đặt lại mật khẩu | Quản trị viên cấp lại mật khẩu tạm thời cho tài khoản thường khi bị kẹt/quên mật khẩu; reset đồng thời chuyển tài khoản `Locked` sang `Active`, thu hồi mọi phiên cũ và buộc đổi mật khẩu ở lần đăng nhập tiếp theo. |
| `USER_LOCK` | Khóa / Mở khóa tài khoản | Khóa tài khoản thường với lý do, vô hiệu hóa mọi phiên ngay; mở khóa cho phép đăng nhập mới nhưng không khôi phục phiên cũ. Không áp dụng cho tài khoản Admin. |
| `ROLE_VIEW` | Xem danh mục vai trò | Xem danh sách vai trò hệ thống và các quyền chức năng thuộc về từng vai trò. |
| `ROLE_MANAGE` | Tạo / Sửa vai trò | Tạo vai trò tùy biến; cập nhật tên và mô tả của vai trò gốc hoặc tùy biến. Mã định danh của vai trò không được thay đổi. |
| `ROLE_ASSIGN` | Gán vai trò cho người dùng | Gán hoặc thu hồi vai trò không phải `ADMIN` của tài khoản thường (cho phép gán nhiều vai trò, hiệu lực tức thì). |
| `PERM_ASSIGN` | Cấu hình quyền cho vai trò | Cấp thêm hoặc thu hồi bớt danh mục quyền chức năng của một vai trò (hiệu lực tức thì toàn hệ thống). |
| `AUDIT_VIEW` | Xem nhật ký kiểm toán | Tra cứu, tìm kiếm, lọc lịch sử biến động và xem so sánh dữ liệu Before/After (Append-Only). |

---

### 1.2. Nhóm quyền Nghiệp vụ Logistics tổng thể (Tham chiếu đề bài & Ghi chú WS2)
*(Danh mục quyền tham chiếu đóng vai trò dữ liệu mẫu/seed data để Quản trị viên phân quyền cho các phòng ban nghiệp vụ; việc xử lý dữ liệu chi tiết do các phân hệ tương ứng thực hiện khi triển khai)*

| Mã quyền (Permission Code) | Phân hệ nghiệp vụ | Mô tả thao tác nghiệp vụ | Căn cứ đề bài / Ghi chú WS2 |
| :--- | :--- | :--- | :--- |
| **Quản lý Khách hàng** | | | |
| `CUSTOMER_VIEW` | Khách hàng | Tra cứu, xem danh sách và hồ sơ khách hàng. | Mục 4.1: Tra cứu hợp đồng, bảng giá, BTT theo khách hàng. |
| `CUSTOMER_MANAGE` | Khách hàng | Tạo mới, cập nhật thông tin và tạm ngưng khách hàng. | Mục 4.1: Nghiệp vụ phòng Kinh doanh. |
| **Quản lý Hợp đồng & Phụ lục** | | | |
| `CONTRACT_VIEW` | Hợp đồng | Xem danh sách, chi tiết hợp đồng, phụ lục và tiến độ phê duyệt. | Mục 4.2. |
| `CONTRACT_CREATE` | Hợp đồng | Tạo mới hồ sơ hợp đồng dịch vụ logistics. | Mục 4.2: Nghiệp vụ phòng Kinh doanh. |
| `CONTRACT_UPDATE` | Hợp đồng | Chỉnh sửa hợp đồng khi còn ở trạng thái `Draft` hoặc `Revision Requested`. | Quy tắc CTR-01. |
| `CONTRACT_SUBMIT` | Hợp đồng | Gửi hồ sơ hợp đồng vào quy trình phê duyệt rà soát. | Quy tắc CTR-02, CTR-03. |
| `ANNEX_CREATE` | Hợp đồng | Tạo phụ lục khi thay đổi điều khoản quan trọng của hợp đồng Approved hoặc Active. | Mục 4.3 & Quy tắc CTR-07. |
| `CONTRACT_CANCEL` | Hợp đồng | Lập và trình yêu cầu hủy hợp đồng đang hiệu lực. Ban Giám đốc được giao xử lý yêu cầu qua F1. | CTR-06 và thiết kế F2/F3. |
| **Quản lý Bảng giá** | | | |
| `PRICELIST_VIEW` | Bảng giá | Xem danh mục, chi tiết các phiên bản bảng giá dịch vụ. | Mục 4.4. |
| `PRICELIST_CREATE` | Bảng giá | Tạo bảng giá mới hoặc tạo phiên bản mới (Version). | Mục 4.4 & Quy tắc PRC-01, PRC-04. |
| `PRICELIST_UPDATE` | Bảng giá | Chỉnh sửa bảng giá Draft; việc sửa bảng giá Rejected chỉ áp dụng nếu nhóm chốt cho phép. | Quy tắc PRC-06. |
| `PRICELIST_SUBMIT` | Bảng giá | Gửi bảng giá trình phê duyệt hiệu lực. | Mục 4.4. |
| **Quản lý Sản lượng** | | | |
| `VOLUME_VIEW` | Sản lượng | Xem bảng ghi nhận sản lượng thực tế (container, tấn, chuyến, lưu kho). | Mục 4.5. |
| `VOLUME_INPUT` | Sản lượng | Nhập số liệu và điều chỉnh sản lượng trước khi khóa kỳ. | Mục 4.5: Nghiệp vụ phòng Khai thác. |
| `VOLUME_LOCK` | Sản lượng | Khóa kỳ sản lượng; sau khi khóa không được sửa nếu không có quyền đặc biệt. | Mục 4.5: Quyền kiểm soát kỳ sản lượng. |
| `VOLUME_CONFIRM_SUBMIT` | Sản lượng | Đối soát sản lượng thực tế và gửi duyệt kết quả đối soát. | **Theo WS2:** Bộ phận Khai thác thực hiện gửi duyệt đối soát. |
| **Quản lý Bảng thanh toán (BTT)** | | | |
| `PAYMENT_VIEW` | Bảng thanh toán | Xem danh sách BTT, chi tiết dịch vụ, đơn giá, thuế và tổng tiền. | Mục 4.6. |
| `PAYMENT_CREATE` | Bảng thanh toán | Lập BTT từ Hợp đồng đến kỳ, Bảng giá hiệu lực và Sản lượng đã chốt. | **Theo WS2:** Chỉ người phụ trách hợp đồng mới được tạo BTT. |
| `PAYMENT_UPDATE` | Bảng thanh toán | Chỉnh sửa, đối chiếu có kiểm soát các dòng chi phí trước khi trình duyệt. | Mục 4.6. |
| `PAYMENT_SUBMIT` | Bảng thanh toán | Gửi bảng thanh toán trình phê duyệt nội bộ. | Quy tắc PAY-04. |
| `PAYMENT_ADJUST` | Bảng thanh toán | Lập hồ sơ điều chỉnh đối với BTT đã duyệt/đã ký khi phát hiện sai sót. | Mục 4.6 & Quy tắc PAY-05. |
| **Phê duyệt & Ký điện tử** | | | |
| `APPROVAL_ACTION` | Phê duyệt chung | Thực hiện thao tác Duyệt (Approve), Từ chối (Reject), Yêu cầu sửa (Revise). | Mục 4.7 & Quy tắc APR-01 (gắn với Assignee bước duyệt). |
| `ESIGN_REQUEST` | Ký điện tử | Gửi hồ sơ BTT/Hợp đồng đã Approved nội bộ sang dịch vụ ký điện tử. | Mục 4.8 & Quy tắc PAY-06. |
| **Thông báo & Cấu hình** | | | |
| `NOTIFICATION_VIEW` | Thông báo | Xem danh sách thông báo và đánh dấu đã đọc. | Mục 4.9. |
| `WORKFLOW_CONFIG` | Cấu hình hệ thống | Cấu hình quy trình phê duyệt và định nghĩa loại hồ sơ. | Mục 2: Nghiệp vụ Quản trị hệ thống. |

---

# PHẦN 2: BẢNG MA TRẬN VAI TRÒ VS QUYỀN HẠN (ROLE-PERMISSION MATRIX)

### 2.1. Danh mục 6 Vai trò Nền tảng (Core Roles)
1. **`ADMIN` (Quản trị hệ thống):** Quản lý toàn diện tài khoản, vai trò, phân quyền, cấu hình quy trình và nhật ký hệ thống.
2. **`SALES` (Phòng Kinh doanh):** Quản lý khách hàng, khởi tạo hợp đồng, phụ lục, đề xuất bảng giá và theo dõi ký kết.
3. **`OPERATIONS` (Phòng Khai thác):** Ghi nhận sản lượng thực tế, kiểm tra vận hành, khóa kỳ, đối soát và gửi duyệt đối soát sản lượng.
4. **`ACCOUNTING` (Phòng Kế toán):** Kiểm tra hồ sơ thanh toán, lập/chỉnh sửa/điều chỉnh BTT, gửi duyệt BTT và theo dõi ký kết thanh toán.
5. **`LEGAL` (Phòng Pháp chế):** Rà soát pháp lý hợp đồng, phụ lục, tham gia các bước phê duyệt chuyên môn.
6. **`BOD` (Ban Giám đốc):** Phê duyệt cấp cao đối với hợp đồng, bảng giá, bảng thanh toán và các hồ sơ quan trọng.

---

### 2.2. Bảng Ma trận Phân quyền Chi tiết

*Ký hiệu:*
- `✔` : Có quyền chức năng.
- `-` : Không có quyền (Hệ thống chặn `403 Forbidden`).
- `(*)` : Có quyền chức năng nhưng khi thực thi bắt buộc thỏa mãn thêm **Điều kiện ngữ cảnh Workflow / Người phụ trách**.

| Nhóm chức năng | Mã quyền chức năng (Permission Code) | `ADMIN` (Quản trị) | `SALES` (Kinh doanh) | `OPERATIONS` (Khai thác) | `ACCOUNTING` (Kế toán) | `LEGAL` (Pháp chế) | `BOD` (Ban Giám đốc) |
| :--- | :--- | :---: | :---: | :---: | :---: | :---: | :---: |
| **Xác thực cá nhân** | `AUTH_CHANGE_PASSWORD` | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ |
| **Quản lý tài khoản (US)** | `USER_VIEW` | ✔ | - | - | - | - | - |
| | `USER_CREATE` | ✔ | - | - | - | - | - |
| | `USER_RESET_PASSWORD` | ✔ | - | - | - | - | - |
| | `USER_LOCK` | ✔ | - | - | - | - | - |
| **Quản lý vai trò & quyền (US)** | `ROLE_VIEW` | ✔ | - | - | - | - | - |
| | `ROLE_MANAGE` | ✔ | - | - | - | - | - |
| | `ROLE_ASSIGN` | ✔ | - | - | - | - | - |
| | `PERM_ASSIGN` | ✔ | - | - | - | - | - |
| **Nhật ký kiểm toán (US)** | `AUDIT_VIEW` | ✔ | - | - | - | - | - |
| **Cấu hình hệ thống** | `WORKFLOW_CONFIG` | ✔ | - | - | - | - | - |
| **Thông báo** | `NOTIFICATION_VIEW` | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ |
| **Quản lý Khách hàng** | `CUSTOMER_VIEW` | ✔ | ✔ `(*)` | ✔ `(*)` | ✔ `(*)` | ✔ `(*)` | ✔ `(*)` |
| | `CUSTOMER_MANAGE` | - | ✔ `(*)` | - | - | - | - |
| **Quản lý Hợp đồng & Phụ lục** | `CONTRACT_VIEW` | ✔ | ✔ `(*)` | ✔ `(*)` | ✔ `(*)` | ✔ `(*)` | ✔ `(*)` |
| | `CONTRACT_CREATE` | - | ✔ | - | - | - | - |
| | `CONTRACT_UPDATE` | - | ✔ `(*)` | - | - | - | - |
| | `CONTRACT_SUBMIT` | - | ✔ `(*)` | - | - | - | - |
| | `ANNEX_CREATE` | - | ✔ `(*)` | - | - | - | - |
| | `CONTRACT_CANCEL` | - | ✔ `(*)` | - | - | - | - |
| **Quản lý Bảng giá** | `PRICELIST_VIEW` | ✔ | ✔ `(*)` | ✔ `(*)` | ✔ `(*)` | ✔ `(*)` | ✔ `(*)` |
| | `PRICELIST_CREATE` | - | ✔ | - | - | - | - |
| | `PRICELIST_UPDATE` | - | ✔ `(*)` | - | - | - | - |
| | `PRICELIST_SUBMIT` | - | ✔ `(*)` | - | - | - | - |
| **Quản lý Sản lượng** | `VOLUME_VIEW` | ✔ | ✔ `(*)` | ✔ `(*)` | ✔ `(*)` | - | ✔ `(*)` |
| | `VOLUME_INPUT` | - | - | ✔ `(*)` | - | - | - |
| | `VOLUME_LOCK` | - | - | ✔ `(*)` | - | - | - |
| | `VOLUME_CONFIRM_SUBMIT` | - | - | ✔ `(*)` | - | - | - |
| **Quản lý Bảng thanh toán (BTT)** | `PAYMENT_VIEW` | ✔ | ✔ `(*)` | ✔ `(*)` | ✔ `(*)` | - | ✔ `(*)` |
| | `PAYMENT_CREATE` | - | - | - | ✔ `(*)` | - | - |
| | `PAYMENT_UPDATE` | - | - | - | ✔ `(*)` | - | - |
| | `PAYMENT_SUBMIT` | - | - | - | ✔ `(*)` | - | - |
| | `PAYMENT_ADJUST` | - | - | - | ✔ `(*)` | - | - |
| **Quy trình Phê duyệt** | `APPROVAL_ACTION` | - | ✔ `(*)` | ✔ `(*)` | ✔ `(*)` | ✔ `(*)` | ✔ `(*)` |
| **Ký điện tử** | `ESIGN_REQUEST` | - | - | - | ✔ `(*)` | - | ✔ `(*)` |

> ### 📌 Nguyên tắc Tổng hợp Quyền và Hiệu lực:
> 1. **Tổng hợp đa vai trò (Union — đã xác nhận ở T01.3):** Khi một tài khoản được gán nhiều vai trò, tập quyền có hiệu lực bằng hợp (Union) của toàn bộ các quyền thuộc các vai trò được gán.
> 2. **Phủ quyết khi bị khóa (Absolute Deny):** Khi tài khoản ở trạng thái `Locked`, toàn bộ quyền bị vô hiệu hóa ngay lập tức; phiên làm việc bị ngắt và token bị thu hồi tức thì.
> 3. **Hiệu lực tức thì:** Khi Quản trị viên thay đổi phân quyền (User–Role hoặc Role–Permission), request kế tiếp phải kiểm tra tập quyền hiện hành, kể cả với phiên đang hoạt động. Thiết kế xác thực/API xác định cách đồng bộ token hoặc cache.
> 4. **Đổi mật khẩu cá nhân:** `AUTH_CHANGE_PASSWORD` là khả năng nền của mọi tài khoản đã xác thực, kể cả tài khoản chưa có vai trò và phiên tạm bắt buộc đổi mật khẩu. Không phụ thuộc vào hợp quyền các vai trò trong trường hợp này.

Các ô quyền thao tác của phân hệ logistics là **đề xuất phân bổ ban đầu** để TV1 và các bộ phận nghiệp vụ xác nhận; đề bài chưa chốt mọi quyền gửi ký hoặc thao tác theo từng vai trò. Quy tắc xem hồ sơ của Admin và nhân sự phụ trách đã được xác nhận ở T01.3. Nhóm quyền này là dữ liệu tham chiếu cho các phân hệ sau, không đồng nghĩa US triển khai các luồng hồ sơ đó.

**Ranh giới Admin theo quyết định T01.3:** Trong quản lý tài khoản, Admin được xem danh sách, tạo, reset mật khẩu, khóa và mở khóa tài khoản thường; US không có thao tác sửa thông tin tài khoản. Tài khoản Admin ban đầu được đưa trực tiếp vào DB với mật khẩu băm; Admin có thể tự đổi mật khẩu. Các quyền `USER_CREATE`, `USER_RESET_PASSWORD`, `USER_LOCK` và `ROLE_ASSIGN` chỉ áp dụng cho tài khoản thường, không dùng để tạo/quản lý tài khoản Admin khác hoặc cấp/gỡ vai trò `ADMIN` qua US. Kiểm tra quyền chức năng phải kết hợp kiểm tra đối tượng đích. Đổi/reset mật khẩu thu hồi mọi phiên cũ; tài khoản mới hoặc vừa được reset đều phải đổi mật khẩu ở lần đăng nhập tiếp theo. Reset tài khoản đang `Locked` đồng thời chuyển sang `Active`. Khóa tài khoản vô hiệu hóa phiên ngay; mở khóa trực tiếp hoặc qua reset chỉ cho phép đăng nhập mới.

**Quyền xem hồ sơ:** Admin được xem dữ liệu của từng phân hệ. Dấu `(*)` ở các quyền `*_VIEW` của vai trò nghiệp vụ yêu cầu người dùng là nhân sự phụ trách hoặc được giao xử lý hồ sơ tương ứng; danh sách và chi tiết đều phải lọc/kiểm tra theo điều kiện này. Từng phân hệ chốt trường phân công cụ thể khi đặc tả API. Quyền `NOTIFICATION_VIEW` chỉ xem thông báo của chính người dùng.

---

# PHẦN 3: RANH GIỚI CỐT LÕI: QUYỀN CHỨC NĂNG VS QUYỀN THEO NGỮ CẢNH (CONTEXTUAL AUTHORIZATION)

### 3.1. Quy tắc APR-01: Phê duyệt hồ sơ (Approval Workflow)
- **Quy tắc đề bài:** *"Chỉ người được giao ở bước hiện tại mới được approve/reject/request revision. Kiểm tra role là chưa đủ. Manager A không được duyệt hồ sơ của Manager B nếu không phải assignee của bước hiện tại."*
- **Xử lý:**
  - **Tầng 1 (US):** Kiểm tra người dùng có quyền chức năng `APPROVAL_ACTION` hay không.
  - **Tầng 2 (Workflow Engine):** Kiểm tra xem mã định danh của người dùng có trùng với `Assignee` của bước duyệt hiện tại trên phiên hồ sơ đó hay không (`CurrentUser.Id == WorkflowStep.AssigneeId`).

### 3.2. Quy tắc Bảng thanh toán BTT (Ghi chú WS2 & PAY-01..05)
- **Quy tắc WS2:** *"Chỉ người phụ trách được tạo BTT. Quyền chức năng cần được kiểm tra cùng việc người đó có phụ trách hồ sơ tương ứng hay không."* WS2 chưa xác nhận người phụ trách hợp đồng luôn thuộc Kế toán; ô `PAYMENT_CREATE` chỉ cấp cho Kế toán trong ma trận là đề xuất cần TV1 chốt.
- **Xử lý:**
  - **Tầng 1 (US):** Kiểm tra quyền `PAYMENT_CREATE`, `PAYMENT_UPDATE`, `PAYMENT_SUBMIT`, `PAYMENT_ADJUST` (thuộc vai trò Kế toán).
  - **Tầng 2 (Payment Service):** Kiểm tra người dùng có phải là nhân sự được phân công phụ trách hồ sơ hợp đồng tương ứng hay không (`CurrentUser.Id == Contract.PersonInChargeId`) và kiểm tra điều kiện trạng thái BTT (chưa duyệt, chưa khóa kỳ).

### 3.3. Quy tắc Hợp đồng & Phụ lục (CTR-01, CTR-02, CTR-06, CTR-07)
- **Quy tắc đề bài:** Chỉ được sửa hợp đồng ở trạng thái `Draft` hoặc `Revision Requested` (CTR-01); chỉ submit khi hợp đồng đủ điều kiện (CTR-02); hợp đồng `Approved` hoặc `Active` thay đổi điều khoản quan trọng phải tạo phụ lục (CTR-07).
- **Xử lý:**
  - **Tầng 1 (US):** Kiểm tra quyền `CONTRACT_UPDATE`, `CONTRACT_SUBMIT`, `ANNEX_CREATE`, `CONTRACT_CANCEL` (thuộc vai trò Kinh doanh).
  - **Tầng 2 (Contract Service):** Kiểm tra người thực hiện là chuyên viên Kinh doanh phụ trách khách hàng/hợp đồng đó (`CurrentUser.Id == Contract.CreatedBy / PersonInChargeId`) VÀ hợp đồng đang ở đúng trạng thái cho phép thao tác.

### 3.4. Quy tắc Bảng giá (PRC-01..06)
- **Quy tắc đề bài:** Bảng giá đã dùng sinh BTT không được sửa trực tiếp mà phải tạo version mới (PRC-05); bảng giá Rejected chỉ được sửa và submit lại nếu nhóm thiết kế chốt cho phép (PRC-06).
- **Xử lý:**
  - **Tầng 1 (US):** Kiểm tra quyền `PRICELIST_UPDATE`, `PRICELIST_SUBMIT`.
  - **Tầng 2 (Pricing Service):** Kiểm tra người thực hiện là nhân sự Kinh doanh phụ trách bảng giá đó VÀ bảng giá ở trạng thái `Draft`; với `Rejected`, chỉ cho phép sau khi nhóm xác nhận lựa chọn theo PRC-06.

### 3.5. Quy tắc Sản lượng thực hiện (Mục 4.5 & Ghi chú WS2)
- **Quy tắc đề bài & WS2:** Khai thác ghi nhận sản lượng; chỉ được sửa trước khi khóa kỳ; bộ phận Khai thác thực hiện gửi duyệt đối soát.
- **Xử lý:**
  - **Tầng 1 (US):** Kiểm tra quyền `VOLUME_INPUT`, `VOLUME_LOCK`, `VOLUME_CONFIRM_SUBMIT` (thuộc vai trò Khai thác).
  - **Tầng 2 (Operations Service):**
    - Với `VOLUME_INPUT`: Kiểm tra kỳ sản lượng chưa bị khóa (`Period.IsLocked == false`).
    - Với `VOLUME_LOCK`: Kiểm tra người thực hiện là Quản lý/Trưởng bộ phận Khai thác phụ trách kỳ đó.
    - Với `VOLUME_CONFIRM_SUBMIT`: Kiểm tra người thực hiện là nhân sự Khai thác được phân công đối soát kỳ sản lượng đó.

### 3.6. Quy tắc Ký điện tử (PAY-06)
- **Quy tắc đề bài:** Hồ sơ chỉ được gửi ký điện tử sau khi đã được phê duyệt nội bộ (`Approved`).
- **Xử lý:**
  - **Tầng 1 (US):** Kiểm tra quyền `ESIGN_REQUEST` (Kế toán hoặc Ban Giám đốc).
  - **Tầng 2 (E-Sign Service):** Kiểm tra trạng thái hồ sơ bắt buộc là `Approved` nội bộ và người gửi ký là người phụ trách hồ sơ hoặc đại diện có thẩm quyền ký kết.

---

# PHẦN 4: TÌNH HUỐNG CẦN KIỂM TRA THEO MA TRẬN

Các tình huống thuộc US dưới đây dẫn chiếu [tiêu chí nghiệm thu T01.3](us-rules-acceptance.md). Tình huống liên quan hồ sơ logistics là điều kiện tích hợp để phân hệ sở hữu hồ sơ kiểm tra, không phải kết quả triển khai của US.

| Tình huống | Quyền và điều kiện cần kiểm tra | Kết quả mong đợi | Đối chiếu |
| :--- | :--- | :--- | :--- |
| Chưa đăng nhập hoặc đã đăng nhập nhưng thiếu quyền | API yêu cầu xác thực; các quyền `USER_*`, `ROLE_*`, `PERM_ASSIGN`, `AUDIT_VIEW` chỉ được dùng khi tài khoản có quyền tương ứng | Chưa đăng nhập bị từ chối `401`; thiếu quyền bị từ chối `403`; dữ liệu không đổi | `AC-05`, `AC-06`, `AC-08`, `AC-12` |
| Đổi mật khẩu khi chưa được gán vai trò | Tài khoản đã xác thực có khả năng nền `AUTH_CHANGE_PASSWORD`, kể cả phiên bắt buộc đổi mật khẩu | Được vào luồng đổi mật khẩu của chính mình; chưa được dùng chức năng khác khi còn cờ bắt buộc đổi | `UC-03`, `AC-19` |
| Tài khoản bị khóa khi còn phiên | Trạng thái `Locked` phủ quyết toàn bộ quyền, kể cả quyền đến từ nhiều vai trò | Request tiếp theo bị từ chối; mở khóa không khôi phục phiên cũ | `AC-04`, `AC-11` |
| Reset mật khẩu tài khoản thường đang `Locked` | `USER_RESET_PASSWORD` cho phép reset đồng thời mở khóa, không yêu cầu thêm `USER_LOCK`; mật khẩu tạm phải đạt chuẩn | Reset thành công chuyển tài khoản sang `Active`, thu hồi mọi phiên cũ và bắt buộc đổi mật khẩu ở lần đăng nhập mới; reset thất bại giữ nguyên trạng thái và phiên | `UC-08`, `AC-10`, `AC-21` |
| Gán hai vai trò rồi gỡ một vai trò | Hợp quyền của các vai trò hiện hành; thu hồi quyền chỉ do vai trò bị gỡ cấp | Quyền được hợp nhất trước khi gỡ và mất hiệu lực ở request tiếp theo sau khi gỡ | `AC-13` |
| Cấp rồi thu hồi quyền của một vai trò | Quyền hiện hành thay đổi khi phiên vẫn hoạt động | Request tiếp theo phản ánh ngay quyền mới, không đợi đăng nhập lại | `AC-14` |
| Thao tác với tài khoản Admin hoặc vai trò `ADMIN` qua US | `USER_CREATE`, `USER_RESET_PASSWORD`, `USER_LOCK`, `ROLE_ASSIGN` còn phải kiểm tra đối tượng đích | Từ chối tạo/quản lý tài khoản Admin khác và gán/gỡ vai trò `ADMIN` qua US | `AC-18` |
| Sửa thông tin vai trò gốc | `ROLE_MANAGE` cho phép sửa tên, mô tả; mã định danh bất biến | Lưu tên/mô tả mới, từ chối thay đổi mã vai trò | `UC-14`, `AC-12` |
| Xem hoặc duyệt hồ sơ cụ thể | `*_VIEW` của nhân sự nghiệp vụ cần điều kiện phụ trách/được giao; `APPROVAL_ACTION` cần đúng assignee bước hiện tại | Không thấy hồ sơ ngoài phạm vi; người không được giao bước hiện tại không thể duyệt dù có quyền chức năng | `AC-15`, `AC-20`, `APR-01` |
