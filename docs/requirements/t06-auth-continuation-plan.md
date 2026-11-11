# T06 Authentication Continuation Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Đưa phần T06 đã code/test trên nhánh `12-t06-login-auth` tới hợp đồng T03.3 được duyệt, rồi tích hợp và nghiệm thu khi T05 bàn giao; không triển khai CSDL trong giai đoạn trước T05.

**Architecture:** Giữ `AuthService` và bốn endpoint hiện có; hoàn thiện các quyết định HTTP/định danh còn mở với TV3/TV4. `IAuthStore` là ranh giới giữa T06 và schema T05. Chỉ đăng ký API vào `Program.cs` khi có adapter PostgreSQL thật, sau đó kiểm thử transaction, cookie và frontend đầu cuối.

**Tech Stack:** .NET 10 Minimal API, ASP.NET Core cookies/CORS/password hasher, xUnit, PostgreSQL/Npgsql ở giai đoạn tích hợp sau T05; frontend React/Vite đang ở worktree riêng.

**Spec:** `docs/requirements/QTKD_DATH.pdf`, `QTKD_DATH.xlsm` (sheet `Công việc`, `Phân công`), `us-scope.md`, `use-cases.md` (UC-01–03), `us-rules-acceptance.md` (US-AUTH-01–03, US-PWD-01–05, AC-01–05/09/17/19/21/23–26), `t06-auth-contract-proposal.md`, `t06-auth-code-implementation-plan.md`.

## Global Constraints

- TV1/Cường là người chính T06; TV3/Dương là người chính T03.3 và T05; TV4/Kiên sở hữu phần frontend tích hợp; TV3 sở hữu T09.1. Không nhận migration, seed, API tài khoản/vai trò hay guard quyền của task khác.
- Người dùng đã chốt phiên thường không ghi nhớ hết hạn server sau **8 giờ tuyệt đối**; phiên thường ghi nhớ tối đa **7 ngày tuyệt đối**; phiên hạn chế không được ghi nhớ. Đổi/reset mật khẩu và khóa thu hồi mọi phiên; đăng xuất chỉ thu hồi phiên hiện tại.
- Hợp đồng trong `t06-auth-contract-proposal.md` vẫn là **đề xuất**, chưa có tài liệu T03.3 đã duyệt. Không báo T06 hoàn thành hoặc mở auth API trong runtime chỉ dựa vào fake store/test host.
- `D:\HTTTHD` đang có nhiều thay đổi riêng; tiếp tục trên worktree `C:\Users\84328\.codex\worktrees\66bd\HTTTHD`, không chép đè lên checkout chính. Theo `docs/gitlab-workflow.md`, MR trỏ `main` và chỉ đóng Issue khi có kết quả tích hợp/kiểm thử thực tế.

## Review Focus

1. Username và email sau khi trim/so khớp không phân biệt hoa thường vẫn xác định đúng **một** account; không đăng nhập nhầm khi định danh trùng chéo.
2. Cookie đã hết hạn hoặc bị thu hồi gọi logout: phản hồi đúng hợp đồng, cookie client được xóa, không hồi sinh phiên.
3. Account bị khóa/reset đúng lúc login hoặc đổi mật khẩu: phiên/hash/audit chỉ ghi nếu trạng thái và credential version vẫn hợp lệ trong transaction.
4. Hai yêu cầu đổi mật khẩu cạnh tranh: chỉ một commit; mọi phiên cũ bị thu hồi, audit không chứa password/hash/token.
5. Frontend đóng/mở trình duyệt trước và sau mốc 8 giờ/7 ngày, dùng origin dev/production: cookie gửi và hết hạn đúng chính sách thực tế của browser.

---

## Điểm xuất phát đã kiểm chứng

