# Gói B - Quy tắc và tiêu chí nghiệm thu

| Mã | Quy tắc | Kết quả lỗi/kiểm tra |
| --- | --- | --- |
| PRC-01 | Phạm vi giá và dịch vụ phải rõ ràng | `scope REQUIRED` hoặc lỗi trường |
| PRC-02 | Ngày và số tiền hợp lệ | Validation và database check constraint |
| PRC-03 | Giá cùng phạm vi/dịch vụ không chồng khoảng | `PRICELIST_EFFECTIVE_OVERLAP` |
| PRC-04 | Giá đã dùng tính phí không sửa trực tiếp | `PRICELIST_USED_IN_PAYMENT` |
| PRC-05 | Trình giá cần workflow PriceList Published | `WORKFLOW_NOT_CONFIGURED` |
| VOL-01 | Sản lượng thuộc thời gian hợp đồng, không âm | `VOLUME_OUTSIDE_CONTRACT` hoặc validation |
| VOL-02 | Chỉ Draft được sửa | `VOLUME_NOT_EDITABLE` |
| VOL-03 | Nháp → Xác nhận → Khóa. Có thể rút xác nhận trước khóa nếu chưa lập thanh toán | `VOLUME_INVALID_TRANSITION` |
| VOL-04 | Mở Locked cần `VOLUME_UNLOCK` và phải audit | Kiểm tra quyền, status, audit |
| VOL-05 | An và Bình cùng được giao. Bình sửa và xác nhận nháp An nhập, hoặc An tự xác nhận nếu có quyền | Giữ người tạo, lưu đúng người xác nhận |
| VOL-06 | Giá đã duyệt tính theo container, nhập kg | Cho lưu nháp, từ chối xác nhận với `PRICELIST_UNIT_MISMATCH`. Sửa đúng đơn vị rồi xác nhận lại |
| PAY-04 | Chỉ có giá phụ lục, thiếu bảng giá cơ sở đã duyệt để lấy VAT | `PRICELIST_NOT_FOUND`, chưa giữ chỗ sản lượng |
| PAY-01 | F6 dùng giá Approved và volume Confirmed/Locked đúng kỳ | `PRICELIST_NOT_FOUND`/`VOLUME_NOT_CONFIRMED` |
| PAY-02 | Snapshot giữ revision giá, revision volume, đơn giá và số lượng | Kiểm tra sau khi nguồn đổi |
| PAY-03 | Không giữ cùng volume cho hai payment | `VOLUME_ALREADY_BILLED` |

## Nghiệm thu liên gói trên môi trường thử nghiệm

- Kinh doanh giao hợp đồng đang hoạt động cho từng nhân viên Khai thác. Người chưa được giao hoặc bị thu hồi không nhập được. Người khác không được giao thay chủ hợp đồng.
- Chủ hợp đồng phải có quyền Kế toán để lập thanh toán. Quyền Kế toán riêng không đủ.
- Ví dụ tháng 01/2027, bảng giá lưu kho 100.000 đồng/ngày, phụ lục tăng lên 120.000 đồng/ngày từ 15/01. Bản ghi 31 ngày bị chặn. Sau khi xác nhận 14 ngày và 17 ngày riêng, tiền dịch vụ là 3.440.000 đồng, VAT 10% là 344.000 đồng, tổng duyệt là 3.784.000 đồng.
- Từ chối lập trùng, trình trước đối soát hoặc mở lại sản lượng đã dùng. Khi đổi giá, nếu một đoạn không phát sinh thì xác nhận riêng số 0.

## Checklist

- [x] Migration tạo `PriceLists`, `VolumeEntries` và document type `PriceList`.
- [x] API giá: tạo, sửa, xem, trình duyệt, lịch sử.
- [x] API sản lượng: tạo, sửa Draft, xác nhận, khóa, mở lại.
- [x] Audit cho các thao tác gói B.
- [x] UI Bảng giá và Sản lượng theo quyền.
- [x] F6 dùng adapter nguồn giá/sản lượng thật mặc định.
- [x] Test API PostgreSQL cho vòng đời giá, sản lượng và billing source.
- [x] Chạy PostgreSQL thực tế với `HTTTHD_TEST_POSTGRES`.
- [x] Admin xuất bản workflow PriceList và kiểm tra assignee theo dữ liệu demo.

