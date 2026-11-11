# T06 Authentication API Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Hoàn thành phần code TV1/Cường phụ trách trong US: API đăng nhập, xác định phiên hiện hành, đổi mật khẩu và đăng xuất, có kiểm thử đủ để tích hợp khi T05 bàn giao schema.

**Architecture:** Tách quy tắc xác thực khỏi EF Core qua cổng `IAuthStore`, để viết và test T06 trước bằng fake có kiểm soát. Lớp HTTP của Minimal API phát hành cookie phiên và gọi cùng service; adapter PostgreSQL sẽ được nối vào cổng này sau T05. Session phía server cho phép thu hồi và kiểm tra trạng thái ở mỗi request.

**Tech Stack:** .NET 10 Minimal API, ASP.NET Core password hasher/cookie, xUnit; EF Core/Npgsql chỉ ở bước tích hợp sau T05.

**Spec:** `docs/requirements/QTKD_DATH.pdf`, `QTKD_DATH.xlsm` (sheet `Công việc`, `Phân công`), `us-scope.md`, `use-cases.md` (UC-01–03), `us-rules-acceptance.md` (US-AUTH-01–03, US-PWD-01–05, AC-01–05/09/17/19/21/23–26), `role-permission-matrix.md`, `t03-auth-account-traceability.md`; hợp đồng T03.3 do TV3 chủ trì, TV1 chốt phần auth.

## Global Constraints

- Theo bảng kế hoạch, T06 là **task code chính của TV1**; T05 migration/seed của TV3 và T07/T08/T09/T12 là task chính của người khác. TV1 phối hợp T03.3, T09.1, T13/T14; T15 là tài liệu/demo, không nằm trong plan code này.
- Theo yêu cầu ngày 10/11/2026, **chưa triển khai schema, migration, seed hoặc adapter PostgreSQL** trong đợt code đầu. T06 chỉ được xem là hoàn thành sau khi tích hợp thật với T05 và đạt kiểm thử API.
- Đăng nhập bằng username hoặc email; sai định danh/mật khẩu có cùng lỗi và không tạo phiên. `Locked` không được đăng nhập. Tài khoản bắt buộc đổi mật khẩu chỉ nhận phiên `restricted` để đổi mật khẩu hoặc đăng xuất.
- Mật khẩu mới tối thiểu 8 ký tự, có chữ hoa, chữ thường và chữ số. Đổi mật khẩu thành công thu hồi **mọi phiên** của tài khoản, ghi audit không chứa bí mật và yêu cầu đăng nhập lại; thất bại không thay đổi mật khẩu/cờ/phiên/audit.
- “Ghi nhớ phiên” mặc định bỏ chọn. Phiên `normal` được ghi nhớ có hạn tuyệt đối 7 ngày từ login, không trượt; phiên `restricted` không được ghi nhớ. Bỏ chọn dùng cookie phiên, đóng/mở browser không tự đăng nhập và phiên server hết hạn tuyệt đối sau 8 giờ (người dùng chốt ngày 10/11/2026).
- API thiếu phiên hợp lệ trả `401`; phân biệt thiếu quyền `403` thuộc T09.1. T06 phải cung cấp thông tin phiên/actor cho T09.1, không tự viết toàn bộ cơ chế phân quyền. API hội thoại/AI mẫu chưa tự động chuyển thành API US.
- Frontend hiện dùng tạm `GET /api/auth/session`, `POST /api/auth/login`, `POST /api/auth/change-password`, `POST /api/auth/logout` và body `{identifier,password,rememberSession}`; T03.3 phải xác nhận hoặc chỉnh đồng thời frontend/backend. Không lưu password hay token trong localStorage.
- Workspace `D:\HTTTHD` đang có thay đổi chưa commit; khi bắt đầu code, dùng nhánh/worktree riêng từ `main` mới nhất theo `docs/gitlab-workflow.md`, không ghi đè thay đổi sẵn có. MR cho T06 trỏ vào `main`, gắn Issue T06 và bằng chứng kiểm thử.

## Review Focus

1. Username lẫn email có phân biệt chữ hoa/thường hoặc có khoảng trắng đầu/cuối: chuẩn hóa theo quy tắc T03.3 và không xác thực nhầm tài khoản (Task 2).
2. Sai password và không tồn tại identifier: cùng lỗi bên ngoài, không tạo session và không lộ thành phần sai (Task 2).
3. Hai request đổi mật khẩu đồng thời hoặc một request lỗi sau khi kiểm tra password: không để hash/phiên/audit ở trạng thái từng phần (Tasks 2, 4).
4. Phiên `normal` ghi nhớ hoạt động liên tục qua mốc 7 ngày, hoặc phiên `restricted` có chọn ghi nhớ: hết hạn đúng mốc, `restricted` không có cookie bền (Tasks 2, 3).
5. Phiên đã logout, tài khoản vừa khóa/reset hoặc vừa đổi password: request kế tiếp bị từ chối; mở khóa không khôi phục phiên cũ (Tasks 2, 4).

