# US-01 và US-03 — Thiết kế backend đề xuất

**Trạng thái:** đề xuất kỹ thuật để TV3/TV4 và nhóm chốt trước khi viết code; chưa có code, migration hay kiểm thử nào. Căn cứ: [US-01](us01/scope.md), [US-03](us03/scope.md), [Use Case](us01/use-cases.md), [quy tắc nghiệm thu](us01/rules-acceptance.md), [ma trận quyền](us01/role-permission-matrix.md), cùng bản tương ứng của US-03, và hạ tầng US-20 đã có trên `main` ([hợp đồng API T03.3](t03-3-api-contract.md)).

## 1. Nguyên tắc

- Tái dùng hạ tầng US-20: guard `RequirePermission`, `AuditRecord`, `AuditService`, mẫu service + endpoint + transaction. Không viết lại xác thực hay audit.
- Quyền gồm **hai lớp**: quyền chức năng (`CUSTOMER_*`, `CONTRACT_*`, đã seed) và **quyền theo hồ sơ** (người phụ trách, trạng thái, khách hàng còn `Active`). Chỉ lớp một thì chưa đủ; backend phải kiểm lớp hai trên từng request.
- Mọi thao tác ghi, kèm audit và dữ liệu phụ, nằm trong **một transaction**; lỗi không để lại dữ liệu từng phần.
- Làm theo từng lát chạy được, theo thứ tự phụ thuộc: khách hàng → hợp đồng nháp → tệp PDF → liên kết tạm ngưng/kích hoạt lại.

## 2. Mô hình dữ liệu (migration mới)

| Bảng | Cột chính | Ghi chú |
| --- | --- | --- |
| `Customers` | `Id`, `Code` (unique), `Name`, `TaxCode` (unique, đã chuẩn hóa), `Address`, `Representative`, `Email`, `Phone`, `Status` (`Active`/`Suspended`), `OwnerAccountId` (FK `UserAccounts`, Restrict), `CreatedAtUtc`, `UpdatedAtUtc`, token đồng thời | `TaxCode` lưu chuỗi, bỏ khoảng trắng; giữ số 0 đầu. |
| `CodeSequences` | `Prefix` (`KH`/`HD`), `Year`, `LastNumber`; khóa `(Prefix, Year)` | Sinh mã `KH-YYYY-000001`, `HD-YYYY-000001`. |
| `Currencies` | `Code` (khóa), `Name`, `IsActive` | Seed VND, USD, EUR; thêm loại bằng dữ liệu. |
| `Contracts` | `Id`, `Code` (unique), `CustomerId` (FK, Restrict, **bất biến**), `StartDate`, `EndDate` (`date`), `Value` (`bigint` > 0), `CurrencyCode` (FK), `PaymentTerms`, `ServiceTerms`, `PaymentPeriods` (int > 0), `Status`, `OwnerAccountId`, `CreatedAtUtc`, `UpdatedAtUtc`, token đồng thời | `Status`: `Draft`, `RevisionRequested`, `Submitted`, `Rejected`, `Approved`, `Active`, `Cancelled`, `Expired`. Đợt này chỉ ghi `Draft`. |
| `ContractAttachments` | `Id`, `ContractId`, `FileName`, `ContentType`, `SizeBytes`, `StorageKey`, `UploadedBy`, `UploadedAtUtc`, `RemovedAtUtc?`, `RemovedBy?`, `ReplacedByAttachmentId?` | Tệp đang gắn là `RemovedAtUtc IS NULL`. Thay/xóa là **gỡ mềm** để giữ truy vết. |

Ràng buộc DB (kiểm tra ở cả service và DB để chặn đua): unique `Customers.TaxCode`, unique `Code`, `CHECK (Value > 0)`, `CHECK (PaymentPeriods > 0)`, `CHECK (StartDate <= EndDate)`.

**Mã nghiệp vụ không tái dùng:** `CodeSequences` tăng bằng `INSERT … ON CONFLICT DO UPDATE SET LastNumber = LastNumber + 1 RETURNING LastNumber` **trong cùng transaction** với việc tạo bản ghi. Hai yêu cầu đồng thời bị khóa hàng tuần tự; transaction hủy thì số cũng hủy, nên không có số bị bỏ trống rồi dùng lại.

