# Thiết kế F1 và nền ghi audit F11

Ngày lập 21/12/2026. Chủ gói Nguyễn Tuấn Cường. Theo dõi tại Issue #27.

Chủ gói đã duyệt thiết kế ngày 21/12/2026 và yêu cầu triển khai, push trực tiếp lên main. Kết quả rà soát thiết kế được ghi ở cuối tài liệu.

## 1. Căn cứ và mục tiêu

- `QTKD_DATH.pdf`, đặc biệt CTR-01 đến CTR-04, APR-01 đến APR-07, nhật ký và các tình huống cạnh tranh.
- `QTKD_DATH.xlsm`, sheet `Công việc` và `Phân công`, dùng để đối chiếu nền US20 và trách nhiệm nhóm. Các trạng thái trong bảng được giữ nguyên theo dữ liệu gốc.
- `Danh_gia_US_26_10.xlsx`, US-21 cấu hình loại hồ sơ/quy trình, US-14 trình duyệt/theo dõi, US-15 quyết định ở bước hiện tại.
- `output/binh-chon-4-goi-cong-viec.html`, phần Cường giữ F1, F6, nền ghi audit F11 và AI nghiệp vụ F12.
- Các đặc tả hiện hành `role-permission-matrix.md`, `us03-contract-draft.md`, `us03-api-contract.md`.

Người lập cần gửi hồ sơ và biết hồ sơ đang ở bước nào. Người được giao cần xem đủ nội dung để quyết định đúng thẩm quyền. Quản trị cần cấu hình quy trình theo loại hồ sơ. Các gói khác cần nhận sự kiện và ghi audit theo cùng hợp đồng.

Lượt triển khai đầu tiên bao gồm cấu hình quy trình, trình duyệt hợp đồng, danh sách chờ xử lý, quyết định, tiến độ, audit giao dịch và outbox. F6 tiếp tục sau khi có dữ liệu hợp đồng, bảng giá và sản lượng phù hợp. F12 tiếp tục với dữ liệu nghiệp vụ thực tế và phạm vi truy cập đã xác định.

## 2. Hiện trạng đã kiểm tra

- Backend .NET 10, EF Core và PostgreSQL có tài khoản, vai trò, quyền, khách hàng, hợp đồng và tệp PDF đính kèm. Frontend React có các màn hình tương ứng.
- `ContractService` tạo `Draft`, cho người phụ trách sửa `Draft` hoặc `RevisionRequested`, khóa khách hàng rồi khóa hợp đồng khi ghi. `Version` đang phục vụ kiểm soát cập nhật cạnh tranh.
- `RecordScopeService` hiện lọc người phụ trách hoặc Admin. Tích hợp workflow phải mở phạm vi xem hồ sơ cho người được giao xử lý, bao gồm danh sách, chi tiết và tải tệp.
- `ContractAttachmentService` đã giữ metadata và bản vật lý khi thay/xóa tệp, thông qua `RemovedAtUtc` và `ReplacedByAttachmentId`. Download hiện tại chỉ trả tệp đang hoạt động. Các thao tác tệp dùng khóa hợp đồng nhưng hiện chưa tăng `Contract.Version`.
- `AuditRecord` có actor, target, thời gian, action, JSON trước/sau và reason. Các service hiện ghi audit cùng transaction. `AuditService` đang đọc nhật ký.
- Quyền `WORKFLOW_CONFIG`, `CONTRACT_SUBMIT` và `APPROVAL_ACTION` đã có trong seed. Migration hiện tại kết thúc ở hợp đồng và tệp đính kèm.
- Test hiện có dùng PostgreSQL thực, mỗi request có DbContext riêng. Các test đó cần `HTTTHD_TEST_POSTGRES` và sẽ bị bỏ qua khi thiếu biến môi trường.

## 3. Phương án thực hiện

### Phương án được đề xuất

Thêm module workflow dùng chung trong ứng dụng .NET hiện tại, dùng cùng PostgreSQL và transaction với hồ sơ, audit, outbox. Bộ tích hợp theo loại hồ sơ chịu trách nhiệm kiểm tra điều kiện trình duyệt, khóa hồ sơ và cập nhật trạng thái nghiệp vụ. Đầu tiên hỗ trợ `Contract`.

