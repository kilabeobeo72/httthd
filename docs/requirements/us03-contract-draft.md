# US-03 — Lập và cập nhật hợp đồng

**Trạng thái:** dự thảo tài liệu nghiệp vụ. Phạm vi tập trung hợp đồng `Draft`; người yêu cầu đã chốt người phụ trách, tác động của khách hàng tạm ngưng, mã nghiệp vụ, trường bắt buộc, tiền tệ, PDF và số kỳ nhập lúc lập. Tài liệu này không xác nhận chức năng đã được triển khai.

## 1. Mục tiêu và ranh giới

Nhân viên Kinh doanh lập hồ sơ hợp đồng gắn với khách hàng, hiệu lực, giá trị, điều khoản thanh toán/dịch vụ và tệp đính kèm; sửa khi trạng thái cho phép để chuẩn bị trình duyệt. Đợt đầu có danh sách, chi tiết, tạo và sửa `Draft`, thêm/thay/xóa/xem PDF có kiểm quyền. Việc submit, duyệt/từ chối/yêu cầu chỉnh sửa, kích hoạt, gia hạn/hủy và phụ lục thuộc US-14/15/05/06 cùng workflow; không tạo đường tắt `Draft → Approved`.

Nguồn: `QTKD_DATH.pdf` mục 4.2, 5.1 (`CTR-01` đến `CTR-07`); bảng `Danh_gia_US_26_10.xlsx` dòng US-03 do người dùng cung cấp (chưa được theo dõi trong repository); `role-permission-matrix.md`. Sheet `Công việc` và `Phân công` trong `QTKD_DATH.xlsm` chỉ lập kế hoạch cho US-20.

## 2. Tác nhân và quyền

| Tác nhân | Hành vi |
| --- | --- |
| `SALES` có `CONTRACT_CREATE` | Tạo `Draft` cho khách hàng hợp lệ trong phạm vi quản lý. |
| `SALES` có `CONTRACT_UPDATE` và phụ trách hợp đồng | Sửa `Draft`; về sau sửa `Revision Requested` khi workflow đưa hồ sơ về trạng thái đó. |
| Người có `CONTRACT_VIEW` | Xem hồ sơ mình phụ trách hoặc được giao xử lý. |
| `ADMIN` có `CONTRACT_VIEW` | Xem toàn bộ; ma trận không cấp quyền tạo/sửa hợp đồng cho Admin. |

API kiểm tra quyền chức năng và quyền theo ngữ cảnh ở cả danh sách, chi tiết, sửa và tệp. **Đã chốt:** người tạo là người phụ trách ban đầu và chỉ họ sửa hồ sơ; Admin xem mọi hồ sơ. Không có thao tác chuyển người phụ trách ở đợt đầu. Không dùng quyền `APPROVAL_ACTION` để sửa hoặc duyệt khi chưa có workflow.

## 3. Dữ liệu và trạng thái

Hợp đồng gồm ID kỹ thuật, mã nghiệp vụ `HD-YYYY-000001` hệ thống tự sinh theo năm, khách hàng, ngày bắt đầu/kết thúc hiệu lực, giá trị dương nguyên, đồng tiền, số kỳ thanh toán, điều khoản thanh toán, điều khoản dịch vụ/nội dung, trạng thái, người tạo/người phụ trách, thời điểm tạo/cập nhật. Các trường nghiệp vụ này bắt buộc khi lưu Draft; khách hàng liên kết không được đổi sau khi lưu. Danh mục tiền ban đầu VND/USD/EUR, cấu hình được thêm loại khác. Số kỳ được nhập ngay khi lập; lịch/số tiền từng kỳ thuộc US-11. Tệp đính kèm có ID, tên gốc, loại, kích thước, vị trí lưu riêng, người tải lên và thời điểm. Không trả đường dẫn lưu tệp trực tiếp cho client.

- `Draft` là trạng thái khởi tạo. Chỉ cho sửa khi `Draft` hoặc `Revision Requested` (`CTR-01`); đợt đầu không có thao tác nghiệp vụ tạo ra `Revision Requested`.
- PDF 4.2 mô tả lập hợp đồng với khách hàng, hiệu lực, giá trị, điều khoản thanh toán/dịch vụ và tệp đính kèm; vì vậy màn lập phải thu các nhóm thông tin này cùng số kỳ. CTR-02 đặt điều kiện hợp lệ khi **Submit**, gồm khách hàng, hiệu lực và ít nhất một tệp **hoặc** hạng mục nội dung bắt buộc. Không suy từ CTR-02 rằng tệp phải có ngay khi lưu Draft. **Đã chốt:** khách hàng `Suspended` không nhận hợp đồng mới; hợp đồng cũ tạm dừng khả năng sử dụng, giữ nguyên trạng thái vòng đời và vẫn xem được.
- Không chuyển thẳng `Draft → Approved` (`CTR-03`). Hợp đồng `Approved`/`Active` không sửa điều khoản quan trọng trực tiếp (`CTR-07`).
- **Đã chốt:** tối đa 10 PDF hiện hành mỗi hợp đồng, mỗi tệp ≤10 MB; chủ hồ sơ được thêm/thay/xóa ở `Draft`/`Revision Requested` khi khách hàng `Active`; ở `Submitted` và trạng thái không cho sửa chỉ xem, còn `Revision Requested` cho phép sửa lại; thay/xóa giữ audit. Chọn VND/USD/EUR hoặc đồng tiền thêm qua cấu hình, giá trị dương nguyên không thập phân; số kỳ nhập lúc lập. Tệp lưu riêng không public.

## 4. Use Case

