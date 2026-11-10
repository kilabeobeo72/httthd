# Hoàn thiện demo đăng nhập US — kế hoạch triển khai

Đây là kế hoạch được lập **trước khi triển khai**; các ô checklist giữ nguyên ý định ban đầu, không dùng để kết luận trạng thái hiện tại. Kết quả kiểm chứng UC-01–03 nằm ở [báo cáo T06](t06-auth-demo-verification.md); trạng thái màn quản lý sau đăng nhập và phần còn chờ T07/T09.1 nằm ở [bàn giao T10](t10-user-management-ui-handoff.md).

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Chạy được UC-01–03 từ giao diện React qua API .NET và PostgreSQL thật: Admin khởi tạo đăng nhập, bắt buộc đổi mật khẩu, đăng nhập phiên thường, ghi nhớ phiên và đăng xuất.

**Architecture:** Dùng migration/seed T05 làm nguồn dữ liệu; `EfAuthStore` hiện thực `IAuthStore` T06 bằng transaction PostgreSQL. API đăng ký bốn route auth trong `Program.cs`. Vite proxy `/api` về backend để trình duyệt dùng cookie cùng origin; frontend map mã lỗi đã thống nhất. T05, T06 và T10 giữ phần bàn giao/MR riêng, ghép trong worktree tích hợp trước khi nhập `main`.

**Tech Stack:** .NET 10, EF Core 10/Npgsql, PostgreSQL 17, xUnit, React/TypeScript/Vite/Vitest, Playwright hoặc trình duyệt thật để smoke test.

**Spec:** `QTKD_DATH.pdf`, `QTKD_DATH.xlsm` (sheet `Công việc`, `Phân công`), `us-rules-acceptance.md` (UC-01–03; AC-01–05/09/17/19/21/23–26), `role-permission-matrix.md`, `t06-auth-contract-proposal.md`, `t06-t09-auth-handoff.md`, thiết kế T05 trên nhánh `11-t05-identity-db`, Figma T04.4 và frontend T10 hiện có.

## Trạng thái đầu vào đã kiểm tra

| Phần | Hiện trạng | Việc còn thiếu |
| --- | --- | --- |
| T05, nhánh `11-t05-identity-db` tại `34db6fc` | Hai migration, seed 6 vai trò/35 quyền/73 liên kết, Admin bootstrap qua môi trường; 20/20 backend test có PostgreSQL | Chưa merge vào `main`; chưa có DB dev được cấu hình Admin thật |
| T06, nhánh `12-t06-login-auth` tại `cb66271` | Service, bốn endpoint, cookie/CORS, test host; 48/48 backend test | Chưa có `EfAuthStore`, đăng ký runtime và test PostgreSQL |
| Frontend T10, worktree `6a32` | Màn đăng nhập/đổi mật khẩu và gateway đang là thay đổi chưa commit | Chưa có proxy Vite, chưa map ba lỗi đổi mật khẩu `400`, chưa chạy browser với backend thật |
| T03.3/T09.1 | Đề xuất hợp đồng và bàn giao T06 đã có | Chưa có xác nhận hợp đồng cuối và guard quyền dùng chung |

`git merge-tree --write-tree 11-t05-identity-db 12-t06-login-auth` trả về cây hợp nhất không xung đột ở trạng thái trên. Đây chỉ là kiểm tra Git, chưa thay thế build/test tích hợp.

## Quyết định và ranh giới

- Đã chốt: username không có `@`; login có `@` chỉ tra email, còn lại chỉ tra username. T05 dùng `citext` để unique/lookup không phân biệt hoa thường. Phiên thường không nhớ hết hạn tuyệt đối sau **8 giờ**; có nhớ sau **7 ngày**; phiên hạn chế không được nhớ.
- Cho bản demo dùng hợp đồng T06 hiện tại: bốn route `/api/auth/*`, logout `204` idempotent, cookie `httthd.session` `HttpOnly`/`SameSite=Lax`/`Path=/api`, `401` phiên lỗi, `423` tài khoản khóa, lỗi đổi mật khẩu theo `code`. TTL phiên hạn chế **30 phút là cấu hình tạm**, cần T03.3 xác nhận trước khi coi là hợp đồng cuối.
- Dev dùng **cùng origin qua Vite proxy**. T03.3/TV4 cần xác nhận origin production, reverse proxy HTTPS và mã lỗi cuối. Đổi quyết định nào phải cập nhật backend, frontend, test và tài liệu cùng lần.
- Demo này chỉ chứng minh đăng nhập, đổi mật khẩu và đăng xuất bằng Admin bootstrap. Reset/khóa tài khoản thường của T07 và guard vai trò/quyền T09.1 chưa có API thật; không ghi AC-25 phần reset/khóa hoặc toàn bộ US là đạt khi chưa có các task đó.
- Không ghi mật khẩu bootstrap vào repo/log; dùng biến môi trường hoặc secret cục bộ. Giữ checkout `D:\HTTTHD` và worktree frontend chưa commit nguyên vẹn cho đến khi đã rà soát diff.

