# Gói B - Thiết kế bảng giá và sản lượng

## Phạm vi

Gói B triển khai F4 + F5: bảng giá theo khách hàng/hợp đồng/dịch vụ, nhiều phiên bản và khoảng hiệu lực; sản lượng theo hợp đồng/dịch vụ/kỳ, đối soát, xác nhận và khóa kỳ; bàn giao snapshot nguồn cho F6.

## Quyết định nghiệp vụ

1. Một bảng giá có phạm vi chính là hợp đồng hoặc khách hàng. Bảng giá theo hợp đồng được ưu tiên hơn bảng giá theo khách hàng.
2. Một dòng giá có mã dịch vụ, tên, đơn vị, đơn giá, thuế suất và khoảng hiệu lực đóng.
3. Giá `Submitted`/`Approved` cùng phạm vi và dịch vụ không được chồng khoảng hiệu lực.
4. Giá đã dùng lập bảng thanh toán không được sửa trực tiếp. Thay đổi phải tạo phiên bản mới.
5. Sản lượng phải thuộc khoảng hiệu lực hợp đồng, là số thập phân không âm và có thể kèm mã chứng từ.
6. Sản lượng đi qua `Draft -> Confirmed -> Locked`. Chỉ `Draft` được sửa. Mở lại `Locked` dùng quyền `VOLUME_UNLOCK` và phải audit.
7. F6 chỉ đọc giá `Approved` phủ kín từng đoạn sản lượng và sản lượng `Confirmed`/`Locked` đúng kỳ.
8. Mọi thao tác tạo/sửa/trình duyệt/xác nhận/khóa/mở lại ghi `AuditRecords` trong cùng transaction.
9. Chủ hợp đồng có quyền sửa giao hoặc thu hồi từng nhân viên Khai thác qua `VolumeAssignments`. Thu hồi không xóa dữ liệu đã nhập.
10. Chủ hợp đồng có quyền Kế toán lập thanh toán. Giá phụ lục đúng dịch vụ và đơn vị được ưu tiên từ ngày hiệu lực. Bảng giá được duyệt theo hợp đồng, sau đó theo khách hàng, cung cấp giá cơ sở và thuế suất. Tách và xác nhận riêng từng đoạn khi phụ lục đổi giá. Không tự phân bổ tổng cả kỳ.
11. Có thể rút xác nhận trước khóa. Sau khi dùng lập thanh toán, không rút xác nhận hay mở lại kỳ.

12. Đồng nghiệp cùng được giao có thể sửa bản nháp và xác nhận theo quyền của mình. Người nhập cũng được tự xác nhận khi có quyền.
13. Sai đơn vị vẫn lưu nháp được. Khi xác nhận, so với bảng giá đã duyệt đúng phạm vi, mã dịch vụ và kỳ. Nếu không có đơn vị phù hợp, giữ nguyên nháp để sửa. Khi chưa có bảng giá đã duyệt, vẫn được xác nhận sản lượng, nhưng không được lập thanh toán cho đến khi có giá cơ sở và thuế suất. Phụ lục không cung cấp VAT thay bảng giá.

## Schema

`PriceLists` gồm `Code`, phạm vi `CustomerId?`/`ContractId?`, dịch vụ, `UnitPrice`, `TaxRate`, `EffectiveFrom/To`, `Revision`, `SupersedesId?`, `UsedInPayment`, `Status`, chủ sở hữu và `Version` optimistic concurrency.

`VolumeEntries` gồm hợp đồng/khách hàng/dịch vụ, `Quantity`, `PeriodStart/End`, chứng từ, trạng thái, người/thời điểm xác nhận và khóa, `ReservedPaymentId?`, chủ sở hữu và `Version`.

## Phân quyền

`PRICELIST_VIEW/CREATE/UPDATE/SUBMIT` phục vụ bảng giá. `VOLUME_VIEW/INPUT/CONFIRM_SUBMIT/LOCK` phục vụ sản lượng. F1 vẫn kiểm tra assignee thực tế, không chỉ kiểm tra role.

## Tích hợp F1/F6

`PriceList` đăng ký `IWorkflowDocumentHandler` với `DocumentType = PriceList`. Admin phải xuất bản workflow loại hồ sơ này trước khi trình.

`PricingBillingSource` là adapter mặc định của `IBillingSource`: kiểm tra hợp đồng Active, lấy volume đúng kỳ, chọn giá theo thứ tự hợp đồng rồi khách hàng, yêu cầu giá Approved phủ từng đoạn, tạo snapshot bất biến, giữ chỗ volume và đánh dấu giá đã dùng trong transaction tạo payment.

