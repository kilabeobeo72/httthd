# US-01 — Đặc tả Use Case quản lý khách hàng

**Trạng thái:** dự thảo nghiệp vụ; không xác nhận chức năng đã triển khai. Quy tắc đã chốt và điểm còn mở ở [phạm vi](scope.md), [nghiệm thu](rules-acceptance.md).

## Tác nhân và quy ước chung

- **Kinh doanh:** tạo hồ sơ; người tạo là người phụ trách ban đầu và là người duy nhất được sửa, tạm ngưng, kích hoạt lại.
- **Người xem:** có `CUSTOMER_VIEW` và thuộc phạm vi phụ trách/được giao. Admin có quyền này xem toàn bộ. Quan hệ được giao chỉ có tác dụng khi dữ liệu giao việc tồn tại.
- **Hệ thống:** xác thực theo US-20, kiểm quyền ở máy chủ và ghi lịch sử thay đổi theo mục 4.10 PDF. Tra cứu lịch sử đầy đủ thuộc US-19.
- Mọi UC bị chặn khi thiếu phiên (401) hoặc quyền chức năng (403). Với ID không tồn tại/ngoài phạm vi, phản hồi không tiết lộ hồ sơ (đề xuất 404). Danh sách áp phạm vi **trước** tìm, lọc, đếm và phân trang.
- Không có UC xóa vật lý hoặc đổi người phụ trách. Tra cứu hợp đồng/bảng giá/thanh toán theo khách hàng thuộc US-02.

## Danh mục và truy vết

| Mã | Mục đích | Quy tắc và nghiệm thu | Sơ đồ |
| --- | --- | --- | --- |
| UC01-01 | Tìm/lọc danh sách | CUS-BR-03; CUS-AC-03/05/06 | [Hoạt động riêng](../../uml/us01-uc01-01-list-activity.puml) |
| UC01-02 | Xem chi tiết | CUS-BR-03/04; CUS-AC-03/05 | [Hoạt động riêng](../../uml/us01-uc01-02-detail-activity.puml) |
| UC01-03 | Tạo khách hàng | CUS-BR-01/02/05/06; CUS-AC-01/02/08 | [Hoạt động riêng](../../uml/us01-uc01-03-create-activity.puml) |
| UC01-04 | Cập nhật | CUS-BR-01/02/05; CUS-AC-02/04/05 | [Hoạt động riêng](../../uml/us01-uc01-04-update-activity.puml) |
| UC01-05 | Tạm ngưng | CUS-BR-02/04/05; CUS-AC-04/05/07/08 | [Hoạt động riêng](../../uml/us01-uc01-05-suspend-activity.puml) |
| UC01-06 | Kích hoạt lại | CUS-BR-02/05/07; CUS-AC-05/09 | [Hoạt động riêng](../../uml/us01-uc01-06-reactivate-activity.puml) |

Mỗi UC có **một sơ đồ hoạt động riêng** theo mẫu US-20. [Sơ đồ Use Case, trình tự, trạng thái và lớp](../us01-us03-uml-index.md) bổ sung góc nhìn tổng thể và tương tác.

## UC01-01 — Tìm và lọc danh sách khách hàng

**Mục tiêu/kích hoạt:** người xem mở Khách hàng hoặc đổi điều kiện tìm kiếm. **Tiền điều kiện:** phiên hợp lệ, `CUSTOMER_VIEW`. **Đầu vào:** từ khóa mã/tên/mã số thuế, trạng thái, trang và cỡ trang.

**Luồng chính:** (1) Hệ thống xác định phạm vi hồ sơ theo người phụ trách/được giao; Admin xem toàn bộ. (2) Áp từ khóa, trạng thái trong phạm vi đó. (3) Tính tổng, phân trang, trả thông tin nhận diện/trạng thái/người phụ trách. (4) Khi người dùng đổi điều kiện/trang, lặp lại toàn bộ kiểm tra.