## Review Focus

1. Login cạnh tranh với khóa/reset hoặc đổi mật khẩu: không tạo phiên/audit thành công từ trạng thái cũ.
2. Hai request đổi mật khẩu đồng thời: tối đa một request commit; hash, cờ, mọi phiên và audit thay đổi cùng transaction.
3. Cookie ở `127.0.0.1:5173` qua proxy vẫn gửi cho `/api`, Origin được chấp nhận; không cần lưu token ở frontend.
4. Mật khẩu Admin seed xác thực được bằng `PasswordHashService` T06 và buộc đổi lần đầu.
5. Test chạy trên DB trắng lẫn DB có migration demo, không làm mất bản ghi hội thoại; CI báo rõ test PostgreSQL nếu không chạy.

---

### Task 1: Ghép nguồn T05/T06 và cố định hợp đồng demo

**Files:** Review `docs/requirements/t05-identity-db-design.md` (T05), `t06-auth-contract-proposal.md`, `t06-t09-auth-handoff.md`; cập nhật tài liệu T03.3 do TV3 sở hữu khi có xác nhận. Chưa sửa worktree frontend chưa commit.

**Interfaces:** `UserAccount.FullName` → `AuthAccount.DisplayName`; `AuthSession.Kind` (`Normal`/`Restricted`) ↔ `AuthSessionKind`; `TokenHash` SHA-256 hex; `PasswordHasher<object>` của T05 tương thích `PasswordHashService` T06.

- [ ] Xác minh số Issue/nhánh T05, T06, T10 và diff với `origin/main` mới nhất; giữ các thay đổi chưa commit của TV4. Rà soát/CI T05 rồi đưa T05 vào `main` theo `docs/gitlab-workflow.md`. Trước khi merge thật, tích hợp local trong worktree riêng từ T06 + T05 để viết adapter; sau T05 merge, rebase T06 lên `main`.
- [ ] Ghi bảng bốn route/payload/status/cookie và các quyết định tạm ở trên vào hồ sơ T03.3; yêu cầu owner TV3/TV4 chốt TTL hạn chế, Origin production, logout và lỗi form. Công việc code độc lập có thể tiến hành với giá trị tạm; không ghi tài liệu là “đã duyệt” khi chưa có xác nhận.
- [ ] Build và chạy cả test T05/T06 sau khi ghép. **Gate:** không có xung đột model/Program/test project, giữ migration demo và schema T05.

### Task 2: Adapter PostgreSQL và API runtime T06

**Files:** Create `src/backend/HTTTHD.Api/Identity/Authentication/EfAuthStore.cs`, `tests/backend/HTTTHD.Tests/Identity/AuthPostgresTests.cs`; modify `src/backend/HTTTHD.Api/Program.cs`, `src/backend/HTTTHD.Api/appsettings.Development.json`, cấu hình Compose nếu cần.

**Interfaces:** `EfAuthStore : IAuthStore`; `FindAccountByUserNameAsync`/`FindAccountByEmailAsync` dùng `citext`; `TryCreateSessionAsync`, `TryChangePasswordAndRevokeAsync`, `RevokeSessionAsync` tuân theo `IAuthStore.cs`. Chỉ lưu token hash, không lưu token rõ trong DB/audit.