| Bàn giao hiện có | Bằng chứng | Trạng thái |
| --- | --- | --- |
| `AuthService`, `IAuthStore`, password policy/hash, token ngẫu nhiên chỉ lưu hash | Commit `5acce47`, `202e71a`; 21 test service trong suite cuối | Đã code, chưa có DB adapter |
| Bốn endpoint auth, cookie, CSRF Origin, CORS allowlist, `NormalSessionFilter` | Commit `13de88e`; 11 test HTTP trong suite cuối | Chỉ map trong test host |
| Review độc lập và sửa hai vấn đề quan trọng | Commit `202e71a`; suite backend 44/44, build 0 warning | Đã kiểm chứng trên nhánh |
| Quy tắc nhớ phiên 7 ngày và không nhớ 8 giờ | `us-rules-acceptance.md`; quyết định người dùng 10/11/2026 | Đã ghi vào nhánh T06 |
| T03.3 chốt API, T05 schema/seed | Chưa có trong nhánh | Là cổng tích hợp còn thiếu |

## Task 1: Chốt hợp đồng T03.3 và bàn giao T09.1

**Files:** Modify `docs/requirements/t06-auth-contract-proposal.md`; create/modify tài liệu T03.3 do TV3 sở hữu; review `src/backend/HTTTHD.Api/Identity/Authentication/AuthContracts.cs`, `IAuthStore.cs`, `AuthEndpoints.cs`, `AuthCookie.cs`, `AuthCors.cs`; review frontend `src/frontend/src/features/auth/httpGateway.ts` ở worktree frontend.

**Interfaces:** `LoginAsync` trả `LoginOutcome`; `GetSessionAsync` trả `SessionOutcome` chứa `AuthSessionView(AccountId, SessionId, Kind, DisplayName, Remembered, ExpiresAtUtc)`; `NormalSessionFilter` đặt view trong `HttpContext.Items[typeof(AuthSessionView)]`. TV3/T09.1 dùng account id/loại phiên để đọc quyền **hiện hành** từ DB, không lấy quyền từ cookie.

- [ ] TV1 gửi bảng bốn route/status/error/cookie hiện có cho TV3/TV4; ghi quyết định T03.3 cho `restricted` TTL (code test hiện dùng 30 phút), `423` Locked, lỗi password, CSRF/CORS và origin thực tế.
- [ ] Chốt chuẩn hóa username/email: trim ở service hiện có; DB lookup, uniqueness và tình huống username giống email của account khác phải trả kết quả không mơ hồ. Ghi rule được chọn vào T03.3 và test adapter T05 trước khi nối DB.
- [ ] Chốt logout khi cookie thiếu/hết hạn: **đề xuất** `204` idempotent và luôn xóa cookie để frontend không bị kẹt; nếu T03.3 chọn `401`, cả test lẫn frontend phải cùng theo hợp đồng đó.
- [ ] Bàn giao `AuthSessionView`/`NormalSessionFilter` và ca `401`/`403 restricted` cho TV3/T09.1; TV3 xác nhận nơi đọc quyền và quy tắc account `Locked` trên từng request. Không tự đánh dấu T03.3/T09.1 xong thay owner.

## Task 2: Đồng bộ T06 và frontend theo hợp đồng đã chốt (chưa cần DB)

**Files:** Modify khi cần `src/backend/HTTTHD.Api/Identity/Authentication/AuthService.cs`, `AuthEndpoints.cs`, `AuthCookie.cs`, `AuthCors.cs`; test `tests/backend/HTTTHD.Tests/Identity/AuthServiceTests.cs`, `AuthEndpointTests.cs`; phía TV4 review `src/frontend/src/features/auth/httpGateway.ts` và test tương ứng.

**Interfaces:** Giữ bốn route và DTO hiện tại nếu T03.3 duyệt; mọi thay đổi status/error/cookie phải cập nhật backend, frontend và tài liệu trong cùng nhịp tích hợp. Không đăng ký fake store vào `Program.cs`.

- [ ] Viết test fail cho mỗi quyết định T03.3 làm đổi hành vi hiện có; tối thiểu kiểm tra logout với cookie hết hạn và cookie bị thu hồi, lỗi đúng `code`, cookie được xóa. Chạy filtered test để xác nhận fail do hành vi cũ.
- [ ] Sửa tối thiểu service/endpoint/cookie theo contract; chạy `dotnet test tests/backend/HTTTHD.Tests/HTTTHD.Tests.csproj --no-restore -v quiet` và `dotnet build HTTTHD.slnx --no-restore -v quiet` đến 0 lỗi/warning.
- [ ] TV4 đối chiếu gateway và thông báo lỗi cho `INVALID_CURRENT_PASSWORD`, `WEAK_PASSWORD`, `PASSWORD_UNCHANGED`, `423`; chạy test frontend. Chỉ nhận frontend diff vào MR T06 nếu owner thống nhất ranh giới MR; nếu không, liên kết MR frontend tương ứng.
- [ ] Cập nhật proposal thành hợp đồng đã duyệt hoặc trỏ tới file T03.3 chính thức; commit phần đồng bộ. Chưa coi T06 hoàn thành vì chưa có adapter thật.

