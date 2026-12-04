# Bộ test case US-01 và US-03

## Thông tin chung

| Thuộc tính | Nội dung |
| --- | --- |
| Phạm vi | US-01 Quản lý khách hàng và US-03 Lập/cập nhật hợp đồng nháp |
| Căn cứ | [Đề bài tổng thể](../../docs/requirements/QTKD_DATH.pdf), [Use Case và tiêu chí US-01](../../docs/requirements/us01/), [Use Case và tiêu chí US-03](../../docs/requirements/us03/), [hợp đồng API US-01](../../docs/requirements/us01-api-contract.md), [hợp đồng API US-03](../../docs/requirements/us03-api-contract.md) |
| Mã kiểm thử | `CUS-TC-*` cho US-01; `CTR-TC-*` cho US-03 |
| Môi trường dự kiến | .NET 10 API, PostgreSQL test riêng, TestServer/API; kho tệp test riêng. Không dùng dữ liệu production. |
| Tiền điều kiện chung | DB test đã áp migration; có tài khoản `ADMIN`, hai tài khoản `SALES` độc lập (`sales1`, `sales2`) và tài khoản không có quyền; mỗi ca tạo dữ liệu riêng hoặc làm sạch DB sau ca. |
| Tệp PDF hợp lệ mẫu | Nội dung bắt đầu `%PDF-1.4`; dùng tệp test nhỏ, không chứa dữ liệu thật. |
| Trạng thái tài liệu | Bảng ca bên dưới là mốc 03/12/2026: 84 test backend đạt, UI/thủ công chưa chạy ở thời điểm đó. Cập nhật 04/12/2026: 87/87 test backend US-01/US-03 đạt; bằng chứng UI, API QA, DB, audit và PDF nằm trong [báo cáo E2E](../../docs/qa/us01-us03-e2e-results.md). |

### Phạm vi kiểm thử

**Trong phạm vi**

- US-01: danh sách/tìm kiếm/lọc/phân trang, xem chi tiết, tạo, cập nhật, tạm ngưng, kích hoạt lại khách hàng; quyền, phạm vi hồ sơ, mã/MST, đồng thời và audit.
- US-03: danh sách/chi tiết hợp đồng, danh mục tiền tệ, tạo và cập nhật `Draft`, quyền/phạm vi hồ sơ, giới hạn trạng thái, PDF thêm/xem/tải/thay/xóa, audit và tích hợp trạng thái khách hàng tạm ngưng/kích hoạt lại.
- Kiểm tra nhất quán API, DB, audit và kho tệp; truy cập trực tiếp API không được vượt qua quyền/ngữ cảnh.

**Ngoài phạm vi**

- Submit, phê duyệt, từ chối, yêu cầu chỉnh sửa qua workflow; gia hạn, hủy, phụ lục; bảng giá, thanh toán và chữ ký điện tử. Các luồng này thuộc các US/workflow khác.
- Giao diện/Figma chỉ được nghiệm thu khi chạy UI riêng; các ca dưới đây tập trung API và dữ liệu thực.

### Quy ước kết quả

- **Đạt:** HTTP/mã lỗi, phản hồi, dữ liệu lưu và audit đều khớp kết quả mong đợi; yêu cầu bị từ chối không gây thay đổi một phần.
- **Không đạt:** sai quyền/phạm vi, sai mã HTTP/lỗi, dữ liệu hoặc audit không nhất quán, có dữ liệu/tệp mồ côi hay lỗi máy chủ không được đặc tả.
- **Đạt tự động:** test backend hiện có cho phạm vi tương ứng đạt trong lần chạy ở nhật ký. Kết quả này không xác nhận mọi biến thể mô tả trong từng ca đã được chạy riêng, và không thay thế kiểm thử UI/thủ công.
- **Chưa thực hiện:** bước kiểm thử thủ công hoặc biến thể chưa được chạy; không được xem là đạt.
- Khi chạy bổ sung, ghi ngày, build/commit và bằng chứng DB/audit/log. Không ghi mật khẩu, cookie phiên hay bí mật vào báo cáo.

## Bộ dữ liệu kiểm thử

