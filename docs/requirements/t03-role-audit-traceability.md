# T03.1 — Truy vết Use Case UC-09 đến UC-14

**Issue:** [#5 — Vẽ Use Case Diagram và luồng nghiệp vụ](https://gitlab.com/ntuancuong2005/httthd/-/work_items/5)

**Phạm vi tài liệu:** Đối chiếu sáu Use Case quản lý vai trò, phân quyền và nhật ký kiểm toán: `UC-09`–`UC-14`.
**Trạng thái:** Tài liệu đối chiếu phạm vi T03.1; kết quả nghiệm thu theo tiến độ thực tế.

## Căn cứ và ranh giới

- Đề bài `QTKD_DATH.pdf`, mục Quản trị hệ thống, mục 4.10 và các quy tắc liên quan đến phân quyền.
- Kế hoạch `QTKD_DATH.xlsm`, sheet `Công việc` và `Phân công`, task T03.1.
- Đặc tả Use Case: [use-cases.md](use-cases.md), nhóm 3 và nhóm 4.
- Ma trận quyền: [role-permission-matrix.md](role-permission-matrix.md).
- Quy tắc và tiêu chí nghiệm thu: [us-rules-acceptance.md](us-rules-acceptance.md).
- Sơ đồ: [us-role-permission-use-cases.puml](../uml/us-role-permission-use-cases.puml), [us-audit-use-cases.puml](../uml/us-audit-use-cases.puml), [us-role-permission-flows.puml](../uml/us-role-permission-flows.puml), [us-audit-flows.puml](../uml/us-audit-flows.puml).

Tài liệu này chỉ truy vết các UC nêu trên. Hệ thống kiểm tra quyền chức năng theo quyền hiện hành; quyền của tài khoản đa vai trò là hợp các quyền được gán. Trạng thái tài khoản bị khóa phủ quyết quyền. Các thay đổi quyền phải có hiệu lực ở request tiếp theo và được ghi audit.

## Bảng đối chiếu Use Case

| UC | Tác nhân; tiền điều kiện | Quyền / điều kiện đối tượng | Luồng và kết quả cần đạt | Quy tắc | AC |
| --- | --- | --- | --- | --- | --- |
| `UC-09` Xem danh mục vai trò | Admin có phiên thường hợp lệ và tài khoản `Active` | `ROLE_VIEW` | Hiển thị sáu vai trò cốt lõi, vai trò tùy biến và quyền đang gắn. Từ danh mục, Admin có thể chọn tạo vai trò; sau khi chọn một vai trò, có thể chọn cấu hình quyền hoặc cập nhật vai trò nếu có quyền tương ứng. | `US-ROLE-01` | `AC-12/16` |
| `UC-10` Cấu hình quyền cho vai trò | Admin có phiên thường hợp lệ và tài khoản `Active`; bắt đầu từ thao tác trên một vai trò được chọn trong `UC-09` | `PERM_ASSIGN`; vai trò đích đã được xác định | Admin chọn cấp/thu hồi quyền, nhấn lưu và xác nhận. Hệ thống từ chối thay đổi làm mất toàn bộ khả năng quản trị tài khoản và phân quyền của các Admin đang hoạt động, giữ nguyên tập quyền hiện tại; nếu hợp lệ, cập nhật tập quyền, áp dụng ở request tiếp theo và ghi audit danh sách quyền thêm/gỡ. | `US-PERM-01`, `US-ADMIN-01`, `US-AUDIT-01` | `AC-14/16/18` |
| `UC-11` Gán/gỡ vai trò | Admin có phiên thường hợp lệ; tài khoản đích là tài khoản thường | `ROLE_ASSIGN`; không được gán/gỡ vai trò `ADMIN` hoặc quản lý tài khoản Admin | Hệ thống cập nhật quan hệ người dùng–vai trò, quyền hiệu lực là hợp các vai trò hiện hành và được áp dụng ở request tiếp theo; audit ghi rõ các vai trò thêm/gỡ. | `US-ROLE-01/02`, `US-PERM-01`, `US-ADMIN-01`, `US-AUDIT-01` | `AC-13/16/18` |
| `UC-12` Tra cứu nhật ký | Admin có phiên thường hợp lệ và tài khoản `Active` | `AUDIT_VIEW` | Hiển thị nhật ký; lọc theo thời gian, hành động, người thực hiện hoặc đối tượng; cho phép xem ngữ cảnh, Before/After và lý do nếu có. Nhật ký bất biến, không sửa/xóa; dữ liệu mật khẩu chỉ có metadata, không chứa mật khẩu, mật khẩu tạm, hash hoặc token. | `US-AUDIT-01` | `AC-16/17` |
| `UC-13` Tạo vai trò | Admin có phiên thường hợp lệ và tài khoản `Active`; bắt đầu từ thao tác tạo trong `UC-09` | `ROLE_MANAGE`; mã vai trò phải duy nhất, trường bắt buộc hợp lệ | Tạo vai trò tùy biến chưa được cấp quyền, ghi audit và hiển thị trong danh mục. Thiếu trường hoặc trùng mã thì không lưu và cho phép nhập lại. | `US-ROLE-01`, `US-AUDIT-01` | `AC-12/16` |
| `UC-14` Cập nhật vai trò | Admin có phiên thường hợp lệ và tài khoản `Active`; vai trò đích tồn tại và được chọn từ `UC-09` | `ROLE_MANAGE`; chỉ cập nhật tên và mô tả, mã định danh bất biến | Lưu thay đổi tên/mô tả và ghi audit trước/sau. Vai trò không tồn tại hoặc dữ liệu không hợp lệ thì không lưu. Cấp/thu hồi quyền thực hiện riêng ở `UC-10`. | `US-ROLE-01`, `US-AUDIT-01` | `AC-12/16` |

## Nhánh và điều kiện cần đối chiếu trên sơ đồ

| UC | Điều kiện / nhánh | Kết quả mong đợi |
| --- | --- | --- |
| `UC-09`–`UC-14` | Phiên không hợp lệ, phiên hạn chế, tài khoản Admin không hoạt động hoặc thiếu quyền tương ứng | Từ chối yêu cầu, không hiển thị hay thay đổi dữ liệu; phân biệt `401` khi phiên không hợp lệ và `403` khi thiếu quyền theo hợp đồng API. |
| `UC-09` | Admin chọn chỉ xem, tạo vai trò, cấu hình quyền hoặc cập nhật vai trò | Các thao tác tạo/cấu hình/cập nhật là các nhánh lựa chọn từ danh mục; cấu hình/cập nhật yêu cầu chọn vai trò đích. |
| `UC-10` | Hủy xác nhận hoặc thay đổi làm mất khả năng quản trị tài khoản và phân quyền của Admin ban đầu | Không cập nhật quyền, không ghi audit thay đổi. |
| `UC-10`–`UC-11` | Quyền vai trò hoặc vai trò người dùng được thay đổi | Request tiếp theo kiểm tra tập quyền hiện hành; không phụ thuộc quyền được lưu cố định trong phiên đăng nhập. |
| `UC-11` | Tài khoản đích là Admin hoặc yêu cầu có vai trò `ADMIN` | Từ chối; quan hệ vai trò và quyền không đổi. |
| `UC-13`–`UC-14` | Thiếu dữ liệu, mã trùng hoặc vai trò không còn tồn tại | Không lưu; thông báo lỗi phù hợp. Tạo vai trò cho phép nhập lại sau khi sửa dữ liệu. |
| `UC-12` | Tra cứu bản ghi đổi/reset mật khẩu | Chỉ hiển thị loại hành động và metadata; không ghi hoặc trả về mật khẩu, mật khẩu tạm, hash hay token. |
| `UC-12` | Yêu cầu sửa/xóa nhật ký | Không cung cấp thao tác; audit chỉ cho phép ghi mới và đọc. |

## Kiểm tra sơ đồ và bàn giao

- Use Case diagram cần thể hiện Admin truy cập `UC-09`, `UC-11` và `UC-12`; `UC-10`, `UC-13`, `UC-14` mở rộng `UC-09` tại thao tác tương ứng, với quyền và vai trò đích làm điều kiện.
- Activity flow của `UC-09` cần biểu diễn các lựa chọn thay thế từ danh mục và hội tụ về điểm kết thúc chung. Flow của các UC còn lại cần giữ rõ kiểm tra quyền/đối tượng, kết quả thành công và nhánh từ chối hoặc lỗi.
- Đối chiếu nghiệp vụ với [use-cases.md](use-cases.md), phân quyền với [role-permission-matrix.md](role-permission-matrix.md), và xác nhận các ca `AC-12`, `AC-13`, `AC-14`, `AC-16`, `AC-17`, `AC-18` theo [us-rules-acceptance.md](us-rules-acceptance.md).
