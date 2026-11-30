# US-03 — Ma trận vai trò và quyền theo ngữ cảnh

Nguồn quyền chức năng: `../role-permission-matrix.md`. Dấu `*` yêu cầu thêm điều kiện người phụ trách/được giao và trạng thái, không chỉ quyền trong session.

| Hành động | `ADMIN` | `SALES` | `OPERATIONS` | `ACCOUNTING` | `LEGAL` | `BOD` | Điều kiện backend |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Danh sách, chi tiết, tệp | `CONTRACT_VIEW` tất cả | `CONTRACT_VIEW`* | `CONTRACT_VIEW`* | `CONTRACT_VIEW`* | `CONTRACT_VIEW`* | `CONTRACT_VIEW`* | Non-Admin chỉ hồ sơ phụ trách/được giao. |
| Tạo Draft | — | `CONTRACT_CREATE` | — | — | — | — | Khách hàng Active và người lập có quyền quản lý khách hàng đó. |
| Sửa thông tin / thêm, thay, xóa PDF | — | `CONTRACT_UPDATE`* | — | — | — | — | Chủ hồ sơ, `Draft` hoặc `Revision Requested`, khách hàng vẫn `Active`; không đổi khách hàng liên kết. Ở `Submitted` và trạng thái không cho sửa chỉ xem. Nếu workflow đưa về `Revision Requested` thì được sửa lại. |
| Submit | — | `CONTRACT_SUBMIT`* | — | — | — | — | Chưa có endpoint đợt đầu; cần workflow, CTR-02 và khách hàng vẫn `Active`. |

Người tạo là người phụ trách ban đầu. Người được giao xử lý từ workflow sẽ được đưa vào điều kiện xem sau khi có dữ liệu giao việc thật. `ADMIN` không có quyền tạo/sửa trong ma trận hiện hành; quyền xem không nâng thành quyền ghi.
