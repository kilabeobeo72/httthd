# US-03 — Đặc tả Use Case hợp đồng nháp

**Trạng thái:** dự thảo nghiệp vụ; không xác nhận triển khai. Xem [phạm vi/phụ thuộc](scope.md), [quy tắc/nghiệm thu](rules-acceptance.md) và [ma trận quyền](role-permission-matrix.md).

## Tác nhân và quy ước chung

- **Kinh doanh:** có `CONTRACT_CREATE` để lập Draft; người tạo là người phụ trách ban đầu và chỉ họ có `CONTRACT_UPDATE` mới sửa/thêm/thay/xóa tệp. Admin có `CONTRACT_VIEW` xem toàn bộ, không có quyền ghi theo ma trận hiện hành.
- **Người xem:** có `CONTRACT_VIEW` và thuộc phạm vi phụ trách/được giao. Quyền được giao chỉ dùng khi workflow có dữ liệu giao việc thật.
- Mọi thao tác kiểm phiên/quyền ở máy chủ: thiếu phiên 401, thiếu quyền 403; ID ngoài phạm vi hoặc không tồn tại không tiết lộ nội dung (đề xuất 404). Danh sách lọc phạm vi trước tìm/đếm/phân trang; tệp áp cùng quyền xem hợp đồng.
- Chỉ `Draft` được tạo trong US-03. CTR-01 cho sửa `Draft` hoặc `Revision Requested`, nhưng trạng thái sau chỉ do workflow US-14/15 tạo. Submit/duyệt/từ chối/gia hạn/hủy/phụ lục thuộc US-14/15/05/06. Lịch sử tra cứu đầy đủ thuộc US-19.
- Khi lập Draft bắt buộc nhập khách hàng, ngày bắt đầu/kết thúc, giá trị dương nguyên, đồng tiền, điều khoản thanh toán/dịch vụ và số kỳ dương nguyên. Khách hàng liên kết không được đổi sau khi lưu. Danh mục tiền ban đầu VND/USD/EUR, có thể cấu hình thêm. Mã nghiệp vụ `HD-YYYY-000001` do hệ thống sinh, khác ID DB. Tối đa 10 PDF, mỗi tệp ≤10 MB; chủ hồ sơ được thêm/thay/xóa khi trạng thái cho sửa và khách hàng Active. CTR-02 quy định điều kiện **Submit**, không biến tệp thành bắt buộc khi lưu Draft. Danh mục nội dung bắt buộc của CTR-02 vẫn chốt ở US-14.

## Danh mục và truy vết

| Mã | Mục đích | Quy tắc và nghiệm thu | Sơ đồ |
| --- | --- | --- | --- |
| UC03-01 | Tìm/lọc hợp đồng | CTR-BR-02; CTR-AC-05 | [Hoạt động riêng](../../uml/us03-uc03-01-list-activity.puml) |
| UC03-02 | Xem chi tiết | CTR-BR-02; CTR-AC-05 | [Hoạt động riêng](../../uml/us03-uc03-02-detail-activity.puml) |
| UC03-03 | Tạo Draft | CTR-01/03, CTR-BR-01/02/04/05/06/07; CTR-AC-01/02/07 | [Hoạt động riêng](../../uml/us03-uc03-03-create-activity.puml) |
| UC03-04 | Cập nhật Draft | CTR-01/07, CTR-BR-02/04/08; CTR-AC-03/04 | [Hoạt động riêng](../../uml/us03-uc03-04-update-activity.puml) |
| UC03-05 | Tải PDF lên | CTR-01, CTR-BR-03/04; CTR-AC-06/08 | [Hoạt động riêng](../../uml/us03-uc03-05-upload-activity.puml) |
| UC03-06 | Xem/tải PDF xuống | CTR-BR-02/03; CTR-AC-05/06 | [Hoạt động riêng](../../uml/us03-uc03-06-download-activity.puml) |
| UC03-07 | Thay PDF | CTR-01, CTR-BR-01/02/03/04; CTR-AC-09 | [Hoạt động riêng](../../uml/us03-uc03-07-replace-activity.puml) |
| UC03-08 | Xóa PDF | CTR-01, CTR-BR-01/02/03/04; CTR-AC-10 | [Hoạt động riêng](../../uml/us03-uc03-08-delete-activity.puml) |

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

**Mục tiêu/kích hoạt:** Kinh doanh chọn Lập hợp đồng. **Tiền điều kiện:** phiên hợp lệ, `CONTRACT_CREATE`; khách hàng tồn tại, `Active` và trong phạm vi quản lý của người tạo. **Đầu vào bắt buộc:** khách hàng, ngày bắt đầu/kết thúc hiệu lực, giá trị dương nguyên, đồng tiền được hỗ trợ, điều khoản thanh toán/dịch vụ, số kỳ thanh toán nguyên dương; tệp PDF có thể bổ sung qua UC03-05.

