# US-03 — Đặc tả Use Case

## Danh mục và quan hệ

| Mã | Use Case | Tác nhân chính | Quan hệ |
| --- | --- | --- | --- |
| UC03-01 | Tra cứu danh sách/chi tiết hợp đồng | Người có `CONTRACT_VIEW` | Cơ sở cho sửa và xem tệp. |
| UC03-02 | Lập hợp đồng nháp | Kinh doanh có `CONTRACT_CREATE` | Bao gồm chọn khách hàng hợp lệ từ US-01. |
| UC03-03 | Cập nhật hợp đồng | Người phụ trách có `CONTRACT_UPDATE` | Bắt đầu từ UC03-01; kiểm trạng thái. |
| UC03-04 | Đính kèm và xem tệp | Người phụ trách/người xem có quyền tương ứng | Mở rộng UC03-02/03/01. |

## UC03-01 — Tra cứu

**Tiền điều kiện:** phiên bình thường, `CONTRACT_VIEW`. **Luồng chính:** tìm/lọc theo mã, khách hàng, trạng thái; xem chi tiết và danh sách tệp trong phạm vi phụ trách/được giao. **Ngoại lệ:** không có phiên → 401; không có quyền → 403; ID ngoài phạm vi → 404. **Hậu điều kiện:** không thay đổi dữ liệu, không lộ số lượng hồ sơ ngoài phạm vi.

## UC03-02 — Lập nháp

**Tiền điều kiện:** `CONTRACT_CREATE`, khách hàng `Active` trong phạm vi được phép. **Luồng chính:** chọn khách hàng; nhập ngày hiệu lực, giá trị, điều khoản thanh toán/dịch vụ; kiểm tra và lưu `Draft`, sinh mã, gán người tạo là phụ trách, ghi audit; có thể thêm tệp PDF. **Ngoại lệ:** khách hàng không thấy/không tồn tại/đã tạm ngưng → từ chối; ngày sai, giá trị âm hoặc thiếu dữ liệu được xử lý theo quy tắc Draft còn cần chốt; không để lại bản ghi hoặc tệp nửa chừng. **Hậu điều kiện:** chủ hồ sơ thấy bản nháp sau tải lại.

## UC03-03 — Cập nhật

**Tiền điều kiện:** `CONTRACT_UPDATE`, đúng người phụ trách và trạng thái `Draft`/`Revision Requested`. **Luồng chính:** mở hồ sơ, sửa thông tin hợp lệ, lưu và ghi trước/sau. **Ngoại lệ:** người khác, trạng thái `Approved`/`Active`/khác, dữ liệu sai → từ chối; hồ sơ cũ giữ nguyên. **Hậu điều kiện:** chi tiết mới và audit nhất quán. Không tạo trạng thái `Revision Requested` khi workflow chưa có.

## UC03-04 — Tệp đính kèm

**Tiền điều kiện:** tải lên cần điều kiện của UC03-03; xem/tải xuống cần `CONTRACT_VIEW` và phạm vi xem hồ sơ. **Luồng chính:** chọn PDF ≤10 MB, kiểm tra loại thực tế, lưu tệp trong vùng không public và metadata; người được phép mở lại qua API. **Ngoại lệ:** sai loại, quá dung lượng, tệp rỗng, upload lỗi, truy cập ID đoán được → từ chối, không lộ đường dẫn vật lý và không để tệp mồ côi.
