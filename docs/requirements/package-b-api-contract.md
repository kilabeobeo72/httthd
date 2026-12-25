# Gói B - Hợp đồng API

Tất cả route yêu cầu session và quyền tương ứng, lỗi trả dạng `{ code, message, fields }`.

## Bảng giá

| Method | Route | Quyền | Mục đích |
| --- | --- | --- | --- |
| GET | `/api/pricelists?page=1&pageSize=20&search=&contractId=&customerId=&status=` | `PRICELIST_VIEW` | Danh sách có lọc |
| GET | `/api/pricelists/{id}` | `PRICELIST_VIEW` | Chi tiết |
| POST | `/api/pricelists` | `PRICELIST_CREATE` | Tạo Draft |
| PUT | `/api/pricelists/{id}` | `PRICELIST_UPDATE` | Sửa Draft/Revision Requested với `version` |
| POST | `/api/pricelists/{id}/submit` | `PRICELIST_SUBMIT` | Trình qua F1, cần `Idempotency-Key` |
| GET | `/api/pricelists/{id}/approval-history` | `PRICELIST_VIEW` | Lịch sử phê duyệt |

Body giá gồm `customerId?`, `contractId?`, `serviceId?`, `serviceCode`, `serviceName`, `unit`, `unitPrice`, `taxRate`, `effectiveFrom`, `effectiveTo`, `supersedesId?`, `version?`. Số tiền truyền dạng chuỗi decimal invariant.

## Sản lượng

| Method | Route | Quyền | Mục đích |
| --- | --- | --- | --- |
| GET | `/api/volumes?page=1&pageSize=20&contractId=&periodStart=&periodEnd=&status=` | `VOLUME_VIEW` | Danh sách theo hợp đồng/kỳ/trạng thái |
| GET | `/api/volumes/{id}` | `VOLUME_VIEW` | Chi tiết |
| POST | `/api/volumes` | `VOLUME_INPUT` | Tạo Draft |
| PUT | `/api/volumes/{id}` | `VOLUME_INPUT` | Sửa Draft, `version` trong body |
| POST | `/api/volumes/{id}/confirm` | `VOLUME_CONFIRM_SUBMIT` | Xác nhận |
| POST | `/api/volumes/{id}/lock` | `VOLUME_LOCK` | Khóa kỳ |
| POST | `/api/volumes/{id}/reopen` | `VOLUME_UNLOCK` | Mở lại bằng quyền đặc biệt |

Body sản lượng gồm `contractId`, `serviceId?`, `serviceCode`, `serviceName`, `unit`, `quantity`, `periodStart`, `periodEnd`, `sourceDocument?`, `version?`.

## Tra cứu và giao việc

- `GET /api/pricelists/contracts` và `GET /api/pricelists/customers` tìm trong phạm vi chủ hồ sơ. `GET /api/volumes/contracts` chỉ trả các hợp đồng được giao. Cả ba nhận `search` và trả tối đa 50 kết quả.
- `GET /api/volumes/assignments/{contractId}` lấy nhân viên. `PUT` cùng đường dẫn nhận `accountId` và `assigned`. Chủ hợp đồng cần `CONTRACT_UPDATE`.
- `POST /api/volumes/{id}/unconfirm` nhận `version`, yêu cầu `VOLUME_CONFIRM_SUBMIT` và trả bản đã xác nhận về nháp trước khi khóa hoặc lập thanh toán.

## Nguồn cho F6

`GET /api/payments/source` giữ nguyên contract. `BillingPreview.lines[]` lấy `priceVersion`, `volumeRevision`, `quantity`, `unitPrice`, `taxRate` từ `PricingBillingSource` và vẫn qua `BillingSourceValidator`.

