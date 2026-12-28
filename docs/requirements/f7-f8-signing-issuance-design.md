# Thiết kế kỹ thuật Gói C — F7 Ký điện tử & F8 Phát hành, Lưu trữ

Tài liệu đặc tả thiết kế backend, frontend, tích hợp liên phân hệ và kiểm thử cho **Gói C (`US-16`, `US-17` / `F7`, `F8`)**, đối chiếu theo [QTKD_DATH.pdf](./QTKD_DATH.pdf) (mục 4.8–4.10, `CTR-01..07`, `PAY-06..07`, `APR-01..07`), [phase1-integration-handoff.md](./phase1-integration-handoff.md) và [role-permission-matrix.md](./role-permission-matrix.md).

## 1. Phạm vi chức năng

| Phân hệ | User Story | Mục tiêu |
| --- | --- | --- |
| **F7 — Ký điện tử** | `US-16` | Tạo phiên ký điện tử `KS-YYYY-000001` cho hồ sơ đã duyệt (`Contract`, `ContractAddendum`, `PaymentStatement`, `PaymentAdjustment`), gửi bất đồng bộ qua Outbox, theo dõi trạng thái `WaitingToSend -> Signing -> Signed / Failed / Cancelled`, hỗ trợ `Retry` và `Cancel`, xử lý webhook xác thực HMAC-SHA256 và giả lập callback ở môi trường dev. |
| **F8 — Phát hành & Lưu trữ** | `US-17` | Chỉ cho phép phát hành khi phiên ký ở trạng thái `Signed`. Cấp số phát hành duy nhất `PH-YYYY-000001`, đóng gói bản PDF chính thức lưu trữ cục bộ (`ArchiveStorageKey`) kèm mã kiểm tra toàn vẹn `ArtifactSha256`, phát sự kiện `DocumentIssued` và ghi nhận `AuditRecords`. Hỗ trợ tải về và xem trước PDF chính thức. |

## 2. Quy tắc nghiệp vụ & Bất biến

1. **Chặn phát hành trước khi ký (`APR-07`)**: `POST /api/issuances` kiểm tra `SigningSession.Status == Signed` và hồ sơ chưa có `DocumentIssuance`. Nếu chưa ký hoàn tất, hệ thống từ chối phát hành (`409 SIGNING_NOT_COMPLETED` / `SIGNING_NOT_SIGNED`).
2. **Đơn nhất phiên ký mở / đã ký**: Chỉ mục lọc duy nhất trên `(DocumentType, DocumentId)` với `Status IN ('WaitingToSend', 'Signing', 'Signed')` bảo đảm mỗi hồ sơ chỉ có tối đa 1 phiên đang hoạt động hoặc đã ký hoàn tất; chỉ được `Retry` (hoặc tạo lại) khi phiên trước chuyển sang `Failed` hoặc `Cancelled`.
3. **Thứ tự khóa bi quan chuẩn liên phân hệ**: `Customers` (`FOR SHARE`) -> `Contracts` (`FOR UPDATE`) -> hồ sơ con (`ContractAddendum` / `PaymentStatement`) (`FOR UPDATE`) -> `SigningSessions` (`FOR UPDATE`), tránh deadlock với Core, Gói A và Gói B.
4. **Cách ly lỗi nhà cung cấp & Outbox (`APR-07`)**:
   - Lệnh `POST /api/signing-sessions` và `POST /api/signing-sessions/{id}/retry` lưu trạng thái `WaitingToSend` cùng `SigningRequested` trong `OutboxMessages`.
   - `SigningOutboxConsumer` (`signing-dispatch`) gọi `IESignProvider.DispatchAsync(...)` ngoài giao dịch tạo phiên ban đầu. Nếu nhà cung cấp gặp lỗi mạng/tạm thời (`HttpRequestException`, mô phỏng qua `+transient-error`), bản ghi phê duyệt gốc vẫn nguyên vẹn và Outbox tự động backoff để gửi lại. Nếu nhà cung cấp từ chối nghiệp vụ (`+fail-dispatch`), phiên chuyển sang `Failed` kèm `FailureReason` để người dùng sửa thông tin và `Retry`.
5. **Chống trùng lặp Webhook & Idempotency**:
   - Các lệnh ghi (`POST /api/signing-sessions`, `/retry`, `/cancel`, `/api/issuances`) dùng `IdempotentCommandExecutor` với header `Idempotency-Key`.
   - Webhook `POST /api/signing/webhook` xác thực chữ ký header `X-ESign-Signature` (HMAC-SHA256 của raw JSON body) và chống phát lại qua bảng `SigningCallbackReceipts` (`UNIQUE (ProviderCode, CallbackEventId)`).
6. **Đồng bộ hủy hồ sơ từ Gói A / F6**: Khi `Contract` chuyển `Cancelled` (`ContractLifecycleService`) hoặc `PaymentCancellation` được duyệt (`PaymentCancellationWorkflowDocument`), `SigningDocumentStore.CancelOpenSessionsForDocumentAsync(...)` tự động hủy các phiên `WaitingToSend`/`Signing` đang mở mà vẫn bảo toàn trạng thái `Signed` và bản gốc đã phát hành (`PAY-06`).
7. **Phân quyền & Phạm vi dữ liệu**:
   - Xem phiên ký / bản phát hành: yêu cầu một trong các quyền `CONTRACT_VIEW`, `PAYMENT_VIEW`, `ESIGN_REQUEST` kết hợp kiểm tra phạm vi hồ sơ (`SigningDocumentStore`).
   - Tạo phiên, gửi lại, hủy phiên, giả lập callback và phát hành: yêu cầu quyền `ESIGN_REQUEST` (`ACCOUNTING`, `BOD`).