Đây là lựa chọn kỹ thuật do người triển khai đề xuất. Cách này tận dụng xác thực, quyền, phạm vi dữ liệu và thứ tự khóa hiện có, đồng thời đáp ứng yêu cầu cấu hình nhiều loại hồ sơ.

### Các phương án đã cân nhắc

| Phương án | Đánh đổi |
| --- | --- |
| Gắn toàn bộ bước duyệt vào `ContractService` | Ít thành phần ban đầu, nhưng mỗi phân hệ phải lặp trạng thái, lịch sử và quy tắc cạnh tranh |
| Module dùng chung trong ứng dụng hiện tại | Giữ transaction xuyên hồ sơ, audit và sự kiện, cần ranh giới tích hợp rõ theo loại hồ sơ |
| Dịch vụ workflow tách riêng | Có thể triển khai độc lập, cần xử lý nhất quán phân tán giữa dữ liệu hồ sơ và tiến độ duyệt |

## 4. Quyết định nghiệp vụ

### Chủ gói đã xác nhận

Ngày 21/12/2026, chủ gói chọn tách hai quyết định sau.

- `Reject` kết thúc lượt duyệt và chuyển hồ sơ sang `Rejected`.
- `RequestRevision` kết thúc lượt duyệt với kết quả yêu cầu sửa, chuyển hồ sơ sang `RevisionRequested`. Người lập sửa rồi trình lại từ bước đầu, giữ đầy đủ lượt duyệt cũ.

Theo gói công việc, quy trình và danh sách người xử lý được snapshot khi trình duyệt. Thay đổi cấu hình áp dụng cho lượt trình duyệt mới.

### Đề xuất cần duyệt cùng thiết kế

- Mỗi bước có thứ tự liên tiếp, tên, một vai trò yêu cầu và một tài khoản xử lý cụ thể. Admin chọn cấu hình, hệ thống kiểm tra tài khoản còn hoạt động, thuộc vai trò và có quyền duyệt cùng quyền xem loại hồ sơ.
- Mỗi loại hồ sơ có tối đa một phiên bản quy trình đang được dùng cho lần trình mới. Xuất bản phiên bản mới diễn ra nguyên tử. Phiên bản đã xuất bản được lưu nguyên vẹn.
- Admin quản lý danh mục loại hồ sơ bằng mã ổn định, tên và trạng thái cho phép trình mới. Bộ tích hợp nghiệp vụ được đăng ký trong code. Loại chưa có bộ tích hợp được hiển thị rõ trạng thái và chặn xuất bản quy trình để sử dụng.
- Hợp đồng trình duyệt phải đạt validation US03, khách hàng hoạt động và có nội dung dịch vụ/điều khoản thanh toán đã nhập. Hai phần nội dung này đáp ứng nhánh nội dung của CTR-02. PDF đính kèm được đưa vào snapshot khi có.
- Lượt mới sau `RevisionRequested` lấy phiên bản quy trình đang dùng lúc trình lại. Các bước bắt đầu lại từ đầu.
- Hợp đồng `Rejected` giữ kết quả. Tạo bản sửa đổi sau từ chối thuộc luồng phiên bản hợp đồng do gói A phụ trách.
- Phê duyệt cuối chuyển hợp đồng sang `Approved`. Gói A xử lý hiệu lực và vòng đời tiếp theo.
- Khách hàng bị tạm ngưng sẽ chặn trình mới và các quyết định duyệt trên hồ sơ đang giữ. Hồ sơ vẫn hiển thị tiến độ để xử lý sau khi khách hàng hoạt động lại.
- Nếu người xử lý bị khóa hoặc mất quyền, lượt duyệt giữ nguyên vị trí. Admin có thể đổi người ở bước hiện tại hoặc bước còn chờ, bắt buộc lý do, kiểm tra người thay thế và lưu lịch sử phân công.
- Người được phân công trong lịch sử lượt duyệt được xem hồ sơ và tệp kèm theo khi vẫn có quyền xem loại hồ sơ hiện hành. Thay đổi người xử lý lưu cả người cũ và người mới. Quyền thao tác quyết định chỉ thuộc người xử lý hiện tại.
- Duyệt có thể kèm ý kiến. Từ chối và yêu cầu sửa bắt buộc lý do từ 1 đến 1.000 ký tự sau khi trim.

