# US-03 — Quy tắc và tiêu chí nghiệm thu

**Quyết định Gói A ngày 25/12/2026.** F1 dùng điều khoản dịch vụ và thanh toán để đáp ứng nhánh nội dung của CTR-02. Hợp đồng bị từ chối được tạo một bản nháp có mã riêng và liên kết lịch sử. Hồ sơ ở `RevisionRequested` được chỉnh sửa và trình lại trên cùng mã. Xem [thiết kế F2/F3](../f2-f3-contract-lifecycle-design.md#quyết-định-triển-khai).

## Quy tắc nghiệp vụ

| Mã | Quy tắc | Nguồn |
| --- | --- | --- |
| CTR-01 | Chỉ sửa hợp đồng ở `Draft` hoặc `Revision Requested`. | Đề bài 5.1. |
| CTR-02 | Submit chỉ khi khách hàng hoạt động, thời gian hiệu lực hợp lệ và đạt nhánh nội dung của F1. PDF được ghi vào bản chụp khi có. | Đề bài 5.1, thiết kế F1/F2/F3. |
| CTR-03 | Không chuyển trực tiếp `Draft → Approved`; phải qua phê duyệt. | Đề bài 5.1. |
| CTR-04 | `Rejected` giữ kết quả. Chủ hợp đồng tạo một bản nháp sửa có mã riêng và giữ liên kết với bản gốc. `RevisionRequested` cho sửa và trình lại trên hồ sơ hiện tại. | Đề bài 5.1, thiết kế F1/F2/F3. |
| CTR-05 | `Approved` chỉ chuyển `Active` khi đến ngày hiệu lực. | Đề bài 5.1; xử lý trạng thái ở US-14/15. |
| CTR-06 | Không xóa hợp đồng `Active`; khi ngừng sử dụng phải `Cancelled` hoặc `Expired`. | Đề bài 5.1; thuộc US-05. |
| CTR-07 | Hợp đồng `Approved`/`Active` đổi điều khoản quan trọng bằng phụ lục, không sửa trực tiếp. | Đề bài 5.1. |
| CTR-BR-01 | Chỉ tạo hợp đồng mới cho khách hàng `Active`. Khi khách hàng tạm ngưng, các hợp đồng liên quan tạm dừng khả năng sử dụng nhưng giữ nguyên trạng thái vòng đời, hồ sơ và tệp; chặn sửa, thêm/thay/xóa tệp, Submit, phê duyệt, kích hoạt và nghiệp vụ phát sinh. Hiển thị dấu hiệu tạm dừng và ghi sự kiện theo từng hợp đồng; không chuyển `Cancelled`/`Expired`. Hợp đồng tạm dừng không làm đầu vào bảng thanh toán mới theo PAY-01. UC01-06 kích hoạt lại khách hàng; hợp đồng chỉ tiếp tục nếu trạng thái/thời hạn còn hợp lệ, `Cancelled`/`Expired` không tự khôi phục. | Quyết định người yêu cầu; PDF 4.10; phân biệt với CTR-06, áp PAY-01 khi tạm dừng. |
| CTR-BR-02 | Người tạo là phụ trách ban đầu và chỉ họ sửa; Admin xem toàn bộ; danh sách, chi tiết và tệp cùng áp phạm vi. | Quyết định 30/11, ma trận US-20. |
| CTR-BR-03 | Mỗi hợp đồng có tối đa 10 PDF đang gắn, mỗi tệp không rỗng và ≤10 MB, truy cập qua API có kiểm quyền. Chủ hồ sơ được thêm/thay/xóa khi `Draft` hoặc `Revision Requested` và khách hàng `Active`; ở `Submitted` hoặc trạng thái không cho sửa thì chỉ xem. Nếu workflow đưa về `Revision Requested`, quyền sửa có hiệu lực lại. Thay/xóa ghi audit và giữ khả năng truy vết lịch sử. CTR-02 yêu cầu khi Submit có tệp **hoặc** hạng mục nội dung bắt buộc, không bắt buộc tệp ngay khi lưu Draft. | Quyết định người yêu cầu; PDF 4.2, 5.1 CTR-01/02. |
| CTR-BR-04 | Tạo/sửa/đính kèm ghi người thực hiện, thời điểm, hành động, trạng thái/giá trị trước và sau, ghi chú khi có; lịch sử tra cứu theo hợp đồng và không phụ thuộc dữ liệu hiện tại. Lỗi không làm phát sinh dữ liệu từng phần. | Đề bài 4.10; tra cứu lịch sử chi tiết thuộc US-19. |
| CTR-BR-05 | Đồng tiền ban đầu VND, USD, EUR và có thể cấu hình thêm. Giá trị hợp đồng >0, nguyên theo đơn vị đồng tiền đã chọn, không có phần thập phân, tối đa 9.007.199.254.740.991 để giao diện JavaScript giữ chính xác. Số kỳ thanh toán là số nguyên dương, nhập khi lập hợp đồng; chi tiết từng kỳ thuộc US-11. | Quyết định người yêu cầu; ghi chú WS2 tài liệu US-20. |
| CTR-BR-06 | Khi lưu Draft phải có khách hàng, ngày bắt đầu/kết thúc hiệu lực, giá trị, đồng tiền, điều khoản thanh toán, điều khoản dịch vụ và số kỳ thanh toán. Ngày bắt đầu không sau ngày kết thúc. PDF có thể bổ sung sau; CTR-02 vẫn là điều kiện riêng khi Submit. Danh mục nội dung bắt buộc của CTR-02 chốt ở US-14. | Quyết định người yêu cầu; PDF 4.2, 5.1 CTR-02. |
| CTR-BR-07 | Mã hợp đồng là mã nghiệp vụ duy nhất do hệ thống sinh theo `HD-YYYY-000001`, số thứ tự theo năm và không tái dùng; tách với ID kỹ thuật DB. | Quyết định người yêu cầu. |
| CTR-BR-08 | Khách hàng liên kết được chọn khi tạo Draft và không được đổi sau khi lưu, kể cả ở `Draft` hoặc `Revision Requested`. UC03-04 từ chối yêu cầu thay khách hàng; các trường hợp lệ khác vẫn sửa theo CTR-01. | Quyết định người yêu cầu. |

CTR-06 nói về **kết thúc sử dụng** hợp đồng `Active`. Tạm dừng do khách hàng `Suspended` là điều kiện vận hành riêng, không phải hủy/hết hạn hợp đồng.

## Quyền sửa theo trạng thái

| Trạng thái | Sửa thông tin/tệp trong US-03 | Căn cứ |
| --- | --- | --- |
| `Draft` | Người phụ trách có `CONTRACT_UPDATE` được sửa thông tin, thêm/thay/xóa PDF khi khách hàng Active. | CTR-01, BR-03. |
| `Revision Requested` | Chỉ sửa thông tin, thêm/thay/xóa PDF khi workflow sau thực sự đưa hợp đồng về trạng thái này và khách hàng Active. | CTR-01, BR-03, US-14/15. |
| `Submitted`, `Rejected`, `Approved`, `Active`, `Cancelled`, `Expired` | Không sửa thông tin hoặc thêm/thay/xóa PDF; chỉ xem theo quyền. `Rejected` và `Approved`/`Active` xử lý theo CTR-04/07. | CTR-01, CTR-04, CTR-07, BR-03. |

US-03 chỉ xác định điều kiện sửa, không tự tạo các trạng thái ngoài `Draft` hoặc định nghĩa luồng chuyển trạng thái thay US-14/15/05.

## Tiêu chí nghiệm thu

| Mã | Điều kiện / thao tác | Kết quả cần quan sát | Quy tắc |
| --- | --- | --- | --- |
| CTR-AC-01 | Kinh doanh tạo Draft cho khách hàng Active mình quản lý, điền đủ trường bắt buộc và chọn VND/USD/EUR. | Mã `HD-YYYY-000001` duy nhất khác ID DB, liên kết khách hàng đúng, giá trị dương nguyên/đồng tiền/số kỳ được lưu, người tạo/phụ trách đúng, UI/API/DB và audit khớp. | BR-01/02/04/05/06/07 |
| CTR-AC-02 | Tạo với khách hàng Suspended/ngoài phạm vi, thiếu trường bắt buộc, ngày hiệu lực ngược, đồng tiền chưa hỗ trợ, giá trị ≤0/có phần thập phân hoặc số kỳ không dương. | Từ chối với lỗi theo trường; không lưu hợp đồng/audit. | BR-01/02/05/06 |
| CTR-AC-03 | Chủ hồ sơ sửa Draft; chủ thử đổi khách hàng liên kết; người khác thử sửa trực tiếp. | Chủ sửa được các trường cho phép; yêu cầu đổi khách hàng và người khác sửa bị chặn ở API, không đổi dữ liệu/audit thành công. | CTR-01, BR-02/08 |
| CTR-AC-04 | Thử sửa Approved/Active; thử chuyển Draft thẳng Approved. | Không có API chuyển thẳng; sửa bị từ chối, dữ liệu giữ nguyên. | CTR-01/03/07 |
| CTR-AC-05 | Admin/người phụ trách/người ngoài phạm vi gọi danh sách, chi tiết và tệp. | Admin xem tất cả; người phụ trách xem được; người ngoài không thấy nội dung hay tổng số. | BR-02 |
| CTR-AC-06 | Tải PDF hợp lệ, giả MIME, quá 10 MB, tệp rỗng, hoặc tệp thứ 11; truy cập tệp không quyền. | Chỉ tối đa 10 PDF hợp lệ đang gắn được lưu/tải; ca sai bị từ chối, không có tệp mồ côi, không lộ đường dẫn vật lý. | BR-03/04 |
| CTR-AC-07 | Khách hàng có hợp đồng `Active` và Draft bị tạm ngưng; thử xem hồ sơ/tệp, tạo hợp đồng mới, sửa/Submit Draft, dùng hợp đồng `Active` và lập bảng thanh toán mới. | Hồ sơ/tệp cũ còn đọc được; không tạo hợp đồng mới hoặc thực hiện nghiệp vụ phát sinh; hai hợp đồng giữ nguyên trạng thái vòng đời, hiển thị tạm dừng, không bị `Cancelled`/`Expired`; có audit khách hàng và từng hợp đồng. | BR-01/02/03/04, PAY-01 |
| CTR-AC-08 | Chủ hồ sơ tải tệp lên cùng lúc khách hàng bị tạm ngưng, hợp đồng đổi sang trạng thái không cho sửa hoặc lưu metadata thất bại. | Không gắn tệp khi khách hàng/hợp đồng không còn cho sửa; không có tệp/metadata mồ côi hoặc audit thành công sai. | CTR-01, BR-01/03/04 |
| CTR-AC-09 | Chủ hồ sơ thay một PDF ở Draft/Revision Requested bằng PDF hợp lệ; thử thay khi không phải chủ, khách hàng Suspended hoặc hồ sơ đang Submitted. | Tệp mới hiện đúng, số tệp không đổi, lịch sử tệp cũ và audit còn truy vết; ca sai không đổi tệp. | CTR-01, BR-01/02/03/04 |
| CTR-AC-10 | Chủ hồ sơ xóa một PDF ở Draft/Revision Requested; thử xóa khi không phải chủ, khách hàng Suspended hoặc hồ sơ đang Submitted. | Tệp không còn trong danh sách hiện hành, audit vẫn truy vết; ca sai không đổi tệp. | CTR-01, BR-01/02/03/04 |
| CTR-AC-11 | Kích hoạt lại khách hàng có hợp đồng tạm dừng còn hạn, hết hạn, `Cancelled` và `Expired`. | Chỉ hợp đồng có trạng thái/thời hạn hợp lệ tiếp tục; `Cancelled`/`Expired` không tự phục hồi; giữ lịch sử tạm dừng/tiếp tục. | BR-01/04, CUS-BR-07 |

Chỉ đánh dấu nghiệm thu các ca đã chạy thực tế. Các ca submit/approve/revision cần US-14/15 và sẽ được bổ sung khi workflow có thật.