## 3. Mô hình dữ liệu chính (`Signing/`)

- **`SigningSessions`**: `Id`, `Code` (`KS-YYYY-000001`), `DocumentType`, `DocumentId`, `DocumentCode`, `DocumentVersion`, `OwnerAccountId`, `RequestedById`, `SignerName`, `SignerEmail`, `ProviderCode` (`MockESign`), `ExternalTransactionId`, `SigningUrl`, `Status` (`WaitingToSend`, `Signing`, `Signed`, `Failed`, `Cancelled`), `FailureReason`, `CancelReason`, `PayloadFileName`, `PayloadSha256`, `PayloadStorageKey`, `SignedArtifactHash`, `AttemptCount`, `Version` (concurrency token).
- **`SigningCallbackReceipts`**: `Id`, `SessionId`, `ProviderCode`, `CallbackEventId`, `Outcome`, `ReceivedAtUtc`.
- **`DocumentIssuances`**: `Id`, `IssuanceNumber` (`PH-YYYY-000001`), `DocumentType`, `DocumentId` (`UNIQUE`), `DocumentCode`, `DocumentVersion`, `OwnerAccountId`, `SigningSessionId` (`UNIQUE`), `IssuedById`, `IssuedAtUtc`, `ArtifactFileName`, `ArtifactContentType` (`application/pdf`), `ArtifactSizeBytes`, `ArtifactSha256`, `ArchiveStorageKey`, `Notes`, `Version`.

## 4. Hợp đồng API

| Method | Route | Quyền | Mục đích |
| --- | --- | --- | --- |
| `GET` | `/api/signing-sessions/eligible` | `CONTRACT_VIEW` \| `PAYMENT_VIEW` \| `ESIGN_REQUEST` | Danh sách hồ sơ đủ điều kiện ký (đã duyệt, kèm trạng thái ký/phát hành gần nhất) |
| `GET` | `/api/signing-sessions` | `CONTRACT_VIEW` \| `PAYMENT_VIEW` \| `ESIGN_REQUEST` | Danh sách phiên ký có phân trang & lọc |
| `GET` | `/api/signing-sessions/{id}` | `CONTRACT_VIEW` \| `PAYMENT_VIEW` \| `ESIGN_REQUEST` | Chi tiết phiên ký |
| `POST` | `/api/signing-sessions` | `ESIGN_REQUEST` | Tạo yêu cầu ký mới (`Idempotency-Key`) -> `201 Created` (`WaitingToSend`) |
| `POST` | `/api/signing-sessions/{id}/dispatch` | `ESIGN_REQUEST` | Đẩy thủ công phiên `WaitingToSend` qua nhà cung cấp |
| `POST` | `/api/signing-sessions/{id}/retry` | `ESIGN_REQUEST` | Gửi lại phiên `Failed` (`Idempotency-Key`, tăng `AttemptCount`) |
| `POST` | `/api/signing-sessions/{id}/cancel` | `ESIGN_REQUEST` | Hủy phiên `WaitingToSend` hoặc `Signing` kèm `reason` (`Idempotency-Key`) |
| `POST` | `/api/signing-sessions/{id}/simulate-callback` | `ESIGN_REQUEST` | Giả lập callback `Signed` / `Failed` / `Cancelled` từ `MockESign` |
| `POST` | `/api/signing/webhook` | HMAC `X-ESign-Signature` | Webhook machine-to-machine nhận kết quả ký từ nhà cung cấp |
| `GET` | `/api/issuances` | `CONTRACT_VIEW` \| `PAYMENT_VIEW` \| `ESIGN_REQUEST` | Danh sách tài liệu đã phát hành |
| `GET` | `/api/issuances/{id}` | `CONTRACT_VIEW` \| `PAYMENT_VIEW` \| `ESIGN_REQUEST` | Chi tiết bản phát hành |
| `POST` | `/api/issuances` | `ESIGN_REQUEST` | Phát hành chính thức từ phiên `Signed` (`Idempotency-Key`) -> `201 Created` |
| `GET` | `/api/issuances/{id}/download?preview=true\|false` | `CONTRACT_VIEW` \| `PAYMENT_VIEW` \| `ESIGN_REQUEST` | Tải xuống hoặc xem trước bản PDF lưu trữ (`Cache-Control: no-store`) |

## 5. Giao diện Frontend (`features/signing/`)

- **`SigningManagement.tsx`**: Không gian làm việc **Ký & phát hành** gồm 3 phần: Hồ sơ sẵn sàng ký/phát hành, Phiên ký điện tử (`KS-...`), và Kho lưu trữ & phát hành (`PH-...`, tải/xem trước PDF).
- **`DocumentSigningPanel.tsx`**: Thành phần nhúng trực tiếp trong chi tiết `Contract`, `ContractAddendum`, `PaymentStatement` (và bản điều chỉnh), tự động đồng bộ trạng thái ký, thao tác Retry/Cancel/Giả lập kết quả ký, phát hành và xem/tải PDF chính thức.

## 6. Kiểm thử tự động

- **Backend**: `tests/backend/HTTTHD.Tests/Signing/SigningUnitTests.cs` và `SigningApiPostgresTests.cs` kiểm chứng PDF builder + SHA-256, `MockESignProvider` (normal, `+fail-dispatch`, `+transient-error`, HMAC signature), vòng đời E2E có Outbox failure/retry, idempotency, hủy tự động khi hủy hợp đồng/thanh toán và chặn phát hành khi chưa ký.
- **Frontend**: `src/frontend/src/features/signing/SigningManagement.test.tsx` kiểm chứng hiển thị workspace, tạo phiên ký, giả lập thất bại/gửi lại/ký xong, phát hành `PH-...` và ràng buộc phân quyền.
