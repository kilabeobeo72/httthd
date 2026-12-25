# Gói A — Chốt nghiệp vụ hợp đồng và phụ lục

**Trạng thái: Đã duyệt phạm vi Gói A ngày 25/12/2026.** Mục 11–12 là đề xuất tích hợp cần B/F6 xác nhận trước khi dùng nguồn thật.

## Quyết định triển khai

| # | Vấn đề | Quy tắc áp dụng |
| --- | --- | --- |
| 1 | Điều kiện trình và tệp | Giữ cách kiểm tra CTR-02 của F1. Hợp đồng cần khách hàng đang hoạt động, ngày hợp lệ và hai nhóm nội dung dịch vụ, thanh toán theo US-03. PDF đính kèm được lưu vào bản chụp lúc trình khi có. Phụ lục cần hợp đồng gốc đủ điều kiện, ngày dự kiến áp dụng và ít nhất một thay đổi hợp lệ. Cả hai loại hồ sơ có thể trình khi đã đủ nội dung nghiệp vụ. |
| 2 | Quyền trên hồ sơ | Kinh doanh có quyền tương ứng và đang phụ trách hợp đồng được sửa, trình, tạo phụ lục, đề nghị gia hạn hoặc hủy. Giữ quyền xem của Admin, người phụ trách và người từng được giao duyệt còn quyền xem theo F1. Chỉ người được giao bước hiện tại mới được quyết định. Gói A dùng người phụ trách hiện có của hợp đồng và lịch sử đổi người duyệt của F1. |
| 3 | Rà soát Pháp chế | Cấu hình nghiệm thu hợp đồng và phụ lục theo thứ tự Kinh doanh → Pháp chế → Ban Giám đốc, với người được giao cụ thể ở mỗi bước. Hai loại hồ sơ có cấu hình riêng trên F1. Pháp chế ghi góp ý trong quyết định của bước rà soát. Ý kiến khi duyệt có thể để trống theo F1. Từ chối hoặc yêu cầu sửa phải có lý do. |
| 4 | Bản sửa sau từ chối | Chủ hợp đồng có `CONTRACT_CREATE` được tạo một `Draft` từ mỗi bản `Rejected`. Bản mới được cấp mã hợp đồng mới theo quy tắc US-03, có liên kết hai chiều với bản bị từ chối và sao chép nội dung, khách hàng cùng danh sách PDF hiện hành tại bản nguồn. Bản tải của lượt cũ giữ nguyên và thao tác trên tệp của bản mới áp dụng riêng cho bản mới. Một hợp đồng `RevisionRequested` tiếp tục được chỉnh sửa và trình lại trên cùng hồ sơ theo F1. |
| 5 | Kích hoạt và hết hạn | Dùng ngày nghiệp vụ theo múi giờ Việt Nam. Hợp đồng đã duyệt tự có hiệu lực khi đến ngày bắt đầu, với khách hàng đang hoạt động. Ký và phát hành dùng trạng thái riêng. Nếu duyệt sau ngày bắt đầu nhưng trong thời hạn, ngày có hiệu lực thực tế sớm nhất là ngày duyệt. Nếu đã qua ngày kết thúc, bước duyệt cuối báo lỗi để người duyệt yêu cầu sửa ngày. Ngày kết thúc được tính trọn ngày. Sau mốc đó chuyển `Expired` nếu thời hạn chưa được gia hạn. |
| 6 | Gia hạn | Gia hạn hợp đồng `Active` bằng phụ lục kéo dài ngày kết thúc, qua quy trình F1. Phụ lục gia hạn phải được duyệt chậm nhất trong ngày kết thúc hiện hành và áp dụng chậm nhất vào ngày liền sau để duy trì hiệu lực liên tục. Nếu hợp đồng đã `Expired` hoặc đã `Cancelled`, Kinh doanh lập hợp đồng mới. |
| 7 | Hủy | Chủ hợp đồng có `CONTRACT_CANCEL` lập yêu cầu hủy đối với hợp đồng `Active`, ghi lý do và ngày dự kiến. Ban Giám đốc được giao bước duyệt trên F1; chỉ yêu cầu được duyệt mới chuyển hợp đồng sang `Cancelled` khi tới ngày áp dụng. Ngày hủy sớm nhất là ngày kế tiếp sau ngày duyệt và phải nằm trong thời hạn còn hiệu lực. Ngày hủy là ngày đầu tiên hợp đồng dừng sử dụng. Giữ nguyên chứng từ và dữ liệu đã hình thành trước mốc hủy. |
| 8 | Phạm vi và ngày áp dụng phụ lục | Kinh doanh được lập và trình phụ lục cho hợp đồng `Approved` hoặc `Active`. Một phụ lục có thể đổi đơn giá, thời hạn, điều khoản thanh toán và bổ sung dịch vụ. Chỉ áp dụng vào ngày muộn nhất trong ba mốc là ngày dự kiến, ngày liền sau ngày duyệt cuối và ngày hợp đồng bắt đầu có hiệu lực thực tế. Nếu hợp đồng kết thúc trước ngày áp dụng, phụ lục không phát sinh hiệu lực, trừ gia hạn liền kỳ hợp lệ theo mục 6. Tạm ngưng khách hàng tiếp tục áp dụng quy tắc US-03. |
| 9 | Hai phụ lục cùng tác động | Xét riêng từng điều khoản hoặc đơn giá của từng dịch vụ. Nếu cùng một nội dung có nhiều bản đã duyệt và đủ hiệu lực, dùng bản có ngày áp dụng muộn nhất. Chặn duyệt hai phụ lục cùng sửa một nội dung từ cùng một ngày và yêu cầu sửa hồ sơ đến sau. Các thay đổi mỗi phụ lục được áp dụng theo dòng thời gian cho đến khi có thay đổi tiếp theo hoặc hợp đồng kết thúc. Giữ bản cũ để tra cứu theo ngày. |
| 10 | Lịch sử | Dùng lịch sử F1 để xem nội dung, tệp, góp ý và quyết định của từng lượt. Dùng cùng chính sách quyền trên hợp đồng cho phụ lục và yêu cầu hủy, đồng thời giới hạn quyền truy cập theo hồ sơ được giao. Bàn giao nhật ký thay đổi cho gói D bằng `AuditWriter`. |
| 11 | Ưu tiên đơn giá với B/F6 | **Đề xuất liên gói.** Đơn giá được ghi rõ trong phụ lục đang có hiệu lực ưu tiên cho đúng hợp đồng, dịch vụ và đơn vị tính. Dịch vụ không có giá riêng trong phụ lục dùng bảng giá B phù hợp tại ngày tính phí. A bàn giao mã dịch vụ, đơn vị tính và phiên bản phụ lục nguồn. B và F6 dùng cùng danh mục dịch vụ và mã đơn vị đã thống nhất. |
| 12 | Kỳ tính phí qua ngày thay đổi | **Đề xuất liên gói.** Trong kỳ đủ điều kiện, chia dòng tính phí tại ngày đổi điều khoản hoặc đơn giá khi có sản lượng đã xác nhận cho đúng từng đoạn. Nếu nguồn chỉ có tổng sản lượng cả kỳ, báo cần xác nhận theo đoạn trước khi tính. Giữ điều kiện hiện hành của F6 là hợp đồng `Active` tại lúc lập và thời hạn phủ toàn bộ kỳ yêu cầu. A vẫn cung cấp lịch sử điều khoản của phần đã thực hiện trước hủy hoặc hết hạn. Việc lập bảng mới sau đó cần quyết định riêng của nhóm F6 vì nó thay đổi điều kiện trạng thái hiện hành. |

