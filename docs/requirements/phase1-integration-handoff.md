# Bàn giao giai đoạn đầu gói lõi (F1 · F11 phần ghi · F6 · F12) cho 4 gói A–D

Ngày cập nhật: 23/12/2026. Chủ gói lõi: Nguyễn Tuấn Cường (TV1).

**Bàn giao Gói A ngày 25/12/2026.** Loại hồ sơ `ContractAddendum` và `ContractCancellation` dùng F1. Hợp đồng dùng ngày nghiệp vụ Việt Nam, tính ngày kết thúc trọn ngày và dừng từ ngày hủy đã duyệt. `EffectiveContractTermsService.ReadAsync(contractId, day, ct)` đọc điều khoản, thời hạn, phiên bản và nguồn thay đổi. `ChangeDatesAsync` trả các mốc áp dụng phụ lục và hủy trong kỳ. A phát các sự kiện `ContractActivated`, `ContractExpired`, `ContractCancelled` với ngày áp dụng. Quy tắc hợp nhất giá và chia kỳ vẫn chờ B/F6 xác nhận. Xem [thiết kế F2/F3](f2-f3-contract-lifecycle-design.md).

Tài liệu này tổng hợp các hợp đồng code, sự kiện, quy tắc khóa/giao dịch đã sẵn sàng trên nhánh triển khai để 4 gói **A (Hợp đồng & Phụ lục)**, **B (Bảng giá & Sản lượng)**, **C (Ký điện tử & Phát hành)** và **D (Thông báo & Tra cứu)** làm song song và ghép nối theo kế hoạch 4 gói.

## 1. Tài liệu thiết kế và sơ đồ liên quan

- Thiết kế F1 + nền ghi Audit/Outbox F11: [f1-workflow-audit-design.md](f1-workflow-audit-design.md)
- Thiết kế F6 (Bảng thanh toán & điều chỉnh/hủy): [f6-payments-design.md](f6-payments-design.md)
- Thiết kế F12 (Trợ lý tra cứu tiến độ): [f12-business-assistant-design.md](f12-business-assistant-design.md)
- Sơ đồ UML (PlantUML):
  - Use Case tổng hợp: [f1-f6-f12-use-cases.puml](../uml/f1-f6-f12-use-cases.puml)
  - Class Diagram: [f1-f6-f11-domain-classes.puml](../uml/f1-f6-f11-domain-classes.puml)
  - Sequence F1/F11: [f1-approval-workflow-sequence.puml](../uml/f1-approval-workflow-sequence.puml)
  - Sequence F6: [f6-payment-lifecycle-sequence.puml](../uml/f6-payment-lifecycle-sequence.puml)
  - Sequence F12: [f12-business-assistant-sequence.puml](../uml/f12-business-assistant-sequence.puml)

## 2. Bốn hợp đồng kỹ thuật dùng chung đã sẵn sàng

### 2.1 Tích hợp loại hồ sơ mới vào Workflow F1 (cho gói A, B)

- Interface: `IWorkflowDocumentHandler` trong `src/backend/HTTTHD.Api/Workflow/WorkflowDocumentRegistry.cs`.
- Các loại hồ sơ đã đăng ký: `Contract`, `ContractAddendum`, `ContractCancellation`, `PaymentStatement`, `PaymentAdjustment`, `PaymentCancellation`.
- Khi gói A thêm `ContractAddendum` hoặc gói B thêm `PriceList`:
  1. Seed bản ghi tương ứng vào bảng `WorkflowDocumentTypes` (giữ mã ổn định).
  2. Triển khai `IWorkflowDocumentHandler` (`VisibleAsync`, `LockAsync`, `SnapshotAsync`, `TransitionAsync`) và đăng ký Scoped qua DI (`services.AddScoped<IWorkflowDocumentHandler, ...>()`).
  3. **Không** gọi `SaveChangesAsync()`/commit trong `TransitionAsync` — engine F1 chịu trách nhiệm commit cùng `ApprovalInstance`, `AuditRecord`, `OutboxMessage` và `WorkflowCommand`.
  4. Route trình duyệt mới chỉ cần gọi `WorkflowService.SubmitAsync(actor, documentType, id, idempotencyKey, input, ct)` với header `Idempotency-Key` (UUID) và `documentVersion`.