| Dữ liệu | Dùng cho | Giá trị / trạng thái khởi tạo |
| --- | --- | --- |
| Chủ hồ sơ 1 | Tạo/sửa và thao tác hồ sơ của mình | `sales1`, có quyền quản lý khách hàng và hợp đồng; tạo hồ sơ thành owner |
| Chủ hồ sơ 2 | Kiểm tra cách ly hồ sơ | `sales2`, độc lập với `sales1` |
| Admin | Kiểm tra quyền xem toàn bộ | `ADMIN`, có quyền xem, không có quyền ghi nghiệp vụ |
| Tài khoản không quyền | Kiểm tra guard | Tài khoản hợp lệ nhưng không có `CUSTOMER_*`/`CONTRACT_*` |
| Khách hàng Active | Tạo/sửa hợp đồng | Tạo bởi `sales1`, tên `Công ty kiểm thử`, MST `0012345678` |
| Khách hàng Suspended | Từ chối tạo/sửa hợp đồng | Tạo bởi `sales1`, sau đó tạm ngưng bởi owner |
| Khách hàng ngoài phạm vi | Kiểm tra ẩn hồ sơ | Tạo bởi `sales2` |
| Hợp đồng Draft | Sửa và kiểm tra PDF | Gắn khách hàng Active thuộc `sales1`; ngày hợp lệ, giá trị nguyên dương, tiền tệ `VND`, điều khoản và số kỳ hợp lệ |
| Hợp đồng không sửa được | Kiểm tra trạng thái | Dùng dữ liệu test đặt lần lượt `Submitted`, `Rejected`, `Approved`, `Active`, `Cancelled`, `Expired` |
| PDF hợp lệ | Thêm/thay/tải | `application/pdf`, nội dung bắt đầu `%PDF-`, kích thước dưới 10 MiB |
| PDF không hợp lệ | Kiểm tra ranh giới | Thiếu tệp, 0 byte, MIME giả, nội dung không phải PDF, 10 MiB + 1 byte; tạo riêng 10 tệp hiện hành để kiểm tra tệp thứ 11 |

## Test case US-01 — Quản lý khách hàng