Danh mục chính thức gồm **8 UC**: UC03-01 tra cứu danh sách, UC03-02 xem chi tiết, UC03-03 tạo Draft, UC03-04 cập nhật, UC03-05 tải PDF lên, UC03-06 xem/tải PDF xuống, UC03-07 thay PDF và UC03-08 xóa PDF. Luồng chính, luồng thay thế, ngoại lệ, hậu điều kiện, truy vết nghiệm thu và sơ đồ tương ứng ở [đặc tả Use Case US-03](us03/use-cases.md). Các mục tóm tắt dưới đây được thay bởi đặc tả đó.

### Tóm tắt nghiệp vụ

- Tiền điều kiện: phiên hợp lệ và có `CONTRACT_VIEW`.
- Luồng chính: tìm/lọc theo mã, khách hàng, trạng thái; mở chi tiết và tệp của hồ sơ trong phạm vi phụ trách/được giao.
- Ngoại lệ: hồ sơ ngoài phạm vi không xuất hiện trong danh sách, truy cập ID/tệp trực tiếp không làm lộ nội dung.

### Lập hợp đồng nháp (UC03-03)

- Tiền điều kiện: `CONTRACT_CREATE`, khách hàng hợp lệ trong phạm vi người lập.
- Luồng chính: chọn khách hàng, nhập đủ hiệu lực, giá trị dương nguyên và đồng tiền hỗ trợ, số kỳ thanh toán, điều khoản; hệ thống sinh mã `HD-YYYY-000001` và lưu `Draft`, người tạo là người phụ trách ban đầu, ghi audit; có thể bổ sung PDF.
- Ngoại lệ: khách hàng không hợp lệ, ngày/giá trị sai, thiếu trường, tệp bị từ chối; không để hồ sơ hoặc tệp mồ côi sau lỗi.

### Sửa hợp đồng nháp (UC03-04)

- Tiền điều kiện: `CONTRACT_UPDATE`, người thao tác phụ trách hợp đồng, trạng thái `Draft` (hoặc `Revision Requested` khi workflow tồn tại).
- Luồng chính: cập nhật các trường cho phép nhưng giữ nguyên khách hàng liên kết, thêm/thay/xóa PDF hợp lệ; ghi trước/sau và thời điểm.
- Ngoại lệ: yêu cầu đổi khách hàng liên kết, trạng thái không cho sửa, không phụ trách hoặc dữ liệu không hợp lệ; hồ sơ cũ giữ nguyên.

## 5. Tiêu chí nghiệm thu

| Mã | Ca kiểm tra | Kết quả cần thấy |
| --- | --- | --- |
| CTR-AC-01 | Kinh doanh tạo `Draft` cho khách hàng hợp lệ | Mã `HD-YYYY-000001` khác ID DB; lưu DB, có đồng tiền, giá trị dương nguyên, đủ điều khoản và số kỳ; hiện trên UI sau tải lại, liên kết đúng khách hàng, có audit. |
| CTR-AC-02 | Thiếu trường, ngày hiệu lực ngược, tiền tệ không hỗ trợ, giá trị ≤0/có thập phân, số kỳ không dương hoặc khách hàng không hợp lệ | Bị từ chối với lỗi trường; không lưu nửa chừng. |
| CTR-AC-03 | Chủ hồ sơ sửa `Draft`, thử đổi khách hàng; người khác thử sửa | Chủ sửa được các trường cho phép; đổi khách hàng và người khác sửa bị chặn ở backend. |
| CTR-AC-04 | Thử sửa hồ sơ không ở `Draft`/`Revision Requested` | Bị từ chối; dữ liệu và tệp không đổi. |
| CTR-AC-05 | Admin và người có/không có phạm vi xem gọi danh sách, chi tiết, tệp | Admin xem toàn bộ; người khác chỉ thấy hồ sơ được phép. |
| CTR-AC-06 | Tải tệp đúng/sai loại, vượt 10 MB/10 tệp, hoặc truy cập trực tiếp khi thiếu quyền | Tệp hợp lệ lưu và tải được; các ca sai bị từ chối và không lộ đường dẫn vật lý. |
| CTR-AC-07 | Khách hàng có hợp đồng Draft/Active bị tạm ngưng | Hợp đồng cũ vẫn xem được, giữ trạng thái vòng đời nhưng tạm dừng thao tác và nghiệp vụ phát sinh. |
| CTR-AC-08 | Tải PDF đồng thời với đổi trạng thái hợp đồng/khách hàng hoặc lỗi lưu | Không gắn tệp ngoài điều kiện; không để tệp/metadata mồ côi. |
| CTR-AC-09 | Thay PDF ở trạng thái cho sửa; thử khi hồ sơ đang `Submitted` | Chỉ chủ hồ sơ thay được; PDF cũ còn truy vết, số tệp không đổi; ở `Submitted` bị chặn. |
| CTR-AC-10 | Xóa PDF ở trạng thái cho sửa; thử khi hồ sơ đang `Submitted` | Chỉ chủ hồ sơ xóa được; danh sách hiện hành và audit nhất quán; ở `Submitted` bị chặn. |
| CTR-AC-11 | Kích hoạt lại khách hàng có hợp đồng tạm dừng | Chỉ hợp đồng còn trạng thái/thời hạn hợp lệ tiếp tục; không tự khôi phục Cancelled/Expired. |

## 6. Bàn giao và phụ thuộc

US-03 phụ thuộc khách hàng US-01 và quyền từ US-20. `Revision Requested` chỉ có khi workflow sau tạo ra; điều kiện nội dung bắt buộc lúc Submit bàn giao US-14. Việc triển khai sau đó mới cần migration, API, giao diện, kiểm thử UI–API–DB và CI; tài liệu này không xác nhận US-03 đã hoàn thành chức năng.