**Thay thế/ngoại lệ:** không có kết quả thì danh sách rỗng, tổng bằng 0; tham số phân trang sai được báo lỗi nhập liệu; thiếu phiên/quyền bị chặn. Không trả tổng số toàn hệ thống cho người không phải Admin. **Hậu điều kiện:** dữ liệu không đổi; có thể chọn hồ sơ cho UC01-02. **Nghiệm thu:** CUS-AC-03/05/06.

## UC01-02 — Xem chi tiết khách hàng

**Mục tiêu/kích hoạt:** đọc hồ sơ hiện tại từ danh sách hoặc ID trực tiếp. **Tiền điều kiện:** phiên hợp lệ, `CUSTOMER_VIEW`, ID trong phạm vi xem.

**Luồng chính:** (1) Người xem yêu cầu ID. (2) Hệ thống kiểm quyền chức năng và phạm vi trên ID. (3) Trả mã, tên, mã số thuế, địa chỉ, đại diện, liên hệ, trạng thái, người phụ trách và thời điểm tạo/cập nhật. Hồ sơ `Suspended` vẫn đọc được.

**Thay thế/ngoại lệ:** ID không tồn tại/ngoài phạm vi cùng phản hồi không tiết lộ; thiếu phiên/quyền bị chặn. Không giả lập dữ liệu hợp đồng/bảng giá/thanh toán của US-02. **Hậu điều kiện:** dữ liệu không đổi; chỉ người phụ trách có quyền quản lý mới sang UC01-04/05/06. **Nghiệm thu:** CUS-AC-03/05.

## UC01-03 — Tạo khách hàng

**Mục tiêu/kích hoạt:** Kinh doanh chọn Tạo khách hàng. **Tiền điều kiện:** phiên hợp lệ, `CUSTOMER_MANAGE`. **Đầu vào:** tên và MST bắt buộc; địa chỉ, đại diện, liên hệ tùy chọn khi tạo.

**Luồng chính:** (1) Nhập và xác nhận lưu. (2) Hệ thống bắt buộc tên/MST, lưu MST dạng chuỗi giữ số 0 đầu, bỏ khoảng trắng để kiểm duy nhất. (3) Sinh mã nghiệp vụ `KH-YYYY-000001` duy nhất, tách ID kỹ thuật lưu DB; đặt `Active`, gán người tạo làm người phụ trách ban đầu. (4) Lưu hồ sơ cùng audit actor, thời điểm, hành động, giá trị sau tạo; trả ID/mã. (5) Người tạo mở lại danh sách/chi tiết thấy bản ghi.

**Thay thế/ngoại lệ:** thiếu/sai trường báo đúng trường; MST trùng, kể cả hai yêu cầu đồng thời, chỉ một yêu cầu được tạo; lỗi lưu không để hồ sơ/audit từng phần. **Hậu điều kiện:** có một khách hàng `Active` mới và audit tương ứng, hoặc không có gì mới. **Nghiệm thu:** CUS-AC-01/02/08.

## UC01-04 — Cập nhật khách hàng

**Mục tiêu/kích hoạt:** người phụ trách chọn Sửa từ chi tiết. **Tiền điều kiện:** phiên hợp lệ, `CUSTOMER_MANAGE`, đúng người phụ trách ban đầu. Có thể cập nhật thông tin khách hàng `Suspended`; thao tác này không tự kích hoạt lại.

**Luồng chính:** (1) Tải giá trị hiện tại; người phụ trách sửa trường thông tin cho phép. (2) Khi lưu, hệ thống kiểm lại quyền trên ID, tên/MST bắt buộc và MST duy nhất theo giá trị bỏ khoảng trắng. (3) Lưu giá trị mới, thời điểm và audit trước/sau trong một kết quả nhất quán. (4) Danh sách/chi tiết hiện giá trị mới sau tải lại.