| ID / liên kết | Phạm vi và tiền điều kiện | Dữ liệu, bước thực hiện | Kết quả mong đợi | Kết quả thực tế |
| --- | --- | --- | --- | --- |
| CUS-TC-01 `CUS-AC-01`, UC01-03 | Tạo khách hàng hợp lệ với phiên `SALES` có `CUSTOMER_MANAGE`. | Gửi `POST /api/customers` với tên, MST `0012345678`, địa chỉ, đại diện, email, điện thoại hợp lệ. Sau đó đọc lại bằng ID và kiểm tra DB/audit. | `201`; khách hàng `Active`; mã dạng `KH-YYYY-000001` duy nhất và khác ID DB; MST giữ số 0 đầu, được chuẩn hóa; owner là `sales1`; có đúng một `CUSTOMER_CREATE` audit và phản hồi không chứa dữ liệu ngoài hợp đồng API. | **Backend tự động: Đạt** (suite 84/84); UI/thủ công chưa thực hiện. |
| CUS-TC-02 `CUS-AC-02`, UC01-03 | Kiểm tra dữ liệu bắt buộc, chuẩn hóa và trùng MST. | Thử lần lượt: tên rỗng; MST rỗng; MST đã dùng nhưng gửi biến thể có khoảng trắng (`00 123 456 78`); email sai định dạng; trường tùy chọn vượt giới hạn. | Dữ liệu bắt buộc/lỗi định dạng trả `400 INVALID_INPUT` kèm lỗi đúng trường; MST trùng sau chuẩn hóa trả `409 DUPLICATE_FIELD`; không tạo customer/audit mới. Giá trị đầu vào hợp lệ được giữ theo quy tắc chuẩn hóa. | **Backend tự động: Đạt** (suite 84/84); UI/thủ công chưa thực hiện. |
| CUS-TC-03 `CUS-AC-08`, UC01-03 | Kiểm tra tranh chấp tạo đồng thời; DB test sạch cho MST được chọn. | Gửi song song ít nhất 2 yêu cầu tạo với cùng MST sau chuẩn hóa, dùng nhiều phiên/owner nếu phù hợp; sau đó tạo thêm một khách hàng khác. | Chỉ một yêu cầu thành công, các yêu cầu còn lại nhận lỗi trùng; chỉ có một bản ghi và một audit tạo; giao dịch thất bại không để lại dữ liệu và không làm hở số mã nghiệp vụ. | **Backend tự động: Đạt** (suite 84/84); UI/thủ công chưa thực hiện. |
| CUS-TC-04 `CUS-AC-03`, UC01-01 | Kiểm tra tìm kiếm, lọc, phân trang và phạm vi. Có khách hàng của `sales1`, `sales2` và khách hàng `Suspended`. | Gọi danh sách theo từ khóa mã/tên/MST (MST thử với khoảng trắng), từng trạng thái `active`/`suspended`, `page`/`pageSize`; lặp bằng `sales1` và Admin. | `200`; kết quả, `totalCount` và phân trang chỉ tính hồ sơ trong phạm vi trước khi tìm/lọc; tìm không phân biệt hoa thường; Admin xem toàn bộ; không có kết quả trả danh sách rỗng và tổng 0; `status` không hợp lệ trả `400 INVALID_INPUT`. | **Backend tự động: Đạt** (suite 84/84); UI/thủ công chưa thực hiện. |
| CUS-TC-05 `CUS-AC-03`, `CUS-AC-05`, UC01-02 | Kiểm tra xem chi tiết và che giấu hồ sơ ngoài phạm vi. | Owner xem khách hàng Active rồi Suspended; actor khác thử GET ID owner và ID ngẫu nhiên; Admin xem ID của cả hai owner. | Owner/Admin được phép nhận `200`, dữ liệu chi tiết đúng; khách hàng Suspended vẫn xem được. Actor ngoài phạm vi và ID không tồn tại cùng trả `404 CUSTOMER_NOT_FOUND`, không tiết lộ dữ liệu. | **Backend tự động: Đạt** (suite 84/84); UI/thủ công chưa thực hiện. |
| CUS-TC-06 `CUS-AC-04`, `CUS-AC-05`, UC01-04 | Kiểm tra cập nhật, quyền owner, version và audit. Có customer do `sales1` tạo. | Owner gửi PUT đủ trường và `version` hiện hành; đọc lại. Lặp với version cũ/thiếu, MST trùng, actor `sales2` và Admin. | PUT hợp lệ trả `200`, trường đổi, version tăng đúng một và audit `CUSTOMER_UPDATE` có trước/sau; không đổi dữ liệu thì version giữ nguyên theo hợp đồng. Version cũ trả `409 CONCURRENT_UPDATE`, thiếu version/sai dữ liệu trả `400`; ngoài phạm vi trả `404`, Admin không có quyền ghi trả `403`. Các ca bị từ chối không đổi DB/audit. | **Backend tự động: Đạt** (suite 84/84); UI/thủ công chưa thực hiện. |
| CUS-TC-07 `CUS-AC-06`, UC01-01…06 | Kiểm tra phiên, quyền chức năng và Origin cho request ghi. | Không gửi cookie gọi GET/POST; dùng phiên không có quyền; dùng phiên SALES gửi request ghi với Origin không được phép. | Không phiên: `401`; thiếu quyền: `403 FORBIDDEN`; Origin sai: `403 CSRF_ORIGIN_INVALID`; không có dữ liệu/audit nào được ghi. Admin được đọc nhưng POST/PUT/suspend/reactivate đều bị từ chối `403`. | **Backend tự động: Đạt** (suite 84/84); UI/thủ công chưa thực hiện. |
| CUS-TC-08 `CUS-AC-04/07`, `CTR-AC-07`, UC01-05 | Kiểm tra tạm ngưng và ảnh hưởng hợp đồng. Có một Draft và một hợp đồng Active cùng khách hàng; có tệp trên Draft. | Owner suspend khách hàng, đọc lại customer/contract/tệp; thử tạo hợp đồng mới, cập nhật Draft và thêm/thay/xóa PDF. | Suspend hợp lệ trả `200`, trạng thái customer thành `Suspended`, audit `CUSTOMER_SUSPEND` và `CONTRACT_ON_HOLD` cho từng hợp đồng chưa terminal. Hợp đồng giữ nguyên trạng thái vòng đời, `onHold=true`; hồ sơ/tệp cũ vẫn xem/tải theo quyền; tạo hợp đồng mới và mọi ghi/phát sinh trên hợp đồng bị chặn `CUSTOMER_SUSPENDED`; không phát sinh audit thành công cho thao tác bị chặn. | **Backend tự động: Đạt** (suite 84/84); UI/thủ công chưa thực hiện. |
| CUS-TC-09 `CUS-AC-08`, UC01-05 | Kiểm tra hai yêu cầu suspend đồng thời trên cùng khách hàng Active. | Gửi song song nhiều POST `/suspend` từ owner; sau đó kiểm tra trạng thái và audit. | Một lần chuyển trạng thái thành công; các lần còn lại trả `409 STATE_CONFLICT`; chỉ có một `CUSTOMER_SUSPEND` audit và không có thay đổi/sự kiện trùng. | **Backend tự động: Đạt** (suite 84/84); UI/thủ công chưa thực hiện. |
| CUS-TC-10 `CUS-AC-09`, `CTR-AC-11`, UC01-06 | Kích hoạt lại khách hàng và phân loại hợp đồng liên quan. Chuẩn bị hợp đồng còn hạn, quá hạn, `Cancelled`, `Expired`; customer đang Suspended. | Owner gọi reactivate với lý do hợp lệ; thử reason rỗng/quá dài, actor không phải owner, customer đang Active và gọi lần hai. Kiểm tra audit và trạng thái/onHold từng hợp đồng. | Lý do hợp lệ trả `200`, customer thành `Active`, có `CUSTOMER_REACTIVATE` kèm lý do. Chỉ hợp đồng đủ điều kiện được ghi `CONTRACT_RESUMED`; hợp đồng quá hạn/hủy/hết hạn có `CONTRACT_NOT_ELIGIBLE` với lý do tương ứng và không tự đổi trạng thái vòng đời. Thiếu/sai lý do trả `400`; sai owner trả `404`; đã Active trả `409 STATE_CONFLICT`; nhánh bị từ chối không ghi audit thành công. | **Backend tự động: Đạt** (suite 84/84); UI/thủ công chưa thực hiện. |
| CUS-TC-11 `CUS-AC-08`, UC01-04 | Kiểm tra cập nhật đồng thời không ghi đè âm thầm. Customer có một version hiện hành; hai request dùng cùng version. | Gửi đồng thời hai PUT với nội dung khác nhau, cùng `version`; đọc lại dữ liệu/audit. | Chỉ một request được cập nhật; request còn lại `409 CONCURRENT_UPDATE`; DB phản ánh một giá trị cuối hợp lệ và chỉ có một `CUSTOMER_UPDATE` audit. | **Backend tự động: Đạt** (suite 84/84); UI/thủ công chưa thực hiện. |