---

## Phạm vi và phụ thuộc

| Phần việc | TV1 làm gì | Mốc |
| --- | --- | --- |
| T03.3 | Gửi và chốt contract auth với TV3/TV4: route, DTO, cookie, mã lỗi, CSRF; TTL phiên không nhớ đã chốt 8 giờ | Trước khi tích hợp chính thức |
| T06 | Viết service, endpoint, test auth; sau đó nối adapter T05 | Là phần code chính |
| T09.1 | Bàn giao session/actor contract và test `401` để TV3 viết guard quyền | Sau T06 service |
| T13/T14.1/T14.2 | Cùng TV5 đối chiếu test case, sửa lỗi thuộc T06, cung cấp bằng chứng hồi quy | Theo bàn giao |
| T05, T07/T08/T09/T12 | Chờ hoặc phối hợp interface; không nhận implementation/migration của các task này | Theo owner |

## Task 1: Chốt phần auth của hợp đồng T03.3

**Files:** Review `src/frontend/src/features/auth/authGateway.ts`, `httpGateway.ts`, `src/frontend/README.md`; create `docs/requirements/t06-auth-contract-proposal.md` để TV3 nhập vào hợp đồng T03.3.

**Interfaces cần chốt:** Login request `{identifier: string, password: string, rememberSession: boolean}`; session response `{kind: "normal"|"restricted", displayName: string}`; change password `{currentPassword,newPassword}`. Chốt route auth đang dùng ở frontend, trạng thái HTTP và error code cho sai credentials, `Locked`, mật khẩu hiện tại sai, password mới yếu, session hết hạn; chốt cookie domain/path/SameSite/Secure, CSRF và thời hạn phía server cho phiên **không** ghi nhớ.

- [ ] Đối chiếu UC-01–03, AC-01–05/09/17/19/21/23–26 và frontend gateway; ghi bảng request/response/lỗi/cookie/actor của bốn route vào file đề xuất.
- [ ] TV3 và TV4 rà soát, cập nhật hợp đồng T03.3 chính thức; nếu thay đổi route/DTO, ghi yêu cầu sửa frontend trong cùng bàn giao. Chỉ coi đề xuất là contract khi các bên thống nhất.
- [ ] Ghi rõ service T06 trả thông tin session/actor cho `CurrentAccessPolicy` của TV3; quyền hiệu lực đọc mới ở mỗi request, không nhúng vào cookie phiên.

## Task 2: Code lõi T06 bằng cổng lưu trữ giả lập

**Files:** Create `src/backend/HTTTHD.Api/Identity/Authentication/AuthContracts.cs`, `IAuthStore.cs`, `PasswordHashService.cs`, `PasswordPolicy.cs`, `AuthService.cs`; test `tests/backend/HTTTHD.Tests/Identity/AuthServiceTests.cs`.

**Interfaces:** `AuthService.LoginAsync(LoginCommand, CancellationToken) -> AuthResult`, `GetSessionAsync(string token, CancellationToken) -> SessionView?`, `ChangePasswordAsync(string token, string currentPassword, string newPassword, CancellationToken) -> ChangePasswordResult`, `LogoutAsync(string token, CancellationToken) -> bool`. `IAuthStore` cung cấp đọc account theo username/email, đọc/tạo/thu hồi session và một thao tác **nguyên tử** đổi hash + tắt cờ bắt buộc đổi + thu hồi mọi session + ghi audit. `PasswordHashService` là định dạng hash dùng chung cho T05 bootstrap/seed sau này; `TimeProvider` điều khiển đồng hồ trong test.

- [ ] Viết test fail cho login username/email, sai credentials, `Locked`, session `normal`/`restricted`, remember 7 ngày không trượt, logout, đổi password hợp lệ/sai hiện tại/yếu và không lộ bí mật. Fake store mô phỏng thay đổi nguyên tử; test riêng đường lỗi giữa thao tác ghi.
- [ ] Chạy `dotnet test tests/backend/HTTTHD.Tests/HTTTHD.Tests.csproj --filter FullyQualifiedName~AuthServiceTests` để xác nhận fail vì code chưa có.
- [ ] Viết model/service/hash/policy tối thiểu; token phiên ngẫu nhiên từ nguồn mật mã, chỉ giữ hash ở cổng lưu trữ. Phiên `restricted` không được nâng quyền; mọi request session phải kiểm tra hết hạn, thu hồi và trạng thái tài khoản.
- [ ] Chạy lại test tới pass và `dotnet build HTTTHD.slnx`; commit phần lõi độc lập, không đăng ký fake store vào môi trường production.