### 2.2 Cung cấp nguồn tính phí cho Bảng thanh toán F6 (cho gói A, B)

- Interface: `IBillingSource` trong `src/backend/HTTTHD.Api/Payments/BillingSource.cs`.
- Hai phương thức bắt buộc:
  - `ReadAsync(Guid contractId, DateOnly periodStart, DateOnly periodEnd, CancellationToken ct)` trả `BillingSourceSnapshot`.
  - `ReserveAsync(BillingSourceSnapshot snapshot, Guid paymentId, CancellationToken ct)` chạy **trong cùng transaction PostgreSQL** với lệnh tạo bảng thanh toán để giữ chỗ sản lượng đã xác nhận và đánh dấu phiên bản giá đã dùng (nếu có lỗi, toàn bộ lệnh tạo bảng và audit tự rollback).
- Quy tắc kiểm tra nguồn của F6 (`BillingSourceValidator.Validate` + `PaymentService`):
  - Hợp đồng phải đang ở trạng thái `Active` và còn hiệu lực phủ kín `[periodStart, periodEnd]`.
  - `snapshot.ContractVersion` và `snapshot.CurrencyCode` phải khớp bản hợp đồng đang khóa.
  - Mỗi dòng phải có `VolumeConfirmed = true`, `PriceFrom <= ChargeFrom <= ChargeTo <= PriceTo`, `VolumeFrom == ChargeFrom`, `VolumeTo == ChargeTo`, `[ChargeFrom, ChargeTo]` nằm trong `[periodStart, periodEnd]`, không trùng `Line.Id`, `1..200` dòng.
  - `snapshot.Id` ổn định theo tập nguồn đã xác nhận để unique index `(SourceSnapshotId) WHERE Kind = 'Original'` chặn lập trùng.
- Gói B đã bàn giao module `Pricing` gồm `PriceList`, `VolumeEntry`, route `/api/pricelists`, `/api/volumes` và `PricingBillingSource` đăng ký mặc định cho `IBillingSource`. Khi dữ liệu B chưa đủ, F6 trả lỗi cụ thể `PRICELIST_NOT_FOUND` hoặc `VOLUME_NOT_CONFIRMED`. Riêng môi trường `Development`, có thể bật adapter mẫu `DevelopmentSampleBillingSource` bằng `Payments__SampleBillingSource__Enabled=true` để thử nghiệm UI/API; Production không đăng ký adapter mẫu.

### 2.3 Nhận sự kiện bất đồng bộ từ Outbox (cho gói C, D)

- Interface: `IWorkflowEventConsumer` trong `src/backend/HTTTHD.Api/Workflow/WorkflowOutbox.cs`.
- Cơ chế giao của `WorkflowOutboxWorker`:
  - Chỉ claim các event có ít nhất một consumer đã đăng ký qua DI (`FOR UPDATE SKIP LOCKED`, lease 5 phút, timeout xử lý 4 phút, backoff khi lỗi).
  - Giao **ít nhất một lần (at-least-once)** — mọi consumer bắt buộc khử trùng theo cặp `(Consumer.Code, envelope.EventId)` trong cùng transaction nghiệp vụ của mình.
  - Sự kiện chưa có consumer vẫn được lưu bền trong `OutboxMessages` để replay khi gói C/D đăng ký consumer.
- Danh sách `EventType` hiện đang phát (`SchemaVersion = 1`):
  - Workflow F1: `DocumentSubmitted`, `ApprovalStepAssigned`, `ApprovalStepCompleted`, `DocumentApproved`, `DocumentRejected`, `DocumentRevisionRequested`, `ApprovalReassigned`.
  - Thanh toán F6: `PaymentReplaced`, `PaymentCancelled`.
- Các trường chuẩn trong `PayloadJson`: `eventId`, `schemaVersion`, `eventType`, `occurredAtUtc`, `documentType`, `documentId`, `documentCode`, `documentVersion`, `actorId` (riêng F1 có thêm `instanceId`, `ownerAccountId`, `stepId`, `assigneeId`, `stepStatus`, `previousAssigneeId`, `currentStepId`, `currentAssigneeId`, `status`; F6 có thêm `changeId`, `status`).

### 2.4 Ghi nhật ký dùng chung F11 (cho mọi gói) và điểm đọc (cho gói D)

