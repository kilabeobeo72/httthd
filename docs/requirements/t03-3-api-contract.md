# T03.3 — Hợp đồng API US quản lý người dùng và phân quyền

**Người phụ trách:** TV3 Dương. **Trạng thái:** Bản đề xuất để TV1, TV4 và TV5 rà soát; chưa phải hợp đồng đã chốt. Phần xác thực dựa trên [đề xuất T06](t06-auth-contract-proposal.md). API tài khoản (T07), vai trò/quyền (T08) và tra cứu audit (T12.2) đã có code; các bên vẫn cần xác nhận hợp đồng trước khi đóng T03.3.

Căn cứ: [quy tắc và tiêu chí nghiệm thu](us-rules-acceptance.md), [ma trận vai trò/quyền](role-permission-matrix.md), [Use Case](use-cases.md).

## Quy ước chung

- Tiền tố `/api`, JSON camelCase, xác thực bằng cookie `httthd.session`. Mọi route trong tài liệu này trả `Cache-Control: no-store`.
- Lỗi: `{ "code": string, "message": string }`; lỗi trường thêm `fields`: `{ "<tên trường>": "<mã lỗi trường>" }`. Không trả mật khẩu, hash, token hay định danh nào sai khi xác thực.
- Request `POST` kiểm tra `Origin` trước mọi việc khác (`403 CSRF_ORIGIN_INVALID`).
- Mỗi request qua guard quyền theo thứ tự: Origin → phiên → quyền. Quyền và trạng thái khóa đọc từ DB **ở mỗi request**, không lưu trong cookie.

| HTTP | `code` | Khi nào |
| --- | --- | --- |
| 400 | `INVALID_INPUT` | Thiếu hoặc sai trường; kèm `fields` |
| 401 | `SESSION_INVALID` | Thiếu, hết hạn hoặc bị thu hồi phiên |
| 403 | `CSRF_ORIGIN_INVALID` | `POST` có Origin không hợp lệ |
| 403 | `SESSION_RESTRICTED` | Phiên hạn chế (đang bắt buộc đổi mật khẩu) gọi API quản lý |
| 403 | `FORBIDDEN` | Đã xác thực nhưng thiếu quyền chức năng |
| 403 | `TARGET_NOT_ALLOWED` | Đối tượng đích là Admin hoặc chính người thao tác |
| 404 | `USER_NOT_FOUND` | Không có tài khoản đích |
| 409 | `DUPLICATE_FIELD` | Trùng tên đăng nhập, email, CCCD hoặc số điện thoại; kèm `fields` |
| 409 | `ACCOUNT_STATE_CONFLICT` | Khóa tài khoản đã khóa hoặc mở khóa tài khoản đang hoạt động |
| 423 | `ACCOUNT_LOCKED` | Tài khoản của người gọi đang bị khóa |

Mã lỗi trường: `REQUIRED`, `INVALID_FORMAT`, `TOO_LONG`, `WEAK_PASSWORD`, `DUPLICATE`.

## Xác thực (T06, đã có code)

| Route | Kết quả | Ghi chú |
| --- | --- | --- |
| `POST /api/auth/login` | `200 {kind, displayName, permissions}` + cookie | `400 INVALID_INPUT`, `401 INVALID_CREDENTIALS`, `423 ACCOUNT_LOCKED` |
| `GET /api/auth/session` | `200 {kind, displayName, permissions}` | `401 SESSION_INVALID`, `423 ACCOUNT_LOCKED` |
| `POST /api/auth/change-password` | `204`, thu hồi mọi phiên | `400 INVALID_CURRENT_PASSWORD`/`WEAK_PASSWORD`/`PASSWORD_UNCHANGED` |
| `POST /api/auth/logout` | `204`, luôn xóa cookie, lặp lại an toàn | |

`permissions` là mảng mã quyền hiệu lực hiện tại, sắp xếp theo mã; phiên hạn chế trả mảng rỗng. Frontend dùng mảng này để hiển thị thao tác, còn backend kiểm tra lại quyền từ DB ở từng request.

## Quản lý tài khoản (T07, đã có code)

| Route | Quyền | Kết quả |
| --- | --- | --- |
| `GET /api/users?page&pageSize&search&status&role` | `USER_VIEW` | `200 {items, page, pageSize, totalCount}` |
| `POST /api/users` | `USER_CREATE` | `201` tài khoản vừa tạo; `400`; `409 DUPLICATE_FIELD` |
| `POST /api/users/{id}/reset-password` body `{newPassword}` | `USER_RESET_PASSWORD` | `204`; `400`; `403 TARGET_NOT_ALLOWED`; `404` |
| `POST /api/users/{id}/lock` body `{reason}` | `USER_LOCK` | `204`; `400` nếu thiếu lý do; `409 ACCOUNT_STATE_CONFLICT` |
| `POST /api/users/{id}/unlock` body `{reason?}` | `USER_LOCK` | `204`; `409 ACCOUNT_STATE_CONFLICT` |

Không có route sửa thông tin tài khoản (`US-ACC-02`, `AC-22`).

**Danh sách.** `page` mặc định 1; `pageSize` mặc định 20, tối đa 100. `search` tìm không phân biệt hoa thường trên tên đăng nhập, email, họ tên, CCCD, số điện thoại; ký tự `%`, `_` được hiểu theo nghĩa đen. `status` là `active` hoặc `locked`; `role` là mã vai trò. Sắp xếp theo ngày tạo giảm dần rồi tên đăng nhập. Mỗi phần tử gồm `id, userName, email, fullName, citizenId, phoneNumber, status ("Active"|"Locked"), requiresPasswordChange, isAdmin, roles[], createdAtUtc`. Danh sách có cả tài khoản Admin (`isAdmin: true`) để xem, nhưng không thao tác được.