- [ ] Viết test PostgreSQL fail cho Admin seed login bằng username/email, case-insensitive lookup, `Locked`, session 8 giờ/7 ngày, phiên hạn chế, logout lặp lại/hết hạn, đổi mật khẩu và audit không chứa bí mật. Test chạy trên DB tạm, không dùng DB dev chung.
- [ ] Viết test fail cho login/đổi mật khẩu cạnh tranh và lỗi chèn giữa transaction; DB phải rollback hash, cờ đổi mật khẩu, session và audit cùng nhau.
- [ ] Triển khai adapter: khóa/recheck account và hash trước khi tạo session; đổi mật khẩu khóa/recheck account + session còn hạn/chưa thu hồi, cập nhật hash và cờ, thu hồi tất cả phiên, ghi audit trong một transaction; logout thu hồi phiên hiện tại. Dùng expected hash để tránh ghi dựa vào thông tin cũ.
- [ ] Đăng ký `TimeProvider.System`, `IPasswordHashService`, `AuthSessionOptions` (8 giờ/7 ngày/30 phút tạm), `IAuthStore`, `AuthService`, `AuthCors`, middleware CORS và `MapAuthEndpoints()` trong runtime. Không đăng ký fake store. `Program.cs` vẫn migrate/seed T05 trước khi phục vụ request.
- [ ] Chạy backend test + build + `dotnet ef migrations has-pending-model-changes`; thử API thực bằng DB mới và DB đã có demo. **Gate:** `POST /login` tạo cookie và audit, `GET /session` đọc lại, đổi mật khẩu thu hồi mọi phiên, không lộ hash/token trong JSON/log/audit.

### Task 3: Nối frontend T10 với API thật

**Files:** Review và đưa các file đang chưa commit của TV4 ở `src/frontend/` vào nhánh T10 riêng; modify `src/frontend/vite.config.ts`, `src/frontend/src/features/auth/httpGateway.ts` và test gateway/form, `src/frontend/README.md`.

- [ ] Chụp diff và xác nhận ranh giới T10 trước khi chuyển/commit frontend; không ghi đè worktree `6a32`. Dùng Vite proxy `/api` → API dev cùng hostname `127.0.0.1`, cấu hình `Auth:AllowedOrigins` cho `http://127.0.0.1:5173`; kiểm tra Host/Origin, cookie path và CORS thực bằng browser.
- [ ] Viết test fail cho `400 INVALID_CURRENT_PASSWORD`, `WEAK_PASSWORD`, `PASSWORD_UNCHANGED`; map từng `code` về thông báo đúng trên form. Giữ xử lý `401`, `423`, `restricted` và logout `204` phù hợp backend.
- [ ] Chạy `pnpm test` và `pnpm build`, kiểm tra không lưu password/token ở localStorage và font/CSS chung vẫn hiển thị đúng Figma T04.4. **Gate:** frontend không cần `VITE_API_BASE_URL` khác origin khi demo local.

### Task 4: Chạy demo và ghi bằng chứng nghiệm thu

**Files:** Update `README.md`, `src/frontend/README.md`, báo cáo test T13/T14 theo owner TV5; không thêm secret hoặc dữ liệu cá nhân thật vào git.

- [ ] Chạy PostgreSQL dev (Compose hoặc instance thử nghiệm), cung cấp sáu biến bootstrap Admin từ secret cục bộ, khởi động API rồi Vite. Xác nhận `/health`, migration, 6 role/35 permission, một Admin có hash và cờ bắt buộc đổi; chạy seed lần hai không ghi đè.
- [ ] Browser smoke: Admin đăng nhập lần đầu → phiên hạn chế → đổi mật khẩu → phiên cũ `401` → đăng nhập lại → xem chào → đăng xuất → phiên cũ `401`. Thử sai định danh/mật khẩu, email, nhớ/bỏ nhớ và đóng/mở trình duyệt. Mốc 8 giờ/7 ngày kiểm tra bằng `TimeProvider`/DB test; không chờ thời gian thực.
- [ ] Lưu kết quả AC-01–05/09/17/19/21/23/24/26 và phần logout của AC-25; ghi rõ AC nào còn chờ T07/T09.1/TV5. Chạy full backend test có PostgreSQL, frontend test/build, `git diff --check`, CI và rà soát code.
- [ ] Tạo MR T05/T06/T10 theo đúng Issue, trỏ `main`, mô tả cách chạy demo và giới hạn. Chỉ chuyển Issue sang Review/Closed khi phần bàn giao tương ứng đã merge và có bằng chứng; không tự coi demo auth là nghiệm thu toàn bộ US.

## Kết quả cần thấy

Một người có thể làm theo README trên máy sạch, khởi tạo DB với Admin do họ cung cấp, mở frontend và thực hiện trọn UC-01–03 qua API PostgreSQL; test tự động và browser xác nhận cookie, hạn phiên, đổi mật khẩu và thu hồi. Phần quản lý tài khoản thường, vai trò/quyền và audit tra cứu tiếp tục theo T07–T09/T12.
