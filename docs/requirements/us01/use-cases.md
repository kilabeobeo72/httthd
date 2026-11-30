# US-01 — Đặc tả Use Case

## Danh mục và quan hệ

| Mã | Use Case | Tác nhân chính | Quan hệ |
| --- | --- | --- | --- |
| UC01-01 | Tra cứu danh sách và chi tiết khách hàng | Người có `CUSTOMER_VIEW` | Cơ sở cho UC01-03/04. |
| UC01-02 | Tạo khách hàng | Kinh doanh có `CUSTOMER_MANAGE` | Độc lập. |
| UC01-03 | Cập nhật khách hàng | Người phụ trách có `CUSTOMER_MANAGE` | Bắt đầu từ UC01-01. |
| UC01-04 | Tạm ngưng khách hàng | Người phụ trách có `CUSTOMER_MANAGE` | Bắt đầu từ UC01-01. |

## UC01-01 — Tra cứu

**Tiền điều kiện:** phiên bình thường, quyền `CUSTOMER_VIEW`. **Luồng chính:** (1) mở danh sách; (2) hệ thống áp phạm vi theo người phụ trách trước tìm/lọc/phân trang; (3) người dùng tìm theo mã/tên/mã số thuế, lọc trạng thái; (4) mở chi tiết hồ sơ được phép xem. **Ngoại lệ:** thiếu phiên → 401; thiếu quyền → 403; ID không tồn tại/ngoài phạm vi → 404. **Hậu điều kiện:** không thay đổi dữ liệu; không lộ tổng số hồ sơ ngoài phạm vi.

## UC01-02 — Tạo

**Tiền điều kiện:** phiên bình thường và `CUSTOMER_MANAGE`. **Luồng chính:** (1) nhập tên, mã số thuế và thông tin bổ sung; (2) kiểm tra bắt buộc/độ dài/email khi có; (3) kiểm tra mã số thuế duy nhất kể cả request đồng thời; (4) sinh mã, lưu `Active`, gán người tạo là người phụ trách; (5) ghi audit trong cùng thao tác lưu; (6) trả hồ sơ đã tạo. **Ngoại lệ:** dữ liệu sai → 400 theo trường; mã số thuế trùng → 409; không lưu một phần. **Hậu điều kiện:** người tạo tìm và xem được hồ sơ.

## UC01-03 — Cập nhật

**Tiền điều kiện:** `CUSTOMER_MANAGE`, đúng người phụ trách. **Luồng chính:** mở chi tiết, sửa trường thông tin, kiểm tra dữ liệu/trùng, lưu và ghi trước/sau. **Ngoại lệ:** không phụ trách hoặc không thấy ID → 404; dữ liệu sai/trùng → 400/409; giữ nguyên bản cũ. **Hậu điều kiện:** chi tiết và danh sách hiện giá trị mới.

## UC01-04 — Tạm ngưng

**Tiền điều kiện:** `CUSTOMER_MANAGE`, đúng người phụ trách, trạng thái `Active`. **Luồng chính:** xác nhận, đổi sang `Suspended`, ghi audit. **Ngoại lệ:** đã `Suspended` → 409; không phụ trách → 404. **Hậu điều kiện:** vẫn xem được hồ sơ và hợp đồng cũ; không lập hợp đồng mới cho khách hàng này.