## 5. Use Case và ma trận quyền

| Use Case | Tác nhân và quyền chức năng | Điều kiện đối tượng | Kết quả |
| --- | --- | --- | --- |
| UC-F1-01 quản lý loại hồ sơ và phiên bản quy trình | Admin có `WORKFLOW_CONFIG` | Bộ tích hợp hỗ trợ, các bước/người xử lý hợp lệ | Lưu nháp hoặc xuất bản phiên bản mới |
| UC-F1-02 trình duyệt | Người lập có `CONTRACT_SUBMIT` | Là người phụ trách, hồ sơ sửa được, nội dung hợp lệ, khách hàng hoạt động | Tạo lượt và bước snapshot, `Submitted` |
| UC-F1-03 xem tiến độ | Có `CONTRACT_VIEW` | Người phụ trách, người được giao trong lịch sử hoặc Admin | Hiển thị mọi lượt, bước, assignee và quyết định |
| UC-F1-04 xem việc cần xử lý | Có `APPROVAL_ACTION` và quyền xem loại hồ sơ | Là assignee của bước hiện tại | Danh sách được lọc trước đếm và phân trang |
| UC-F1-05 phê duyệt | Có `APPROVAL_ACTION` và quyền xem loại hồ sơ | Đúng assignee, vai trò bước còn hiệu lực, lượt đang chạy | Chuyển bước hoặc `Approved` |
| UC-F1-06 từ chối/yêu cầu sửa | Như UC-F1-05 | Có lý do hợp lệ | Kết thúc lượt, `Rejected` hoặc `RevisionRequested` |
| UC-F1-07 đổi người xử lý | Admin có `WORKFLOW_CONFIG` | Bước hiện tại hoặc còn chờ, có lý do, người mới hợp lệ | Cập nhật assignee, giữ dấu vết phân công |
| UC-F1-08 đọc audit quản trị | Có `AUDIT_VIEW` | Theo chính sách US20 hiện tại | Dùng API audit đã có |

Seed hiện tại cấp cấu hình cho Admin và cấp quyền duyệt cho các vai trò nghiệp vụ. Khi thực thi luôn đọc quyền/role hiện tại từ DB. Tài khoản nhiều vai trò dùng hợp quyền. Quyền Admin xem toàn bộ hồ sơ được giữ, thao tác quyết định vẫn kiểm tra assignee, vai trò và quyền chức năng.

## 6. Trạng thái và giao diện

```mermaid
stateDiagram-v2
    Draft --> Submitted: Trình duyệt
    RevisionRequested --> Submitted: Trình lại từ bước đầu
    Submitted --> Submitted: Duyệt bước trung gian
    Submitted --> Approved: Duyệt bước cuối
    Submitted --> Rejected: Từ chối có lý do
    Submitted --> RevisionRequested: Yêu cầu sửa có lý do
```

Màn hình cấu hình cho Admin có danh mục loại hồ sơ, phiên bản nháp, các bước theo thứ tự và lựa chọn vai trò/tài khoản. Màn hình xuất bản hiển thị lỗi theo trường nếu cấu hình thiếu hoặc người xử lý mất quyền.

Chi tiết hợp đồng thêm nút Trình duyệt và phần Tiến độ. Tiến độ hiển thị các lượt, phiên bản quy trình, người trình, bước đã xong, bước đang xử lý, bước còn chờ, người xử lý và ý kiến. Người đang xử lý thấy ba nút Duyệt, Từ chối, Yêu cầu chỉnh sửa. Màn hình Việc cần duyệt mở đúng hồ sơ tương ứng.

