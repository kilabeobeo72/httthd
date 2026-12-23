# F12 — Trợ lý tra cứu tiến độ hồ sơ

Ngày 21/12/2026. Chủ gói đã duyệt use case tra cứu tiến độ và tập dữ liệu gửi AI cho gói công việc của Cường, dựa trên yêu cầu AI Agent của PDF và dữ liệu hồ sơ/workflow hiện có.

## Nguồn và mục tiêu

`QTKD_DATH.pdf` yêu cầu AI Agent cùng hệ thống logistics. Tài liệu `output/binh-chon-4-goi-cong-viec.html` yêu cầu chọn use case nghiệp vụ cụ thể, dữ liệu thật và kiểm soát quyền. `QTKD_DATH.xlsm`, sheet `Công việc` và `Phân công`, cung cấp nền xác thực/phân quyền đã dùng.

Đề xuất cho người dùng hỏi hồ sơ mình phụ trách/được giao đang ở đâu, ai đang xử lý, các bước đã hoàn thành và lý do hồ sơ được yêu cầu sửa hoặc bị từ chối. Câu trả lời có danh sách nguồn để mở lại hồ sơ và tiến độ.

Mỗi request nạp lại dữ liệu theo phiên và quyền hiện hành. UI giữ các lượt hỏi/đáp trong phiên mở. Hợp đồng là nguồn dữ liệu đầu tiên. Nguồn bảng thanh toán được nối sau khi F6 và adapter nguồn ổn định.

## Phương án thực hiện

Tiếp tục dùng .NET và `IAgentClient` hiện có, bổ sung một service truy xuất nghiệp vụ có scope và route được bảo vệ. Backend chọn trường dữ liệu trước khi gọi model. Các lệnh nghiệp vụ tiếp tục nằm trong service hồ sơ/workflow hiện có.

| Phương án | Đánh đổi |
| --- | --- |
| Backend truy xuất dữ liệu được phép rồi gọi model | Kiểm tra được phạm vi trước truyền dữ liệu, tái dùng client AI đã có |
| Cho model truy vấn DB trực tiếp | Cần kiểm soát SQL, công cụ và phạm vi dữ liệu động chặt hơn |
| Chỉ trả dữ liệu có cấu trúc từ truy vấn | Đáp ứng tra cứu tiến độ, phần hỏi đáp ngôn ngữ tự nhiên cần model để diễn giải |

Người triển khai chọn backend truy xuất trước. Model phân loại ý định và chọn nguồn, backend tạo phần trả lời tiếng Việt từ các dữ kiện đã truy xuất. Các ý định gồm danh sách, trạng thái, người xử lý, lịch sử, lý do chờ và ngoài phạm vi.

## Phạm vi dữ liệu và quyền đề xuất

- Route hợp đồng yêu cầu `CONTRACT_VIEW`, phiên bình thường và tài khoản hoạt động. Bộ truy xuất tái dùng `RecordScopeService`, gồm người phụ trách, người được giao trong lịch sử và Admin.
- Phần dữ liệu gửi model gồm mã hồ sơ, trạng thái, người phụ trách/người xử lý, các bước duyệt, thời điểm, quyết định và lý do xử lý của những hồ sơ người hỏi được xem.
- Một câu hỏi có thể chọn hợp đồng cụ thể hoặc tìm trong danh sách được xem. Backend áp scope trước tìm kiếm, đếm và giới hạn kết quả. Response báo rõ khi danh sách đã giới hạn.
- `sourceId`, loại hồ sơ, recordId và nhãn nguồn do backend sinh từ kết quả truy vấn. UI mở nguồn qua API hồ sơ có kiểm tra quyền hiện hành.
- API đọc dữ liệu nghiệp vụ và trả câu trả lời. Nội dung nguồn được đánh dấu là dữ liệu trích dẫn trong prompt. Model chỉ nhận phần ngữ cảnh backend cung cấp.
- Giao diện hiển thị việc mã/trạng thái/người xử lý và lý do xử lý được gửi đến dịch vụ AI đã cấu hình khi người dùng gửi câu hỏi.