Sau khi duyệt, ghi các quyết định vào mục đầu của tài liệu chịu ảnh hưởng và tham chiếu số mục tại đây. Cập nhật tài liệu US-03 và ma trận quyền cho mục 1–4. Cập nhật tài liệu bàn giao liên gói cho trạng thái, sự kiện và nguồn tính phí ở mục 5–12. Trong file code thực thi một quy tắc quan trọng, đặt ghi chú ngắn đầu file và dẫn về mục tương ứng. Mục 11–12 cần đại diện B và F6 xác nhận trước khi ghép nguồn thật. A có thể nghiệm thu phần của mình bằng dữ liệu mẫu sau khi bản này được duyệt.

## Phạm vi và cách thực hiện sau khi duyệt

1. **Hợp đồng và Pháp chế — F2, US-03 còn lại và US-04.** Giữ API trình duyệt, tiến độ và bản chụp hiện hành của F1. Bổ sung luồng lập bản sửa và liên kết lịch sử. Nghiệm thu hồ sơ qua bước Pháp chế với cả quyết định duyệt kèm ý kiến và yêu cầu sửa có lý do.
2. **Hiệu lực và yêu cầu hủy — F2, US-05.** Dùng một quy tắc ngày nghiệp vụ chung cho chuyển trạng thái và đọc điều khoản. Tác vụ chuyển trạng thái chạy lại an toàn và ghi audit cùng thay đổi dữ liệu. Đăng ký `ContractCancellation` cho yêu cầu hủy. Cho phép trình yêu cầu hủy khi hợp đồng chưa có phụ lục đang trong lượt duyệt. Khi đã có yêu cầu hủy đang duyệt hoặc đã duyệt chờ áp dụng, chặn trình phụ lục mới để hai luồng khỏi thay đổi mốc thời hạn đồng thời. Phụ lục đã duyệt chỉ có thể áp dụng trước ngày hủy. `Reject` hoặc `RequestRevision` trên yêu cầu hủy giữ nguyên trạng thái hợp đồng.
3. **Phụ lục — F3, US-06 và phần US-04.** Đăng ký `ContractAddendum` và đưa màn chi tiết vào inbox. Lưu riêng các thay đổi của phụ lục. Kiểm tra xung đột theo từng nội dung ở bước duyệt cuối dưới khóa hợp đồng. Khi đến hạn gia hạn liên tục, tính thời hạn mới trước khi quyết định chuyển `Expired`. Dùng thứ tự khóa của tài liệu bàn giao là khách hàng, hợp đồng, hồ sơ con, rồi lượt duyệt.
4. **Đầu ra cho F6.** Cung cấp hàm đọc theo hợp đồng và ngày nghiệp vụ, trả thời hạn hiệu lực, phiên bản, điều khoản, dịch vụ và nguồn của từng thay đổi. Có thể dùng hàm này để lấy các mốc thay đổi trong kỳ. Gói A bàn giao ví dụ dữ liệu trước, đúng và sau ngày áp dụng. Chủ F6 và gói B ghép nguồn sản lượng, bảng giá và giữ snapshot theo `IBillingSource`.

