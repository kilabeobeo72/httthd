# US-03 — Phạm vi lập và cập nhật hợp đồng

**Trạng thái:** dự thảo nghiệp vụ để rà soát; chưa xác nhận triển khai hoặc nghiệm thu.

**User Story:** Là nhân viên Kinh doanh, tôi muốn lập hợp đồng với thông tin khách hàng, hiệu lực, giá trị, điều khoản và tệp đính kèm để chuẩn bị hồ sơ trình duyệt; chỉ sửa ở trạng thái cho phép.

**Nguồn:** `../QTKD_DATH.pdf` mục 4.2, 5.1; bảng đánh giá `Danh_gia_US_26_10.xlsx` dòng US-03 (tệp người dùng cung cấp, hiện chưa được theo dõi trong repository). `../QTKD_DATH.xlsm` chỉ có kế hoạch US-20, không phân công/hạn cho US-03.

## Mục tiêu và tác nhân

- Kinh doanh tạo bản `Draft` gắn khách hàng `Active`, thêm PDF, xem và sửa hợp đồng mình phụ trách.
- Admin xem mọi hợp đồng; người có `CONTRACT_VIEW` khác chỉ xem hồ sơ mình phụ trách/được giao.
- Hệ thống bảo vệ dữ liệu và tệp bằng phiên, quyền chức năng, người phụ trách và trạng thái; lưu lịch sử thay đổi.

## Chức năng trong phạm vi

Danh sách, tìm kiếm/lọc, chi tiết, tạo hợp đồng `Draft`, sửa khi `Draft` (và `Revision Requested` khi workflow về sau tạo trạng thái đó), tải lên/xem PDF tối đa 10 MB, audit. Lúc lập hợp đồng nhập khách hàng, hiệu lực, giá trị, đồng tiền, điều khoản thanh toán/dịch vụ và số kỳ thanh toán. Giá trị là số nguyên theo đơn vị tiền đã chọn, không lưu phần thập phân; hệ thống hỗ trợ nhiều loại tiền.

| Thông tin | Quy tắc ở mức nghiệp vụ | Trạng thái quyết định |
| --- | --- | --- |
| Mã hợp đồng, khách hàng | Đề xuất mã duy nhất do hệ thống sinh; hợp đồng mới chỉ gắn khách hàng `Active`. | Quy tắc khách hàng đã chốt; mẫu mã chưa chốt. |
| Ngày bắt đầu/kết thúc hiệu lực | Nhập khi lập hợp đồng; ngày bắt đầu không sau ngày kết thúc. | Diễn giải phạm vi từ PDF 4.2; CTR-02 yêu cầu hiệu lực hợp lệ khi Submit. |
| Giá trị, đồng tiền, điều khoản thanh toán, nội dung dịch vụ | Nhập khi lập hợp đồng; chọn đồng tiền, giá trị nguyên không có phần thập phân. | Nhiều đồng tiền và không thập phân đã chốt; danh mục đồng tiền/giá trị tối thiểu chưa quy định. |
| Số kỳ thanh toán | Nhập số kỳ nguyên dương lúc lập hợp đồng; lịch và số tiền từng kỳ xử lý ở US-11. | Quyết định người yêu cầu; ghi chú WS2 của tài liệu US-20. |
| Trạng thái, người tạo/phụ trách, thời điểm | Tạo ở `Draft` theo phạm vi này; người tạo là người phụ trách ban đầu và chỉ người đó sửa. | Quyền sửa đã chốt; luồng chuyển trạng thái thuộc các US sau. |
| Tệp đính kèm | Hợp đồng hỗ trợ tệp; mỗi tệp chỉ PDF tối đa 10 MB, được xem trong phạm vi quyền hợp đồng. | PDF 4.2 không quy định số tệp hay thay/xóa; CTR-02 chỉ yêu cầu tệp **hoặc** nội dung bắt buộc khi Submit. |