Địa chỉ dịch vụ, model và credential dùng cấu hình `Agent__BaseUrl`, `Agent__Model`, `Agent__ApiKey` đang có. Cần xác nhận tập dữ liệu gửi model trước khi thử với nhà cung cấp thật. Kiểm thử phát triển dùng AI client giả lập và dữ liệu PostgreSQL thử riêng.

## API, UI và giới hạn

`POST /api/business-assistant/ask` nhận `question`, `contractId` tùy chọn và từ khóa tra cứu tùy chọn. Câu hỏi từ 1 đến 4.000 ký tự. Ngữ cảnh danh sách tối đa 20 hồ sơ, tiến độ chi tiết tối đa 10 lượt gần nhất cho hồ sơ được chọn. Response gồm answer, sources, thời điểm nạp dữ liệu và dấu hiệu còn kết quả ngoài giới hạn.

`GET /api/business-assistant/context` trả ngữ cảnh có cấu trúc được phép xem để UI hiển thị hồ sơ được chọn và phục vụ kiểm chứng phạm vi. Mọi tham số id/search được kiểm tra lại trên backend.

### Lựa chọn và giới hạn ngữ cảnh

- UI có bộ lọc hồ sơ được xem, hồ sơ phụ trách và hồ sơ đang chờ người hỏi xử lý. Bộ lọc inbox yêu cầu quyền duyệt và assignee/role hiện hành.
- Khi có documentId, backend lấy đúng hồ sơ thuộc loại được chọn. Với mã hợp đồng/bảng thanh toán có cấu trúc được nêu rõ trong câu hỏi, backend tra mã chính xác trong scope. Tìm kiếm riêng khớp mã hồ sơ; danh sách mặc định sắp cập nhật gần nhất rồi id ổn định.
- Danh sách tối đa 20 hồ sơ. Tiến độ ưu tiên bước hiện tại và lịch sử mới nhất. Ngữ cảnh gửi model tối đa 12.000 ký tự JSON, thêm từng mục hoàn chỉnh và báo rõ truncated cùng tổng kết quả đã biết khi vượt giới hạn.
- Một hồ sơ bị bỏ ngoài danh sách gần nhất có thể được chọn bằng mã/id/tìm kiếm để lấy ngữ cảnh riêng. Kết quả trả lời nêu phạm vi danh sách đang được dùng.

### Kiểm tra đầu ra model

Model trả JSON gồm intent và danh sách sourceId trong ngữ cảnh. Backend kiểm tra schema, intent và sourceId trước khi dựng câu trả lời. Các giá trị trạng thái, người xử lý và lý do hiển thị lấy từ dữ liệu server. Ý định ngoài phạm vi hoặc ngữ cảnh rỗng nhận câu trả lời thiếu dữ liệu rõ ràng. Đầu ra model chứa nguồn không được cung cấp hoặc sai schema được xử lý như lỗi provider, cho thử lại. UI hiển thị câu trả lời dạng văn bản và các nút mở nguồn do backend sinh.

UI có ô hỏi, bộ chọn hồ sơ, các lượt hỏi/đáp và nguồn tham chiếu. Nguồn mở được nội dung và tiến độ hiện hành. Khi provider chưa cấu hình hoặc tạm lỗi, UI thông báo trạng thái và cho thử lại. Endpoint trả 400/401/403/404/423 theo convention hiện tại, lỗi provider là 503.

## Tiêu chí nghiệm thu