## File dự kiến sửa hoặc tạo

Đường dẫn tính từ thư mục `httthd/`. `API` là `src/backend/HTTTHD.Api/`. `UI` là `src/frontend/src/features/`. Tên file mới có thể được điều chỉnh theo cấu trúc thực tế khi triển khai.

| Hạng mục | Sửa | Tạo |
| --- | --- | --- |
| Thiết kế và bàn giao | `docs/requirements/us03/rules-acceptance.md`, `docs/requirements/role-permission-matrix.md`, `docs/requirements/phase1-integration-handoff.md`, `docs/ui/figma-guidelines.md` | `docs/uml/f2-f3-use-cases.puml`, `docs/uml/f2-f3-domain-classes.puml`, `docs/uml/f2-f3-sequence.puml` |
| Hợp đồng, hiệu lực và yêu cầu hủy | `API/Contracts/Contract.cs`, `API/Contracts/ContractService.cs`, `API/Contracts/ContractContracts.cs`, `API/Customers/CustomerService.cs`, `API/Program.cs` | `API/Contracts/ContractLifecycleService.cs` |
| Phụ lục, yêu cầu hủy và DB | `API/Data/AppDbContext.cs`, `API/Data/Migrations/AppDbContextModelSnapshot.cs`, tích hợp đăng ký loại hồ sơ và bước duyệt trong `API/Workflow/` | `API/Contracts/ContractChange.cs`, `ContractChangeService.cs`, `ContractChangeEndpoints.cs`, `EffectiveContractTermsService.cs` trong cùng thư mục, `API/Workflow/ContractChangeWorkflowDocument.cs`, migration EF Core `AddContractLifecycleAndAddenda` |
| Giao diện | `UI/contracts/ContractDetailView.tsx`, `ContractManagement.tsx`, `contractGateway.ts` trong cùng thư mục, `UI/workflow/WorkflowManagement.tsx` và `workflowGateway.ts` | `UI/contracts/ContractLifecycleActions.tsx`, `ContractChangeDetail.tsx`, `ContractChangeForm.tsx`, `contractChangeGateway.ts`, `contractChanges.css` trong cùng thư mục |
| Nghiệm thu | `UI/workflow/WorkflowManagement.test.tsx` | `tests/backend/HTTTHD.Tests/Customers/ContractLifecyclePostgresTests.cs`, `tests/backend/HTTTHD.Tests/Customers/ContractAddendumPostgresTests.cs`, `tests/manual/f2-f3-test-cases.md` |

