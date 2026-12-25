# Gói B - Ma trận vai trò và quyền

| Use Case | Sales | Operations | Accounting | Legal | BOD | Admin |
| --- | --- | --- | --- | --- | --- |
| Xem bảng giá | Có | Có | Có | Có | Có | Toàn bộ |
| Tạo/sửa/trình bảng giá | Có | Không | Không | Không | Không | Không theo mặc định |
| Xem sản lượng | Có | Có | Có | Không | Có | Toàn bộ |
| Nhập/sửa Draft | Không | Có | Không | Không | Không | Không theo mặc định |
| Xác nhận sản lượng | Không | Có | Không | Không | Không | Khi được cấp |
| Khóa/mở kỳ | Không | Có | Không | Không | Không | Khi được cấp |
| Approve PriceList | Theo `APPROVAL_ACTION` + assignee | Theo assignee | Theo assignee | Theo assignee | Theo assignee | Không vượt assignee |

Quyền chức năng không thay thế kiểm tra người được giao ở bước hiện tại. F1 tiếp tục kiểm tra assignee, role, quyền xem và version hồ sơ.

`VOLUME_UNLOCK` là quyền độc lập với `VOLUME_LOCK`; mặc định Operations được cấp cả hai quyền, còn Admin chỉ có quyền mở lại khi được seed/cấp theo cấu hình vai trò. Danh mục hiện có 36 quyền sau khi bổ sung quyền mở lại kỳ.

