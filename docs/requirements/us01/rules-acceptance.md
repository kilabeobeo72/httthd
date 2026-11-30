# US-01 — Quy tắc và tiêu chí nghiệm thu

## Quy tắc nghiệp vụ

| Mã | Quy tắc | Nguồn |
| --- | --- | --- |
| CUS-BR-01 | Mã số thuế khách hàng duy nhất. | Quyết định người yêu cầu 30/11. |
| CUS-BR-02 | Người tạo là người phụ trách ban đầu; chỉ họ được sửa/tạm ngưng. | Quyết định 30/11. |
| CUS-BR-03 | Admin xem tất cả; nhân sự nghiệp vụ chỉ xem hồ sơ mình phụ trách/được giao. Danh sách và chi tiết cùng áp quy tắc. | Ma trận US-20 và quyết định 30/11. |
| CUS-BR-04 | Tạm ngưng không xóa dữ liệu hoặc hợp đồng cũ nhưng chặn hợp đồng mới. | Quyết định 30/11. |
| CUS-BR-05 | Tạo/sửa/tạm ngưng ghi người thực hiện, thời điểm, hành động, trạng thái/giá trị trước và sau, ghi chú khi có; lỗi không lưu thay đổi từng phần. | Đề bài 4.10. |
| CUS-BR-06 (đề xuất) | Tên và mã số thuế bắt buộc; chuẩn hóa khoảng trắng đầu/cuối. Đề bài 4.1 chỉ liệt kê trường, chưa xác nhận ràng buộc bắt buộc. | Cần rà soát trước khi chốt nhập liệu. |

## Tiêu chí nghiệm thu

| Mã | Điều kiện / thao tác | Kết quả cần quan sát | Quy tắc |
| --- | --- | --- | --- |
| CUS-AC-01 | Kinh doanh tạo khách hàng hợp lệ. | Có bản ghi `Active`, mã sinh, người phụ trách là người tạo; UI/API/DB khớp và có audit. | 01, 02, 05 |
| CUS-AC-02 (dự thảo) | Bỏ tên/mã số thuế theo đề xuất CUS-BR-06, email sai, mã số thuế trùng hoặc hai request trùng đồng thời. | Lỗi theo trường; chỉ một bản ghi hợp lệ, không có audit sai. Chốt danh sách trường bắt buộc trước khi chạy ca này. | 01, 05, 06 |
| CUS-AC-03 | Tìm, lọc, phân trang bằng hai nhân viên và Admin. | Tổng số và kết quả chỉ gồm hồ sơ được phép xem; Admin thấy tất cả. | 03 |
| CUS-AC-04 | Chủ hồ sơ sửa, tạm ngưng rồi tải lại trang. | Giá trị mới tồn tại, lịch sử trước/sau đúng; lần tạm ngưng thứ hai bị từ chối. | 02, 04, 05 |
| CUS-AC-05 | Người khác gọi trực tiếp danh sách, chi tiết, sửa/tạm ngưng. | Không thấy hồ sơ và không thay đổi dữ liệu. | 02, 03 |
| CUS-AC-06 | Chưa đăng nhập/thiếu quyền gọi API; Admin thử ghi. | 401/403; Admin chỉ đọc theo ma trận. | 02, 03 |
| CUS-AC-07 | Tạm ngưng khách hàng đã có hợp đồng; sau đó tra cứu khách hàng/hợp đồng cũ và thử lập hợp đồng mới. | Hồ sơ/hợp đồng cũ vẫn đọc được theo quyền; hợp đồng mới bị từ chối, không đổi trạng thái hợp đồng cũ. | 04 |
| CUS-AC-08 | Hai yêu cầu tạo cùng mã số thuế hoặc hai yêu cầu tạm ngưng cùng lúc. | Mã số thuế chỉ có một hồ sơ; tạm ngưng chỉ ghi một lần; không có audit hoặc dữ liệu từng phần. | 01, 04, 05 |

Ca liên kết US-03 là `CUS-AC-07`; kết quả kiểm thử thực tế phải được ghi sau khi chạy, không suy từ tài liệu.
