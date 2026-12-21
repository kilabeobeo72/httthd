# F6 — Bảng thanh toán và xử lý sai sót

Ngày 21/12/2026. Phạm vi của Cường theo tài liệu phân chia gói công việc. Chủ gói đã duyệt người phụ trách hợp đồng kèm quyền PAYMENT_CREATE, chính sách kỳ/thuế/làm tròn và mô hình điều chỉnh/hủy. Thay đổi được thực hiện trong repository và giữ ở máy phát triển theo chỉ đạo mới nhất.

## Nguồn và hiện trạng

- `QTKD_DATH.pdf`, mục 4.6, PAY-01 đến PAY-07, APR-01 đến APR-07 và các ràng buộc giao dịch.
- `QTKD_DATH.xlsm`, sheet `Công việc` và `Phân công`, đối chiếu nền US20 và trách nhiệm chung.
- `Danh_gia_US_26_10.xlsx`, US-11 lập/tính bảng thanh toán, US-12 đối soát trước trình, US-13 xử lý sai sót sau duyệt/ký.
- `output/binh-chon-4-goi-cong-viec.html`, yêu cầu làm phép tính với hợp đồng mẫu trước, sau đó nối nguồn gói A/B.
- `role-permission-matrix.md`, WS2 và các quyền `PAYMENT_*`.

Source hiện có hợp đồng Draft và workflow F1, lưu audit/outbox chung. Các module bảng giá, sản lượng, hiệu lực phụ lục và ký điện tử do các gói khác phụ trách đang chờ bàn giao. F6 cần có hợp đồng dữ liệu nguồn ổn định cùng dữ liệu kiểm thử mẫu để chứng minh phép tính và quy trình.

## Mục tiêu và phạm vi

Kế toán lập bảng thanh toán theo hợp đồng và kỳ tính phí, kiểm tra từng dịch vụ, đơn giá, sản lượng, thuế và tổng. Người phụ trách đối soát trước khi trình F1. Sau Approved/Signed, xử lý sai sót bằng hồ sơ mới có liên kết và lịch sử.

Bàn giao gồm bộ tính tiền decimal, lưu snapshot nguồn/đơn giá, schema và API bảng thanh toán, điều chỉnh/hủy, tích hợp F1, audit/outbox, UI và test. Các bộ đọc giá/sản lượng thực tế nối qua hợp đồng tích hợp của gói A/B. Ký, phát hành và thông báo sử dụng sự kiện chung với gói C/D.

## Phương án thực hiện

Tiếp tục modular monolith .NET/PostgreSQL/React hiện tại. Module thanh toán có bộ đọc nguồn qua interface, bộ tính tiền thuần và service giao dịch. Workflow dùng bộ tích hợp hồ sơ theo loại để hỗ trợ Contract, PaymentStatement, PaymentAdjustment và PaymentCancellation.

| Phương án đã cân nhắc | Đánh đổi |
| --- | --- |
| Nhận đơn giá và sản lượng tự do từ client | Dễ làm màn hình, cần cơ chế xác nhận nguồn để đáp ứng PAY-01/02/03 |
| Đọc snapshot từ nguồn nghiệp vụ qua interface | Giữ tham chiếu phiên bản và nguồn đối soát, triển khai/kiểm thử bằng adapter mẫu trước khi nối A/B |
| Gọi dịch vụ thanh toán tách riêng | Cần phối hợp transaction phân tán cho hồ sơ, workflow và audit |

Người triển khai đề xuất phương án interface nguồn trong ứng dụng hiện tại.

## Quyết định cần chủ gói chốt

### Người được lập bảng thanh toán đã chốt

Chủ gói chọn ngày 21/12/2026 dùng người phụ trách hợp đồng, kèm quyền `PAYMENT_CREATE`. Tài khoản có thể mang cả vai trò Sales và Kế toán. Các thao tác sửa/trình/điều chỉnh vẫn kiểm tra quyền tương ứng và người phụ trách hồ sơ.

