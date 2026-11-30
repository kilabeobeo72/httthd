# US-03 — Đặc tả Use Case hợp đồng nháp

**Trạng thái:** dự thảo nghiệp vụ; không xác nhận triển khai. Xem [phạm vi/phụ thuộc](scope.md), [quy tắc/nghiệm thu](rules-acceptance.md) và [ma trận quyền](role-permission-matrix.md).

## Tác nhân và quy ước chung

- **Kinh doanh:** có `CONTRACT_CREATE` để lập Draft; người tạo là người phụ trách ban đầu và chỉ họ có `CONTRACT_UPDATE` mới sửa/thêm tệp. Admin có `CONTRACT_VIEW` xem toàn bộ, không có quyền ghi theo ma trận hiện hành.
- **Người xem:** có `CONTRACT_VIEW` và thuộc phạm vi phụ trách/được giao. Quyền được giao chỉ dùng khi workflow có dữ liệu giao việc thật.
- Mọi thao tác kiểm phiên/quyền ở máy chủ: thiếu phiên 401, thiếu quyền 403; ID ngoài phạm vi hoặc không tồn tại không tiết lộ nội dung (đề xuất 404). Danh sách lọc phạm vi trước tìm/đếm/phân trang; tệp áp cùng quyền xem hợp đồng.
- Chỉ `Draft` được tạo trong US-03. CTR-01 cho sửa `Draft` hoặc `Revision Requested`, nhưng trạng thái sau chỉ do workflow US-14/15 tạo. Submit/duyệt/từ chối/gia hạn/hủy/phụ lục thuộc US-14/15/05/06. Lịch sử tra cứu đầy đủ thuộc US-19.
- Khi lập hợp đồng nhập các nhóm thông tin ở PDF 4.2 cùng đồng tiền và số kỳ thanh toán; tệp PDF được thêm qua UC03-05. CTR-02 quy định điều kiện **Submit**, không biến tệp thành bắt buộc khi lưu Draft. Số lượng/thay/xóa tệp và danh mục nội dung bắt buộc của CTR-02 không có trong đề bài; không tự đặt quy tắc cho các thao tác đó.

## Danh mục và truy vết

| Mã | Mục đích | Quy tắc và nghiệm thu | Sơ đồ |
| --- | --- | --- | --- |
| UC03-01 | Tìm/lọc hợp đồng | CTR-BR-02; CTR-AC-05 | [Hoạt động riêng](../../uml/us03-uc03-01-list-activity.puml) |
| UC03-02 | Xem chi tiết | CTR-BR-02; CTR-AC-05 | [Hoạt động riêng](../../uml/us03-uc03-02-detail-activity.puml) |
| UC03-03 | Tạo Draft | CTR-01/03, CTR-BR-01/02/04/05/06; CTR-AC-01/02/07 | [Hoạt động riêng](../../uml/us03-uc03-03-create-activity.puml) |
| UC03-04 | Cập nhật Draft | CTR-01/07, CTR-BR-02/04; CTR-AC-03/04 | [Hoạt động riêng](../../uml/us03-uc03-04-update-activity.puml) |
| UC03-05 | Tải PDF lên | CTR-01, CTR-BR-03/04; CTR-AC-06/08 | [Hoạt động riêng](../../uml/us03-uc03-05-upload-activity.puml) |
| UC03-06 | Xem/tải PDF xuống | CTR-BR-02/03; CTR-AC-05/06 | [Hoạt động riêng](../../uml/us03-uc03-06-download-activity.puml) |

Mỗi UC có **một sơ đồ hoạt động riêng** theo mẫu US-20. [Sơ đồ Use Case, trình tự, trạng thái và lớp](../us01-us03-uml-index.md) bổ sung góc nhìn tổng thể và tương tác.

## UC03-01 — Tìm và lọc hợp đồng

**Mục tiêu/kích hoạt:** người xem mở danh sách hoặc đổi từ khóa/bộ lọc. **Tiền điều kiện:** phiên hợp lệ, `CONTRACT_VIEW`. **Đầu vào:** mã hợp đồng, khách hàng, trạng thái, trang/cỡ trang.