```text
Tiến độ hợp đồng HD-2026-000001
Lượt 2 · Quy trình phiên bản 3 · Đang trình duyệt
Pháp chế       Nguyễn Văn A      Đã duyệt
Ban giám đốc   Trần Thị B        Đang xử lý

[Duyệt]  [Từ chối]  [Yêu cầu chỉnh sửa]
Ý kiến hoặc lý do quyết định
```

## 7. Schema đề xuất

| Bảng | Nội dung và ràng buộc chính |
| --- | --- |
| `WorkflowDocumentTypes` | Mã, tên, cho phép trình mới, version cập nhật. Mã duy nhất, ổn định. Backend xác định có bộ tích hợp hỗ trợ |
| `WorkflowDefinitions` | Loại hồ sơ, số phiên bản, trạng thái Draft/Published/Retired, người tạo/xuất bản, thời gian, version cập nhật. Unique loại + số phiên bản, partial unique một Published mỗi loại |
| `WorkflowDefinitionSteps` | DefinitionId, thứ tự, tên, RoleId, AssigneeAccountId. Unique definition + thứ tự, FK role và tài khoản Restrict |
| `ApprovalInstances` | Loại/id hồ sơ, số lượt, definition/version snapshot, chủ hồ sơ lúc trình, người trình, mã/tên hồ sơ snapshot, phiên bản và nội dung hồ sơ snapshot, trạng thái, bước hiện tại, thời gian, version cập nhật. Unique loại/id/số lượt và partial unique một lượt Running mỗi hồ sơ |
| `ApprovalSteps` | InstanceId, thứ tự/tên, RoleId và tên/mã vai trò snapshot, assignee id và tên snapshot, trạng thái, thời gian. Unique instance + thứ tự |
| `ApprovalDecisions` | InstanceId/StepId, actor id và tên snapshot, hành động, ý kiến/lý do, thời gian. Mỗi bước có tối đa một quyết định, ghi append-only |
| `ApprovalAssignments` | StepId, assignee cũ/mới, tên snapshot, actor đổi, lý do, thời gian. Ghi cả phân công ban đầu và các lần đổi, append-only |
| `WorkflowCommands` | ActorId, operation, target id, IdempotencyKey, nội dung request chuẩn hóa, status/JSON phản hồi, thời gian. Unique actor + key. Lưu cùng transaction, giữ để retry truy ra kết quả cũ |
| `OutboxMessages` | EventId, loại, SchemaVersion, OccurredAtUtc, aggregate type/id/version, payload JSON, số lần thử, lịch thử lại, lease tới hạn, processedAt và lỗi gần nhất |

Mọi thời gian dùng UTC. Tên actor, role và hồ sơ được snapshot để lịch sử đọc độc lập dữ liệu hiển thị hiện tại. Nội dung snapshot hợp đồng gồm thông tin nghiệp vụ và metadata tệp đang dùng. Việc sửa và tải tệp hiện tại tuân theo phiên bản hồ sơ được khóa. Việc thay/xóa tệp sau trả sửa cần giữ được bản tệp từng trình để đọc lịch sử, dùng chính sách lưu trữ phiên bản tệp tại mục 10.

Nền audit tái dùng bảng `AuditRecords`, bổ sung trường nullable cho `ActorDisplayName`, `DocumentType`, `DocumentId`, `WorkflowInstanceId`, `CorrelationId` và `SigningSessionId`. Giữ nguyên payload và bản ghi lịch sử US20. Dữ liệu cũ đọc được với giá trị null và cơ chế hiển thị cũ. Writer dùng cùng DbContext với transaction nghiệp vụ. Thông tin định danh hồ sơ và người thao tác nằm trong snapshot audit mới.

Các chỉ mục danh sách cần duyệt dùng assignee + trạng thái và instance + trạng thái. Mã/id hồ sơ đa loại được kiểm tra bởi bộ tích hợp khi ghi. Các FK nội bộ workflow dùng Restrict. Migration chỉ thêm bảng/cột/index và giữ dữ liệu hiện có.

## 8. Hợp đồng API đề xuất

Tất cả route dùng xác thực và permission filter hiện có. Các command nghiệp vụ yêu cầu `Idempotency-Key` và version dự kiến. Idempotency key là UUID do client giữ ổn định trong một lần bấm và retry. Response command có documentVersion, instanceVersion và tiến độ sau thao tác.

