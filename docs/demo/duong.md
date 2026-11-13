# Dương (TV3) — CSDL, API tài khoản, guard và audit

**Thời lượng:** 4–5 phút, sau Quỳnh. **Theo kế hoạch:** T03.3 hợp đồng API, T05 dữ liệu/migration/seed, T07 API tài khoản, T09.1 kiểm tra quyền dùng chung, T09.2 hiệu lực quyền/trạng thái, T12.1 audit tài khoản, T12.2 audit vai trò/quyền và tra cứu; phối hợp T06 xác thực và T08 vai trò. Xem [bảng phân vai](README.md). T06 do **Cường** phụ trách chính; Dương chỉ trình bày phần tích hợp khi được hỏi.

## Chuẩn bị màn hình

Mở [thiết kế CSDL T05](../requirements/t05-identity-db-design.md), [hợp đồng API T03.3](../requirements/t03-3-api-contract.md), [migration](../../src/backend/HTTTHD.Api/Data/Migrations/20261110113738_AddIdentitySchema.cs), [API tài khoản](../../src/backend/HTTTHD.Api/Identity/Accounts/AccountEndpoints.cs), [API audit](../../src/backend/HTTTHD.Api/Identity/Audit/AuditEndpoints.cs), [API vai trò](../../src/backend/HTTTHD.Api/Identity/Roles/RoleEndpoints.cs) và [QA từng phần](../qa/us20-partial-results.md). Chuẩn bị Network/HTTP client dùng phiên thử, chỉ hiện **mã phản hồi và body đã che bí mật**. Không đưa connection string chứa mật khẩu lên màn chiếu.

## Kịch bản nói và chỉ màn hình

| Mốc | Màn hình/thao tác | Lời nói có thể đọc | Kết quả/chứng cứ |
| --- | --- | --- | --- |
| 0:00–0:55 | T05 và migration | “US thêm bảng tài khoản, vai trò, quyền, liên kết người dùng–vai trò/vai trò–quyền, phiên và audit vào PostgreSQL. Migration/seed tạo sáu vai trò, 35 mã quyền và Admin ban đầu. Seed không ghi đè các thay đổi đã có khi khởi động lại.” | Chỉ bảng và khóa liên kết; không trình bày dữ liệu mẫu như production. |
| 0:55–1:55 | T03.3, nhóm `/api/users` | “API tạo tài khoản trả `201`, kiểm tra định dạng/trùng dữ liệu trước khi lưu; tài khoản mới chưa tự có vai trò. Danh sách hỗ trợ tìm/lọc/phân trang. Khóa, mở khóa và reset mật khẩu là thao tác riêng; US không có route sửa thông tin tài khoản.” | Chỉ `GET/POST /api/users`, `POST /lock`, `/unlock`, `/reset-password` và các quyền `USER_*`. |
| 1:55–2:55 | Guard T09.1/T09.2, Network hoặc T03.3 | “Request không có phiên bị từ chối `401`; có phiên nhưng thiếu quyền bị `403`. Quyền được đọc lại cho request tiếp theo, nên cấp/thu hồi quyền không cần người dùng đăng nhập lại. Khóa tài khoản vô hiệu hóa phiên cũ; mở khóa không hồi sinh phiên đó.” | Nếu có fixture sẵn, chỉ response cùng cookie trước/sau đổi quyền. Không cố sửa vai trò khi Kiên đang demo. |
| 2:55–3:50 | `GET /api/audit`, T12.1/T12.2 | “Tạo, reset, khóa/mở, thay đổi vai trò và quyền có nhật ký actor, target, thời gian, trước/sau. Audit không chứa mật khẩu, hash hay token. `GET /api/audit` cần `AUDIT_VIEW`, có bộ lọc và phân trang; đây là API, chưa có màn audit UI.” | Chỉ một record đã che định danh; người thiếu quyền nhận `403`. |
| 3:50–4:35 | QA từng phần và T03.3 | “Backend có kiểm thử PostgreSQL thật và HTTP cho các nhánh chính; pipeline của MR !22/main đã chạy đạt. Kết quả này cần ghép với kiểm thử UI thật, Figma và xác nhận QA. Hợp đồng T03.3 ghi sáu quyết định đã chốt với người yêu cầu, còn rà soát nhóm ở bước bàn giao.” | Không gọi tài liệu QA hiện tại là biên bản nghiệm thu cuối. |

## Câu hỏi dễ gặp

- **“Ai đăng ký tài khoản?”** “Admin tạo tài khoản thường bằng `USER_CREATE`, sau đó người có `ROLE_ASSIGN` gán vai trò bằng API riêng. Không có public sign-up.”
- **“API có kiểm tra lại quyền nếu UI ẩn nút không?”** “Có. UI chỉ hỗ trợ trải nghiệm; guard ở server quyết định 401/403 cho từng request.”
- **“Có tạo mã quyền mới trên UI không?”** “Không. Danh mục mã quyền seed theo ma trận; T08 cấp/thu hồi các mã đó trên vai trò.”
- **“Audit có ghi giao dịch lỗi không?”** “Một thao tác ghi thất bại không được coi là thay đổi thành công. Cần kiểm tra DB/audit theo test case; ca fault injection của reset vẫn nằm trong phần kiểm thử còn thiếu.”

**Câu chuyển:** “Các endpoint và guard này là nền cho giao diện. Kiên sẽ thao tác trọn luồng trên frontend thật để thấy tài khoản, vai trò và quyền thay đổi ra sao.”
