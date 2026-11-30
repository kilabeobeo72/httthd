# US-03 — Phạm vi lập và cập nhật hợp đồng

**Trạng thái:** dự thảo nghiệp vụ để rà soát; chưa xác nhận triển khai hoặc nghiệm thu.

**User Story:** Là nhân viên Kinh doanh, tôi muốn lập hợp đồng với thông tin khách hàng, hiệu lực, giá trị, điều khoản và tệp đính kèm để chuẩn bị hồ sơ trình duyệt; chỉ sửa ở trạng thái cho phép.

**Nguồn:** `../QTKD_DATH.pdf` mục 4.2, 5.1; bảng đánh giá `Danh_gia_US_26_10.xlsx` dòng US-03 (tệp người dùng cung cấp, hiện chưa được theo dõi trong repository). `../QTKD_DATH.xlsm` chỉ có kế hoạch US-20, không phân công/hạn cho US-03.

## Mục tiêu và tác nhân

- Kinh doanh tạo bản `Draft` gắn khách hàng `Active`, thêm PDF, xem và sửa hợp đồng mình phụ trách.
- Admin xem mọi hợp đồng; người có `CONTRACT_VIEW` khác chỉ xem hồ sơ mình phụ trách/được giao.
- Hệ thống bảo vệ dữ liệu và tệp bằng phiên, quyền chức năng, người phụ trách và trạng thái; lưu lịch sử thay đổi.

## Chức năng trong phạm vi

Danh sách, tìm kiếm/lọc, chi tiết, tạo hợp đồng `Draft`, sửa khi `Draft` (và `Revision Requested` khi workflow về sau tạo trạng thái đó), thêm/thay/xóa/xem PDF, audit. Lúc lập hợp đồng bắt buộc nhập khách hàng, ngày bắt đầu/kết thúc hiệu lực, giá trị dương nguyên, đồng tiền, điều khoản thanh toán/dịch vụ và số kỳ thanh toán nguyên dương. PDF không bắt buộc khi lưu Draft.

| Thông tin | Quy tắc ở mức nghiệp vụ | Trạng thái quyết định |
| --- | --- | --- |
| Mã hợp đồng, khách hàng | Hệ thống sinh mã nghiệp vụ `HD-YYYY-000001` theo năm, duy nhất, không tái dùng, khác ID kỹ thuật DB; hợp đồng mới chỉ gắn khách hàng `Active`. | Quyết định người yêu cầu. |
| Ngày bắt đầu/kết thúc hiệu lực | Nhập khi lập hợp đồng; ngày bắt đầu không sau ngày kết thúc. | Diễn giải phạm vi từ PDF 4.2; CTR-02 yêu cầu hiệu lực hợp lệ khi Submit. |
| Giá trị, đồng tiền, điều khoản thanh toán, nội dung dịch vụ | Bắt buộc khi lập; giá trị > 0, nguyên theo đồng tiền chọn. Danh mục ban đầu VND, USD, EUR; có thể cấu hình để thêm loại khác. | Quyết định người yêu cầu. |
| Số kỳ thanh toán | Nhập số kỳ nguyên dương lúc lập hợp đồng; lịch và số tiền từng kỳ xử lý ở US-11. | Quyết định người yêu cầu; ghi chú WS2 của tài liệu US-20. |
| Trạng thái, người tạo/phụ trách, thời điểm | Tạo ở `Draft` theo phạm vi này; người tạo là người phụ trách ban đầu và chỉ người đó sửa. | Quyền sửa đã chốt; luồng chuyển trạng thái thuộc các US sau. |
| Tệp đính kèm | Tối đa 10 PDF đang gắn mỗi hợp đồng, mỗi tệp không rỗng và ≤ 10 MB. Chủ hồ sơ được thêm, thay, xóa ở `Draft`/`Revision Requested`; khi hồ sơ ở `Submitted` hoặc trạng thái không cho sửa thì chỉ xem theo quyền. Nếu workflow đưa về `Revision Requested`, quyền sửa có hiệu lực lại. Thay/xóa có audit, không làm mất truy vết lịch sử. | Quyết định người yêu cầu; CTR-01/02. |

