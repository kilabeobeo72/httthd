# US-03 — Quy tắc và tiêu chí nghiệm thu

## Quy tắc nghiệp vụ

| Mã | Quy tắc | Nguồn |
| --- | --- | --- |
| CTR-01 | Chỉ sửa hợp đồng ở `Draft` hoặc `Revision Requested`. | Đề bài 5.1. |
| CTR-02 | Submit chỉ khi khách hàng hợp lệ, thời gian hiệu lực hợp lệ và đủ tệp/nội dung bắt buộc. Submit thuộc workflow sau. | Đề bài 5.1. |
| CTR-03 | Không chuyển trực tiếp `Draft → Approved`; phải qua phê duyệt. | Đề bài 5.1. |
| CTR-07 | Hợp đồng `Approved`/`Active` đổi điều khoản quan trọng bằng phụ lục, không sửa trực tiếp. | Đề bài 5.1. |
| CTR-BR-01 | Chỉ tạo hợp đồng mới cho khách hàng `Active`; khách hàng tạm ngưng không ảnh hưởng hợp đồng cũ. | Quyết định 30/11. |
| CTR-BR-02 | Người tạo là phụ trách ban đầu và chỉ họ sửa; Admin xem toàn bộ; danh sách, chi tiết và tệp cùng áp phạm vi. | Quyết định 30/11, ma trận US-20. |
| CTR-BR-03 | Tệp đính kèm là PDF ≤10 MB, truy cập qua API có kiểm quyền. | Quyết định 30/11. |
| CTR-BR-04 | Tạo/sửa/đính kèm ghi actor, thời điểm và thay đổi; lỗi không làm phát sinh dữ liệu từng phần. | Đề bài 4.10. |

## Tiêu chí nghiệm thu

| Mã | Điều kiện / thao tác | Kết quả cần quan sát | Quy tắc |
| --- | --- | --- | --- |
| CTR-AC-01 | Kinh doanh tạo Draft cho khách hàng Active mình quản lý. | Mã duy nhất, liên kết khách hàng đúng, người tạo/phụ trách đúng, UI/API/DB và audit khớp. | BR-01/02/04 |
| CTR-AC-02 | Tạo với khách hàng Suspended/ngoài phạm vi, ngày sai, giá trị âm. | Từ chối với lỗi rõ; không lưu hợp đồng/audit. | BR-01/02, CTR-02 |
| CTR-AC-03 | Chủ hồ sơ sửa Draft; người khác thử sửa trực tiếp. | Chủ sửa được; người khác bị chặn ở API, không đổi dữ liệu. | CTR-01, BR-02 |
| CTR-AC-04 | Thử sửa Approved/Active; thử chuyển Draft thẳng Approved. | Không có API chuyển thẳng; sửa bị từ chối, dữ liệu giữ nguyên. | CTR-01/03/07 |
| CTR-AC-05 | Admin/người phụ trách/người ngoài phạm vi gọi danh sách, chi tiết và tệp. | Admin xem tất cả; người phụ trách xem được; người ngoài không thấy nội dung hay tổng số. | BR-02 |
| CTR-AC-06 | Tải PDF hợp lệ, giả MIME, quá 10 MB, tệp rỗng; truy cập tệp không quyền. | Chỉ PDF hợp lệ lưu/tải được; không có tệp mồ côi, không lộ đường dẫn vật lý. | BR-03/04 |

Chỉ đánh dấu nghiệm thu các ca đã chạy thực tế. Các ca submit/approve/revision cần US-14/15 và sẽ được bổ sung khi workflow có thật.