| Method và route | Chức năng |
| --- | --- |
| `GET /api/workflow/document-types` | Danh mục cho màn hình cấu hình, kèm trạng thái hỗ trợ |
| `POST /api/workflow/document-types` | Tạo loại hồ sơ cấu hình |
| `PUT /api/workflow/document-types/{code}` | Cập nhật tên/cho phép trình mới với version |
| `GET /api/workflow/definitions?documentType=Contract` | Danh sách phiên bản |
| `POST /api/workflow/definitions` | Tạo nháp và các bước |
| `PUT /api/workflow/definitions/{id}` | Sửa nháp với version |
| `POST /api/workflow/definitions/{id}/publish` | Kiểm tra và xuất bản nguyên tử với version |
| `GET /api/workflow/assignee-options?documentType=Contract&roleId={id}` | Tài khoản đủ điều kiện cho Admin, trả id/tên cần thiết |
| `POST /api/contracts/{id}/submit` | Trình lần đầu hoặc trình lại với documentVersion |
| `GET /api/contracts/{id}/approval-history` | Mọi lượt duyệt và snapshot nội dung/tệp |
| `GET /api/contracts/{id}/approval-history/{instanceId}/attachments/{fileId}` | Tải tệp thuộc snapshot của lượt được phép xem |
| `GET /api/approvals/inbox?page=1&pageSize=20` | Việc của actor ở bước hiện tại |
| `POST /api/approvals/{instanceId}/decisions` | StepId, action, reason/comment, documentVersion và instanceVersion |
| `POST /api/approvals/{instanceId}/assignments` | StepId, assigneeId mới, reason và instanceVersion |

Validation dùng `400 INVALID_INPUT` và `fields` theo convention hiện tại. Thiếu quyền chức năng dùng `403 FORBIDDEN`. Đối tượng ngoài phạm vi xem trả `404`. Xem được hồ sơ nhưng sai người quyết định trả `403`. Sai trạng thái, sai version, bước đã xử lý hoặc key tái dùng với request khác trả `409` cùng mã cụ thể. Các mã gồm `CONCURRENT_UPDATE`, `WORKFLOW_NOT_CONFIGURED`, `WORKFLOW_NOT_RUNNING`, `STEP_ALREADY_COMPLETED`, `ASSIGNEE_UNAVAILABLE`, `CUSTOMER_SUSPENDED`, `IDEMPOTENCY_KEY_REUSED`.

## 9. Transaction, retry và cạnh tranh

1. Xác thực phiên và quyền hiện hành. Chuẩn hóa request. Claim idempotency key trong cùng transaction. Request cùng actor/key đang xử lý được DB chờ và đọc lại sau commit. Retry cùng request trả kết quả đã lưu, vẫn kiểm tra quyền và phạm vi xem hiện hành.
2. Đối với hợp đồng, theo thứ tự khóa khách hàng shared, hợp đồng update, instance update và step update. Mọi command và upload/delete tệp phải dùng thứ tự tương thích. Đổi assignee phải đi qua cùng bộ tích hợp để giữ thứ tự khóa.
3. Trình duyệt khóa phiên bản cấu hình Published để snapshot nhất quán. Xuất bản tuần tự theo loại hồ sơ. Kiểm tra version hợp đồng và các điều kiện hiện hành trước khi tạo lượt.
4. Mọi quyết định kiểm tra lại assignee, role, permission, phiên bản, step hiện tại và trạng thái Running dưới khóa. Duyệt bước trung gian đổi vị trí, duyệt cuối cập nhật hồ sơ Approved. Reject/RequestRevision kết thúc lượt và đánh dấu các bước còn lại không tiếp tục.
5. Lưu thay đổi hồ sơ, tiến độ, quyết định, audit, outbox và kết quả idempotency trong một commit. Thất bại trước commit rollback toàn bộ. Unique constraint là lớp bảo vệ bổ sung cho submit/decision trùng.
6. Các request khác key cùng version chỉ có một thao tác thành công. Request thua nhận `409`, client tải lại tiến độ. Trình lại hồ sơ đang Submitted giữ một lượt Running duy nhất.

