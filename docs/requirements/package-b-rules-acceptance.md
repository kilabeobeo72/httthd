# Gói B - Quy tắc và tiêu chí nghiệm thu

| Mã | Quy tắc | Kết quả lỗi/kiểm tra |
| --- | --- | --- |
| PRC-01 | Phạm vi giá và dịch vụ phải rõ ràng | `scope REQUIRED` hoặc lỗi trường |
| PRC-02 | Ngày và số tiền hợp lệ | Validation và database check constraint |
| PRC-03 | Giá cùng phạm vi/dịch vụ không chồng khoảng | `PRICELIST_EFFECTIVE_OVERLAP` |
| PRC-04 | Giá đã dùng tính phí không sửa trực tiếp | `PRICELIST_USED_IN_PAYMENT` |
| PRC-05 | Trình giá cần workflow PriceList Published | `WORKFLOW_NOT_CONFIGURED` |
| PRC-06 | Đơn vị bảng giá phải trùng đơn vị sản lượng | `PRICELIST_UNIT_MISMATCH` |
| VOL-01 | Sản lượng thuộc thời gian hợp đồng, không âm | `VOLUME_OUTSIDE_CONTRACT` hoặc validation |
| VOL-02 | Chỉ Draft được sửa | `VOLUME_NOT_EDITABLE` |
| VOL-03 | Chỉ Draft -> Confirmed -> Locked | `VOLUME_INVALID_TRANSITION` |
| VOL-04 | Mở Locked cần `VOLUME_LOCK` và phải audit | Kiểm tra quyền, status, audit |
| PAY-01 | F6 dùng giá Approved và volume Confirmed/Locked đúng kỳ | `PRICELIST_NOT_FOUND`/`VOLUME_NOT_CONFIRMED` |
| PAY-02 | Snapshot giữ revision giá, revision volume, đơn giá và số lượng | Kiểm tra sau khi nguồn đổi |
| PAY-03 | Không giữ cùng volume cho hai payment | `VOLUME_ALREADY_BILLED` |

Phạm vi bàn giao F5 hiện được chốt theo quy tắc: tài khoản có `VOLUME_INPUT` được nhập sản lượng cho hợp đồng đang `Active`; người tạo bản ghi trở thành owner của bản ghi sản lượng và vẫn chịu kiểm tra quyền khi sửa/chuyển trạng thái. Không được dùng đơn vị khác với bảng giá khi đọc nguồn tính phí.

## Checklist

- [x] Migration tạo `PriceLists`, `VolumeEntries` và document type `PriceList`.
- [x] API giá: tạo, sửa, xem, trình duyệt, lịch sử.
- [x] API sản lượng: tạo, sửa Draft, xác nhận, khóa, mở lại.
- [x] Audit cho các thao tác gói B.
- [x] UI Bảng giá và Sản lượng theo quyền.
- [x] F6 dùng adapter nguồn giá/sản lượng thật mặc định.
- [x] Test API PostgreSQL cho vòng đời giá, sản lượng và billing source.
- [x] Người duyệt được đọc hồ sơ PriceList được giao, dù không phải owner hồ sơ.
- [x] Operations được nhập sản lượng cho hợp đồng Active do Sales tạo.
- [x] Billing source chặn khác đơn vị giữa giá và sản lượng.
- [ ] Chạy PostgreSQL thực tế với `HTTTHD_TEST_POSTGRES`.
- [ ] Admin xuất bản workflow PriceList và kiểm tra assignee theo dữ liệu demo.