**Luồng chính:** (1) Hệ thống xác định phạm vi hợp đồng phụ trách/được giao; Admin xem tất cả. (2) Tìm/lọc trong phạm vi, tính tổng và phân trang. (3) Trả mã, khách hàng, hiệu lực, giá trị, trạng thái, người phụ trách; người dùng đổi điều kiện thì kiểm lại quyền.

**Thay thế/ngoại lệ:** không có kết quả thì danh sách/tổng rỗng; tham số sai báo lỗi; không tiết lộ số hợp đồng ngoài phạm vi. Hợp đồng của khách hàng đã `Suspended` vẫn hiển thị theo quyền, kèm dấu hiệu tạm dừng sử dụng; trạng thái vòng đời vẫn giữ nguyên. **Hậu điều kiện:** không đổi dữ liệu; chọn hồ sơ sang UC03-02. **Nghiệm thu:** CTR-AC-05.

## UC03-02 — Xem chi tiết hợp đồng

**Mục tiêu/kích hoạt:** mở ID từ danh sách hoặc đường dẫn trực tiếp. **Tiền điều kiện:** phiên hợp lệ, `CONTRACT_VIEW`, ID trong phạm vi xem.

**Luồng chính:** (1) Hệ thống kiểm quyền trên ID. (2) Trả khách hàng, thời gian hiệu lực, giá trị, điều khoản thanh toán/dịch vụ, trạng thái vòng đời, dấu hiệu tạm dừng theo khách hàng, chủ hồ sơ, thời điểm và danh sách metadata tệp. (3) Người xem có thể chọn tệp để chạy UC03-06.

**Thay thế/ngoại lệ:** ID không tồn tại/ngoài phạm vi không lộ dữ liệu; tệp không trả đường dẫn lưu vật lý. Chi tiết cũ vẫn xem được khi khách hàng tạm ngưng. **Hậu điều kiện:** không đổi dữ liệu. **Nghiệm thu:** CTR-AC-05.

## UC03-03 — Tạo hợp đồng Draft

**Mục tiêu/kích hoạt:** Kinh doanh chọn Lập hợp đồng. **Tiền điều kiện:** phiên hợp lệ, `CONTRACT_CREATE`; khách hàng tồn tại, `Active` và trong phạm vi quản lý của người tạo. **Đầu vào:** khách hàng, ngày hiệu lực, giá trị nguyên và đồng tiền, điều khoản thanh toán/dịch vụ, số kỳ thanh toán nguyên dương; tệp PDF có thể bổ sung qua UC03-05.

**Luồng chính:** (1) Người tạo chọn khách hàng; nhập hiệu lực, giá trị nguyên, đồng tiền, điều khoản thanh toán/dịch vụ và số kỳ. (2) Hệ thống kiểm lại quyền/trạng thái khách hàng ngay lúc lưu, ngày bắt đầu không sau ngày kết thúc, giá trị không có phần thập phân và số kỳ nguyên dương. (3) Sinh mã hợp đồng duy nhất theo mẫu cần chốt, tạo `Draft`, người tạo thành phụ trách ban đầu; lưu audit. (4) Trả ID/mã để mở lại và thêm PDF qua UC03-05. Khi Submit sau này, US-14 kiểm đủ CTR-02.

**Thay thế/ngoại lệ:** khách hàng không tồn tại/ngoài phạm vi/đã `Suspended`, ngày hiệu lực ngược, giá trị có thập phân hoặc số kỳ không dương bị từ chối với lỗi theo trường; lỗi lưu không để hợp đồng/audit từng phần. Tệp không bắt buộc khi lưu Draft vì CTR-02 yêu cầu tệp **hoặc** hạng mục nội dung bắt buộc lúc Submit. **Hậu điều kiện:** một Draft thuộc người tạo, không chuyển thẳng Approved (CTR-03). **Nghiệm thu:** CTR-AC-01/02/07.