Quyền duyệt được đánh giá lại ngay trước cập nhật trong transaction. Thu hồi quyền ảnh hưởng request tiếp theo theo cơ chế US20. Retry không tạo thêm audit, quyết định hoặc event. Bản ghi idempotency chỉ được tạo khi command thành công, các lỗi có thể thử lại bằng cùng key.

## 10. Audit, tệp và hợp đồng sự kiện

Audit mới gồm cấu hình/xuất bản, trình duyệt, duyệt bước, từ chối, yêu cầu sửa và đổi người. Mỗi bản ghi có actor snapshot, UTC, action, target, document/instance liên quan, before/after và reason. Các action dự kiến `WORKFLOW_PUBLISH`, `DOCUMENT_SUBMIT`, `APPROVAL_APPROVE`, `APPROVAL_REJECT`, `APPROVAL_REQUEST_REVISION`, `APPROVAL_REASSIGN`. Writer chỉ thêm bản ghi, API hiện tại tiếp tục đọc được dữ liệu cũ.

Tái dùng cơ chế giữ bản vật lý và metadata tệp đang có. Snapshot lưu danh sách attachment id hiện hành tại lần trình. Endpoint tải bản lịch sử kiểm tra quyền xem hồ sơ, instance cùng hồ sơ và file id thực sự nằm trong snapshot, rồi mới mở bản vật lý kể cả khi đã được thay/xóa khỏi bản hiện tại. Không đưa đường dẫn máy chủ vào response. Tệp từng trình chỉ được thu hồi theo chính sách lưu trữ chung mà nhóm chốt sau. Trong F1, dữ liệu snapshot còn tham chiếu được giữ lại.

Thêm/thay/xóa tệp thành công tăng `Contract.Version` và `UpdatedAtUtc` dưới khóa đang có để submit phát hiện nội dung tệp đổi từ tab khác. Frontend tải lại chi tiết hợp đồng sau thao tác tệp. Response và route tệp đang có tiếp tục phục vụ các caller hiện hành. Kiểm thử hồi quy kiểm tra cả thao tác sửa nội dung hợp đồng ngay sau upload.

Outbox phát các sự kiện `DocumentSubmitted`, `ApprovalStepAssigned`, `ApprovalStepCompleted`, `DocumentApproved`, `DocumentRejected`, `DocumentRevisionRequested`, `ApprovalReassigned`. Envelope có eventId, schemaVersion, occurredAtUtc, documentType/id/code, instanceId, documentVersion và actorId. Payload chứa các id liên quan và assignee cần nhận thông báo. Event hoàn tất cuối có định danh phiên bản hồ sơ để bên ký xác định đúng dữ liệu.

Gói D tiêu thụ thông báo, gói C tiêu thụ trạng thái đủ điều kiện gửi ký. Việc ký có bước kích hoạt và trạng thái riêng theo gói C. Event được lưu bền ngay cả khi chưa có consumer. Worker chỉ claim event có consumer đăng ký, giao ít nhất một lần, dùng lease với `FOR UPDATE SKIP LOCKED`, retry lỗi có backoff và chỉ đánh dấu processed sau khi mọi consumer đã đăng ký hoàn tất. Consumer dùng eventId để khử trùng và lưu xử lý cùng transaction của mình. Event đã xử lý được giữ lại. Gói mới đăng ký consumer cần có kế hoạch replay theo loại và thời điểm bàn giao, dùng cùng cơ chế khử trùng. Lỗi consumer giữ trạng thái Approved đã commit và hiển thị lỗi vận hành qua log/outbox.

