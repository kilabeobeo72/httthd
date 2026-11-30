# US-01 — Quy tắc và tiêu chí nghiệm thu

## Quy tắc nghiệp vụ

| Mã | Quy tắc | Nguồn |
| --- | --- | --- |
| CUS-BR-01 | Mã số thuế bắt buộc và duy nhất; không tạo khách hàng thiếu mã số thuế. | Quyết định người yêu cầu 30/11 và bổ sung sau đó. |
| CUS-BR-02 | Người tạo là người phụ trách ban đầu; chỉ họ được sửa/tạm ngưng. | Quyết định 30/11. |
| CUS-BR-03 | Admin xem tất cả; nhân sự nghiệp vụ chỉ xem hồ sơ mình phụ trách/được giao. Danh sách và chi tiết cùng áp quy tắc. | Ma trận US-20 và quyết định 30/11. |
| CUS-BR-04 | Tạm ngưng không xóa hồ sơ/hợp đồng cũ, chặn hợp đồng mới và tạm dừng sử dụng hợp đồng đã có. Trạng thái vòng đời hợp đồng giữ nguyên; trong lúc khách hàng `Suspended`, chặn sửa, thêm tệp, Submit, phê duyệt, kích hoạt và nghiệp vụ phát sinh. Ghi sự kiện tạm dừng cho từng hợp đồng liên quan; không chuyển `Cancelled`/`Expired` chỉ vì khách hàng tạm ngưng. | Quyết định người yêu cầu; PDF 4.10; phân biệt với CTR-06. |
| CUS-BR-05 | Tạo/sửa/tạm ngưng ghi người thực hiện, thời điểm, hành động, trạng thái/giá trị trước và sau, ghi chú khi có; lỗi không lưu thay đổi từng phần. | Đề bài 4.10. |
| CUS-BR-06 | Mã nghiệp vụ khách hàng do hệ thống sinh, duy nhất và tách khỏi ID kỹ thuật lưu DB. Mẫu mã, tên bắt buộc và chuẩn hóa MST còn cần chốt. | Quyết định người yêu cầu; PDF 4.1. |

## Tiêu chí nghiệm thu

| Mã | Điều kiện / thao tác | Kết quả cần quan sát | Quy tắc |
| --- | --- | --- | --- |
| CUS-AC-01 | Kinh doanh tạo khách hàng hợp lệ. | Có bản ghi `Active`, ID kỹ thuật và mã nghiệp vụ tự sinh khác nhau, người phụ trách là người tạo; UI/API/DB khớp và có audit. | 01, 02, 05, 06 |
| CUS-AC-02 | Bỏ mã số thuế, nhập mã số thuế trùng hoặc hai request trùng đồng thời. | Lỗi theo trường; chỉ một bản ghi hợp lệ, không có audit sai. Ca tên/email sai sẽ bổ sung sau khi chốt quy tắc nhập liệu tương ứng. | 01, 05 |
| CUS-AC-03 | Tìm, lọc, phân trang bằng hai nhân viên và Admin. | Tổng số và kết quả chỉ gồm hồ sơ được phép xem; Admin thấy tất cả. | 03 |
| CUS-AC-04 | Chủ hồ sơ sửa, tạm ngưng rồi tải lại trang. | Giá trị mới tồn tại, lịch sử trước/sau đúng; lần tạm ngưng thứ hai bị từ chối. | 02, 04, 05 |
| CUS-AC-05 | Người khác gọi trực tiếp danh sách, chi tiết, sửa/tạm ngưng. | Không thấy hồ sơ và không thay đổi dữ liệu. | 02, 03 |
| CUS-AC-06 | Chưa đăng nhập/thiếu quyền gọi API; Admin thử ghi. | 401/403; Admin chỉ đọc theo ma trận. | 02, 03 |
| CUS-AC-07 | Tạm ngưng khách hàng có hợp đồng `Active` và Draft; tra cứu hồ sơ/tệp cũ, thử tạo hợp đồng mới, sửa/Submit Draft cũ và sử dụng hợp đồng `Active`. | Hồ sơ/tệp cũ vẫn đọc được theo quyền; trạng thái vòng đời của hai hợp đồng không đổi nhưng hiển thị tạm dừng; hợp đồng mới và thao tác phát sinh bị chặn; có audit khách hàng và sự kiện tạm dừng theo từng hợp đồng. | 04, 05 |
| CUS-AC-08 | Hai yêu cầu tạo cùng mã số thuế hoặc hai yêu cầu tạm ngưng cùng lúc. | Mã số thuế chỉ có một hồ sơ; tạm ngưng chỉ ghi một lần; không có audit hoặc dữ liệu từng phần. | 01, 04, 05 |

Ca liên kết US-03 là `CUS-AC-07`; kết quả kiểm thử thực tế phải được ghi sau khi chạy, không suy từ tài liệu.