- Dùng người phụ trách hợp đồng, kèm quyền `PAYMENT_CREATE`. Hệ thống đã hỗ trợ tài khoản có nhiều vai trò.

### Chính sách kỳ, tính tiền và xử lý sai sót đã được duyệt

- Kỳ là khoảng ngày bắt đầu/kết thúc, hai đầu đều được tính. Dữ liệu nguồn xác nhận đầy đủ sản lượng trong khoảng, đơn vị dịch vụ và phiên bản giá áp dụng. Snapshot nguồn có định danh ổn định, dùng để nhận diện một tập dữ liệu tính phí đã xác nhận.
- Thuế suất lấy theo từng dòng nguồn, lưu snapshot và kiểm tra từ 0 đến 100 phần trăm. Mức thuế cụ thể thuộc dữ liệu giá/dịch vụ đã chốt của nhóm.
- Chính sách làm tròn đi cùng snapshot nguồn và được lưu với bảng thanh toán. Đề xuất mặc định hai chữ số thập phân, midpoint ra xa số 0. Thành tiền được làm tròn mỗi dòng, thuế tính trên thành tiền đã làm tròn rồi làm tròn mỗi dòng. Tổng bằng tổng các dòng đã làm tròn.
- Trước trình duyệt, cho đối chiếu và sửa sản lượng tính phí hoặc đơn giá áp dụng với lý do bắt buộc. Giữ riêng đơn giá/sản lượng nguồn ban đầu và giá trị sau đối soát. Thay đổi nội dung làm mất xác nhận đối soát cũ.
- Lần trình duyệt phải có xác nhận đối soát khớp phiên bản hiện tại, đầy đủ dịch vụ bắt buộc và tổng tiền từ 0 trở lên.
- Hồ sơ điều chỉnh là bảng thay thế đầy đủ có liên kết bản gốc và lý do. Sau khi được duyệt, bản mới được xác định là bản thay thế. Các giá trị tài chính, tệp, lịch sử và kết quả ký cũ được giữ nguyên trên bản gốc.
- Điều chỉnh lần sau tham chiếu bảng đang có hiệu lực trong chuỗi thay thế. Bản điều chỉnh bắt đầu từ snapshot đã lưu của bảng đó, giữ riêng dữ liệu nguồn và giá trị hiệu chỉnh có lý do. Kỳ nghiệp vụ lịch sử được giữ nguyên, việc hợp đồng đã hết hạn ở thời điểm xử lý sai sót được xét theo dữ liệu hiệu lực của kỳ gốc.
- Yêu cầu hủy là hồ sơ riêng có lý do và đi qua F1. Khi được duyệt mới đánh dấu bảng gốc Cancelled, ghi audit và phát sự kiện. Gói C xử lý tương tác với phiên ký khi tích hợp.
- Reject kết thúc lượt. RequestRevision cho sửa và trình lại từ bước đầu theo quy tắc F1 đã duyệt.

## Use Case và quyền

| Use Case | Quyền | Kiểm tra đối tượng và trạng thái |
| --- | --- | --- |
| UC-F6-01 xem danh sách/chi tiết/nguồn | `PAYMENT_VIEW` | Chủ phụ trách, người được giao duyệt trong lịch sử hoặc Admin |
| UC-F6-02 lập và tính bảng | `PAYMENT_CREATE` | Đúng người phụ trách được chốt, khách hàng hoạt động, hợp đồng còn hiệu lực, nguồn đủ điều kiện |
| UC-F6-03 đối chiếu và sửa trước trình | `PAYMENT_UPDATE` | Phụ trách bảng, Draft/RevisionRequested, có version và lý do |
| UC-F6-04 xác nhận đối soát | `PAYMENT_UPDATE` | Phụ trách, lưu người/thời điểm và phiên bản được xác nhận |
| UC-F6-05 trình duyệt | `PAYMENT_SUBMIT` | Đúng phụ trách, dữ liệu và đối soát hợp lệ, có quy trình Published |
| UC-F6-06 quyết định | `APPROVAL_ACTION` cùng `PAYMENT_VIEW` | Đúng assignee và role của bước hiện tại |
| UC-F6-07 tạo điều chỉnh/yêu cầu hủy | `PAYMENT_ADJUST` | Phụ trách, bản gốc Approved/Signed, có lý do và còn hiệu lực |