Phần bàn giao F1 gồm persistence outbox, worker và hợp đồng nội bộ `IWorkflowEventConsumer` đăng ký qua DI, có mã consumer ổn định, tập event type hỗ trợ và `ConsumeAsync` nhận envelope cùng CancellationToken. Khi một consumer lỗi, worker thử lại lượt giao, mọi consumer phải khử trùng theo cặp consumerCode/eventId. Kiểm thử dùng consumer thử nghiệm để chứng minh giao, retry, worker khởi động lại và xử lý trùng. Consumer nghiệp vụ thông báo và ký điện tử do gói D/C cung cấp khi tích hợp. Trước thời điểm đó các event tương ứng tiếp tục nằm trong outbox. Kết quả nghiệm thu F1 chứng minh giao tới test consumer và độ bền dữ liệu chờ tích hợp. Kiểm thử với dịch vụ thông báo/ký thực tế thuộc mốc tích hợp liên gói.

Worker cho phép giao lại sau khi lease hết hạn và giao song song. Consumer kiểm tra eventId cùng documentVersion để xử lý sự kiện đến trễ hoặc sai thứ tự. Việc thu hồi quyền áp dụng ở request tiếp theo theo US20, trong khi người từng được giao vẫn có quyền đọc lịch sử theo mục 4. Sự kiện hoàn tất/đổi người mang stepId và assigneeId của bước bị tác động, kèm currentStepId/currentAssigneeId để consumer phân biệt tiến độ hiện tại.

## 11. Tiêu chí nghiệm thu

| Mã | Kịch bản và kết quả cần chứng minh |
| --- | --- |
| AC-01 | Admin cấu hình/đổi phiên bản. Lượt đang chạy giữ nguyên bước/assignee snapshot |
| AC-02 | Chặn xuất bản khi bước rỗng, thứ tự sai, role/account thiếu quyền hoặc loại chưa có bộ tích hợp |
| AC-03 | Chủ hồ sơ hợp lệ trình Draft. Lưu đúng phiên bản, nội dung/tệp, actor và bước đầu |
| AC-04 | Chặn người khác trình, hồ sơ sai trạng thái, nội dung thiếu hoặc khách hàng tạm ngưng |
| AC-05 | Danh sách, chi tiết, tệp và tiến độ lọc đúng chủ hồ sơ/Admin/người đã được giao. Quyền bị thu hồi có hiệu lực ở request kế tiếp |
| AC-06 | Chỉ assignee hiện tại có quyền và role hợp lệ mới quyết định. Chặn nhảy bước và duyệt lại |
| AC-07 | Duyệt bước giữa chuyển đúng bước. Duyệt cuối đặt Approved và tạo một event kết quả |
| AC-08 | Reject/RequestRevision thiếu lý do bị chặn. Reject kết thúc. RequestRevision cho sửa và trình lại từ đầu với lượt mới, lịch sử/tệp cũ đọc được |
| AC-09 | Hai submit/decision đồng thời và retry sau mất response tạo đúng một kết quả nghiệp vụ. Key tái dùng cho request khác nhận 409 |
| AC-10 | Admin đổi assignee với lý do. Người mới nhận việc, người cũ mất quyền quyết định và lịch sử phân công còn nguyên |
| AC-11 | Fault trước commit rollback hồ sơ, quyết định, audit và outbox. Consumer lỗi retry độc lập, event trùng không tạo kết quả trùng |
| AC-12 | Migration chạy với DB có dữ liệu US20/US01/US03. Audit cũ, chức năng hợp đồng Draft và attachment hiện tại tiếp tục đọc/ghi đúng |
| AC-13 | UI đi được từ cấu hình đến trình, inbox, quyết định và tiến độ. Các lỗi version/quyền hiển thị rõ và tải lại được trạng thái |

Kiểm chứng bằng test service/API trên PostgreSQL thực cho khóa/transaction/unique/JSON, test UI theo harness đang có và build hai phía. Các test mới tập trung các hồi quy workflow, quyền theo assignment, tệp lịch sử và audit tương thích. CI GitLab cần hosted runner sau khi chủ tài khoản hoàn tất xác minh danh tính.

## 12. Thứ tự bàn giao