## Tiêu chí bàn giao

- Luồng Pháp chế giữ được góp ý, lý do và tệp đúng lượt trình. Người ngoài phạm vi không đọc được hồ sơ. Người đã được đổi khỏi bước hiện tại không quyết định được bước đó.
- Từ một bản `Rejected`, gửi lại lệnh tạo bản sửa không sinh thêm nháp. Lượt duyệt cũ và tệp của nó vẫn tra cứu được. `RevisionRequested` sửa và trình lại đúng hồ sơ cũ.
- Nghiệm thu trước, đúng và sau ngày hiệu lực, ngày cuối còn hiệu lực, ngày gia hạn nối tiếp, và ngày bắt đầu hủy. Khách hàng bị tạm ngưng vẫn áp dụng đúng điều kiện chặn nghiệp vụ. Thao tác lặp không ghi thêm lần chuyển trạng thái hoặc thêm audit trùng.
- Nghiệm thu đủ bốn loại thay đổi của phụ lục, từ chối thay đổi cùng nội dung cùng ngày, trước và sau ngày áp dụng, và hợp đồng bị hủy trước khi phụ lục đến hạn. Hồ sơ lịch sử không bị thay đổi khi điều khoản mới có hiệu lực.
- Demo độc lập bằng dữ liệu mẫu và cấu hình F1 có sẵn. Kiểm chứng điểm ghép F6 bằng một kỳ có hai đoạn giá với sản lượng đã xác nhận cho từng đoạn, cùng một ca nguồn chỉ có sản lượng cả kỳ. Hợp đồng hủy hoặc hết hạn vẫn cho đọc lịch sử đúng ngày.

## API Gói A

| Đường dẫn | Công việc |
| --- | --- |
| `POST /api/contracts/{id}/revisions` | Tạo hoặc mở bản nháp từ một hợp đồng bị từ chối. |
| `GET /api/contracts/{id}/changes` | Liệt kê hồ sơ thay đổi trong phạm vi được xem. |
| `POST /api/contracts/{id}/addenda` và `POST /api/contracts/{id}/cancellations` | Lập phụ lục hoặc yêu cầu hủy. Gửi `Idempotency-Key` để thử lại an toàn. |
| `GET/PUT /api/contract-addenda/{id}` và `GET/PUT /api/contract-cancellations/{id}` | Xem hoặc chỉnh hồ sơ con. Lệnh sửa gửi phiên bản hiện tại. |
| `/submit` và `/approval-history` trên hai đường dẫn hồ sơ con | Trình qua F1 hoặc tra lịch sử. Quyết định duyệt dùng API F1. |

## Nguồn đối chiếu

- [Đề bài QTKD_DATH.pdf](QTKD_DATH.pdf), mục 2–3, 4.2–4.3, 4.7, 4.10, CTR-01–07, APR-01–05 và PAY-01/03.
- [Lộ trình các phân hệ](full-system-roadmap.md) và [phạm vi triển khai trong repo](../../README.md).
- [Thiết kế F1/F11](f1-workflow-audit-design.md), [quy tắc US-03](us03/rules-acceptance.md), [thiết kế F6](f6-payments-design.md) và [hợp đồng tích hợp liên gói](phase1-integration-handoff.md).
