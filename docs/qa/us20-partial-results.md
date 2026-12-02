# US-20 — kết quả kiểm thử từng phần

**Ngày:** 13/11/2026. **Mã nền:** `db2ac39c` (`origin/main` sau MR !20). **Nhánh kiểm tra:** `7-t03-3-us20-closeout`. **Môi trường:** .NET 10, PostgreSQL 17 Alpine trong container `httthd-us20-closeout-pg`, frontend Vitest 4.1.12 trên Windows. DB của từng test tích hợp được tạo riêng và xóa sau test; không dùng dữ liệu production. Đây là kết quả chạy tự động và đối chiếu source, chưa phải xác nhận QA thủ công của TV5.

**Lượt bổ sung 24/11/2026:** trên `main` tại `c10980c`, PostgreSQL 17: backend Release **116/116**, frontend Vitest **66/66** (10 file), build TypeScript/Vite đạt. [Bài HTTP trực tiếp](us20-closeout-2026-11-24.md) trên DB QA mới đạt các ca hiệu lực quyền cùng cookie, body gán sai, khóa/mở và audit cơ bản. Kết quả ngày 13/11 dưới đây được giữ làm lịch sử; không thay kết quả hồi quy/duyệt của TV5 ở HEAD cuối.

**Lượt tiếp tục cùng ngày:** `main` tại `63b08f59` có [pipeline #3107610286](https://gitlab.com/ntuancuong2005/httthd/-/pipelines/3107610286) đạt hai job. Chạy lại smoke API trên DB QA riêng đạt; Edge xác nhận sửa drawer gán vai trò ở [MR !27](https://gitlab.com/ntuancuong2005/httthd/-/merge_requests/27), đối chiếu cấu trúc Figma T04.3 với UI và kiểm form tạo tài khoản ở viewport 429×805. Chi tiết và phần chưa kiểm ở [sổ bằng chứng](us20-closeout-2026-11-24.md); TV5 vẫn chưa xác nhận hồi quy đầy đủ.

**Lượt API bổ sung:** `main` tại `fe05e343` có [pipeline #3107716640](https://gitlab.com/ntuancuong2005/httthd/-/pipelines/3107716640) đạt. Smoke mở rộng trên DB QA riêng `qa_us20_20261124172619808` đạt các ca đăng nhập sai/khóa, CSRF, tạo trùng/sai, reset Active/Locked, thu hồi hai phiên sau đổi mật khẩu, logout độc lập và audit; xem [chi tiết](us20-closeout-2026-11-24.md). Chưa coi đây là nghiệm thu UI hoặc xác nhận TV5.

| Nhóm | Lệnh / ca | Kết quả thực tế | Giới hạn |
| --- | --- | --- | --- |
| Backend tại mã nền | `HTTTHD_TEST_POSTGRES=Host=127.0.0.1;Port=55433;Username=httthd_test;Password=...` và `dotnet test HTTTHD.slnx --configuration Release -m:1 --logger 'console;verbosity=minimal'` | 110 đạt, 0 lỗi, 0 bỏ qua; PostgreSQL test thực chạy. | Đây là test tự động, chưa gồm UI/browser. |
| Frontend tại mã nền, chạy đồng thời backend | `vitest run` | 62 đạt, 3 timeout 5 giây ở các ca tạo vai trò, lỗi tạo tài khoản và preview. | Không thấy assertion chức năng thất bại; chạy lại tách tải để chẩn đoán. |
| Frontend tại mã nền, chạy riêng | `vitest run --maxWorkers=1` | 65 đạt, 0 lỗi, 10 file; thời gian 139 giây. | Các ca timeout trước không tái hiện khi chạy riêng. CI `main` #3064111206 trước đó đạt 65/65 trên Linux. |
| Frontend sau ca refresh quyền khi tab nhận focus | `vitest run --maxWorkers=1` | 66 đạt, 0 lỗi, 10 file; thời gian 158 giây. `tsc -b` đạt. | Ca mới xác minh UI cập nhật `ROLE_VIEW` khi tab nhận focus; cần kiểm tra browser thật và CI trên MR. |
| T09.2 cùng cookie với DB và HTTP thật | `SameHttpCookieSeesRoleAndPermissionChangesThenLockRevokesIt` | Ca mở rộng đạt 1/1: gán hai vai trò cho quyền hợp `CONTRACT_CREATE` + `ROLE_VIEW`, gỡ vai trò thử bằng cùng cookie thì `ROLE_VIEW` mất còn `CONTRACT_CREATE`; gán lại rồi thu hồi quyền thì `GET /api/roles` chuyển `200 → 403 FORBIDDEN`. Khóa trả `204` và cookie cũ `401`, mở khóa `204` nhưng cookie cũ vẫn `401`; DB vai trò và audit `ROLE_ASSIGN` trước/sau được đối chiếu. Toàn suite sau sửa đạt 111/111. | Cần kiểm tra UI/browser theo T09.2 và CI sau push. |
| Backend sau ca T09.2 và sửa header | Cùng lệnh backend toàn suite | 111 đạt, 0 lỗi, 0 bỏ qua; 25 giây ở lần chạy cuối. | Chưa gồm UI/browser. |
| Header cache của guard | `MissingOrUnknownCookieReturns401` | Test mới đỏ: phản hồi `401` không có `Cache-Control`; thêm header ở `RequirePermissionFilter`, chạy lại ca đạt 1/1 và toàn suite 111/111. | Cần CI sau push. |

## Ma trận nhóm ca T14.1

| Nhóm | Tự động hiện có | HTTP / DB / audit | UI thật / người rà | Trạng thái T14.1 |
| --- | --- | --- | --- | --- |
| Xác thực, phiên, mật khẩu | `AuthPostgresIntegrationTests`, `AuthEndpointTests`, `AuthServiceTests` | Có test PostgreSQL và HTTP riêng; phiên 8 giờ/7 ngày và restricted 30 phút | Chưa ghi kết quả đóng/mở trình duyệt và đổi mật khẩu qua UI | Chưa nghiệm thu thủ công |
| Tài khoản và audit ghi | `AccountAdminPostgresTests` | Có DB, giao dịch, hash/audit, HTTP create và ca T09.2 mới | Chưa chạy đủ tạo/khóa/reset/mở qua UI thật | Chưa nghiệm thu thủ công |
| Vai trò, quyền, guard | `RoleAdminPostgresTests`, `RequirePermissionHttpTests`, ca T09.2 mới | Có DB, guard HTTP, cùng cookie sau đổi quyền; đã đối chiếu cấu trúc chính T04.3 | Còn rà chi tiết UI/Figma, mobile/keyboard và TV5 xác nhận | Chưa nghiệm thu thủ công |
| Tra cứu audit | `AuditLookupPostgresTests` | API/DB; chưa có màn audit frontend trong US hiện hành | Cần gọi API trực tiếp và đối chiếu dữ liệu test | Chưa nghiệm thu thủ công |

## Lỗi và bước chạy lại

Ba timeout frontend xảy ra lúc backend và frontend chạy đồng thời; chạy lại toàn bộ frontend riêng đã đạt. Không mở issue lỗi cho timeout môi trường khi chưa tái hiện được trong điều kiện chạy chuẩn. Lệch header cache được tái hiện bằng test và sửa trong cùng nhánh; chạy lại bộ đầy đủ trước khi review. Sau khi tài liệu/test được review và merge, thao tác UI thật, ghi commit, HTTP, DB/audit, ảnh và người xác nhận vào đây. Không tự ghi các ca thủ công là pass.

`AC-15` và `AC-20` phụ thuộc API workflow/hồ sơ chưa thuộc US; không có kết quả pass từ bộ test này.