Khách hàng `Suspended` không nhận hợp đồng mới. Hợp đồng cũ **tạm dừng khả năng sử dụng** trong thời gian khách hàng tạm ngưng: trạng thái vòng đời hợp đồng giữ nguyên, hồ sơ/tệp vẫn xem được theo quyền; chặn sửa, thêm/thay/xóa tệp, Submit, phê duyệt, kích hoạt và nghiệp vụ phát sinh. Không chuyển `Cancelled`/`Expired` vì tạm dừng; CTR-06 áp dụng khi thật sự kết thúc sử dụng. UC01-06 kích hoạt lại khách hàng cho phép hợp đồng tiếp tục chỉ khi trạng thái vòng đời và thời hạn vẫn hợp lệ; hợp đồng `Cancelled`/`Expired` không tự khôi phục.

## Ranh giới và phụ thuộc

Phụ thuộc US-01 (khách hàng) và US-20 (xác thực/quyền). Đợt đầu không submit/approve/reject/request revision, không tự chuyển `Draft → Approved`, không gia hạn/hủy/phụ lục. Các thao tác này cần US-14/15/05/06 và workflow; không hiển thị nút có tác dụng giả. `Revision Requested` là trạng thái hợp lệ để sửa theo CTR-01 nhưng chưa có luồng tạo ra nó trong đợt này.

**Quyết định người yêu cầu 30/11/2026 và bổ sung sau đó:** tạm ngưng khách hàng chặn hợp đồng mới và tạm dừng hợp đồng cũ, không hủy hoặc xóa, vẫn giữ hồ sơ để xem; người tạo là phụ trách và chỉ họ sửa; Admin xem toàn bộ; tối đa 10 PDF, mỗi tệp ≤ 10 MB, được thay/xóa ở trạng thái sửa được; mã nghiệp vụ tự sinh; VND/USD/EUR ban đầu, cấu hình được thêm tiền tệ; giá trị dương nguyên; nhập số kỳ ngay khi lập hợp đồng.

## Phụ thuộc, quyết định và phần còn mở

| Chủ đề | Hiện trạng trong tài liệu | Ảnh hưởng |
| --- | --- | --- |
| Submit và theo dõi người xử lý | Thuộc US-14; rà soát/duyệt hoặc yêu cầu chỉnh sửa thuộc US-04/15. CTR-02 yêu cầu ít nhất một tệp **hoặc** hạng mục nội dung bắt buộc nhưng chưa chỉ rõ danh mục và cách kiểm tra. | Không thể chốt điều kiện Submit hoặc nghiệm thu luồng phê duyệt trong US-03. |
| Gia hạn, hủy, phụ lục | Thuộc US-05/06; CTR-04 đến CTR-07 vẫn là ràng buộc cần chuyển giao. | Không gộp các thao tác này vào Use Case lập/sửa nháp. |
| Khách hàng tạm ngưng sau khi đã có hợp đồng | Tạm dừng khả năng sử dụng nhưng giữ trạng thái vòng đời; mọi thao tác phát sinh bị khóa trong lúc tạm dừng. UC01-06 kích hoạt lại khách hàng; khả năng tiếp tục của hợp đồng phải kiểm tra trạng thái/thời hạn. | Quyền thao tác và audit liên phân hệ, không dùng chuyển `Cancelled` của CTR-06. |
| Kỳ thanh toán | Số kỳ nguyên dương nhập ở US-03; lịch/số tiền chi tiết từng kỳ ở US-11. | Liên kết dữ liệu hợp đồng và bảng thanh toán. |
| Tệp đính kèm | PDF 4.2 yêu cầu hỗ trợ tệp, CTR-02 quy định điều kiện Submit theo tệp **hoặc** nội dung; không yêu cầu tệp khi lưu Draft. Giới hạn 10 PDF và UC thay/xóa đã được người yêu cầu chốt bổ sung. | Kiểm số tệp khi thêm, kiểm quyền/trạng thái và audit khi thay/xóa. |
| Tiền tệ và giá trị | Danh mục đầu VND/USD/EUR, có cấu hình thêm; giá trị dương nguyên không thập phân. | Quy tắc nhập liệu và liên kết thanh toán. |
| Đổi khách hàng liên kết khi sửa Draft | Đề bài chỉ nói được chỉnh sửa ở trạng thái cho phép, chưa nói có thể đổi khách hàng của hợp đồng đã lập hay không. Đề xuất: cho đổi ở `Draft`/`Revision Requested` chỉ khi khách hàng mới `Active` và thuộc phạm vi người phụ trách; ghi audit trước/sau. | Cần người yêu cầu chốt trước khi xác định trường sửa được và hợp đồng API UC03-04. |

Xem tiếp [Use Case](use-cases.md), [quy tắc và nghiệm thu](rules-acceptance.md), [ma trận quyền](role-permission-matrix.md) và [danh mục sơ đồ UML US-01/03](../us01-us03-uml-index.md).