**Trạng thái tạm dừng của hợp đồng là giá trị suy ra** (`Customers.Status = Suspended`), không lưu thành cột riêng. Nhờ vậy hợp đồng và khách hàng không thể lệch nhau, và `Status` vòng đời của hợp đồng giữ nguyên đúng như CUS-BR-04. Danh sách/chi tiết hợp đồng trả thêm `onHold`.

## 3. Quyền theo hồ sơ

`RecordScopeService` (mới) trả cho người gọi `ViewAll` (người có vai trò `ADMIN`) hoặc chỉ hồ sơ có `OwnerAccountId = actor`. Hiện chưa có dữ liệu giao việc, nên **"được giao" chưa có hiệu lực** (đúng như ma trận US-01/US-03); thêm sau bằng cách mở rộng một chỗ này.

| Thao tác | Quyền chức năng | Điều kiện hồ sơ |
| --- | --- | --- |
| Danh sách/chi tiết khách hàng, hợp đồng, tệp | `*_VIEW` | Trong phạm vi: áp **trước** tìm, lọc, đếm, phân trang. Ngoài phạm vi/không tồn tại → cùng một `404`. |
| Tạo/sửa/tạm ngưng/kích hoạt lại khách hàng | `CUSTOMER_MANAGE` | Tạo: người gọi thành chủ. Còn lại: phải là chủ. |
| Tạo hợp đồng | `CONTRACT_CREATE` | Khách hàng `Active`, người gọi là chủ khách hàng. |
| Sửa hợp đồng, thêm/thay/xóa PDF | `CONTRACT_UPDATE` | Người gọi là chủ hợp đồng; `Status ∈ {Draft, RevisionRequested}`; khách hàng `Active`. |

Admin không có quyền ghi trong ma trận, nên bị guard chặn `403` ở lớp quyền chức năng.

## 4. API đề xuất

Cùng quy ước T03.3: JSON camelCase, lỗi `{code,message,fields?}`, `Cache-Control: no-store`, Origin kiểm trên request ghi.

| Route | Quyền | Kết quả chính |
| --- | --- | --- |
| `GET /api/customers?search&status&page&pageSize` | `CUSTOMER_VIEW` | `{items,page,pageSize,totalCount}`; tìm theo mã, tên, MST. |
| `GET /api/customers/{id}` | `CUSTOMER_VIEW` | Hồ sơ, người phụ trách, `version`. |
| `POST /api/customers` | `CUSTOMER_MANAGE` | `201`; `400` theo trường; `409 DUPLICATE_FIELD` (`taxCode`). |
| `PUT /api/customers/{id}` | `CUSTOMER_MANAGE` | Sửa trường thông tin, kèm `version`; `409 CONCURRENT_UPDATE` nếu lệch. |
| `POST /api/customers/{id}/suspend` | `CUSTOMER_MANAGE` | `204`; `409 STATE_CONFLICT` nếu đã `Suspended`. |
| `POST /api/customers/{id}/reactivate` `{reason}` | `CUSTOMER_MANAGE` | `204`; lý do bắt buộc ≤ 500 ký tự. |
| `GET /api/currencies` | `CONTRACT_VIEW` hoặc `CONTRACT_CREATE` | Danh mục tiền đang dùng. |
| `GET /api/contracts?search&customerId&status&page&pageSize` | `CONTRACT_VIEW` | Danh sách trong phạm vi, có `onHold`. |
| `GET /api/contracts/{id}` | `CONTRACT_VIEW` | Chi tiết, metadata tệp đang gắn, không trả đường dẫn vật lý. |
| `POST /api/contracts` | `CONTRACT_CREATE` | `201`; khách hàng `Suspended` → `409 CUSTOMER_SUSPENDED`. |
| `PUT /api/contracts/{id}` | `CONTRACT_UPDATE` | Không nhận `customerId` (gửi lên thì `400`); kèm `version`. |
| `GET /api/contracts/{id}/attachments/{fileId}` | `CONTRACT_VIEW` | Luồng PDF, tên tệp đúng. |
| `POST /api/contracts/{id}/attachments` (multipart) | `CONTRACT_UPDATE` | `201`; tối đa 10 PDF đang gắn, ≤ 10 MB, không rỗng, đúng PDF. |
| `PUT /api/contracts/{id}/attachments/{fileId}` (multipart) | `CONTRACT_UPDATE` | Thay; số tệp giữ nguyên. |
| `DELETE /api/contracts/{id}/attachments/{fileId}` | `CONTRACT_UPDATE` | Gỡ mềm. |

