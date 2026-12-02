# US-01 — Phạm vi quản lý thông tin khách hàng

**Trạng thái:** dự thảo nghiệp vụ để rà soát; chưa xác nhận triển khai hoặc nghiệm thu.

**User Story:** Là nhân viên Kinh doanh, tôi muốn tạo mới, cập nhật, tạm ngưng và kích hoạt lại khách hàng để quản lý thống nhất thông tin phục vụ hoạt động kinh doanh. UC kích hoạt lại là phạm vi bổ sung đã được người yêu cầu chốt sau đề bài gốc.

**Nguồn:** `../QTKD_DATH.pdf` mục 4.1, bảng đánh giá `Danh_gia_US_26_10.xlsx` dòng US-01 (tệp người dùng cung cấp, hiện chưa được theo dõi trong repository). Sheet `Công việc` và `Phân công` của `../QTKD_DATH.xlsm` chỉ lập kế hoạch cho US-20, không gán người/hạn cho US-01.

## Mục tiêu và tác nhân

- Kinh doanh quản lý khách hàng mình phụ trách, gồm tạo, sửa, tạm ngưng, kích hoạt lại và tra cứu.
- Admin xem toàn bộ khách hàng; các vai trò nghiệp vụ khác chỉ xem hồ sơ mình phụ trách hoặc được giao xử lý theo ma trận US-20.
- Hệ thống bảo vệ API bằng phiên, quyền chức năng và quyền theo đối tượng; thay đổi quan trọng có lịch sử trước/sau.

## Chức năng trong phạm vi

| Nhóm | Kết quả |
| --- | --- |
| Danh sách/chi tiết | Tìm theo mã, tên, mã số thuế; lọc trạng thái; phân trang sau khi lọc theo quyền xem. |
| Tạo | Lưu khách hàng `Active`, người tạo thành người phụ trách ban đầu. |
| Cập nhật | Người phụ trách sửa thông tin và xem kết quả sau tải lại. |
| Tạm ngưng | Chuyển `Active → Suspended`; giữ hồ sơ/lịch sử, chặn hợp đồng mới và tạm dừng khả năng sử dụng các hợp đồng gắn khách hàng. |
| Kích hoạt lại | Người phụ trách chuyển `Suspended → Active`, ghi lý do/audit; hợp đồng chỉ tiếp tục theo trạng thái và thời hạn còn hợp lệ. |
| Truy vết | Ghi actor, thời điểm, đối tượng, hành động, dữ liệu trước/sau. |

## Thông tin quản lý

| Thông tin | Quy tắc ở mức nghiệp vụ | Trạng thái quyết định |
| --- | --- | --- |
| ID kỹ thuật và mã khách hàng | ID lưu DB tách biệt; mã nghiệp vụ `KH-YYYY-000001` do hệ thống sinh, duy nhất; số thứ tự không tái dùng trong cùng năm. | Đã chốt. |
| Tên, mã số thuế | Cả hai bắt buộc; MST lưu dạng chuỗi để giữ số 0 đầu, bỏ khoảng trắng trước khi kiểm tra duy nhất. | Đã chốt. |
| Địa chỉ, người đại diện, email/số điện thoại | Có thể bổ sung sau khi tạo; không bắt buộc trong UC tạo khách hàng. | Đã chốt. |
| Trạng thái | `Active` khi tạo; `Suspended` khi tạm ngưng; kích hoạt lại về `Active`. | Đã chốt. |
| Người phụ trách, thời điểm tạo/cập nhật | Người tạo là người phụ trách ban đầu; lưu vết thay đổi. | Người phụ trách ban đầu đã chốt. |

Đề bài không quy định độ dài/ký tự MST hoặc mẫu mã khách hàng. Các quy tắc trên là đề xuất của nhóm đã được người yêu cầu chốt; không áp thêm giới hạn độ dài MST ngoài việc phải có giá trị và duy nhất sau chuẩn hóa khoảng trắng.

## Ranh giới

Không xóa vật lý hoặc tự đổi người phụ trách. Tra cứu hợp đồng, bảng giá và bảng thanh toán đã phát sinh theo khách hàng ở mục 4.1 của đề bài được tách thành **US-02** trong bảng đánh giá; US-01 chỉ cung cấp hồ sơ khách hàng làm đầu vào. Khi khách hàng `Suspended`, các hợp đồng liên quan **tạm dừng khả năng sử dụng**: giữ nguyên trạng thái vòng đời (`Draft`, `Active`...), hồ sơ và tệp vẫn xem được theo quyền; không sửa, thêm/thay/xóa tệp, Submit, phê duyệt, kích hoạt hoặc phát sinh nghiệp vụ mới. Trong thời gian tạm dừng, hợp đồng không được coi là còn hiệu lực để lập bảng thanh toán mới theo PAY-01. Đây không phải chuyển `Cancelled`/`Expired` của CTR-06. Khi kích hoạt lại khách hàng, bỏ điều kiện tạm dừng sau khi kiểm tra từng hợp đồng còn hợp lệ theo trạng thái/thời hạn; hợp đồng đã hủy/hết hạn không tự khôi phục. Phần việc liên phân hệ thuộc US-05/11/14/15/19.

**Quyết định người yêu cầu 30/11/2026 và bổ sung sau đó:** tên/MST bắt buộc, MST duy nhất; mã nghiệp vụ tự sinh và khác ID kỹ thuật; tạm ngưng chặn hợp đồng mới và **tạm dừng** hợp đồng cũ, không hủy hoặc xóa; người phụ trách được kích hoạt lại khách hàng, có audit; người tạo là người phụ trách ban đầu, chỉ họ sửa; Admin xem tất cả.

## Quy tắc bổ sung và ranh giới

| Chủ đề | Quyết định | Ranh giới |
| --- | --- | --- |
| Trường bắt buộc | Tên và MST; các trường còn lại tùy chọn khi tạo. | Nội dung cần đủ khi Submit hợp đồng được kiểm ở US-14. |
| Mã và MST | Mã `KH-YYYY-000001` tự sinh; MST dạng chuỗi, bỏ khoảng trắng khi so trùng. | Không tự áp độ dài MST khi nguồn chưa quy định. |
| Khôi phục sau tạm dừng | UC01-06 cho người phụ trách kích hoạt lại và ghi lý do/audit; kiểm tra trạng thái/thời hạn hợp đồng trước khi cho tiếp tục. | Không tự khôi phục hợp đồng đã `Cancelled`/`Expired`. |
| Đổi người phụ trách | Không thuộc US-01 đợt này. | Cần UC/quyền/audit riêng nếu phát sinh. |

Xem tiếp [Use Case](use-cases.md), [quy tắc và nghiệm thu](rules-acceptance.md), [ma trận quyền](role-permission-matrix.md) và [danh mục sơ đồ UML US-01/03](../us01-us03-uml-index.md).
