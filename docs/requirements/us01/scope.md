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
| Tạm ngưng | Chuyển `Active → Suspended`; giữ hồ sơ/lịch sử, chặn hợp đồng mới và ngừng sử dụng các hợp đồng gắn khách hàng. |
| Truy vết | Ghi actor, thời điểm, đối tượng, hành động, dữ liệu trước/sau. |

## Thông tin quản lý

| Thông tin | Quy tắc ở mức nghiệp vụ | Trạng thái quyết định |
| --- | --- | --- |
| ID kỹ thuật và mã khách hàng | ID lưu DB tách biệt; mã nghiệp vụ duy nhất do hệ thống sinh. | Đã chốt cách sinh mã nghiệp vụ; mẫu hiển thị chưa chốt. |
| Tên, mã số thuế | Mã số thuế bắt buộc và duy nhất; không tạo khách hàng thiếu mã số thuế. | Đã chốt mã số thuế; tên bắt buộc là đề xuất còn rà soát. |
| Địa chỉ, người đại diện, email/số điện thoại | Lưu thông tin liên hệ khi có. | Chưa chốt trường bắt buộc và định dạng. |
| Trạng thái | Đề xuất `Active` khi tạo, `Suspended` khi tạm ngưng. | Tạm ngưng và tác động lên hợp đồng đã chốt. |
| Người phụ trách, thời điểm tạo/cập nhật | Người tạo là người phụ trách ban đầu; lưu vết thay đổi. | Người phụ trách ban đầu đã chốt. |

Đề bài chưa quy định định dạng mã số thuế, tên/thông tin liên hệ bắt buộc hoặc quy tắc kích hoạt lại, nên tài liệu không tự coi các đề xuất đó là quyết định đã duyệt.

## Ranh giới

Không xóa vật lý, không tự đổi người phụ trách và không có kích hoạt lại trong đợt đầu. Tra cứu hợp đồng, bảng giá và bảng thanh toán đã phát sinh theo khách hàng ở mục 4.1 của đề bài được tách thành **US-02** trong bảng đánh giá; US-01 chỉ cung cấp hồ sơ khách hàng làm đầu vào. Khách hàng `Suspended` khiến hợp đồng liên quan **ngừng sử dụng**; hồ sơ hợp đồng và tệp vẫn giữ để xem theo quyền. Hợp đồng đang `Active` phải chuyển `Cancelled` với lý do khách hàng tạm ngưng theo CTR-06; các hợp đồng chưa `Active` không được tiếp tục sửa, thêm tệp, Submit, phê duyệt hoặc tự chuyển `Active`. Không dùng hợp đồng đã ngừng làm đầu vào bảng thanh toán mới theo PAY-01. Luồng hủy, phê duyệt, thanh toán và audit liên phân hệ cần đặc tả/triển khai cùng US-05/14/15/11/19.

**Quyết định người yêu cầu 30/11/2026 và bổ sung sau đó:** mã số thuế bắt buộc, duy nhất; mã nghiệp vụ tự sinh và khác ID kỹ thuật; tạm ngưng chặn hợp đồng mới, ngừng sử dụng hợp đồng cũ nhưng giữ hồ sơ để xem; người tạo là người phụ trách ban đầu, chỉ họ sửa; Admin xem tất cả.

## Điểm cần chốt trước khi thiết kế

| Chủ đề | Hiện trạng trong tài liệu | Ảnh hưởng |
| --- | --- | --- |
| Trường bắt buộc ngoài mã số thuế | Đề xuất tên khách hàng bắt buộc; đề bài chỉ liệt kê các trường, chưa xác nhận trường nào ngoài mã số thuế là bắt buộc. | Quy tắc nhập liệu và ca nghiệm thu CUS-AC-02. |
| Định dạng mã số thuế và mã nghiệp vụ | Mã nghiệp vụ do hệ thống sinh, khác ID kỹ thuật; chưa có mẫu hiển thị hoặc quy tắc chuẩn hóa MST. | Kiểm tra trùng, nhập liệu và dữ liệu chuyển đổi. |
| Trạng thái hợp đồng chưa Active khi khách hàng tạm ngưng | Ngừng mọi thao tác và không cho kích hoạt; cách kết thúc workflow/trạng thái cuối cùng sẽ thiết kế ở US-05/14/15. | Tránh chuyển trạng thái không có trong CTR-01 đến CTR-07. |
| Kích hoạt lại, đổi người phụ trách | Chưa nằm trong US-01 đợt này. | Cần Use Case/quyền/audit riêng nếu nghiệp vụ yêu cầu. |

Xem tiếp [Use Case](use-cases.md), [quy tắc và nghiệm thu](rules-acceptance.md), [ma trận quyền](role-permission-matrix.md) và [danh mục sơ đồ UML US-01/03](../us01-us03-uml-index.md).
