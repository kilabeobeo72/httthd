# US-03 — Phạm vi lập và cập nhật hợp đồng

**Trạng thái:** dự thảo nghiệp vụ để rà soát; chưa xác nhận triển khai hoặc nghiệm thu.

**User Story:** Là nhân viên Kinh doanh, tôi muốn lập hợp đồng với thông tin khách hàng, hiệu lực, giá trị, điều khoản và tệp đính kèm để chuẩn bị hồ sơ trình duyệt; chỉ sửa ở trạng thái cho phép.

**Nguồn:** `../QTKD_DATH.pdf` mục 4.2, 5.1; `../Danh_gia_US_26_10.xlsx` dòng US-03. `../QTKD_DATH.xlsm` chỉ có kế hoạch US-20, không phân công/hạn cho US-03.

## Mục tiêu và tác nhân

- Kinh doanh tạo bản `Draft` gắn khách hàng `Active`, thêm PDF, xem và sửa hợp đồng mình phụ trách.
- Admin xem mọi hợp đồng; người có `CONTRACT_VIEW` khác chỉ xem hồ sơ mình phụ trách/được giao.
- Hệ thống bảo vệ dữ liệu và tệp bằng phiên, quyền chức năng, người phụ trách và trạng thái; lưu lịch sử thay đổi.

## Chức năng trong phạm vi

Danh sách, tìm kiếm/lọc, chi tiết, tạo hợp đồng `Draft`, sửa khi `Draft` (và `Revision Requested` khi workflow về sau tạo trạng thái đó), tải lên/xem PDF tối đa 10 MB, audit. Đề xuất mã hợp đồng sinh duy nhất và giá trị VND không âm, tối đa hai chữ số thập phân; cần rà soát đơn vị tiền tệ khi kết nối thanh toán.

Thông tin gồm ID, mã, khách hàng, ngày bắt đầu/kết thúc hiệu lực, giá trị, điều khoản thanh toán, nội dung dịch vụ, trạng thái, người tạo/phụ trách, thời điểm và tệp đính kèm. Người tạo là người phụ trách ban đầu và chỉ người đó sửa. Khách hàng `Suspended` không nhận hợp đồng mới; hợp đồng cũ giữ nguyên và được xem.

## Ranh giới và phụ thuộc

Phụ thuộc US-01 (khách hàng) và US-20 (xác thực/quyền). Đợt đầu không submit/approve/reject/request revision, không tự chuyển `Draft → Approved`, không gia hạn/hủy/phụ lục. Các thao tác này cần US-14/15/05/06 và workflow; không hiển thị nút có tác dụng giả. `Revision Requested` là trạng thái hợp lệ để sửa theo CTR-01 nhưng chưa có luồng tạo ra nó trong đợt này.

**Quyết định người yêu cầu 30/11/2026:** tạm ngưng khách hàng chặn hợp đồng mới, giữ hợp đồng cũ; người tạo là phụ trách và chỉ họ sửa; Admin xem toàn bộ; tệp chỉ PDF tối đa 10 MB.

Xem tiếp [Use Case](use-cases.md), [quy tắc và nghiệm thu](rules-acceptance.md), [ma trận quyền](role-permission-matrix.md), [sơ đồ Use Case](../../uml/us03-contract-use-cases.puml) và [sơ đồ trình tự](../../uml/us03-contract-sequence.puml).