| Mã | Kết quả cần chứng minh |
| --- | --- |
| AI-AC-01 | Phiên, khóa tài khoản và quyền được kiểm tra trên route |
| AI-AC-02 | Chủ hồ sơ, assignee lịch sử và Admin chỉ nhận ngữ cảnh thuộc phạm vi được phép |
| AI-AC-03 | Tìm kiếm hoặc đưa id hồ sơ ngoài scope trả kết quả phù hợp mà giữ phạm vi dữ liệu |
| AI-AC-04 | Request gửi model có đúng tập trường và đúng hồ sơ được truy xuất, nguồn response được sinh từ backend |
| AI-AC-05 | Câu trả lời mô tả trạng thái/người giữ/lý do với nguồn mở được và thời điểm nạp dữ liệu |
| AI-AC-06 | Thu hồi role/quyền hoặc khóa tài khoản ảnh hưởng request kế tiếp |
| AI-AC-07 | Câu hỏi rỗng/quá dài, provider lỗi/timeout/trả rỗng được xử lý rõ |
| AI-AC-08 | Hỏi đáp giữ nguyên dữ liệu hồ sơ, quyết định duyệt và các bảng nghiệp vụ |
| AI-AC-09 | Các API hội thoại kỹ thuật mẫu tiếp tục có hành vi cũ cho caller hiện tại |
| AI-AC-10 | Hồ sơ ngoài 20 kết quả mặc định có thể được tìm bằng mã/id, thứ tự và bộ lọc được kiểm tra nhất quán |
| AI-AC-11 | Fixture lịch sử cực đại vẫn giữ ngữ cảnh gửi model trong 12.000 ký tự và báo rõ phần bị giới hạn |

## Trình tự bàn giao

1. Chủ gói xác nhận use case tra cứu tiến độ và tập dữ liệu gửi model.
2. Service ngữ cảnh và API có scope, test nguồn thật trong DB thử.
3. Nối `IAgentClient`, giới hạn ngữ cảnh, nguồn response và xử lý lỗi.
4. UI hỏi đáp/nguồn, test và kiểm chứng quyền.
5. Bổ sung nguồn thanh toán khi F6 và gói A/B được tích hợp.

## Phần đã triển khai trong repository

- `src/backend/HTTTHD.Api/BusinessAssistant/BusinessAssistantContracts.cs`, `BusinessContextReader.cs`, `BusinessAssistantService.cs` và `BusinessAssistantEndpoints.cs` cung cấp API ngữ cảnh/hỏi đáp cho hợp đồng, bảng thanh toán, điều chỉnh và yêu cầu hủy đã lưu trong DB.
- `Program.cs` đăng ký dịch vụ. `src/frontend/src/features/business-assistant/BusinessAssistant.tsx` và stylesheet cùng thư mục cung cấp bộ lọc, chọn nguồn, hỏi đáp, thời điểm nạp dữ liệu và mở nguồn qua API kiểm tra quyền hiện hành.
- `tests/backend/HTTTHD.Tests/BusinessAssistant/BusinessAssistantApiTests.cs` kiểm tra phạm vi và thu hồi quyền, dữ liệu gửi model, lỗi provider, nguồn bịa, hồ sơ cũ ngoài trang mặc định, giới hạn lịch sử và mã trùng hậu tố giữa các loại hồ sơ. `BusinessAssistant.test.tsx` kiểm tra thử lại, nguồn và thay đổi quyền trên UI.

Mã hồ sơ đầy đủ trong câu hỏi được tra cứu bằng phép so sánh chính xác. Bộ lọc tìm kiếm của giao diện vẫn hỗ trợ tìm theo một phần mã. Ngữ cảnh gửi model dùng mã nguồn tạm trong request và các trường nghiệp vụ đã duyệt. Định danh nội bộ dùng cho điều hướng được giữ ở backend. Model trả ý định cùng mã nguồn, backend tạo câu trả lời từ dữ liệu đã nạp. Payload ngữ cảnh tối đa 12.000 ký tự, có thông báo khi lược bớt.

Kiểm thử provider dùng `IAgentClient` giả lập. Giao diện đã kiểm tra trạng thái thiếu cấu hình AI trên DB thử cục bộ. Khả năng tương tác, độ chính xác chọn nguồn và độ trễ của provider thật cần được nghiệm thu cùng cấu hình triển khai.

Kiểm chứng cuối ngày 21/12/2026 đạt 249/249 kiểm thử backend trên PostgreSQL và 111/111 kiểm thử frontend, production build thành công. Câu trả lời có thời điểm nạp dữ liệu. Hai lỗi tra cứu chính xác và nâng cấp schema từ rà soát độc lập đã có test hồi quy đạt sau sửa. Chi tiết lệnh kiểm thử và các phần tích hợp còn chờ được ghi trong `f6-payments-design.md`.