**Thay thế/ngoại lệ:** người khác/ID ngoài phạm vi không sửa được; MST trùng hoặc dữ liệu sai giữ nguyên bản cũ; thay đổi đồng thời phải được phát hiện để tránh ghi đè âm thầm (cách kỹ thuật chốt lúc thiết kế). UC này không đổi người phụ trách/trạng thái. **Hậu điều kiện:** hồ sơ và audit nhất quán hoặc toàn bộ dữ liệu cũ giữ nguyên. **Nghiệm thu:** CUS-AC-02/04/05.

## UC01-05 — Tạm ngưng khách hàng

**Mục tiêu/kích hoạt:** người phụ trách chọn Tạm ngưng và xác nhận. **Tiền điều kiện:** phiên hợp lệ, `CUSTOMER_MANAGE`, đúng người phụ trách, trạng thái `Active`.

**Luồng chính:** (1) Hệ thống thông báo tác động: chặn hợp đồng mới và tạm dừng sử dụng hợp đồng cũ, vẫn giữ hồ sơ/tệp. (2) Người phụ trách xác nhận; hệ thống kiểm lại quyền và trạng thái. (3) Chuyển khách hàng `Active → Suspended`, ghi audit trước/sau và sự kiện tạm dừng theo từng hợp đồng liên quan; trạng thái vòng đời hợp đồng giữ nguyên. (4) Khi khách hàng còn `Suspended`, chặn sửa, thêm/thay/xóa tệp, Submit, phê duyệt, kích hoạt và nghiệp vụ phát sinh trên hợp đồng; hồ sơ cũ vẫn tra cứu theo quyền.

**Thay thế/ngoại lệ:** hủy xác nhận không đổi gì; đã `Suspended` hoặc thay đổi đồng thời thì báo trạng thái hiện tại, không ghi thêm sự kiện tạm ngưng; lỗi lưu không báo thành công từng phần. **Hậu điều kiện:** UC03-03 từ chối hợp đồng **mới**; hợp đồng cũ tạm dừng khả năng sử dụng, vẫn xem được và không bị chuyển `Cancelled`. Chỉ UC01-06 có thể kết thúc việc tạm dừng sau kiểm tra từng hợp đồng. **Nghiệm thu:** CUS-AC-04/05/07/08, CTR-AC-02.

## UC01-06 — Kích hoạt lại khách hàng

**Mục tiêu/kích hoạt:** người phụ trách chọn Kích hoạt lại và nhập lý do để kết thúc việc tạm dừng. **Tiền điều kiện:** phiên hợp lệ, `CUSTOMER_MANAGE`, đúng người phụ trách ban đầu, khách hàng đang `Suspended`.

**Luồng chính:** (1) Hệ thống cho xem tác động và yêu cầu lý do. (2) Người phụ trách nhập lý do, xác nhận; hệ thống kiểm lại quyền, lý do và trạng thái ngay lúc lưu. (3) Chuyển khách hàng `Suspended → Active`, ghi audit trước/sau kèm lý do. (4) Đối với từng hợp đồng liên quan, kiểm trạng thái/thời hạn hiện tại, ghi sự kiện kết thúc tạm dừng hoặc không đủ điều kiện; chỉ hợp đồng còn hợp lệ được tiếp tục theo đúng trạng thái vòng đời vốn có. (5) Trả hồ sơ khách hàng `Active` và kết quả xử lý hợp đồng.

**Thay thế/ngoại lệ:** thiếu lý do, không phải chủ, khách hàng đã `Active` hoặc thay đổi đồng thời thì từ chối, không ghi audit thành công; lỗi ghi trạng thái/audit/sự kiện hợp đồng không báo thành công từng phần. Hợp đồng `Cancelled`/`Expired` hoặc đã quá hạn không tự khôi phục; trạng thái vòng đời của hợp đồng không bị đổi bởi UC này. **Hậu điều kiện:** khách hàng được dùng cho hợp đồng mới; điều kiện tạm dừng được gỡ đối với hợp đồng đủ điều kiện, hồ sơ cũ vẫn giữ lịch sử. **Nghiệm thu:** CUS-AC-09.