**Luồng chính:** (1) Người tạo chọn khách hàng; nhập đủ hiệu lực, giá trị, đồng tiền VND/USD/EUR hoặc loại đã cấu hình, điều khoản thanh toán/dịch vụ và số kỳ. (2) Hệ thống kiểm lại quyền/trạng thái khách hàng ngay lúc lưu, đủ trường bắt buộc, ngày bắt đầu không sau ngày kết thúc, giá trị dương nguyên và số kỳ nguyên dương. (3) Sinh mã nghiệp vụ `HD-YYYY-000001` duy nhất theo năm, khác ID DB, tạo `Draft`, người tạo thành phụ trách ban đầu; lưu audit. (4) Trả ID/mã để mở lại và thêm PDF qua UC03-05. Khi Submit sau này, US-14 kiểm đủ CTR-02.

**Thay thế/ngoại lệ:** khách hàng không tồn tại/ngoài phạm vi/đã `Suspended`, thiếu trường, ngày hiệu lực ngược, đồng tiền không hỗ trợ, giá trị ≤0/có thập phân hoặc số kỳ không dương bị từ chối với lỗi theo trường; lỗi lưu không để hợp đồng/audit từng phần. Tệp không bắt buộc khi lưu Draft vì CTR-02 yêu cầu tệp **hoặc** hạng mục nội dung bắt buộc lúc Submit. **Hậu điều kiện:** một Draft thuộc người tạo, không chuyển thẳng Approved (CTR-03). **Nghiệm thu:** CTR-AC-01/02/07.

## UC03-04 — Cập nhật hợp đồng

**Mục tiêu/kích hoạt:** chủ hồ sơ chọn Sửa từ chi tiết. **Tiền điều kiện:** phiên hợp lệ, `CONTRACT_UPDATE`, đúng người phụ trách và trạng thái `Draft` hoặc `Revision Requested` do workflow sau tạo ra.

**Luồng chính:** (1) Hệ thống tải hồ sơ, kiểm chủ và trạng thái. (2) Người phụ trách sửa các trường cho phép, không đổi khách hàng liên kết; hệ thống kiểm lại quyền/trạng thái và quy tắc dữ liệu ngay khi lưu, gồm đủ trường bắt buộc, thời gian hiệu lực, giá trị dương nguyên, đồng tiền hỗ trợ và số kỳ dương. (3) Lưu giá trị mới và audit trước/sau nhất quán; chi tiết sau tải lại hiện giá trị mới.

**Thay thế/ngoại lệ:** không phải chủ/không thấy ID thì từ chối; trạng thái `Submitted`, `Rejected`, `Approved`, `Active`, `Cancelled`, `Expired` không sửa trực tiếp; yêu cầu đổi khách hàng liên kết bị từ chối ở mọi trạng thái; dữ liệu sai hoặc thay đổi đồng thời không được ghi đè âm thầm. Nếu khách hàng đã `Suspended`, hợp đồng tạm dừng và Draft cũ cũng không được sửa. **Hậu điều kiện:** giữ khách hàng liên kết và trạng thái vòng đời hiện tại; lỗi thì hồ sơ/audit cũ giữ nguyên. Điều khoản quan trọng ở Approved/Active chỉ đổi bằng phụ lục US-06. **Nghiệm thu:** CTR-AC-03/04/07.

## UC03-05 — Tải PDF lên hợp đồng

**Mục tiêu/kích hoạt:** người phụ trách chọn tệp ở Draft hoặc `Revision Requested`. **Tiền điều kiện:** cùng quyền/chủ/trạng thái của UC03-04, khách hàng vẫn `Active`; có hồ sơ hợp đồng đã lưu.

**Luồng chính:** (1) Chọn PDF. (2) Hệ thống kiểm kích thước không quá 10 MB, không rỗng, nội dung là PDF thực, số PDF đang gắn sau thêm không quá 10; kiểm lại quyền/chủ/trạng thái trên hợp đồng. (3) Lưu tệp trong vùng không public, metadata gồm tên gốc/loại/kích thước/người tải/thời điểm và audit sự kiện. (4) Danh sách tệp của hợp đồng hiển thị tệp mới.

