# US-03 — Quy tắc và tiêu chí nghiệm thu

## Quy tắc nghiệp vụ

| Mã | Quy tắc | Nguồn |
| --- | --- | --- |
| CTR-01 | Chỉ sửa hợp đồng ở `Draft` hoặc `Revision Requested`. | Đề bài 5.1. |
| CTR-02 | Submit chỉ khi khách hàng hợp lệ, thời gian hiệu lực hợp lệ và có ít nhất một tệp/hạng mục nội dung bắt buộc. Danh mục nội dung và cách kiểm tra còn cần chốt ở US-14. | Đề bài 5.1. |
| CTR-03 | Không chuyển trực tiếp `Draft → Approved`; phải qua phê duyệt. | Đề bài 5.1. |
| CTR-04 | `Rejected` không tự động sửa và Submit lại; tạo bản chỉnh sửa hoặc chuyển về Revision theo quy tắc sẽ chốt cùng US-14/15. | Đề bài 5.1; ngoài luồng tạo/sửa Draft của US-03. |
| CTR-05 | `Approved` chỉ chuyển `Active` khi đến ngày hiệu lực. | Đề bài 5.1; xử lý trạng thái ở US-14/15. |
| CTR-06 | Không xóa hợp đồng `Active`; khi ngừng sử dụng phải `Cancelled` hoặc `Expired`. | Đề bài 5.1; thuộc US-05. |
| CTR-07 | Hợp đồng `Approved`/`Active` đổi điều khoản quan trọng bằng phụ lục, không sửa trực tiếp. | Đề bài 5.1. |
| CTR-BR-01 | Chỉ tạo hợp đồng mới cho khách hàng `Active`. Khi khách hàng tạm ngưng, các hợp đồng liên quan tạm dừng khả năng sử dụng nhưng giữ nguyên trạng thái vòng đời, hồ sơ và tệp; chặn sửa, thêm tệp, Submit, phê duyệt, kích hoạt và nghiệp vụ phát sinh. Hiển thị dấu hiệu tạm dừng và ghi sự kiện theo từng hợp đồng; không chuyển `Cancelled`/`Expired`. Hợp đồng tạm dừng không làm đầu vào bảng thanh toán mới theo PAY-01; khả năng tiếp tục sau khi khách hàng được kích hoạt lại phải kiểm tra trạng thái/thời hạn. | Quyết định người yêu cầu; PDF 4.10; phân biệt với CTR-06, áp PAY-01 khi tạm dừng. |
| CTR-BR-02 | Người tạo là phụ trách ban đầu và chỉ họ sửa; Admin xem toàn bộ; danh sách, chi tiết và tệp cùng áp phạm vi. | Quyết định 30/11, ma trận US-20. |
| CTR-BR-03 | Mỗi tệp đính kèm là PDF ≤10 MB, truy cập qua API có kiểm quyền. PDF 4.2 yêu cầu hỗ trợ tệp; CTR-02 yêu cầu khi Submit có tệp **hoặc** hạng mục nội dung bắt buộc, không bắt buộc tệp ngay khi lưu Draft. Số tệp và thay/xóa không được nguồn quy định. | Quyết định 30/11; PDF 4.2, 5.1 CTR-02. |
| CTR-BR-04 | Tạo/sửa/đính kèm ghi người thực hiện, thời điểm, hành động, trạng thái/giá trị trước và sau, ghi chú khi có; lịch sử tra cứu theo hợp đồng và không phụ thuộc dữ liệu hiện tại. Lỗi không làm phát sinh dữ liệu từng phần. | Đề bài 4.10; tra cứu lịch sử chi tiết thuộc US-19. |
| CTR-BR-05 | Chọn đồng tiền từ danh mục hỗ trợ nhiều loại; giá trị hợp đồng là số nguyên theo đơn vị đồng tiền đã chọn, không có phần thập phân. Số kỳ thanh toán là số nguyên dương, nhập khi lập hợp đồng; chi tiết từng kỳ thuộc US-11. | Quyết định người yêu cầu; ghi chú WS2 tài liệu US-20. |
| CTR-BR-06 (diễn giải) | UC lập hợp đồng thu khách hàng, hiệu lực, giá trị, điều khoản thanh toán/dịch vụ như PDF 4.2. Kiểm tra ngày bắt đầu không sau ngày kết thúc ngay khi lưu Draft là diễn giải để tránh hồ sơ sai; CTR-02 vẫn là điều kiện riêng khi Submit. Danh mục nội dung bắt buộc của CTR-02 chốt ở US-14. | PDF 4.2, 5.1 CTR-02. |

