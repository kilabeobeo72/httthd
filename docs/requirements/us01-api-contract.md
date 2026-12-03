# US-01 — Hợp đồng API khách hàng

Trạng thái: **bản thực hiện đầu tiên, chưa build/chạy thử** (xem cuối tài liệu). Cùng quy ước với [T03.3](t03-3-api-contract.md): JSON camelCase, lỗi `{ "code", "message", "fields"? }`, `Cache-Control: no-store`, request ghi cần `Origin` hợp lệ, cookie phiên. Thiết kế: [us01-us03-backend-design.md](us01-us03-backend-design.md).

## Dữ liệu trả về — `CustomerItem`

`id`, `code` (`KH-YYYY-000001`), `name`, `taxCode`, `address?`, `representative?`, `contactEmail?`, `contactPhone?`, `status` (`Active` | `Suspended`), `ownerAccountId`, `ownerUserName`, `createdAtUtc`, `updatedAtUtc`, `version`.

## Route

| Route | Quyền | Thành công | Lỗi |
| --- | --- | --- | --- |
| `GET /api/customers?search&status&page&pageSize` | `CUSTOMER_VIEW` | `200 { items, page, pageSize, totalCount }` (mới nhất trước; `pageSize` tối đa 100, mặc định 20) | `400 INVALID_INPUT` (`status`: `INVALID_VALUE`) |
| `GET /api/customers/{id}` | `CUSTOMER_VIEW` | `200 CustomerItem` (đọc được cả khi `Suspended`) | `404 CUSTOMER_NOT_FOUND` |
| `POST /api/customers` | `CUSTOMER_MANAGE` | `201 CustomerItem`; người tạo là người phụ trách | `400 INVALID_INPUT`, `409 DUPLICATE_FIELD` (`taxCode`) |
| `PUT /api/customers/{id}` | `CUSTOMER_MANAGE` | `200 CustomerItem` (`version` tăng 1; không thay đổi gì thì giữ nguyên) | `400`, `404`, `403 FORBIDDEN`, `409 DUPLICATE_FIELD`, `409 CONCURRENT_UPDATE` |
| `POST /api/customers/{id}/suspend` `{ reason? }` | `CUSTOMER_MANAGE` | `200 CustomerItem` (`Suspended`) | `400` (`reason` ≤ 500), `404`, `403`, `409 STATE_CONFLICT` (đã `Suspended`) |
| `POST /api/customers/{id}/reactivate` `{ reason }` | `CUSTOMER_MANAGE` | `200 CustomerItem` (`Active`) | `400` (`reason` bắt buộc, ≤ 500), `404`, `403`, `409 STATE_CONFLICT` (đã `Active`) |

Mọi route còn có `401 SESSION_INVALID`, `403 SESSION_RESTRICTED`, `403 FORBIDDEN` (thiếu quyền), `403 CSRF_ORIGIN_INVALID`, `423 ACCOUNT_LOCKED` theo guard chung.

## Body tạo / sửa

`name`*, `taxCode`*, `address`, `representative`, `contactEmail`, `contactPhone`. `PUT` thêm `version`* (giá trị lấy từ lần đọc gần nhất) và gửi lại **toàn bộ** các trường; trường tùy chọn bỏ trống thì bị xóa.

| Trường | Quy tắc | Mã lỗi |
| --- | --- | --- |
| `name` | bắt buộc, ≤ 200 | `REQUIRED`, `TOO_LONG` |
| `taxCode` | bắt buộc; **bỏ mọi khoảng trắng** rồi lưu dạng chuỗi (giữ số 0 đầu); duy nhất sau chuẩn hóa; ≤ 50 (giới hạn lưu trữ, không phải quy tắc nghiệp vụ) | `REQUIRED`, `TOO_LONG`, `DUPLICATE` |
| `address` / `representative` | tùy chọn, ≤ 500 / ≤ 200 | `TOO_LONG` |
| `contactEmail` | tùy chọn, ≤ 254, đúng một `@`, không khoảng trắng | `TOO_LONG`, `INVALID_FORMAT` |
| `contactPhone` | tùy chọn, ≤ 30 | `TOO_LONG` |
| `version` (PUT) | bắt buộc | `REQUIRED` |

## Phạm vi và quyền theo hồ sơ

- `ADMIN` (và tài khoản admin khởi tạo) xem tất cả khách hàng; người khác chỉ thấy khách hàng mình phụ trách. Phạm vi áp **trước** tìm kiếm, đếm và phân trang.
- Hồ sơ không tồn tại hoặc ngoài phạm vi đều trả cùng `404 CUSTOMER_NOT_FOUND`.
- Sửa / tạm ngưng / kích hoạt lại chỉ dành cho người phụ trách. Người xem được nhưng không phải chủ (hiện chỉ có thể là Admin, vốn không có `CUSTOMER_MANAGE`) nhận `403 FORBIDDEN`.
- Khách hàng `Suspended` vẫn sửa được thông tin; việc này không kích hoạt lại.

## Tìm kiếm

`search` khớp (không phân biệt hoa/thường) với mã, tên hoặc MST (MST so sau khi bỏ khoảng trắng). `status` là `active` hoặc `suspended`.

## Đồng thời và audit

- Tạo trùng MST đồng thời: chỉ một request thành công; số thứ tự mã của request thua bị hủy cùng transaction nên không bị dùng lại hay bỏ trống.
- Sửa / tạm ngưng / kích hoạt lại khóa hàng khách hàng (`FOR UPDATE`): `PUT` với `version` cũ nhận `409 CONCURRENT_UPDATE`; thao tác trạng thái thứ hai nhận `409 STATE_CONFLICT` và không ghi thêm audit.
- Audit (`TargetType = "Customer"`, `TargetId` = id khách hàng, tra bằng `GET /api/audit?target={id}`): `CUSTOMER_CREATE`, `CUSTOMER_UPDATE` (trước/sau), `CUSTOMER_SUSPEND` (lý do nếu có), `CUSTOMER_REACTIVATE` (kèm lý do). Dữ liệu và audit nằm trong một transaction.

## Chưa làm trong lát này

- Sự kiện tạm dừng/tiếp tục **từng hợp đồng** (`CONTRACT_ON_HOLD` / `CONTRACT_RESUMED` / `CONTRACT_NOT_ELIGIBLE`) và chặn hợp đồng mới: cần module hợp đồng (US-03), sẽ thêm vào cùng transaction của suspend/reactivate (đã có chú thích trong `CustomerService`).
- Đổi người phụ trách, dữ liệu "được giao": chưa có nguồn dữ liệu.

## Kiểm thử (chưa chạy)

`tests/backend/HTTTHD.Tests/Customers/`: `CustomerInputValidatorTests` (thuần) và `CustomerPostgresTests` (cần `HTTTHD_TEST_POSTGRES`) bao phủ CUS-AC-01…05, 08, 09 ở mức service. CUS-AC-06 (401/403 qua HTTP) và CUS-AC-07 (hợp đồng) chưa có test.
