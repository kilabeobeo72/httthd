# US-03 — Hợp đồng API hợp đồng nháp

Trạng thái: **bản thực hiện đầu tiên, chưa build/chạy thử.** Cùng quy ước với [T03.3](t03-3-api-contract.md) và [US-01](us01-api-contract.md): JSON camelCase, lỗi `{ "code", "message", "fields"? }`, `Cache-Control: no-store`, request ghi cần `Origin` hợp lệ. Ngày dạng `yyyy-MM-dd`.

## `ContractItem`

`id`, `code` (`HD-YYYY-000001`), `customerId`, `customerCode`, `customerName`, `startDate`, `endDate`, `value` (số nguyên), `currencyCode`, `paymentTerms`, `serviceTerms`, `paymentPeriods`, `status`, `onHold`, `ownerAccountId`, `ownerUserName`, `createdAtUtc`, `updatedAtUtc`, `version`.

`onHold = true` khi khách hàng đang `Suspended` (và hợp đồng chưa `Cancelled`/`Expired`). Đây là giá trị suy ra, **không** đổi `status`.

## Route

| Route | Quyền | Thành công | Lỗi |
| --- | --- | --- | --- |
| `GET /api/currencies` | `CONTRACT_VIEW` hoặc `CONTRACT_CREATE` | `200 [{ code, name }]` (VND, USD, EUR) | guard chung |
| `GET /api/contracts?search&customerId&status&page&pageSize` | `CONTRACT_VIEW` | `200 { items, page, pageSize, totalCount }`; `search` theo mã | `400 INVALID_INPUT` (`status`: `INVALID_VALUE`) |
| `GET /api/contracts/{id}` | `CONTRACT_VIEW` | `200 ContractItem` (đọc được cả khi khách hàng `Suspended`) | `404 CONTRACT_NOT_FOUND` |
| `POST /api/contracts` | `CONTRACT_CREATE` | `201 ContractItem` (`Draft`, người tạo là người phụ trách) | `400 INVALID_INPUT` |
| `PUT /api/contracts/{id}` | `CONTRACT_UPDATE` | `200 ContractItem` (`version` tăng 1; không đổi gì thì giữ nguyên) | `400`, `404`, `403 FORBIDDEN`, `409 CUSTOMER_SUSPENDED`, `409 CONTRACT_NOT_EDITABLE`, `409 CONCURRENT_UPDATE` |

## Tệp PDF (UC03-05…08)

`AttachmentItem`: `id`, `fileName`, `contentType` (luôn `application/pdf`), `sizeBytes`, `uploadedAtUtc`, `uploadedByAccountId`, `uploadedByUserName`. Không bao giờ có đường dẫn hay khóa lưu trữ.

| Route | Quyền | Thành công | Lỗi |
| --- | --- | --- | --- |
| `GET /api/contracts/{id}/attachments` | `CONTRACT_VIEW` | `200 [AttachmentItem]` (chỉ tệp đang gắn, cũ trước) | `404 CONTRACT_NOT_FOUND` |
| `GET /api/contracts/{id}/attachments/{fileId}` | `CONTRACT_VIEW` | `200` luồng PDF, `Content-Type: application/pdf`, `Content-Disposition: attachment` đúng tên tệp, `no-store`; vẫn tải được khi khách hàng `Suspended` | `404 CONTRACT_NOT_FOUND`, `404 ATTACHMENT_NOT_FOUND` |
| `POST /api/contracts/{id}/attachments` | `CONTRACT_UPDATE` | `201 AttachmentItem` | xem dưới |
| `PUT /api/contracts/{id}/attachments/{fileId}` | `CONTRACT_UPDATE` | `200 AttachmentItem` (số tệp không đổi) | xem dưới, `404 ATTACHMENT_NOT_FOUND` |
| `DELETE /api/contracts/{id}/attachments/{fileId}` | `CONTRACT_UPDATE` | `204` | `404 ATTACHMENT_NOT_FOUND`, xem dưới |

`POST`/`PUT` gửi `multipart/form-data` với đúng một phần tên **`file`**. Lỗi chung của ba route ghi: `404 CONTRACT_NOT_FOUND` (ngoài phạm vi), `403 FORBIDDEN` (không phải chủ), `409 CUSTOMER_SUSPENDED`, `409 CONTRACT_NOT_EDITABLE`. Thêm: `409 ATTACHMENT_LIMIT` (đã đủ 10 tệp đang gắn; thay thế vẫn được), `400 INVALID_FILE` với `fields.file` là `MISSING`, `EMPTY`, `TOO_LARGE` (> 10 MB = 10 485 760 byte) hoặc `NOT_PDF` (không phải `application/pdf` **hoặc** nội dung không bắt đầu bằng `%PDF-`, kể cả khi khai báo MIME là PDF).

