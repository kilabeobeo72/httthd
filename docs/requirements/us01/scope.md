# US-01 — Phạm vi quản lý thông tin khách hàng

**Trạng thái:** dự thảo nghiệp vụ để rà soát; chưa xác nhận triển khai hoặc nghiệm thu.

**User Story:** Là nhân viên Kinh doanh, tôi muốn tạo mới, cập nhật và tạm ngưng khách hàng để quản lý thống nhất thông tin phục vụ hoạt động kinh doanh.

**Nguồn:** `../QTKD_DATH.pdf` mục 4.1, `../Danh_gia_US_26_10.xlsx` dòng US-01. Sheet `Công việc` và `Phân công` của `../QTKD_DATH.xlsm` chỉ lập kế hoạch cho US-20, không gán người/hạn cho US-01.

## Mục tiêu và tác nhân

- Kinh doanh quản lý khách hàng mình phụ trách, gồm tạo, sửa, tạm ngưng và tra cứu.
- Admin xem toàn bộ khách hàng; các vai trò nghiệp vụ khác chỉ xem hồ sơ mình phụ trách hoặc được giao xử lý theo ma trận US-20.
- Hệ thống bảo vệ API bằng phiên, quyền chức năng và quyền theo đối tượng; thay đổi quan trọng có lịch sử trước/sau.

## Chức năng trong phạm vi

| Nhóm | Kết quả |
| --- | --- |
| Danh sách/chi tiết | Tìm theo mã, tên, mã số thuế; lọc trạng thái; phân trang sau khi lọc theo quyền xem. |
| Tạo | Lưu khách hàng `Active`, người tạo thành người phụ trách ban đầu. |
| Cập nhật | Người phụ trách sửa thông tin và xem kết quả sau tải lại. |
| Tạm ngưng | Chuyển `Active → Suspended`; giữ hồ sơ và lịch sử; không cho lập hợp đồng mới. |
| Truy vết | Ghi actor, thời điểm, đối tượng, hành động, dữ liệu trước/sau. |

## Thông tin quản lý

ID, mã khách hàng, tên, mã số thuế, địa chỉ, người đại diện, email/số điện thoại liên hệ, trạng thái, người phụ trách, thời điểm tạo/cập nhật. Mã khách hàng do hệ thống sinh. Tên và mã số thuế bắt buộc; mã số thuế duy nhất. Đề bài chưa quy định định dạng mã số thuế hay bắt buộc địa chỉ/liên hệ, nên không tự áp quy tắc chặt hơn.

## Ranh giới

Không xóa vật lý, không tự đổi người phụ trách và không có kích hoạt lại trong đợt đầu. Tra cứu hợp đồng/bảng giá/bảng thanh toán theo khách hàng phụ thuộc dữ liệu của US tương ứng, không hiển thị dữ liệu giả như kết quả nghiệp vụ. Việc khách hàng `Suspended` không làm đổi hay xóa hợp đồng đã tồn tại.

**Quyết định người yêu cầu 30/11/2026:** mã số thuế duy nhất; tạm ngưng chặn hợp đồng mới nhưng giữ hợp đồng cũ; người tạo là người phụ trách ban đầu, chỉ họ sửa; Admin xem tất cả.

Xem tiếp [Use Case](use-cases.md), [quy tắc và nghiệm thu](rules-acceptance.md), [ma trận quyền](role-permission-matrix.md), [sơ đồ Use Case](../../uml/us01-customer-use-cases.puml) và [sơ đồ trình tự](../../uml/us01-customer-sequence.puml).