Không có route xóa vật lý, đổi người phụ trách, đổi khách hàng của hợp đồng, Submit hay chuyển trạng thái (ngoài phạm vi, thuộc US-14/15/05/06).

Mã lỗi mới: `CUSTOMER_NOT_FOUND`, `CONTRACT_NOT_FOUND`, `CUSTOMER_SUSPENDED`, `CONTRACT_NOT_EDITABLE`, `CONCURRENT_UPDATE`, `STATE_CONFLICT`, `ATTACHMENT_LIMIT`, `INVALID_FILE`. Tài liệu hợp đồng API riêng cho US-01/03 nên viết **trước** để frontend bắt đầu song song.

## 5. Các quy tắc khó và cách xử lý

| Yêu cầu | Cách làm |
| --- | --- |
| MST trùng, kể cả hai request đồng thời (CUS-AC-02/08) | Chuẩn hóa (bỏ khoảng trắng) rồi lưu; unique index là chốt cuối; bắt lỗi `23505` → `409 DUPLICATE_FIELD`, giống cách T07 đã làm. |
| Tạm ngưng hai lần đồng thời (CUS-AC-08) | Khóa hàng khách hàng `SELECT … FOR UPDATE` (như `LockAccountAsync`), kiểm trạng thái, rồi đổi; chỉ một request thắng. |
| Phát hiện sửa đồng thời (UC01-04, UC03-04) | Token đồng thời của hàng (cột hệ thống `xmin` theo khuyến nghị của Npgsql, cần xác minh khi cài đặt) trả về `version`; `PUT` phải gửi lại, lệch thì `409`. |
| Chặn sửa/tải tệp khi khách hàng vừa bị tạm ngưng (CTR-AC-08) | Mọi thao tác ghi hợp đồng khóa theo **thứ tự cố định: khách hàng (`FOR SHARE`) rồi hợp đồng (`FOR UPDATE`)**; tạm ngưng khóa khách hàng `FOR UPDATE`, nên hai bên tuần tự, không treo nhau. |
| Tạm ngưng ghi sự kiện cho từng hợp đồng (CUS-BR-04) | Cùng transaction, thêm một `AuditRecord` `CONTRACT_ON_HOLD` cho mỗi hợp đồng của khách hàng (`TargetType = "Contract"`). |
| Kích hoạt lại kiểm từng hợp đồng (CUS-BR-07, CTR-AC-11) | Cùng transaction: hợp đồng còn `Status` sử dụng được và `EndDate` chưa quá hạn → `CONTRACT_RESUMED`; còn lại → `CONTRACT_NOT_ELIGIBLE`. `Status` của hợp đồng không bị đổi, nên `Cancelled`/`Expired` không tự khôi phục. |
| Tệp PDF thật, không mồ côi (CTR-AC-06/08) | Kiểm kích thước, không rỗng, chữ ký `%PDF-` và `Content-Type`. Ghi tệp trước vào kho với khóa ngẫu nhiên, rồi transaction DB; lỗi DB thì xóa tệp vừa ghi. Thay/xóa chỉ gỡ mềm trong DB, **không xóa tệp vật lý** để giữ lịch sử. Tệp tải xuống qua API có kiểm quyền, không phục vụ như tệp tĩnh. |
| Giới hạn 10 PDF đang gắn | Đếm trong transaction đã khóa hàng hợp đồng, nên hai upload đồng thời không vượt giới hạn. |
| Audit trước/sau | `AuditRecord` với `TargetType` `Customer`/`Contract`/`ContractAttachment`, `TargetId` là hồ sơ; `BeforeJson`/`AfterJson` chỉ chứa trường nghiệp vụ. `GET /api/audit?target=<id>` đã tra cứu được. Không ghi nội dung tệp. |

Actions audit: `CUSTOMER_CREATE`, `CUSTOMER_UPDATE`, `CUSTOMER_SUSPEND`, `CUSTOMER_REACTIVATE` (kèm lý do), `CONTRACT_CREATE`, `CONTRACT_UPDATE`, `CONTRACT_ATTACHMENT_ADD`, `CONTRACT_ATTACHMENT_REPLACE`, `CONTRACT_ATTACHMENT_REMOVE`, `CONTRACT_ON_HOLD`, `CONTRACT_RESUMED`, `CONTRACT_NOT_ELIGIBLE`.