## Task 3: Tích hợp T05 sau khi TV3 bàn giao (để sau)

**Files:** Create `src/backend/HTTTHD.Api/Identity/Authentication/EfAuthStore.cs`; modify `src/backend/HTTTHD.Api/Program.cs`, cấu hình auth không bí mật; test `tests/backend/HTTTHD.Tests/Identity/AuthPostgresTests.cs`.

**Interfaces:** `EfAuthStore : IAuthStore` dùng entity và migration T05 thật. `TryCreateSessionAsync` kiểm tra lại account/credential và ghi login audit nguyên tử; `TryChangePasswordAndRevokeAsync` kiểm tra lại phiên, account và expected hash, rồi đổi hash, xóa cờ, thu hồi **mọi** phiên và ghi audit trong cùng transaction. `PasswordHashService` phải tương thích hash Admin seed của T05.

- [ ] Chỉ bắt đầu khi có schema/migration/seed T05 và hợp đồng T03.3 đã duyệt. Đọc model/migration thật; đối chiếu cột lookup, session hash/expiry/revoked, audit, unique index và transaction boundary trước khi viết adapter.
- [ ] Viết PostgreSQL integration tests fail cho login username/email, ambiguity, Admin seed hash, 8 giờ/7 ngày, restricted, expired/logout, đổi password cạnh tranh, lỗi giữa transaction, reset/lock từ T07 và audit không chứa bí mật.
- [ ] Triển khai adapter tối thiểu; đăng ký `IPasswordHashService` singleton, `AuthSessionOptions`, `IAuthStore`, `AuthService`, `AuthCors`, CORS middleware và `MapAuthEndpoints` trong `Program.cs`; đảm bảo không có fake runtime. Chạy tests tới pass trên DB trắng và DB đã có migration demo.
- [ ] Chạy build/test backend, kiểm tra CI; TV3 xác nhận hợp đồng với T09.1/T07. Nếu T05 schema thiếu điều kiện cần, mở cập nhật cho owner T05 thay vì âm thầm sửa migration trong MR T06.

## Task 4: Kiểm thử trình duyệt và bàn giao T06

**Files:** Test report T13/T14 theo owner TV5; update `src/frontend/README.md`, `src/backend/HTTTHD.Api/Identity/README.md` nếu cách chạy thay đổi; MR/Issue T06 theo `docs/gitlab-workflow.md`.

- [ ] Dùng frontend thật kiểm tra login/logout/đổi mật khẩu, phiên hạn chế, 8 giờ/7 ngày, đóng/mở browser, reset/khóa và origin dev/production; test vai trò/quyền thuộc T09.1/T14, không lấy việc T06 qua test làm bằng chứng đủ cho chúng.
- [ ] TV5 xác nhận `AC-01–05/09/17/19/21/23–26`; lưu bằng chứng test và lỗi còn mở. Chạy full backend/frontend test, build và `git diff --check` trước MR.
- [ ] MR T06 trỏ `main`, ghi rõ phần đã code, giới hạn, cách kiểm tra và Issue liên quan. Chỉ đóng T06 khi adapter production, frontend tích hợp và QA đạt; không đóng chỉ vì service/test host đã pass.

## Thứ tự gần nhất

**Ngay bây giờ, chưa làm CSDL:** Task 1 → Task 2 theo quyết định T03.3. **Chờ T05:** Task 3 → Task 4. Nhánh hiện có không cần tạo lại; trước khi đẩy MR cần xác minh số Issue T06 thực tế vì tên `12-t06-login-auth` đã dùng theo ví dụ trong `docs/gitlab-workflow.md`, chưa đối chiếu được Issue private qua API.