## Test case US-03 — Hợp đồng nháp và PDF

| ID / liên kết | Phạm vi và tiền điều kiện | Dữ liệu, bước thực hiện | Kết quả mong đợi | Kết quả thực tế |
| --- | --- | --- | --- | --- |
| CTR-TC-01 `CTR-AC-05`, UC03-01 | Kiểm tra danh sách, lọc, phân trang và quyền xem. Có hợp đồng của hai owner, nhiều trạng thái. | Gọi GET danh sách theo mã, customerId, status và page/pageSize bằng `sales1`, `sales2`, Admin; thử status không hợp lệ. | `200`; phạm vi được áp trước search/count/page; owner chỉ thấy hồ sơ của mình, Admin thấy tất cả; lọc đúng, không có kết quả trả rỗng/tổng 0; status sai trả `400 INVALID_INPUT`. Không làm lộ tổng số hợp đồng ngoài phạm vi. | **Backend tự động: Đạt** (suite 84/84); UI/thủ công chưa thực hiện. |
| CTR-TC-02 `CTR-AC-05/07`, UC03-02/06 | Kiểm tra chi tiết và metadata/tải tệp khi customer Suspended. Có hợp đồng và PDF thuộc owner. | Owner/Admin đọc chi tiết, danh sách metadata và tải tệp trước/sau suspend; actor ngoài phạm vi thử chi tiết/tệp. | Owner/Admin nhận `200`; chi tiết có `onHold=true` sau suspend nhưng giữ `status`; metadata không chứa đường dẫn/storage key; tải về đúng bytes, `application/pdf`, tên tệp đúng, `Content-Disposition: attachment`, `Cache-Control: no-store`. Actor ngoài phạm vi và ID/tệp không hợp lệ không nhận nội dung, trả 404 tương ứng. | **Backend tự động: Đạt** (suite 84/84); UI/thủ công chưa thực hiện. |
| CTR-TC-03 `CTR-AC-01`, UC03-03 | Tạo Draft hợp lệ cho customer Active thuộc owner, quyền `CONTRACT_CREATE`. | GET `/api/currencies`; POST hợp đồng với ngày hợp lệ, giá trị nguyên dương, VND/USD/EUR, điều khoản thanh toán/dịch vụ và số kỳ nguyên dương; không gửi tệp. Đọc lại API/DB/audit. | Currency trả danh mục bật; tạo trả `201`, `Draft`; mã `HD-YYYY-000001` duy nhất và khác ID DB; customer, tiền tệ đã chuẩn hóa, giá trị/số kỳ, owner và các điều khoản khớp; `onHold=false`; có `CONTRACT_CREATE` audit. Tệp không bắt buộc khi lưu Draft. | **Backend tự động: Đạt** (suite 84/84); UI/thủ công chưa thực hiện. |
| CTR-TC-04 `CTR-AC-02`, UC03-03 | Kiểm tra validation các trường bắt buộc và ranh giới. | Gửi lần lượt request thiếu customer/ngày/giá trị/tiền tệ/điều khoản/số kỳ; startDate sau endDate; value 0/âm/thập phân/quá lớn; currency không hỗ trợ; paymentPeriods 0/âm/thập phân. | Từng request trả `400 INVALID_INPUT`, `fields` chỉ rõ trường và mã `REQUIRED`, `BEFORE_START`, `MUST_BE_POSITIVE`, `NOT_INTEGER`, `TOO_LARGE` hoặc `UNSUPPORTED` đúng quy tắc. Không có hợp đồng/audit nào được tạo từng phần; lần tạo kế tiếp không bị bỏ số mã do request lỗi. | **Backend tự động: Đạt** (suite 84/84); UI/thủ công chưa thực hiện. |
| CTR-TC-05 `CTR-AC-02/07`, UC03-03 | Kiểm tra customer không hợp lệ khi lập hợp đồng. Có customer Suspended, customer của `sales2` và ID không tồn tại. | `sales1` lần lượt POST hợp đồng với từng customer; sau đó xác nhận không có hồ sơ tạo mới. | Customer Suspended trả `400 INVALID_INPUT`, `customerId=CUSTOMER_SUSPENDED`; customer ngoài phạm vi/không tồn tại trả lỗi field `customerId=NOT_FOUND`; không tạo contract/audit. | **Backend tự động: Đạt** (suite 84/84); UI/thủ công chưa thực hiện. |
| CTR-TC-06 `CTR-AC-03`, UC03-04 | Kiểm tra cập nhật Draft, customer bất biến, version và audit. | Owner PUT toàn bộ trường với version hiện hành; thử đổi customerId, version cũ/thiếu, dữ liệu trường không hợp lệ, actor khác và Admin. | Owner cập nhật hợp lệ trả `200`, version tăng, mã/customerId giữ nguyên, audit `CONTRACT_UPDATE` có before/after. Đổi customer trả `400 INVALID_INPUT` với `customerId=IMMUTABLE`; version cũ trả `409 CONCURRENT_UPDATE`, thiếu version trả `400`; actor ngoài phạm vi `404`, Admin ghi `403`. Nhánh lỗi không đổi dữ liệu/audit. | **Backend tự động: Đạt** (suite 84/84); UI/thủ công chưa thực hiện. |
| CTR-TC-07 `CTR-AC-04`, UC03-04 | Kiểm tra giới hạn trạng thái sửa. | Tạo Draft rồi đổi trạng thái bằng fixture DB test sang `Submitted`, `Rejected`, `Approved`, `Active`, `Cancelled`, `Expired`; thử PUT. Thử `RevisionRequested` theo trạng thái hợp lệ do workflow cung cấp/test fixture. | `Draft` và `RevisionRequested` cho phép owner sửa; các trạng thái còn lại trả `409 CONTRACT_NOT_EDITABLE`, dữ liệu/tệp/audit giữ nguyên. Không có endpoint trong US-03 cho phép `Draft → Approved`. | **Backend tự động: Đạt** (suite 84/84); UI/thủ công chưa thực hiện. |
| CTR-TC-08 `CTR-AC-05`, UC03-01…08 | Kiểm tra phiên, quyền chức năng, owner và Origin. | Không phiên gọi route; phiên không có quyền truy cập; Admin thử tạo/sửa/upload; actor khác thử ID hợp đồng và ID tệp trực tiếp; POST/PUT/DELETE với Origin không hợp lệ. | Không phiên `401`; thiếu quyền/Admin ghi `403 FORBIDDEN`; Origin sai `403 CSRF_ORIGIN_INVALID`; hồ sơ ngoài scope hoặc không tồn tại trả cùng `404 CONTRACT_NOT_FOUND`/`404 ATTACHMENT_NOT_FOUND`. Dữ liệu hợp đồng/tệp/audit không đổi. | **Backend tự động: Đạt** (suite 84/84); UI/thủ công chưa thực hiện. |
| CTR-TC-09 `CTR-AC-06`, UC03-05 | Thêm PDF hợp lệ cho hợp đồng Draft/customer Active do owner sở hữu. | POST multipart `file` với PDF thật, `application/pdf`, tên tệp có đường dẫn; liệt kê metadata, tải tệp và kiểm tra audit/kho. | Trả `201`; metadata đúng tên đã làm sạch, kích thước, MIME, uploader/thời điểm; tệp được lưu ngoài vùng public và tải lại đúng bytes; có `CONTRACT_ATTACHMENT_ADD`; API/audit không tiết lộ StorageKey hay đường dẫn vật lý. | **Backend tự động: Đạt** (suite 84/84); UI/thủ công chưa thực hiện. |
| CTR-TC-10 `CTR-AC-06`, UC03-05 | Kiểm tra định dạng và biên kích thước PDF. | Thử thiếu phần `file`, file 0 byte, MIME không phải PDF, MIME `application/pdf` nhưng bytes không có `%PDF-`, đúng 10 MiB và 10 MiB + 1 byte. | Thiếu/rỗng/quá cỡ/sai PDF trả `400 INVALID_FILE`, `fields.file` lần lượt `MISSING`, `EMPTY`, `TOO_LARGE`, `NOT_PDF`; đúng giới hạn được chấp nhận nếu nội dung PDF hợp lệ. Trường hợp lỗi không tạo file, metadata hay audit. | **Backend tự động: Đạt** (suite 84/84); UI/thủ công chưa thực hiện. |
| CTR-TC-11 `CTR-AC-06`, UC03-05 | Kiểm tra tối đa 10 PDF hiện hành và xử lý upload đồng thời. | Upload tới 10 PDF; gửi song song thêm nhiều file để vượt ngưỡng; khi đã đủ 10, thay một tệp. | Tối đa 10 upload thành công; phần vượt ngưỡng trả `409 ATTACHMENT_LIMIT`; không lưu file/metadata/audit của request bị từ chối. Thay thế ở ngưỡng 10 vẫn thành công và số tệp hiện hành giữ nguyên 10. | **Backend tự động: Đạt** (suite 84/84); UI/thủ công chưa thực hiện. |
| CTR-TC-12 `CTR-AC-05/06/07`, UC03-06 | Kiểm tra tải PDF, scope và header bảo mật. | Owner/Admin tải file; actor ngoài scope, không phiên, file không tồn tại hoặc file thuộc hợp đồng khác thử tải. Lặp tải khi customer Suspended. | Owner/Admin được tải bytes đúng với `Content-Type: application/pdf`, `Content-Disposition` đúng tên, `no-store`; file vẫn đọc được khi customer Suspended. Không phiên trả `401`; actor ngoài scope/ID file không thuộc hợp đồng không lấy được nội dung; không trả storage path/key. | **Backend tự động: Đạt** (suite 84/84); UI/thủ công chưa thực hiện. |
| CTR-TC-13 `CTR-AC-09`, UC03-07 | Thay PDF hợp lệ ở Draft, owner và customer Active. | Upload PDF bản 1, PUT thay bằng bản 2; lấy danh sách, thử tải bản cũ/mới, xem audit/DB. | PUT trả `200`; danh sách hiện hành chỉ có bản 2, tổng số không đổi; bản cũ giữ lịch sử/gỡ mềm, không còn tải qua API; audit `CONTRACT_ATTACHMENT_REPLACE` có before/after; hai bytes không bị nhầm hoặc xóa khỏi kho lịch sử. | **Backend tự động: Đạt** (suite 84/84); UI/thủ công chưa thực hiện. |
| CTR-TC-14 `CTR-AC-10`, UC03-08 | Xóa PDF ở Draft, owner và customer Active. | Thêm một file, DELETE theo fileId; liệt kê, tải lại, lặp DELETE; kiểm tra DB/audit. | Lần đầu trả `204`; file không còn trong danh sách hiện hành và tải API trả `404 ATTACHMENT_NOT_FOUND`; metadata lịch sử được giữ theo thiết kế gỡ mềm; audit `CONTRACT_ATTACHMENT_REMOVE` có mặt. Xóa lần hai trả 404, không tạo audit mới. | **Backend tự động: Đạt** (suite 84/84); UI/thủ công chưa thực hiện. |
| CTR-TC-15 `CTR-AC-08/09/10`, UC03-05/07/08 | Kiểm tra sai owner, customer Suspended và trạng thái không sửa được trên mọi thao tác tệp. | Actor khác/Admin thử upload/replace/delete; đặt contract `Submitted`; suspend customer; lặp các thao tác từ owner với tệp hợp lệ. | Actor ngoài phạm vi trả `404 CONTRACT_NOT_FOUND`; Admin thiếu quyền ghi bị guard chặn `403`; trạng thái không sửa được trả `409 CONTRACT_NOT_EDITABLE`; customer Suspended trả `409 CUSTOMER_SUSPENDED`. Danh sách/tệp hiện hành, metadata, kho và audit không đổi ở các request bị từ chối. | **Backend tự động: Đạt** (suite 84/84); UI/thủ công chưa thực hiện. |
| CTR-TC-16 `CTR-AC-08`, UC03-05 | Kiểm tra tranh chấp upload PDF với suspend khách hàng. | Gửi song song nhiều upload và suspend customer; kiểm tra thứ tự audit, bytes trong kho và metadata DB. | Mỗi upload hoặc hoàn tất trước suspend, hoặc bị từ chối `CUSTOMER_SUSPENDED`; không có upload thành công sau thời điểm suspend; số bytes trong kho khớp số metadata, không có tệp mồ côi và audit nhất quán. | **Backend tự động: Đạt** (suite 84/84); UI/thủ công chưa thực hiện. |
| CTR-TC-17 `CTR-AC-08`, UC03-05 | Kiểm tra lỗi kho lưu tệp/transaction. Dùng test store cố ý ném lỗi khi Save. | Upload một PDF hợp lệ khi file store lỗi; kiểm tra API/test exception, DB, kho và audit. | Lỗi được báo rõ theo cơ chế hiện có; không có metadata attachment, audit add hoặc file sót trong kho; không phản hồi thành công giả. | **Backend tự động: Đạt** (suite 84/84); UI/thủ công chưa thực hiện. |
| CTR-TC-18 `CTR-AC-07/11`, UC01-05/06, UC03-01/02 | Kiểm tra liên kết tạm ngưng/kích hoạt lại từ góc nhìn hợp đồng. Có Draft, Active, Cancelled, Expired và một hợp đồng quá hạn. | Suspend customer rồi đọc danh sách/chi tiết/tệp và thử cập nhật; reactivate với lý do, đọc lại `onHold`, trạng thái và audit từng hợp đồng. | Khi suspend, hồ sơ/tệp vẫn xem được; hợp đồng chưa terminal có `onHold=true`, trạng thái vòng đời không đổi; mọi thao tác ghi bị khóa. Khi reactivate, customer Active; hợp đồng đủ điều kiện bỏ hold, còn quá hạn/Cancelled/Expired không tự khôi phục; audit hold/resume/not-eligible khớp từng hồ sơ. | **Backend tự động: Đạt** (suite 84/84); UI/thủ công chưa thực hiện. |

