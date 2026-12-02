# T03.3 — Hợp đồng API US quản lý người dùng và phân quyền

**Người phụ trách:** TV3 Dương. **Trạng thái:** Đã đối chiếu route, guard và mã phản hồi với `main` tại `c10980c` ngày 24/11/2026; code API không đổi qua MR !26/!27. Backend PostgreSQL đạt 116/116 ở lượt đó và [pipeline `main` #3107610286](https://gitlab.com/ntuancuong2005/httthd/-/pipelines/3107610286) đạt tại `63b08f59`. Người yêu cầu đã **chốt giữ cả sáu hành vi hiện hành ngày 13/11/2026**; tài liệu đã merge trong MR !26 nhưng vẫn chờ TV3/TV4 rà soát trước khi đóng T03.3. Phần xác thực dựa trên [đề xuất T06](t06-auth-contract-proposal.md). T07, T08, T09.1 và T12.2 đã có code và test; T13 dùng tài liệu này để chốt kỳ vọng ca kiểm thử.

Căn cứ: [quy tắc và tiêu chí nghiệm thu](us-rules-acceptance.md), [ma trận vai trò/quyền](role-permission-matrix.md), [Use Case](use-cases.md).

**Đối chiếu source 24/11:** `AuthEndpoints`, `AccountEndpoints`, `RoleEndpoints`, `AuditEndpoints`, `RequirePermissionFilter`, `AccountAdminService` và `RoleAdminService` cùng khai báo đúng các route, quyền và mã phản hồi bên dưới. Guard route quản lý chạy Origin → phiên → phiên hạn chế → quyền; login/change-password/logout tự kiểm Origin. `GET /api/roles` nhận `ROLE_VIEW` **hoặc** `ROLE_ASSIGN`, còn `GET /api/roles/{id}` và `GET /api/permissions` đòi `ROLE_VIEW`. Hai body thay tập `roles`/`permissions` từ chối thiếu, `null` và phần tử `null` bằng `400 INVALID_INPUT`; `[]` là lệnh thu hồi. Không thấy sai khác hợp đồng ở các điểm này. Nhật ký ca chạy trực tiếp và phần xác nhận còn thiếu ở [sổ bằng chứng](../qa/us20-closeout-2026-11-24.md).

## Quy ước chung

- Tiền tố `/api`, JSON camelCase, xác thực bằng cookie `httthd.session`. Mọi route trong tài liệu này trả `Cache-Control: no-store`.
- Lỗi: `{ "code": string, "message": string }`; lỗi trường thêm `fields`: `{ "<tên trường>": "<mã lỗi trường>" }`. Không trả mật khẩu, hash, token hay định danh nào sai khi xác thực.
- Mọi request ghi (`POST`, `PUT`, v.v.) kiểm tra `Origin` trước phiên và quyền (`403 CSRF_ORIGIN_INVALID`). `GET`/`HEAD` không cần Origin. Frontend dùng `credentials: include` và gửi Origin qua trình duyệt.
- Guard quyền kiểm tra theo thứ tự Origin → phiên → phiên hạn chế → quyền. Quyền và trạng thái khóa đọc từ DB **ở mỗi request**, không lưu trong cookie. Với cookie đã thu hồi do khóa/reset/đổi mật khẩu, request tiếp theo thường là `401 SESSION_INVALID`; `423 ACCOUNT_LOCKED` áp dụng khi guard còn nhận diện được tài khoản đang khóa.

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
| `POST /api/auth/login` body `{identifier,password,rememberSession}` | `200 {kind, displayName, permissions}` + cookie | `400 INVALID_INPUT`, `401 INVALID_CREDENTIALS`, `423 ACCOUNT_LOCKED` |
| `GET /api/auth/session` | `200 {kind, displayName, permissions}` | `401 SESSION_INVALID`, `423 ACCOUNT_LOCKED` |
| `POST /api/auth/change-password` body `{currentPassword,newPassword}` | `204`, thu hồi mọi phiên | `400 INVALID_CURRENT_PASSWORD`/`WEAK_PASSWORD`/`PASSWORD_UNCHANGED` |
| `POST /api/auth/logout` | `204`, luôn xóa cookie, lặp lại an toàn | |

`permissions` là mảng mã quyền hiệu lực hiện tại, sắp xếp theo mã; phiên hạn chế trả mảng rỗng. Frontend dùng mảng này để hiển thị thao tác, còn backend kiểm tra lại quyền từ DB ở từng request.

Cookie `httthd.session` là `HttpOnly`, `SameSite=Lax`, `Path=/api`. Phiên thường không ghi nhớ là cookie phiên với hạn server tuyệt đối 8 giờ; phiên thường ghi nhớ có `Expires`/`Max-Age` và hạn server 7 ngày. Phiên hạn chế luôn là cookie phiên, không ghi nhớ, hạn 30 phút theo cấu hình hiện hành. Đăng xuất chỉ thu hồi cookie hiện tại; đổi/reset mật khẩu và khóa tài khoản thu hồi mọi phiên của tài khoản.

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

Body vai trò hiện hành: tạo `{code,name,description}`; sửa `{name,description}` (không nhận sửa `code`); gán quyền `{permissions:[mã quyền]}`; gán vai trò cho tài khoản `{roles:[mã hoặc id vai trò]}`. Danh sách/chi tiết vai trò có `id,code,name,description,isSystem,permissions,userCount`; danh mục quyền có `code,name,module,requiresContext`. API vai trò trả `403 TARGET_NOT_ALLOWED` khi sửa quyền `ADMIN` hoặc tác động đối tượng Admin; `404 NOT_FOUND` khi vai trò không có. Tạo vai trò trả `201`, sửa trả `200`, gán vai trò/quyền trả `204`.

Hai body gán quyền/gán vai trò bắt buộc có mảng tương ứng; thiếu trường, `null` hoặc phần tử `null` trả `400 INVALID_INPUT` mà không thay đổi dữ liệu hay audit. Mảng rỗng `[]` là yêu cầu thu hồi toàn bộ quyền/vai trò hiện tại của đối tượng được phép thao tác. Cùng một vai trò được tham chiếu bằng cả mã và ID chỉ được gán một lần.

## Sáu quyết định đã chốt, chờ nhóm rà soát đối chiếu

| Quyết định | Hành vi hiện có và đề xuất giữ cho US-20 | Người xác nhận / ngày |
| --- | --- | --- |
| Phiên `restricted` | `Auth:RestrictedMinutes = 30`; cookie phiên dù chọn ghi nhớ. | Người yêu cầu chốt giữ, 13/11/2026; chờ TV3/TV4 rà code |
| Origin và cookie production | Cookie `SameSite=Lax`, `Path=/api`; Origin phải cùng host hoặc nằm trong `Auth:AllowedOrigins`; dev dùng proxy `/api`. URL frontend/API production cụ thể là cấu hình triển khai, cần điền trước demo production. | Người yêu cầu chốt giữ chính sách, 13/11/2026; chờ TV3/TV4 rà cấu hình |
| Tạo tài khoản kèm vai trò | `POST /api/users` tạo tài khoản không vai trò, sau đó `PUT /api/users/{id}/roles` yêu cầu `ROLE_ASSIGN`; hai bước tránh vượt quyền `USER_CREATE`. | Người yêu cầu chốt giữ, 13/11/2026; chờ TV3/TV4 rà code |
| API ngoài US (`D-05`) | API hội thoại/AI là luồng mẫu kỹ thuật, chưa qua guard US; README ghi ranh giới và các phân hệ đó phải được bảo vệ khi đưa vào phạm vi sản phẩm. | Người yêu cầu chốt giữ, 13/11/2026; chờ TV3/TV4 rà ranh giới |
| Định dạng username/email | Username 1–100 ký tự, không khoảng trắng hoặc `@`; email hợp lệ tối đa 254 ký tự, một `@`, không khoảng trắng, không giới hạn domain; giữ validation hiện hành. | Người yêu cầu chốt giữ, 13/11/2026; chờ TV3/TV4 rà code |
| Lý do mở khóa | `reason` tùy chọn, tối đa 500 ký tự nếu có; khóa bắt buộc có lý do. Mở khóa vẫn có actor/time/audit khi không có reason. | Người yêu cầu chốt giữ, 13/11/2026; chờ TV3/TV4 rà code |

Quyết định nghiệp vụ trên đã được người yêu cầu chốt; ghi thêm xác nhận rà soát của TV3/TV4 vào MR/issue #7 trước khi đổi trạng thái task sang hoàn thành. Không dùng việc đã có code làm bằng chứng thay cho review.