**Tạo tài khoản.** Body `{userName, email, fullName, citizenId, phoneNumber, password}`. Quy tắc: tên đăng nhập 1–100 ký tự, không chứa `@` hoặc khoảng trắng; email hợp lệ, tối đa 254 ký tự, mọi tên miền đều được; họ tên tối đa 200 ký tự; CCCD đúng 12 chữ số; số điện thoại đúng 10 chữ số; mật khẩu theo `US-PWD-05`. Tên đăng nhập và email so khớp không phân biệt hoa thường; bốn định danh đều phải duy nhất. Tài khoản mới ở trạng thái `Active` và bắt buộc đổi mật khẩu ở lần đăng nhập đầu. Không có vai trò nào được gán lúc tạo (gán vai trò thuộc T08).

**Reset mật khẩu.** Đặt mật khẩu tạm, bắt buộc đổi ở lần đăng nhập kế tiếp, chuyển `Locked` thành `Active`, thu hồi mọi phiên. Mật khẩu cũ không còn dùng được.

**Khóa / mở khóa.** Khóa bắt buộc có lý do (tối đa 500 ký tự), thu hồi mọi phiên ngay. Mở khóa chỉ cho phép đăng nhập mới, không khôi phục phiên cũ.

**Đối tượng đích.** Từ chối (`403 TARGET_NOT_ALLOWED`) khi tài khoản đích là Admin ban đầu, đang giữ vai trò `ADMIN`, hoặc chính người thao tác (`US-ADMIN-01`, `AC-18`).

**Giao dịch.** Mỗi thao tác ghi dữ liệu, thu hồi phiên và ghi audit trong một giao dịch. Lỗi không để lại thay đổi từng phần (`AC-10`, `AC-21`).

## Nhật ký audit (T12.1)

Đã ghi trong cùng giao dịch của T07 với `Action` là `USER_CREATE`, `USER_RESET_PASSWORD`, `USER_LOCK`, `USER_UNLOCK`; `TargetType = "Account"`; `ActorAccountId` là người thao tác; `BeforeJson`/`AfterJson` chỉ chứa trạng thái và cờ bắt buộc đổi mật khẩu; `Reason` là lý do khóa. Không chứa mật khẩu, hash hay token (`AC-17`). Hai hành động từ T06 (`LOGIN_SUCCEEDED`, `PASSWORD_CHANGED`) vẫn giữ nguyên.

### Tra cứu audit (T12.2, đã có code)

`GET /api/audit?actor&target&action&from&to&page&pageSize`, quyền `AUDIT_VIEW`, chỉ đọc, header `Cache-Control: no-store`.

- `actor`, `target`: GUID tài khoản. `target` khớp `TargetId` hoặc `TargetAccountId`. `action`: mã chính xác, ví dụ `USER_LOCK`. `from`, `to`: ISO 8601, bao gồm hai đầu mút, quy về UTC.
- Các bộ lọc kết hợp bằng AND. `page` mặc định 1 (tối thiểu 1); `pageSize` mặc định 20, giới hạn 1–100.
- Sắp xếp `OccurredAtUtc` giảm dần, rồi `Id` giảm dần.
- 200: `{ items: [{ id, occurredAtUtc, action, actorAccountId, actorUserName, targetType, targetId, targetAccountId, targetUserName, before, after, reason }], page, pageSize, totalCount }`. Bản ghi không có người thao tác (ví dụ `ADMIN_BOOTSTRAPPED`) có `actorUserName = null`.
- 400 `INVALID_INPUT` kèm `fields` (`INVALID_FORMAT`, `TOO_LONG`, `INVALID_RANGE`). 401/403/423 theo guard chung.

## Vai trò và quyền (T08)

| Route | Quyền | Ghi chú |
| --- | --- | --- |
| `GET /api/roles` | `ROLE_VIEW` hoặc `ROLE_ASSIGN` | Kèm danh sách quyền để xem hoặc chọn vai trò khi gán |
| `GET /api/roles/{id}` | `ROLE_VIEW` | Chi tiết và danh sách quyền của vai trò |
| `GET /api/permissions` | `ROLE_VIEW` | Danh mục 35 quyền |
| `POST /api/roles`, `PUT /api/roles/{id}` | `ROLE_MANAGE` | Chỉ sửa tên và mô tả; mã vai trò bất biến |
| `PUT /api/users/{id}/roles` | `ROLE_ASSIGN` | Thay toàn bộ tập vai trò không phải `ADMIN`; từ chối đích là Admin |
| `PUT /api/roles/{id}/permissions` | `PERM_ASSIGN` | Thay tập quyền của vai trò; hiệu lực từ request kế tiếp |

## Điểm cần nhóm chốt

1. **Thời hạn phiên `restricted`:** code đang cấu hình 30 phút (`Auth:RestrictedMinutes`). Cần xác nhận.
2. **Origin và cookie:** origin frontend khi chạy dev và production, và cách chạy cùng site hoặc proxy `/api` vì cookie đang là `SameSite=Lax`.
3. **Tạo tài khoản kèm vai trò:** đề xuất tạo trước, gán vai trò sau bằng `ROLE_ASSIGN`. Nếu muốn một bước thì cần quyết định quyền nào bắt buộc.
4. **Phạm vi API ngoài US cần xác thực** (`D-05`): API hội thoại và AI hiện chưa qua guard.
5. **Quy tắc định dạng do T07 thêm:** tên đăng nhập không chứa khoảng trắng; email chỉ một dấu `@` và không có khoảng trắng. Các quy tắc này chặt hơn ràng buộc DB hiện có.
6. **Lý do khi mở khóa:** đang để tùy chọn.