## Ma trận truy vết

| Tiêu chí nghiệm thu | Test case bao phủ |
| --- | --- |
| CUS-AC-01 | CUS-TC-01 |
| CUS-AC-02 | CUS-TC-02 |
| CUS-AC-03 | CUS-TC-04, CUS-TC-05 |
| CUS-AC-04 | CUS-TC-06, CUS-TC-08 |
| CUS-AC-05 | CUS-TC-05, CUS-TC-06 |
| CUS-AC-06 | CUS-TC-07 |
| CUS-AC-07 | CUS-TC-08 |
| CUS-AC-08 | CUS-TC-03, CUS-TC-09, CUS-TC-11 |
| CUS-AC-09 | CUS-TC-10 |
| CTR-AC-01 | CTR-TC-03 |
| CTR-AC-02 | CTR-TC-04, CTR-TC-05 |
| CTR-AC-03 | CTR-TC-06 |
| CTR-AC-04 | CTR-TC-07 |
| CTR-AC-05 | CTR-TC-01, CTR-TC-02, CTR-TC-08, CTR-TC-12 |
| CTR-AC-06 | CTR-TC-09, CTR-TC-10, CTR-TC-11, CTR-TC-12 |
| CTR-AC-07 | CUS-TC-08, CUS-TC-10, CTR-TC-02, CTR-TC-05, CTR-TC-12, CTR-TC-18 |
| CTR-AC-08 | CTR-TC-11, CTR-TC-15, CTR-TC-16, CTR-TC-17 |
| CTR-AC-09 | CTR-TC-13, CTR-TC-15 |
| CTR-AC-10 | CTR-TC-14, CTR-TC-15 |
| CTR-AC-11 | CUS-TC-10, CTR-TC-18 |

