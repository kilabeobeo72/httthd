# US-01 — Ma trận vai trò và quyền theo ngữ cảnh

Nguồn quyền chức năng: `../role-permission-matrix.md`. Dấu `*` nghĩa là còn phải qua kiểm tra người phụ trách/được giao. Một người có nhiều vai trò nhận hợp quyền, nhưng không vượt qua điều kiện ngữ cảnh.

| Hành động | `ADMIN` | `SALES` | `OPERATIONS` | `ACCOUNTING` | `LEGAL` | `BOD` | Điều kiện backend |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Xem danh sách/chi tiết | `CUSTOMER_VIEW` tất cả | `CUSTOMER_VIEW`* | `CUSTOMER_VIEW`* | `CUSTOMER_VIEW`* | `CUSTOMER_VIEW`* | `CUSTOMER_VIEW`* | Non-Admin chỉ hồ sơ phụ trách/được giao. |
| Tạo | — | `CUSTOMER_MANAGE` | — | — | — | — | Người tạo thành phụ trách. |
| Sửa | — | `CUSTOMER_MANAGE`* | — | — | — | — | Chỉ người phụ trách ban đầu. |
| Tạm ngưng | — | `CUSTOMER_MANAGE`* | — | — | — | — | Chỉ người phụ trách, khách hàng đang `Active`. |
| Kích hoạt lại | — | `CUSTOMER_MANAGE`* | — | — | — | — | Chỉ người phụ trách, khách hàng `Suspended`, có lý do và audit. |

Trong đợt đầu chưa có giao diện gán người xử lý cho khách hàng; do đó quyền xem `*` của người không phải chủ sở hữu chưa tạo thêm hồ sơ hiển thị. Khi workflow/quan hệ phân công có thật, mở rộng điều kiện theo đặc tả của phân hệ sở hữu hồ sơ, không nới lỏng chỉ bằng quyền chức năng.