Khách hàng `Suspended` không nhận hợp đồng mới. Hợp đồng cũ **ngừng sử dụng** nhưng hồ sơ/tệp vẫn xem được theo quyền: hợp đồng `Active` chuyển `Cancelled` theo CTR-06; Draft và các hồ sơ chưa `Active` bị chặn sửa, thêm tệp, Submit, phê duyệt và kích hoạt. Cách kết thúc workflow/trạng thái cuối của các hồ sơ chưa `Active` thuộc US-05/14/15.

## Ranh giới và phụ thuộc

Phụ thuộc US-01 (khách hàng) và US-20 (xác thực/quyền). Đợt đầu không submit/approve/reject/request revision, không tự chuyển `Draft → Approved`, không gia hạn/hủy/phụ lục. Các thao tác này cần US-14/15/05/06 và workflow; không hiển thị nút có tác dụng giả. `Revision Requested` là trạng thái hợp lệ để sửa theo CTR-01 nhưng chưa có luồng tạo ra nó trong đợt này.

**Quyết định người yêu cầu 30/11/2026 và bổ sung sau đó:** tạm ngưng khách hàng chặn hợp đồng mới và ngừng sử dụng hợp đồng cũ, vẫn giữ hồ sơ để xem; người tạo là phụ trách và chỉ họ sửa; Admin xem toàn bộ; tệp chỉ PDF tối đa 10 MB; nhiều loại tiền, không thập phân; nhập số kỳ ngay khi lập hợp đồng.

## Phụ thuộc, quyết định và phần còn mở

| Chủ đề | Hiện trạng trong tài liệu | Ảnh hưởng |
| --- | --- | --- |
| Submit và theo dõi người xử lý | Thuộc US-14; rà soát/duyệt hoặc yêu cầu chỉnh sửa thuộc US-04/15. CTR-02 yêu cầu ít nhất một tệp **hoặc** hạng mục nội dung bắt buộc nhưng chưa chỉ rõ danh mục và cách kiểm tra. | Không thể chốt điều kiện Submit hoặc nghiệm thu luồng phê duyệt trong US-03. |
| Gia hạn, hủy, phụ lục | Thuộc US-05/06; CTR-04 đến CTR-07 vẫn là ràng buộc cần chuyển giao. | Không gộp các thao tác này vào Use Case lập/sửa nháp. |
| Khách hàng tạm ngưng sau khi đã có hợp đồng | Đã chốt ngừng sử dụng hợp đồng. `Active → Cancelled` theo CTR-06; hồ sơ chưa `Active` bị khóa thao tác. Cách kết thúc workflow còn cần thiết kế ở US-05/14/15. | Trạng thái hợp đồng và audit liên phân hệ. |
| Kỳ thanh toán | Số kỳ nguyên dương nhập ở US-03; lịch/số tiền chi tiết từng kỳ ở US-11. | Liên kết dữ liệu hợp đồng và bảng thanh toán. |
| Tệp đính kèm | PDF 4.2 yêu cầu hỗ trợ tệp, CTR-02 quy định điều kiện Submit theo tệp **hoặc** nội dung; không yêu cầu tệp khi lưu Draft. Số lượng tối đa và thay/xóa tệp không được đề bài quy định; UC hiện tại chỉ thêm và xem. | Không tự thêm UC thay/xóa tệp hoặc giới hạn số lượng. |
| Tiền tệ và giá trị | Nhiều loại tiền, giá trị nguyên không thập phân đã chốt; danh mục đồng tiền, giá trị tối thiểu chưa có trong đề bài. | Quy tắc nhập liệu và liên kết thanh toán. |

Xem tiếp [Use Case](use-cases.md), [quy tắc và nghiệm thu](rules-acceptance.md), [ma trận quyền](role-permission-matrix.md) và [danh mục sơ đồ UML US-01/03](../us01-us03-uml-index.md).
