# US-01 — Phạm vi quản lý thông tin khách hàng

**Trạng thái:** dự thảo nghiệp vụ để rà soát; chưa xác nhận triển khai hoặc nghiệm thu.

**User Story:** Là nhân viên Kinh doanh, tôi muốn tạo mới, cập nhật và tạm ngưng khách hàng để quản lý thống nhất thông tin phục vụ hoạt động kinh doanh.

**Nguồn:** `../QTKD_DATH.pdf` mục 4.1, bảng đánh giá `Danh_gia_US_26_10.xlsx` dòng US-01 (tệp người dùng cung cấp, hiện chưa được theo dõi trong repository). Sheet `Công việc` và `Phân công` của `../QTKD_DATH.xlsm` chỉ lập kế hoạch cho US-20, không gán người/hạn cho US-01.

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

| Thông tin | Quy tắc ở mức nghiệp vụ | Trạng thái quyết định |
| --- | --- | --- |
| Mã khách hàng | Định danh duy nhất; đề xuất hệ thống sinh. | Cần chốt mẫu mã và cách sinh. |
| Tên, mã số thuế | Lưu để nhận diện khách hàng; mã số thuế duy nhất. | Tính duy nhất đã chốt; việc bắt buộc nhập cả hai là đề xuất. |
| Địa chỉ, người đại diện, email/số điện thoại | Lưu thông tin liên hệ khi có. | Chưa chốt trường bắt buộc và định dạng. |
| Trạng thái | Đề xuất `Active` khi tạo, `Suspended` khi tạm ngưng. | Tạm ngưng và tác động lên hợp đồng đã chốt. |
| Người phụ trách, thời điểm tạo/cập nhật | Người tạo là người phụ trách ban đầu; lưu vết thay đổi. | Người phụ trách ban đầu đã chốt. |

Đề bài chưa quy định định dạng mã số thuế, thông tin liên hệ bắt buộc hoặc quy tắc kích hoạt lại, nên tài liệu không tự coi các đề xuất đó là quyết định đã duyệt.

## Ranh giới

Không xóa vật lý, không tự đổi người phụ trách và không có kích hoạt lại trong đợt đầu. Tra cứu hợp đồng, bảng giá và bảng thanh toán đã phát sinh theo khách hàng ở mục 4.1 của đề bài được tách thành **US-02** trong bảng đánh giá; US-01 chỉ cung cấp hồ sơ khách hàng làm đầu vào, không hiển thị dữ liệu giả như kết quả tra cứu. Việc khách hàng `Suspended` không làm đổi hay xóa hợp đồng đã tồn tại.

**Quyết định người yêu cầu 30/11/2026:** mã số thuế duy nhất; tạm ngưng chặn hợp đồng mới nhưng giữ hợp đồng cũ; người tạo là người phụ trách ban đầu, chỉ họ sửa; Admin xem tất cả.

## Điểm cần chốt trước khi thiết kế

| Chủ đề | Hiện trạng trong tài liệu | Ảnh hưởng |
| --- | --- | --- |
| Trường bắt buộc ngoài mã số thuế | Đề xuất tên khách hàng bắt buộc; đề bài chỉ liệt kê các trường, chưa xác nhận trường nào ngoài mã số thuế là bắt buộc. | Quy tắc nhập liệu và ca nghiệm thu CUS-AC-02. |
| Định dạng mã số thuế và mã khách hàng | Đề xuất mã khách hàng do hệ thống sinh; chưa có mẫu mã, quy tắc chuẩn hóa MST hoặc áp dụng cho cá nhân/tổ chức. | Kiểm tra trùng, nhập liệu và dữ liệu chuyển đổi. |
| Kích hoạt lại, đổi người phụ trách | Chưa nằm trong US-01 đợt này. | Cần Use Case/quyền/audit riêng nếu nghiệp vụ yêu cầu. |

Xem tiếp [Use Case](use-cases.md), [quy tắc và nghiệm thu](rules-acceptance.md), [ma trận quyền](role-permission-matrix.md), [sơ đồ Use Case](../../uml/us01-customer-use-cases.puml) và [sơ đồ trình tự](../../uml/us01-customer-sequence.puml).
