# Lộ trình triển khai toàn bộ hệ thống quản trị kinh doanh logistics

**Trạng thái:** Đề xuất thiết kế để nhóm chốt trước khi triển khai các phân hệ ngoài US-20. Các mã quyền logistics đã seed trong US-20 là danh mục quyền tham chiếu, chưa phải chức năng nghiệp vụ đã chạy.

## Mục tiêu và cách triển khai

Xây vòng đời hồ sơ tập trung từ khách hàng, hợp đồng/phụ lục, bảng giá, sản lượng, bảng thanh toán đến phê duyệt, ký điện tử, thông báo và truy vết theo `QTKD_DATH.pdf`. Dùng .NET 10 Web API, PostgreSQL và React đang có trong repository. Đề xuất giữ một ứng dụng có ranh giới module rõ và giao dịch dữ liệu thống nhất; event/outbox phục vụ thông báo và ký điện tử bất đồng bộ. Cách này tận dụng bộ khung hiện tại và cho phép bàn giao từng luồng chạy được. Tách thành nhiều service ngay sẽ tăng công việc triển khai, đồng bộ dữ liệu và vận hành trước khi có một luồng nghiệp vụ hoàn chỉnh.

Mỗi phần bàn giao cần có: quy tắc/Use Case, hợp đồng API, schema/migration, kiểm tra quyền chức năng **và** quyền trên hồ sơ cụ thể, UI, test nghiệp vụ và audit. Chỉ triển khai phần tiếp theo khi dữ liệu/đầu ra mà nó phụ thuộc đã được xác nhận.

## Thứ tự phụ thuộc đề xuất

| Bước | Bàn giao có thể nghiệm thu | Phụ thuộc chính |
| --- | --- | --- |
| 0. Chốt US-20 | Chạy lại hồi quy trên `main`, đối chiếu Figma và UI, kiểm tra ca âm/phiên/audit; giữ AC-15 và AC-20 để kiểm ở workflow/hồ sơ. | API và UI US-20 hiện có. |
| 1. Nền hồ sơ | Định danh hồ sơ, tệp đính kèm, lịch sử sự kiện/audit, giao dịch và outbox; API dùng danh tính/quyền từ US-20. | Chốt cách lưu tệp và phạm vi dữ liệu của từng phòng ban. |
| 2. Khách hàng | Tạo, cập nhật, tạm ngưng, tra cứu khách hàng; danh sách/chi tiết theo người phụ trách hoặc được giao. | Bước 1; quy tắc khách hàng và AC-20. |
| 3. Workflow dùng chung | Định nghĩa quy trình theo loại hồ sơ, phiên bản quy trình, bước/assignee, submit/approve/reject/request revision, người đang xử lý và lịch sử. Chặn duyệt nhảy bước, duyệt lại, gửi trùng và hai request duyệt đồng thời. | US-20 và bước 1; APR-01–07. |
| 4. Hợp đồng và phụ lục | Hợp đồng từ Draft đến Approved/Active/Cancelled/Expired, tệp bắt buộc, phụ lục thay điều khoản và hiệu lực theo thời gian; tích hợp workflow. | Khách hàng và workflow; CTR-01–07. |
| 5. Bảng giá | Phạm vi áp dụng, thời gian hiệu lực, version, không chồng thời gian cùng đối tượng/dịch vụ; không sửa version đã dùng để tính tiền. | Khách hàng/hợp đồng; PRC-01–06. |
| 6. Sản lượng | Ghi nhận theo kỳ/dịch vụ, điều chỉnh trước khóa kỳ, xác nhận/đối soát, lưu người và thời điểm khóa. | Hợp đồng và danh mục dịch vụ; quy tắc kỳ. |
| 7. Bảng thanh toán | Chọn hợp đồng còn hiệu lực, bảng giá đúng kỳ, sản lượng đã đối soát; lưu bản chụp đơn giá, thuế, tổng tiền, điều chỉnh sau duyệt; tích hợp workflow. | Bước 4–6; PAY-01–07. |
| 8. Ký điện tử | Phiên ký và trạng thái riêng, gửi sau Approved, callback bất đồng bộ, retry và xử lý lỗi/hủy. | Workflow, hồ sơ đã duyệt, outbox. |
| 9. Thông báo | Thông báo hồ sơ cần xử lý, bị từ chối, được duyệt, ký xong hoặc sắp hết hiệu lực; danh sách cá nhân/đã đọc. | Event/outbox từ các bước trước. |
| 10. AI Agent nghiệp vụ | Trợ lý **chỉ đọc**: trả lời hồ sơ nào người dùng đang phụ trách, đang ở bước nào, vì sao chưa thể đi tiếp và tóm tắt lịch sử có dẫn nguồn từ dữ liệu người đó được phép xem. | Hồ sơ, workflow, audit và kiểm tra quyền theo đối tượng. |

Audit được thêm cùng từng module, không dồn thành một bước cuối. Figma, Use Case/class/sequence diagram và test của module đi cùng phần bàn giao tương ứng. AI Agent mẫu hiện tại không được dùng làm bằng chứng cho bước 10; trước khi nối dữ liệu thật phải giới hạn truy xuất theo phiên, quyền và phạm vi hồ sơ.

## Quyết định cần chốt trước phần code liên quan

- Workflow: định nghĩa bước và người được giao cho từng loại hồ sơ; khi Reject quay về Revision hay kết thúc; cách thay đổi cấu hình khi hồ sơ đang chạy.
- Bảng giá: đã chốt phạm vi hợp đồng/khách hàng, ưu tiên hợp đồng, giá Draft/Submitted/Approved và version mới thay cho giá đã dùng.
- Sản lượng/thanh toán: Operations nhập/xác nhận/khóa; F6 nhận volume Confirmed/Locked đúng kỳ, VAT và làm tròn tiếp tục theo PaymentCalculator.
- Ký điện tử: mô phỏng hay tích hợp nhà cung cấp; người được gửi ký; callback, retry và xử lý trạng thái lỗi.
- Tệp và AI: nơi lưu tệp, giới hạn loại/kích thước; dữ liệu nào được gửi tới nhà cung cấp AI và cách hiển thị nguồn trả lời.

Nguồn: `QTKD_DATH.pdf` mục 2–6; `QTKD_DATH.xlsm` sheet `Công việc` và `Phân công` cho US-20; `us-scope.md`, `us-rules-acceptance.md`, `role-permission-matrix.md`. Tài liệu này chưa xác nhận các task ngoài US-20 đã bắt đầu hoặc hoàn thành.