- Ghi: inject `AuditWriter` (`src/backend/HTTTHD.Api/Identity/Audit/AuditWriter.cs`) và gọi `WriteAsync(...)` **trong cùng `AppDbContext` transaction** với nghiệp vụ.
- Các trường truy vết đã mở rộng trên bảng `AuditRecords`: `ActorDisplayName`, `DocumentType`, `DocumentId`, `WorkflowInstanceId`, `CorrelationId`, `SigningSessionId` (nullable để giữ tương thích dữ liệu cũ US-20).
- Đọc: gói D mở rộng API/màn hình tra cứu tổng hợp từ bảng `AuditRecords` theo `DocumentType`, `DocumentId`, `SigningSessionId` và áp kiểm tra phạm vi quyền xem hồ sơ.

## 3. Quy tắc khóa giao dịch chung (tránh deadlock liên module)

Mọi lệnh ghi chạm nhiều bảng phải khóa theo đúng thứ tự cố định:
1. `Customers` (`FOR SHARE`)
2. `Contracts` (`FOR UPDATE`)
3. Hồ sơ con tương ứng (`PaymentStatements` theo thứ tự `Original` trước `Adjustment`/`Cancellation`, hoặc `PriceList`/`Addendum`) (`FOR UPDATE`)
4. `ApprovalInstances` (`FOR UPDATE`)

## 4. Quy tắc đã chốt và 3 điểm liên miền cần nhóm xác nhận

### Đã chốt trong gói lõi
- `Reject` kết thúc lượt duyệt và chuyển hồ sơ sang `Rejected`; `RequestRevision` chuyển sang `RevisionRequested` để người lập sửa và trình lại từ bước đầu (giữ đủ các lượt cũ).
- Cấu hình quy trình và danh sách assignee được snapshot lúc trình duyệt; phiên bản quy trình mới chỉ áp dụng cho lượt trình mới.
- Bảng thanh toán làm tròn `decimal` 2 chữ số theo `MidpointRounding.AwayFromZero` từng dòng (thành tiền -> thuế trên thành tiền đã làm tròn -> tổng), lưu nguyên bản đơn giá/sản lượng nguồn; sau `Approved`/`Signed` chỉ điều chỉnh bằng bảng thay thế hoặc yêu cầu hủy đi qua F1.
- Trợ lý AI F12 chỉ đọc, áp scope từ DB trên từng request, ngân sách tối đa 12.000 ký tự JSON và chặn nguồn bịa ở backend.

### 3 quyết định liên miền cần chốt cùng các gói A, B, C trước Bước 2–3
1. **Ưu tiên Phụ lục (A) và Bảng giá (B):** Khi phụ lục hợp đồng và bảng giá cùng tác động đơn giá trong kỳ tính phí, bên nào ưu tiên và ai là nơi tổng hợp giá cuối để trả qua `IBillingSource`?
2. **Danh mục mã dịch vụ & đơn vị tính chuẩn:** Thống nhất bảng mã dịch vụ (`ServiceCode`), `ServiceId` và `Unit` giữa gói A, gói B và F6 (hiện adapter mẫu Development tạm dùng `CONT_HANDLING` / `container` và `WAREHOUSE_STORAGE` / `ngày`).
3. **Phương án ký điện tử với gói C:** Chốt dùng dịch vụ ký mô phỏng hay tích hợp bên thứ ba, quy ước tập giá trị `SigningStatus` trên `PaymentStatements` (`WaitingToSend` / `Signing` / `Signed` / `Failed` / `Cancelled`), và quy tắc hủy phiên ký khi `PaymentCancellation` được duyệt.

## 5. Phần ngoài code cần tiếp tục phối hợp

- **Figma:** `docs/ui/figma-guidelines.md` hiện mới có thiết kế cho US-20, US-01 và US-03; cần bổ sung khung Figma cho cấu hình workflow, inbox duyệt, bảng thanh toán và trợ lý AI.
- **CI GitLab:** Đang chờ xác minh tài khoản cho hosted runner; tạm thời dùng kết quả kiểm thử cục bộ trên PostgreSQL thực.
- **Provider AI thật (Bước 4):** F12 hiện đã kiểm chứng đầy đủ bằng `IAgentClient` giả lập và UI trạng thái thiếu cấu hình; cần nghiệm thu độ chính xác/độ trễ với provider thật khi có khóa API triển khai.