Admin cấu hình quy trình bằng `WORKFLOW_CONFIG`, giữ cơ chế đọc quyền hiện hành của US20. Việc xem bảng thanh toán thực hiện bằng phạm vi riêng cho hồ sơ này.

## Hợp đồng dữ liệu với gói A/B

`IBillingSource` cung cấp một snapshot nhất quán cho hợp đồng/kỳ. Snapshot có mã và phiên bản hợp đồng/điều khoản, currency, thời gian hiệu lực, kỳ, chính sách tiền tệ và danh sách dòng. Mỗi dòng có serviceId/code/name/unit, required, priceVersionId/version/effective range, volumeConfirmationId/version/period, quantity, unitPrice và taxRate.

Module nguồn xác nhận hợp đồng/điều khoản còn hiệu lực trong kỳ, giá đúng phiên bản và sản lượng đã đối soát. Dòng tách theo phiên bản giá hoặc khoảng hiệu lực nếu giá đổi trong kỳ. F6 kiểm tra lại cấu trúc, khoảng thời gian và trạng thái xác nhận trước ghi.

Giao diện đánh dấu phiên bản giá đã sử dụng phải phối hợp cùng transaction khi các module dùng chung DB. Gói A/B bàn giao adapter theo hợp đồng này, kèm test source revision và chống dùng sản lượng sai kỳ. Trong thời gian chờ, fixture kiểm thử cung cấp snapshot mẫu. Ứng dụng trả lỗi nguồn chưa sẵn sàng khi thiếu adapter nghiệp vụ.

## Dữ liệu và giao dịch

- `PaymentStatements` giữ mã, contract/customer/currency, owner, kỳ, loại Original/Adjustment, originalId, sourceSnapshot, rounding policy, tổng net/tax/gross, trạng thái, version, người lập/cập nhật và xác nhận đối soát.
- `PaymentStatementLines` giữ thứ tự/dịch vụ/đơn vị, required, giá/sản lượng/thuế nguồn snapshot, giá trị đối soát, thành tiền/thuế/tổng và lý do chỉnh sửa.
- `PaymentCancellationRequests` giữ originalId, reason, owner, trạng thái và version.
- Số lượng/đơn giá/tiền dùng decimal ở backend và numeric ở PostgreSQL. API truyền giá trị decimal dưới dạng chuỗi để client giữ nguyên độ chính xác.
- Unique snapshot nguồn cho bảng gốc để tránh lập trùng cùng một tập sản lượng/giá đã xác nhận. Một yêu cầu điều chỉnh/hủy đang chạy trên cùng bản gốc được giữ bằng OpenChangeId dưới khóa. Đầu vào và phép nhân vượt giới hạn trả validation error.
- Ghi bảng, nguồn snapshot/usage, audit, outbox và kết quả idempotency cùng transaction. Khóa theo khách hàng, hợp đồng, bảng gốc/bảng liên quan theo thứ tự ổn định, rồi workflow instance.
- Hợp đồng API giữ version, `Idempotency-Key` và lỗi 400/403/404/409 theo convention F1. Các thao tác quyết định tiếp tục dùng F1.

## API và UI dự kiến

| Route | Chức năng |
| --- | --- |
| `GET /api/payments` và `GET /api/payments/{id}` | Danh sách/chi tiết có phân trang và phạm vi |
| `GET /api/payments/source?contractId=...&periodStart=...&periodEnd=...` | Xem nguồn đủ điều kiện trước lập |
| `POST /api/payments` | Lập từ nguồn xác nhận |
| `PUT /api/payments/{id}/lines` | Đối soát có kiểm soát, version và lý do |
| `POST /api/payments/{id}/reconcile` | Xác nhận đối soát phiên bản hiện tại |
| `POST /api/payments/{id}/submit` | Trình vào F1 |
| `POST /api/payments/{id}/adjustments` | Tạo bảng thay thế |
| `POST /api/payments/{id}/cancellations` | Tạo yêu cầu hủy để trình F1 |
| `GET /api/payments/{id}/approval-history` | Tiến độ và lịch sử |