**Thay thế/ngoại lệ:** sai loại, MIME giả, quá cỡ, rỗng, đã có 10 PDF, ngoài phạm vi, khách hàng đã `Suspended`, trạng thái không cho sửa hoặc lỗi lưu đều bị từ chối, không để metadata/tệp mồ côi. UC03-07/08 xử lý thay/xóa; CTR-02 yêu cầu tệp **hoặc** nội dung bắt buộc khi Submit. **Hậu điều kiện:** tệp và metadata/audit nhất quán hoặc không đổi. **Nghiệm thu:** CTR-AC-06/08.

## UC03-06 — Xem hoặc tải PDF xuống

**Mục tiêu/kích hoạt:** người xem chọn tệp từ chi tiết. **Tiền điều kiện:** phiên hợp lệ, `CONTRACT_VIEW`, hợp đồng chứa tệp trong phạm vi xem.

**Luồng chính:** (1) Người xem yêu cầu ID tệp trong hợp đồng. (2) Hệ thống kiểm quyền trên hợp đồng và quan hệ tệp–hợp đồng. (3) Trả luồng PDF với tên tệp phù hợp; không trả đường dẫn lưu vật lý. Hợp đồng cũ của khách hàng `Suspended` vẫn xem/tải được theo quyền.

**Thay thế/ngoại lệ:** tệp không thuộc hợp đồng, không tồn tại hoặc ngoài phạm vi không tiết lộ nội dung; lỗi đọc báo thất bại, không trả dữ liệu tệp khác. **Hậu điều kiện:** không đổi dữ liệu. **Nghiệm thu:** CTR-AC-05/06.

## UC03-07 — Thay PDF

**Mục tiêu/kích hoạt:** chủ hồ sơ chọn một PDF đang gắn để thay bằng PDF mới. **Tiền điều kiện:** phiên hợp lệ, `CONTRACT_UPDATE`, đúng người phụ trách, khách hàng `Active`, hợp đồng `Draft` hoặc `Revision Requested`; PDF cũ thuộc hợp đồng. **Đầu vào:** ID hợp đồng, ID tệp cũ, PDF mới.

**Luồng chính:** (1) Hệ thống kiểm lại quyền/chủ, trạng thái và quan hệ tệp–hợp đồng ngay lúc lưu. (2) Kiểm PDF mới là tệp thực, không rỗng, ≤10 MB. (3) Gắn bản mới thay bản cũ trong danh sách hiện hành, số PDF đang gắn không đổi; ghi người thực hiện, thời điểm, ID tệp cũ/mới và audit. (4) Trả danh sách mới; lịch sử vẫn truy vết bản cũ.

**Thay thế/ngoại lệ:** sai quyền, không phải chủ, khách hàng `Suspended`, hợp đồng đang `Submitted` hoặc trạng thái không cho sửa, tệp cũ không thuộc hợp đồng, PDF mới sai hoặc lỗi lưu thì từ chối; không đổi tệp hiện hành, không để tệp/metadata mồ côi. Nếu workflow đưa hồ sơ về `Revision Requested`, chủ hồ sơ có thể thay lại. **Hậu điều kiện:** danh sách và audit nhất quán hoặc không đổi. **Nghiệm thu:** CTR-AC-09.

## UC03-08 — Xóa PDF

**Mục tiêu/kích hoạt:** chủ hồ sơ chọn xóa một PDF đang gắn. **Tiền điều kiện:** phiên hợp lệ, `CONTRACT_UPDATE`, đúng người phụ trách, khách hàng `Active`, hợp đồng `Draft` hoặc `Revision Requested`; PDF thuộc hợp đồng.

**Luồng chính:** (1) Hệ thống kiểm lại quyền/chủ, trạng thái và quan hệ tệp–hợp đồng ngay lúc lưu. (2) Gỡ PDF khỏi danh sách tệp hiện hành, ghi người thực hiện, thời điểm, ID tệp và audit; lịch sử vẫn truy vết tệp đã gỡ. (3) Trả danh sách mới.

**Thay thế/ngoại lệ:** sai quyền, không phải chủ, khách hàng `Suspended`, hợp đồng đang `Submitted` hoặc trạng thái không cho sửa, tệp không thuộc hợp đồng hoặc lỗi lưu thì từ chối; dữ liệu hiện hành và audit không đổi. Nếu workflow đưa hồ sơ về `Revision Requested`, chủ hồ sơ có thể xóa lại. **Hậu điều kiện:** số PDF hiện hành giảm một, lịch sử còn nguyên. CTR-02 có thể không đạt ở bước Submit sau này nếu không còn PDF và thiếu hạng mục nội dung bắt buộc; không áp CTR-02 khi xóa trong Draft. **Nghiệm thu:** CTR-AC-10.