- Tên tệp chỉ giữ phần tên (bỏ mọi đường dẫn), tối đa 255 ký tự.
- Thay/xóa là **gỡ mềm**: dòng metadata và nội dung tệp cũ được giữ lại để truy vết; tệp cũ không còn tải được qua API.
- Nội dung nằm ngoài cơ sở dữ liệu, trong thư mục cấu hình `Contracts:FileRoot` (mặc định `App_Data/contract-files` cạnh ứng dụng, đã thêm vào `.gitignore`), không nằm trong thư mục web. Cần sao lưu thư mục này cùng cơ sở dữ liệu.
- Tệp được ghi trong transaction và bị xóa lại nếu transaction lỗi, nên không còn tệp mồ côi. Ba route multipart tắt antiforgery của ASP.NET; việc chống giả mạo yêu cầu do cookie phiên và kiểm tra `Origin` của guard đảm nhiệm.
- Audit `CONTRACT_ATTACHMENT_ADD`, `CONTRACT_ATTACHMENT_REPLACE` (trước/sau), `CONTRACT_ATTACHMENT_REMOVE` trên hợp đồng; không chứa nội dung hay khóa lưu trữ.

## Body

`customerId`* (chỉ khi tạo), `startDate`*, `endDate`*, `value`*, `currencyCode`*, `paymentTerms`*, `serviceTerms`*, `paymentPeriods`*. `PUT` thêm `version`* và gửi lại toàn bộ trường; `customerId` nếu có phải đúng bằng khách hàng hiện tại.

| Trường | Quy tắc | Mã lỗi |
| --- | --- | --- |
| `customerId` | bắt buộc khi tạo; khách hàng phải tồn tại, thuộc người tạo và `Active` | `REQUIRED`, `NOT_FOUND` (không tồn tại/ngoài phạm vi), `CUSTOMER_SUSPENDED`, `IMMUTABLE` (PUT đổi khách hàng) |
| `startDate`, `endDate` | bắt buộc; ngày bắt đầu không sau ngày kết thúc | `REQUIRED`, `BEFORE_START` (trên `endDate`) |
| `value` | số nguyên dương, không thập phân, tối đa 9.007.199.254.740.991 để JSON/JavaScript giữ chính xác | `REQUIRED`, `NOT_INTEGER`, `MUST_BE_POSITIVE`, `TOO_LARGE` |
| `currencyCode` | mã đang bật trong danh mục, không phân biệt hoa/thường | `REQUIRED`, `UNSUPPORTED` |
| `paymentTerms`, `serviceTerms` | bắt buộc, ≤ 4000 | `REQUIRED`, `TOO_LONG` |
| `paymentPeriods` | số nguyên dương | `REQUIRED`, `NOT_INTEGER`, `MUST_BE_POSITIVE`, `TOO_LARGE` |
| `version` (PUT) | bắt buộc | `REQUIRED` |

Khách hàng `Suspended` hoặc ngoài phạm vi khi **tạo** trả `400` với lỗi theo trường `customerId` (đúng CTR-AC-02), còn khi **sửa** trả `409 CUSTOMER_SUSPENDED` vì hợp đồng đã tồn tại.

## Phạm vi, trạng thái, đồng thời

- Phạm vi như US-01: Admin xem tất cả, người khác chỉ hợp đồng mình phụ trách; ngoài phạm vi = `404`. Admin không có quyền ghi (`403`).
- Chỉ sửa khi `status` là `Draft` hoặc `RevisionRequested`; trạng thái khác `409 CONTRACT_NOT_EDITABLE`. Đợt này chỉ tạo `Draft`; các trạng thái còn lại do workflow US-14/15/05 đặt sau.
- Mọi thao tác ghi khóa hàng khách hàng (`FOR SHARE`) rồi hàng hợp đồng (`FOR UPDATE`); tạm ngưng khách hàng khóa `FOR UPDATE`. Nhờ vậy một lần sửa hợp đồng nằm hẳn trước hoặc hẳn sau lần tạm ngưng.
- Mã `HD-` sinh cùng transaction với hợp đồng; request bị từ chối không làm mất số.

## Audit (`TargetType = "Contract"`, `TargetId` = id hợp đồng)

`CONTRACT_CREATE`, `CONTRACT_UPDATE` (trước/sau). Khi **tạm ngưng khách hàng**, cùng transaction ghi `CONTRACT_ON_HOLD` cho từng hợp đồng chưa `Cancelled`/`Expired`. Khi **kích hoạt lại**, ghi cho từng hợp đồng: `CONTRACT_RESUMED` (còn hạn, chưa `Cancelled`/`Expired`) hoặc `CONTRACT_NOT_ELIGIBLE` với lý do `CONTRACT_CANCELLED`, `CONTRACT_EXPIRED` hoặc `CONTRACT_PAST_END_DATE`. `status` của hợp đồng không bị đổi.

## Chưa làm

Submit/duyệt/từ chối, lịch sử hợp đồng dạng màn hình (US-19), cấu hình thêm đồng tiền qua API (hiện thêm bằng dữ liệu trong bảng `Currencies`), dọn tệp vật lý của tệp đã gỡ (cố ý giữ lại).

## Kiểm thử (chưa chạy)

`tests/backend/HTTTHD.Tests/Customers/`: `ContractInputValidatorTests`, `ContractPostgresTests` (CTR-AC-01…05, 07, 08, 11 ở mức service, gồm đua tạm ngưng với sửa hợp đồng), `ContractApiPostgresTests` (mã HTTP, quyền và các route PDF), `ContractAttachmentTests` (kiểm tra tệp, kho tệp cục bộ, và `ContractAttachmentPostgresTests` cho CTR-AC-05…10: giới hạn 10 tệp khi tải song song, thay/xóa mềm, lỗi kho tệp không để lại metadata, đua với tạm ngưng khách hàng).