UI có danh sách bảng thanh toán, chọn hợp đồng/kỳ, chi tiết dòng nguồn và dòng sau đối soát, tổng tiền, xác nhận đối soát, trình duyệt, lịch sử và các hồ sơ điều chỉnh/hủy liên quan. Tất cả số tiền hiển thị theo currency và chính sách làm tròn đã lưu.

## Tiêu chí nghiệm thu

| Mã | Kết quả cần chứng minh |
| --- | --- |
| F6-AC-01 | Chặn nguồn hợp đồng hết hiệu lực, giá sai khoảng và sản lượng thiếu xác nhận/sai kỳ |
| F6-AC-02 | Kết quả decimal chính xác, đúng thứ tự làm tròn và tổng bằng tổng dòng, xử lý overflow |
| F6-AC-03 | Giá/nguồn snapshot giữ nguyên khi dữ liệu upstream đổi phiên bản |
| F6-AC-04 | Đổi dòng bắt buộc lý do, lưu trước/sau, tăng version và mất xác nhận đối soát cũ |
| F6-AC-05 | Chặn submit thiếu dịch vụ bắt buộc, tổng âm hoặc đối soát không khớp version |
| F6-AC-06 | Đúng phụ trách/quyền mới lập, sửa, trình. Reviewer xem và quyết định theo F1 |
| F6-AC-07 | Approved/Signed giữ số tiền cũ, bảng thay thế hoặc hủy chỉ có hiệu lực sau duyệt |
| F6-AC-08 | Request trùng/cạnh tranh tạo một kết quả, audit/outbox nhất quán và rollback được |
| F6-AC-09 | UI đi được từ dữ liệu nguồn mẫu qua lập, đối soát, trình, quyết định và xem lịch sử |
| F6-AC-10 | Test hợp đồng và workflow F1 hiện có tiếp tục đạt sau tổng quát hóa bộ tích hợp hồ sơ |
| F6-AC-11 | Chỉ hồ sơ Approved mới đủ điều kiện gửi ký, trạng thái ký thành công/thất bại/hủy được giữ riêng và thể hiện rõ khi nối gói C |

## Rà soát thiết kế

Đã rà soát độc lập ngày 21/12/2026. Các quyết định cần chủ gói xác nhận gồm người phụ trách thanh toán, chính sách kỳ/làm tròn và mô hình điều chỉnh/hủy. Hợp đồng adapter nguồn và bộ tính tiền có thể kiểm chứng bằng fixture mẫu. Nghiệm thu nguồn giá/sản lượng, hiệu lực phụ lục và trạng thái ký thực tế thực hiện khi tích hợp các gói liên quan.

Điểm ghép workflow được tách thành `IWorkflowDocumentHandler` và `WorkflowDocumentRegistry`. Bộ tích hợp hồ sơ chịu trách nhiệm scope, khóa, validation/snapshot và chuyển trạng thái trong transaction của workflow. Mọi loại hồ sơ dùng chung cấu hình, assignee, lịch sử, audit, event và command idempotency. Contract giữ tên thao tác idempotency đã lưu để các retry sau nâng cấp còn đọc được kết quả cũ.

## Thứ tự triển khai

1. Chốt người phụ trách và các đề xuất nghiệp vụ, lập kế hoạch chi tiết.
2. Bộ tính tiền và hợp đồng nguồn với fixture mẫu.
3. Schema/service/API, phạm vi truy cập, audit và hồ sơ điều chỉnh/hủy.
4. Bộ tích hợp F1 cho các loại hồ sơ thanh toán, bảo toàn hành vi hợp đồng hiện có.
5. UI và test đầy đủ với nguồn mẫu, bàn giao adapter cho A/B và event cho C/D.
6. F12 truy vấn các hồ sơ và tiến độ được phép xem sau khi F6 ổn định.