## UC03-04 — Cập nhật hợp đồng

**Mục tiêu/kích hoạt:** chủ hồ sơ chọn Sửa từ chi tiết. **Tiền điều kiện:** phiên hợp lệ, `CONTRACT_UPDATE`, đúng người phụ trách và trạng thái `Draft` hoặc `Revision Requested` do workflow sau tạo ra.

**Luồng chính:** (1) Hệ thống tải hồ sơ, kiểm chủ và trạng thái. (2) Người phụ trách sửa trường cho phép; hệ thống kiểm lại quyền/trạng thái và quy tắc dữ liệu ngay khi lưu. (3) Lưu giá trị mới và audit trước/sau nhất quán; chi tiết sau tải lại hiện giá trị mới.

**Thay thế/ngoại lệ:** không phải chủ/không thấy ID thì từ chối; trạng thái `Submitted`, `Rejected`, `Approved`, `Active`, `Cancelled`, `Expired` không sửa trực tiếp; dữ liệu sai hoặc thay đổi đồng thời không được ghi đè âm thầm. Nếu khách hàng đã `Suspended`, hợp đồng tạm dừng và Draft cũ cũng không được sửa hoặc đổi khách hàng trong UC này. **Hậu điều kiện:** giữ trạng thái vòng đời hiện tại; lỗi thì hồ sơ/audit cũ giữ nguyên. Điều khoản quan trọng ở Approved/Active chỉ đổi bằng phụ lục US-06. **Nghiệm thu:** CTR-AC-03/04/07.

## UC03-05 — Tải PDF lên hợp đồng

**Mục tiêu/kích hoạt:** người phụ trách chọn tệp ở Draft hoặc `Revision Requested`. **Tiền điều kiện:** cùng quyền/chủ/trạng thái của UC03-04, khách hàng vẫn `Active`; có hồ sơ hợp đồng đã lưu.

**Luồng chính:** (1) Chọn PDF. (2) Hệ thống kiểm kích thước không quá 10 MB, không rỗng, nội dung là PDF thực; kiểm lại quyền/chủ/trạng thái trên hợp đồng. (3) Lưu tệp trong vùng không public, metadata gồm tên gốc/loại/kích thước/người tải/thời điểm và audit sự kiện. (4) Danh sách tệp của hợp đồng hiển thị tệp mới.

**Thay thế/ngoại lệ:** sai loại, MIME giả, quá cỡ, rỗng, ngoài phạm vi, khách hàng đã `Suspended`, trạng thái không cho sửa hoặc lỗi lưu đều bị từ chối, không để metadata/tệp mồ côi. PDF 4.2 không quy định số lượng tối đa hoặc thay/xóa; UC này chỉ đặc tả **thêm** tệp. CTR-02 yêu cầu tệp **hoặc** nội dung bắt buộc khi Submit. **Hậu điều kiện:** tệp và metadata/audit nhất quán hoặc không đổi. **Nghiệm thu:** CTR-AC-06/08.

## UC03-06 — Xem hoặc tải PDF xuống

**Mục tiêu/kích hoạt:** người xem chọn tệp từ chi tiết. **Tiền điều kiện:** phiên hợp lệ, `CONTRACT_VIEW`, hợp đồng chứa tệp trong phạm vi xem.

**Luồng chính:** (1) Người xem yêu cầu ID tệp trong hợp đồng. (2) Hệ thống kiểm quyền trên hợp đồng và quan hệ tệp–hợp đồng. (3) Trả luồng PDF với tên tệp phù hợp; không trả đường dẫn lưu vật lý. Hợp đồng cũ của khách hàng `Suspended` vẫn xem/tải được theo quyền.

**Thay thế/ngoại lệ:** tệp không thuộc hợp đồng, không tồn tại hoặc ngoài phạm vi không tiết lộ nội dung; lỗi đọc báo thất bại, không trả dữ liệu tệp khác. **Hậu điều kiện:** không đổi dữ liệu. **Nghiệm thu:** CTR-AC-05/06.