1. Chốt thiết kế này cùng chủ gói, tạo kế hoạch triển khai có các phần nhỏ và tiêu chí kiểm chứng.
2. Schema workflow, snapshot, nền audit và outbox, giữ migration dữ liệu cũ.
3. API cấu hình và trình duyệt hợp đồng, tích hợp quyền xem/phiên bản tệp.
4. API quyết định, inbox, đổi assignee, lịch sử và kiểm chứng cạnh tranh.
5. UI đầy đủ cùng kiểm thử hồi quy và bàn giao hợp đồng sự kiện cho gói C/D.
6. Sau F1/F11, tiếp tục thiết kế F6 theo dữ liệu gói A/B. F12 đi sau dữ liệu nghiệp vụ và phạm vi AI được chốt.

Theo chỉ đạo trực tiếp ngày 21/12/2026, lần triển khai này push thẳng lên main sau kiểm thử, bỏ qua các bước Issue/MR tiếp theo. Chủ gói xác nhận mốc mới cho F1, vì bảng US20 gốc dùng lịch tháng 10–11/2026.

## 13. Rà soát thiết kế

Đã thực hiện một lượt rà soát độc lập ngày 21/12/2026. Hai điểm cần làm rõ đã được bổ sung.

- Phiên bản hợp đồng bao gồm thay đổi tập tệp, frontend tải lại sau upload, tệp lịch sử tái dùng cơ chế giữ mềm hiện có.
- Bàn giao F1 bao gồm worker và hợp đồng consumer nội bộ, kiểm chứng bằng test consumer. Consumer nghiệp vụ do gói C/D triển khai ở mốc tích hợp, outbox giữ dữ liệu chờ.

Sau khi cập nhật, người rà soát xác nhận đã đủ thông tin quan trọng để lập kế hoạch. Chủ gói đã duyệt các đề xuất và phạm vi bàn giao.

## 14. Kiểm chứng nền hiện tại

Ngày 21/12/2026 chạy `dotnet test HTTTHD.slnx --no-restore --verbosity quiet` trên source bắt đầu từ main tại commit `d8b31d9`.

- Kết quả 127 passed, 0 failed, 76 skipped, tổng 203 test.
- Môi trường chưa có `HTTTHD_TEST_POSTGRES`, nên các test cần PostgreSQL còn chờ chạy.
- NuGet phát cảnh báo NU1900 khi lấy dữ liệu lỗ hổng từ nuget.org. Lệnh test kết thúc thành công với exit code 0.
- Các kết quả trên là kiểm chứng nền trước triển khai F1. Tài liệu này là phần thay đổi repository của Issue #27.

## 15. Kết quả triển khai F1/F11

Ngày 21/12/2026 đã triển khai migration, module cấu hình và duyệt hợp đồng, lịch sử/snapshot, tải tệp lịch sử, ghi audit trong transaction, idempotency, outbox/worker và các màn hình React tương ứng. Trình duyệt hiển thị thêm `Cấu hình phê duyệt` cho Admin và `Việc cần duyệt` cho người có quyền.

- Backend chạy với PostgreSQL thực, 216/216 test đạt và 0 skipped. Có kiểm chứng nâng cấp từ schema trước workflow giữ hợp đồng/audit, tranh chấp trình/duyệt, retry và phục hồi lease sau khi consumer đã commit.
- Frontend có 103/103 test đạt trên 19 file test. Production build thành công.
- Đã kiểm tra trực tiếp trên trình duyệt với DB thử riêng `httthd_f1_smoke`. Admin xuất bản quy trình, Sales tạo khách hàng/hợp đồng và trình duyệt, Pháp chế mở inbox và duyệt, hợp đồng sang Approved và inbox trở về 0.
- Rà soát độc lập tìm thấy lỗi metadata sự kiện nhận nhầm bước/người và lỗi phân trang khi trang cuối hết hồ sơ. Đã tái hiện bằng test đỏ, sửa và kiểm chứng bộ test đạt.
- Consumer thông báo/ký nghiệp vụ do gói D/C tích hợp. Các sự kiện được giữ bền trong outbox trong thời gian chờ. F6 và F12 tiếp tục theo thứ tự bàn giao ở mục 12.

Hệ thống tự áp dụng migration khi khởi động theo cơ chế đã có trong `Program.cs`. GitLab hosted runner còn phụ thuộc xác minh tài khoản, nên kết quả kiểm thử trên là từ máy phát triển.