## Phần đã triển khai trong repository

- `src/backend/HTTTHD.Api/Payments/` gồm hợp đồng nguồn, calculator, model/schema, DTO, phạm vi hồ sơ, lệnh nghiệp vụ, endpoint và bộ tích hợp workflow.
- `src/backend/HTTTHD.Api/Common/IdempotentCommandExecutor.cs` dùng chung giao dịch và kết quả retry với F1. `WorkflowService.cs`, `WorkflowDocumentRegistry.cs` và `ContractWorkflowDocument.cs` truyền người thực hiện vào chuyển trạng thái để ghi lịch sử liên hồ sơ.
- `Data/AppDbContext.cs`, migration `20261221115234_PaymentStatements.cs`, file Designer và model snapshot bổ sung ba bảng thanh toán. Migration giữ tên, trạng thái bật/tắt và version của loại hồ sơ đã cấu hình. Khi rollback module, cấu hình workflow chung được giữ lại.
- `Program.cs` đăng ký dịch vụ và route. `src/frontend/src/features/payments/` có gateway, định dạng decimal chính xác, danh sách/lập bảng, chi tiết/sửa/đối soát và điều chỉnh/hủy.
- `features/workflow/ApprovalProgress.tsx` dùng chung tiến độ. `ContractApproval.tsx` tiếp tục hiển thị snapshot hợp đồng. `WorkflowManagement.tsx`, `workflowGateway.ts`, `features/auth/AuthApp.tsx` và `shared/ui/AppSidebar.tsx` nối điều hướng theo loại hồ sơ và quyền.
- `tests/backend/HTTTHD.Tests/Payments/` kiểm tra tiền, nguồn, API, vòng đời và cạnh tranh. `Customers/ApiHarness.cs`, `Workflow/WorkflowDocumentHandlerTests.cs` và `WorkflowMigrationTests.cs` kiểm tra tích hợp và nâng cấp. Các test frontend nằm cùng module thanh toán và workflow.

Các kiểm thử dùng snapshot nguồn mẫu được đăng ký riêng trong test host. Ứng dụng hiện trả `BILLING_SOURCE_UNAVAILABLE` khi gói A/B chưa cung cấp adapter. Phần gửi ký, callback và tương tác hủy phiên ký thuộc gói C. Sự kiện đã được lưu bền trong outbox để tích hợp thông báo gói D.

## Kết quả kiểm chứng ngày 21/12/2026

- `dotnet test HTTTHD.slnx --no-restore --verbosity normal` với PostgreSQL thử đạt 249/249.
- `pnpm test --maxWorkers=1 --testTimeout=15000` đạt 111/111. Chạy tuần tự để tránh các ca UI cũ vượt timeout 5 giây khi máy bận.
- `pnpm build` thành công. `dotnet ef migrations has-pending-model-changes --project src/backend/HTTTHD.Api --no-build` xác nhận model khớp migration.
- Rà soát độc lập đã phát hiện và sửa lỗi trùng mã khi tra cứu AI cùng lỗi migration khi loại hồ sơ đã được cấu hình. Mỗi lỗi có test tái hiện thất bại trước sửa và đạt sau sửa. Test nâng cấp cũng kiểm tra giữ cấu hình khi rollback.
- Browser smoke trên DB riêng kiểm tra màn thanh toán theo quyền và trợ lý tra cứu, gồm phản hồi khi thiếu provider. Các luồng lập/đối soát/duyệt/điều chỉnh/hủy được kiểm tra qua API và component với fixture.
- Build phát cảnh báo NU1900 do không truy cập được nguồn dữ liệu lỗ hổng NuGet. EF CLI 10.0.9 báo phiên bản runtime 10.0.14 mới hơn.
