# Gói B - Ma trận vai trò và quyền

| Use Case | Sales | Operations | Accounting | Legal | BOD | Admin |
| --- | --- | --- | --- | --- | --- |
| Xem bảng giá | Có | Có | Có | Có | Có | Toàn bộ |
| Tạo/sửa/trình bảng giá | Có | Không | Không | Không | Không | Không theo mặc định |
| Xem sản lượng | Có | Có | Có | Không | Có | Toàn bộ |
| Giao hoặc thu hồi hợp đồng | Chủ hợp đồng có quyền sửa | Không | Không | Không | Không | Không theo mặc định |
| Nhập/sửa Draft | Không | Có | Không | Không | Không | Không theo mặc định |
| Xác nhận sản lượng | Không | Có | Không | Không | Không | Chỉ khi được giao và đủ quyền |
| Khóa/mở kỳ | Không | Có | Không | Không | Không | Chỉ khi được giao và đủ quyền |
| Approve PriceList | Theo `APPROVAL_ACTION` + assignee | Theo assignee | Theo assignee | Theo assignee | Theo assignee | Không vượt assignee |

Quyền xem phụ thuộc phạm vi hồ sơ. Nhân viên Khai thác phải được giao đích danh để thao tác trên sản lượng. Mở lại kỳ cần quyền riêng `VOLUME_UNLOCK`. Với hệ thống đã có vai trò trước khi cập nhật, quản trị viên kiểm tra và cấp quyền này nếu cần. Hệ thống giữ nguyên các quyền đã tùy chỉnh.

Những người cùng được giao hợp đồng có thể sửa bản nháp và xác nhận thay nhau nếu có quyền tương ứng. Người nhập được phép tự xác nhận. Hệ thống giữ người tạo ban đầu, ghi người thực hiện từng thao tác và người xác nhận.

Chỉ chủ hợp đồng có quyền lập thanh toán (`PAYMENT_CREATE`) được lấy nguồn và lập bảng. Người được giao duyệt thực hiện theo lượt của mình.

Quyền chức năng không thay thế kiểm tra người được giao ở bước hiện tại. F1 tiếp tục kiểm tra assignee, role, quyền xem và version hồ sơ.

Khai thác mặc định có cả quyền khóa và mở kỳ. Có quyền mở lại kỳ vẫn cần được giao hợp đồng.