## 6. Cấu trúc mã

`src/backend/HTTTHD.Api/Customers/` và `.../Contracts/`, mỗi nơi có `*Contracts.cs`, `*Service.cs`, `*Endpoints.cs`; `Common/` cho `RecordScopeService` và bộ sinh mã; `Contracts/Files/` cho `IContractFileStore` (cài đặt đầu tiên: thư mục cục bộ ngoài `wwwroot`, đường dẫn từ cấu hình). Migration mới trong `Data/Migrations`. Frontend theo mẫu `features/users`, `features/roles`.

## 7. Kiểm thử

Theo mẫu US-20: test thuần cho trình kiểm tra dữ liệu, test PostgreSQL (`[PostgresFact]`) cho service/đồng thời, test HTTP cho mã phản hồi và quyền. Mỗi mã nghiệm thu `CUS-AC-01…09`, `CTR-AC-01…11` có ít nhất một test ghi tên mã trong tên test hoặc ghi chú để truy vết. Các ca đồng thời (`CUS-AC-08`, `CTR-AC-06/08`) cần test chạy hai request song song trên DB thật.

## 8. Thứ tự và phân việc đề xuất

| Lát | Nội dung | Phụ thuộc |
| --- | --- | --- |
| 0 | Hợp đồng API US-01/03 (tài liệu), chốt các điểm mở bên dưới | Nhóm |
| 1 | Migration `Customers`, `CodeSequences`, `RecordScopeService`; API khách hàng + test | Lát 0 |
| 2 | Migration `Currencies`, `Contracts`; API hợp đồng Draft + test | Lát 1 |
| 3 | Tệp PDF: kho tệp, upload/thay/xóa/tải + test | Lát 2 |
| 4 | Tạm ngưng/kích hoạt lại tác động lên hợp đồng; chặn ghi khi `Suspended` + test đồng thời | Lát 2–3 |
| FE | Màn khách hàng (từ lát 1), màn hợp đồng (từ lát 2), tải tệp (từ lát 3) | Hợp đồng API |

Backend và frontend đi song song khi hợp đồng API của từng lát đã chốt; việc chia người giữa TV3 và TV4 do hai người thống nhất.

## 9. Điểm cần chốt trước khi code

1. **Chuẩn hóa MST:** bỏ **mọi** khoảng trắng, hay chỉ bỏ khoảng trắng đầu/cuối? Tài liệu nói "bỏ khoảng trắng"; đề xuất bỏ mọi khoảng trắng.
2. **Cơ chế phát hiện sửa đồng thời:** `version` gửi lại trong `PUT` (đề xuất) hay so `UpdatedAtUtc`.
3. **Kho tệp:** thư mục cục bộ có volume trong Docker Compose (đề xuất cho bản demo), cột `bytea` trong DB, hay dịch vụ lưu trữ ngoài. Ảnh hưởng triển khai và sao lưu.
4. **Cấu hình thêm tiền tệ:** chỉ bằng dữ liệu/seed, hay cần API quản trị (ngoài phạm vi đợt này)?
5. **Xác định Admin cho `ViewAll`:** theo vai trò `ADMIN` (đề xuất) hay theo quyền riêng.
6. **Người gọi đã xem được nhưng không phải chủ thì ghi → `403 FORBIDDEN`;** hồ sơ ngoài phạm vi → `404`. Hiện chỉ Admin rơi vào nhánh đầu và đã bị guard chặn, nên điểm này chủ yếu để chuẩn bị cho dữ liệu giao việc sau này.
7. **`Revision Requested` và các trạng thái sau `Draft`:** chỉ định nghĩa giá trị enum và quy tắc sửa; chưa có luồng nào tạo ra chúng trong đợt này.
8. **Lịch sử/tra cứu:** đợt này dùng `GET /api/audit`; màn hình lịch sử riêng thuộc US-19.
9. **`multipart` và antiforgery:** route nhận tệp của minimal API mặc định đòi token antiforgery. Đề xuất tắt cho các route này vì đã có kiểm Origin ở guard (cần ghi vào tài liệu bảo mật).
10. **Giới hạn kích thước request:** nâng giới hạn thân request lên hơn 10 MB chỉ cho các route tệp.