CTR-06 nói về **kết thúc sử dụng** hợp đồng `Active`. Tạm dừng do khách hàng `Suspended` là điều kiện vận hành riêng, không phải hủy/hết hạn hợp đồng.

## Quyền sửa theo trạng thái

| Trạng thái | Sửa thông tin/tệp trong US-03 | Căn cứ |
| --- | --- | --- |
| `Draft` | Người phụ trách có `CONTRACT_UPDATE` được sửa. | CTR-01. |
| `Revision Requested` | Chỉ sửa khi workflow sau thực sự đưa hợp đồng về trạng thái này. | CTR-01, US-14/15. |
| `Submitted`, `Rejected`, `Approved`, `Active`, `Cancelled`, `Expired` | Không sửa trực tiếp theo Use Case hiện tại; `Rejected` và `Approved`/`Active` xử lý theo CTR-04/07. | CTR-01, CTR-04, CTR-07. |

US-03 chỉ xác định điều kiện sửa, không tự tạo các trạng thái ngoài `Draft` hoặc định nghĩa luồng chuyển trạng thái thay US-14/15/05.

## Tiêu chí nghiệm thu

| Mã | Điều kiện / thao tác | Kết quả cần quan sát | Quy tắc |
| --- | --- | --- | --- |
| CTR-AC-01 | Kinh doanh tạo Draft cho khách hàng Active mình quản lý, chọn đồng tiền và nhập số kỳ. | Mã duy nhất, liên kết khách hàng đúng, giá trị nguyên/đồng tiền/số kỳ được lưu, người tạo/phụ trách đúng, UI/API/DB và audit khớp. | BR-01/02/04/05/06 |
| CTR-AC-02 | Tạo với khách hàng Suspended/ngoài phạm vi, ngày hiệu lực ngược, giá trị có phần thập phân hoặc số kỳ không dương. | Từ chối với lỗi theo trường; không lưu hợp đồng/audit. | BR-01/02/05/06 |
| CTR-AC-03 | Chủ hồ sơ sửa Draft; người khác thử sửa trực tiếp. | Chủ sửa được; người khác bị chặn ở API, không đổi dữ liệu. | CTR-01, BR-02 |
| CTR-AC-04 | Thử sửa Approved/Active; thử chuyển Draft thẳng Approved. | Không có API chuyển thẳng; sửa bị từ chối, dữ liệu giữ nguyên. | CTR-01/03/07 |
| CTR-AC-05 | Admin/người phụ trách/người ngoài phạm vi gọi danh sách, chi tiết và tệp. | Admin xem tất cả; người phụ trách xem được; người ngoài không thấy nội dung hay tổng số. | BR-02 |
| CTR-AC-06 | Tải PDF hợp lệ, giả MIME, quá 10 MB, tệp rỗng; truy cập tệp không quyền. | Chỉ PDF hợp lệ lưu/tải được; không có tệp mồ côi, không lộ đường dẫn vật lý. | BR-03/04 |
| CTR-AC-07 | Khách hàng có hợp đồng `Active` và Draft bị tạm ngưng; thử xem hồ sơ/tệp, tạo hợp đồng mới, sửa/Submit Draft, dùng hợp đồng `Active` và lập bảng thanh toán mới. | Hồ sơ/tệp cũ còn đọc được; không tạo hợp đồng mới hoặc thực hiện nghiệp vụ phát sinh; hai hợp đồng giữ nguyên trạng thái vòng đời, hiển thị tạm dừng, không bị `Cancelled`/`Expired`; có audit khách hàng và từng hợp đồng. | BR-01/02/03/04, PAY-01 |
| CTR-AC-08 | Chủ hồ sơ tải tệp lên cùng lúc khách hàng bị tạm ngưng, hợp đồng đổi sang trạng thái không cho sửa hoặc lưu metadata thất bại. | Không gắn tệp khi khách hàng/hợp đồng không còn cho sửa; không có tệp/metadata mồ côi hoặc audit thành công sai. | CTR-01, BR-01/03/04 |

Chỉ đánh dấu nghiệm thu các ca đã chạy thực tế. Các ca submit/approve/revision cần US-14/15 và sẽ được bổ sung khi workflow có thật.