## Đối chiếu với test tự động hiện có

Trong [tests/backend/HTTTHD.Tests/Customers](../backend/HTTTHD.Tests/Customers/) có validator, service/PostgreSQL và HTTP tests cho khách hàng, hợp đồng và PDF. Lần chạy ngày 2026-12-03 trên PostgreSQL test đã thực thi đủ 84 test liên quan: 84 đạt, 0 lỗi, 0 bỏ qua. Các cột kết quả thực tế bên trên ghi nhận kết quả tự động tương ứng; UI/Figma và thao tác thủ công chưa được kiểm tra trong lần chạy này.

### Thay đổi code để chạy các test

| File thay đổi | Loại thay đổi | Test bị ảnh hưởng / lý do |
| --- | --- | --- |
| [20261203050000_AddContracts.cs](../../src/backend/HTTTHD.Api/Data/Migrations/20261203050000_AddContracts.cs), [20261203050000_AddContracts.Designer.cs](../../src/backend/HTTTHD.Api/Data/Migrations/20261203050000_AddContracts.Designer.cs) | Backend migration — thêm EF target model metadata được sinh bằng EF tooling; bỏ metadata `[DbContext]`/`[Migration]` bị trùng khỏi file migration chính. Không đổi schema, endpoint hay quy tắc nghiệp vụ. | Các test PostgreSQL của `CustomerPostgresTests`, `CustomerApiPostgresTests`, `ContractPostgresTests`, `ContractApiPostgresTests`, `ContractAttachmentPostgresTests` (CUS-TC-01…11, CTR-TC-01…18) trước đó dừng khi migrate với `There is no entity type mapped to the table 'Currencies'`; target model cho phép EF ánh xạ seed currency. Đã xác nhận ở lần chạy cuối: 36 test PostgreSQL đều đạt. |
| [PostgresFactAttribute.cs](../backend/HTTTHD.Tests/PostgresFactAttribute.cs), [IdentitySeedTests.cs](../backend/HTTTHD.Tests/Identity/IdentitySeedTests.cs) | Test infrastructure — chuyển attribute dùng chung khỏi namespace Identity sang namespace gốc của test project. | Giúp biên dịch và khám phá các test PostgreSQL cho cả US-01/US-03; trước sửa, các file Customers lỗi `CS0246` với `PostgresFact`. Không thay đổi backend runtime. |
| [ContractInputValidatorTests.cs](../backend/HTTTHD.Tests/Customers/ContractInputValidatorTests.cs) | Test code — parse dữ liệu thập phân bằng `CultureInfo.InvariantCulture`. | Hai ca kiểm tra value `10.5` và paymentPeriods `2.5` bị lỗi theo culture môi trường vì `decimal.Parse` mặc định diễn giải dấu chấm là phân cách hàng nghìn. Sửa cách dựng dữ liệu test; không thay đổi validator production. |

