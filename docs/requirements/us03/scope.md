# US-03 — Phạm vi lập và cập nhật hợp đồng

**Trạng thái:** dự thảo nghiệp vụ để rà soát; chưa xác nhận triển khai hoặc nghiệm thu.

**User Story:** Là nhân viên Kinh doanh, tôi muốn lập hợp đồng với thông tin khách hàng, hiệu lực, giá trị, điều khoản và tệp đính kèm để chuẩn bị hồ sơ trình duyệt; chỉ sửa ở trạng thái cho phép.

**Nguồn:** `../QTKD_DATH.pdf` mục 4.2, 5.1; bảng đánh giá `Danh_gia_US_26_10.xlsx` dòng US-03 (tệp người dùng cung cấp, hiện chưa được theo dõi trong repository). `../QTKD_DATH.xlsm` chỉ có kế hoạch US-20, không phân công/hạn cho US-03.

## Mục tiêu và tác nhân

- Kinh doanh tạo bản `Draft` gắn khách hàng `Active`, thêm PDF, xem và sửa hợp đồng mình phụ trách.
- Admin xem mọi hợp đồng; người có `CONTRACT_VIEW` khác chỉ xem hồ sơ mình phụ trách/được giao.
- Hệ thống bảo vệ dữ liệu và tệp bằng phiên, quyền chức năng, người phụ trách và trạng thái; lưu lịch sử thay đổi.

## Chức năng trong phạm vi

Danh sách, tìm kiếm/lọc, chi tiết, tạo hợp đồng `Draft`, sửa khi `Draft` (và `Revision Requested` khi workflow về sau tạo trạng thái đó), tải lên/xem PDF tối đa 10 MB, audit. Đề xuất mã hợp đồng sinh duy nhất và giá trị VND không âm, tối đa hai chữ số thập phân; cần rà soát đơn vị tiền tệ khi kết nối thanh toán.

| Thông tin | Quy tắc ở mức nghiệp vụ | Trạng thái quyết định |
| --- | --- | --- |
| Mã hợp đồng, khách hàng | Đề xuất mã duy nhất do hệ thống sinh; hợp đồng mới chỉ gắn khách hàng `Active`. | Quy tắc khách hàng đã chốt; mẫu mã chưa chốt. |
| Ngày bắt đầu/kết thúc hiệu lực | Đề xuất ngày kết thúc không trước ngày bắt đầu ngay khi lưu Draft. | CTR-02 chỉ yêu cầu hiệu lực hợp lệ khi Submit; cần chốt mức bắt buộc ở Draft. |
| Giá trị, điều khoản thanh toán, nội dung dịch vụ | Có trong hồ sơ hợp đồng; đề xuất giá trị VND không âm ngay khi lưu Draft. | Cần chốt tiền tệ, độ chính xác và trường bắt buộc của Draft. |
| Trạng thái, người tạo/phụ trách, thời điểm | Tạo ở `Draft` theo phạm vi này; người tạo là người phụ trách ban đầu và chỉ người đó sửa. | Quyền sửa đã chốt; luồng chuyển trạng thái thuộc các US sau. |
| Tệp đính kèm | Chỉ PDF tối đa 10 MB, được xem trong phạm vi quyền hợp đồng. | Loại/kích thước đã chốt; số tệp và vòng đời tệp còn mở. |

Khách hàng `Suspended` không nhận hợp đồng mới; hợp đồng cũ giữ nguyên và được xem. Khả năng tiếp tục sửa một bản Draft đã tồn tại sau khi khách hàng tạm ngưng còn cần chốt.

## Ranh giới và phụ thuộc

Phụ thuộc US-01 (khách hàng) và US-20 (xác thực/quyền). Đợt đầu không submit/approve/reject/request revision, không tự chuyển `Draft → Approved`, không gia hạn/hủy/phụ lục. Các thao tác này cần US-14/15/05/06 và workflow; không hiển thị nút có tác dụng giả. `Revision Requested` là trạng thái hợp lệ để sửa theo CTR-01 nhưng chưa có luồng tạo ra nó trong đợt này.

**Quyết định người yêu cầu 30/11/2026:** tạm ngưng khách hàng chặn hợp đồng mới, giữ hợp đồng cũ; người tạo là phụ trách và chỉ họ sửa; Admin xem toàn bộ; tệp chỉ PDF tối đa 10 MB.

## Phụ thuộc và điểm cần chốt

| Chủ đề | Hiện trạng trong tài liệu | Ảnh hưởng |
| --- | --- | --- |
| Submit và theo dõi người xử lý | Thuộc US-14; rà soát/duyệt hoặc yêu cầu chỉnh sửa thuộc US-04/15. CTR-02 yêu cầu ít nhất một tệp **hoặc** hạng mục nội dung bắt buộc nhưng chưa chỉ rõ danh mục và cách kiểm tra. | Không thể chốt điều kiện Submit hoặc nghiệm thu luồng phê duyệt trong US-03. |
| Gia hạn, hủy, phụ lục | Thuộc US-05/06; CTR-04 đến CTR-07 vẫn là ràng buộc cần chuyển giao. | Không gộp các thao tác này vào Use Case lập/sửa nháp. |
| Khách hàng tạm ngưng sau khi đã có Draft | Đã chốt giữ và xem hợp đồng cũ; chưa chốt có cho tiếp tục sửa Draft hay đổi khách hàng trên Draft đó không. | Quy tắc sửa và ca nghiệm thu khi trạng thái khách hàng thay đổi. |
| Kỳ thanh toán | Ghi chú WS2 trong tài liệu US-20 nói một hợp đồng có thể có nhiều kỳ và chọn số kỳ khi lập. Chưa rõ số kỳ là trường của US-03 hay được cấu hình ở US-11. | Dữ liệu hợp đồng và liên kết bảng thanh toán. |
| Tệp đính kèm | Đã chốt PDF tối đa 10 MB; chưa chốt cho phép nhiều tệp, thay thế/xóa tệp cũ, và tệp có bắt buộc khi lưu Draft hay chỉ khi Submit. | Luồng cập nhật, lịch sử tệp và tiêu chí nghiệm thu. |
| Tiền tệ và giá trị | VND, không âm, hai chữ số thập phân chỉ là đề xuất; đề bài chưa quy định đơn vị tiền tệ. | Quy tắc nhập liệu và liên kết thanh toán. |

Xem tiếp [Use Case](use-cases.md), [quy tắc và nghiệm thu](rules-acceptance.md), [ma trận quyền](role-permission-matrix.md), [sơ đồ Use Case](../../uml/us03-contract-use-cases.puml) và [sơ đồ trình tự](../../uml/us03-contract-sequence.puml).