## Task 3: Bọc service bằng HTTP và cookie

**Files:** Create `src/backend/HTTTHD.Api/Identity/Authentication/AuthEndpoints.cs`, `AuthCookie.cs`, `AuthCors.cs`; test `tests/backend/HTTTHD.Tests/Identity/AuthEndpointTests.cs` (thêm test host dependency tương thích .NET 10 nếu cần). `Program.cs` chỉ đăng ký các endpoint khi có `IAuthStore` thật ở Task 4.

**Interfaces:** Bốn route theo T03.3 gọi `AuthService`; token chỉ đi qua cookie `HttpOnly`, `Secure` trên HTTPS, `SameSite` và CSRF theo contract. Cookie của phiên nhớ có `Max-Age/Expires` không quá 7 ngày; phiên thường không nhớ và phiên hạn chế là session cookie. Endpoint không trả password/hash/token trong JSON.

- [ ] Viết HTTP tests fail: login trả response/cookie đúng loại, session thiếu/hết hạn `401`, `Locked` theo contract, `GET /api/auth/session` nhận diện đúng phiên `restricted`, logout làm cookie hết hiệu lực, lỗi validation không thay đổi trạng thái. Test route bảo vệ giả trong test host xác nhận phiên `restricted` chỉ được đổi password/đăng xuất.
- [ ] Chạy `dotnet test tests/backend/HTTTHD.Tests/HTTTHD.Tests.csproj --filter FullyQualifiedName~AuthEndpointTests` để xác nhận fail.
- [ ] Map route và cookie/CSRF đúng hợp đồng đã chốt, dùng fake store qua test DI; tách đăng ký service để production không chạy với fake. Chạy test tới pass.
- [ ] So response và error code với `src/frontend/src/features/auth/httpGateway.ts`; chỉnh gateway/test frontend chỉ khi contract T03.3 yêu cầu. Chạy `dotnet build HTTTHD.slnx` và frontend tests liên quan, commit phần HTTP.

## Task 4: Tích hợp sau khi T05 bàn giao (để sau, không làm CSDL trong đợt đầu)

**Files:** Create `src/backend/HTTTHD.Api/Identity/Authentication/EfAuthStore.cs`; modify `src/backend/HTTTHD.Api/Program.cs`; test `tests/backend/HTTTHD.Tests/Identity/AuthPostgresTests.cs`.

**Interfaces:** `EfAuthStore : IAuthStore` dùng entity/schema/migration T05 thực tế. Đổi password + thu hồi tất cả session + audit cùng transaction PostgreSQL; T05 dùng cùng `PasswordHashService` cho Admin seed và mật khẩu khởi tạo. T09.1 tiêu thụ `SessionView`/actor và tự tính quyền hiện hành.

- [ ] Sau khi MR T05 và contract T03.3 sẵn sàng, đọc migration/schema thật, kiểm tra tên/kiểu cột và hash format; chỉ lúc đó viết integration tests trên PostgreSQL cho `AC-01–05/09/17/19/21/23–26` và phiên bị khóa/reset ở request tiếp theo.
- [ ] Chạy test để xác nhận fail trước adapter, triển khai `EfAuthStore` và transaction, rồi chạy lại tới pass. Thử DB mới và DB đã có migration demo; không sửa migration T05 trong MR T06 trừ khi owner thống nhất thay đổi schema.
- [ ] Chạy `dotnet build HTTTHD.slnx`, `dotnet test tests/backend/HTTTHD.Tests/HTTTHD.Tests.csproj`, test frontend auth; TV5 xác nhận test case, TV3 xác nhận interface T09.1. Gắn kết quả vào MR/Issue T06 rồi mới đánh dấu T06 hoàn thành.

## Mốc thực hiện

**Làm được trước T05:** Task 1–3, gồm contract đề xuất, business rules, unit/HTTP tests và endpoint chạy với fake trong test host. **Chờ T05:** Task 4, gồm adapter thật, transaction, integration tests và nghiệm thu T06. Không đưa fake store vào cấu hình runtime production để tránh báo đăng nhập thành công khi chưa có dữ liệu thật.

**Trạng thái lúc lập plan:** Backend trong checkout đã xem chỉ có demo conversation/AI và `Identity/README.md`; chưa có code T06. Sheet `Công việc` là phân công gốc, GitLab Issue/MR mới là nơi theo dõi tiến độ hiện tại. Plan này chưa xác nhận T06 đã bắt đầu hoặc hoàn thành.