### Nhật ký thực thi

| Ngày chạy | Build/commit | Môi trường/DB test | Kết quả tổng hợp / link bằng chứng |
| --- | --- | --- | --- |
| 2026-12-03 | Worktree hiện tại; `dotnet test tests\backend\HTTTHD.Tests\HTTTHD.Tests.csproj --no-restore --filter "FullyQualifiedName~HTTTHD.Tests.Customers" -m:1` | PostgreSQL chưa cấu hình trong lần chạy này | Build thành công; 48 test đạt, 0 lỗi, 36 test PostgreSQL bị bỏ qua. Lần chạy sau đã cấu hình DB; xem dòng cuối. |
| 2026-12-03 | Cùng lệnh, có `HTTTHD_TEST_POSTGRES` tới PostgreSQL test local | Docker Compose PostgreSQL 17 (`localhost:5433`) | 48 test đạt; 36 test PostgreSQL dừng ở migration vì thiếu target model metadata cho `Currencies`. Đã sửa và chạy lại thành công; xem dòng cuối. |
| 2026-12-03 | Cùng lệnh, sau khi bổ sung Designer và bỏ metadata trùng | Docker Compose PostgreSQL 17 (`localhost:5433`); mỗi test dùng DB riêng và tự xóa | **84 đạt, 0 lỗi, 0 bỏ qua** (48 không cần PostgreSQL + 36 test PostgreSQL). UI/Figma chưa được kiểm tra. |
