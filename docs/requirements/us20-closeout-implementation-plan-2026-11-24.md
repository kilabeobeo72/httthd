# US-20 Open Issues Closeout Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task by task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Hoàn tất có bằng chứng tám issue US-20 đang mở (#7, #17, #18, #20, #21, #22, #23, #26) và bàn giao bản chạy trên `main`.

**Architecture:** Giữ API .NET 10, PostgreSQL 17 và React/Vite hiện có. Chốt hợp đồng và ca kiểm trước, kiểm tra API/UI trên một DB thử sạch, sửa lỗi phát hiện bằng MR nhỏ, rồi tổng hợp hồi quy và demo. Không coi API hội thoại/AI mẫu hoặc quyền được seed là phân hệ logistics đã triển khai.

**Tech Stack:** .NET 10/xUnit, PostgreSQL 17, React/TypeScript, Vitest, GitLab CI, Microsoft Edge, Figma.

**Spec:** `docs/requirements/QTKD_DATH.pdf`; `docs/requirements/QTKD_DATH.xlsm` (sheet `Công việc`, `Phân công`, chỉ đọc); `docs/requirements/us-rules-acceptance.md`; `docs/requirements/role-permission-matrix.md`; mô tả tám issue GitLab.

## Global Constraints

- Theo `docs/gitlab-workflow.md`: chỉ đóng issue khi có MR đã merge, tài liệu/Figma hoặc kết quả kiểm thử phù hợp; issue Review cần người được giao rà soát. Chỉ tạo nhánh khi bắt đầu sửa file; MR hướng vào `main` và CI phải đạt.
- `main` hiện có merge commit `c10980c` của MR !25; pipeline MR `#3106664224` đã đạt. Trước mỗi vòng kiểm, ghi lại HEAD thực tế thay vì mặc định commit này còn mới nhất.
- Tạo DB/fixture QA riêng, không dùng dữ liệu production và không ghi mật khẩu, cookie, token hoặc định danh đầy đủ vào repo, ảnh hay issue.
- UI nghiệm thu là `/` nối API thật; `?preview=users` chỉ là dữ liệu minh họa. Audit hiện tra cứu qua `GET /api/audit`, chưa có màn audit riêng.
- AC-15 (assignee bước duyệt) và AC-20 (phạm vi hồ sơ) chờ workflow/hồ sơ; ghi rõ trạng thái này trong bàn giao, không đánh dấu đạt từ US-20.
- #25 đã được đóng theo yêu cầu người dùng, nhưng tài liệu QA vẫn ghi phần kiểm thử thủ công chưa hoàn tất. Ghi bằng chứng mới ở #21/#26; không suy ra nghiệm thu từ trạng thái đóng của #25.

## File Map

| Trách nhiệm | File chính |
| --- | --- |
| Hợp đồng API và quyết định đã chốt | `docs/requirements/t03-3-api-contract.md` |
| Test case, fixture và kỳ vọng | `docs/requirements/t13-test-plan-and-test-cases.md` |
| Hướng dẫn và kịch bản nghiệm thu nháp | `docs/requirements/t15-1-user-guide-acceptance-script.md` |
| Nhật ký bằng chứng từng phần, hồi quy và bàn giao | `docs/qa/us20-partial-results.md`, `docs/qa/us20-regression-results.md`, `docs/requirements/t15-2-demo-handoff.md` |
| Theo dõi một lần đóng issue trên HEAD mới | `docs/qa/us20-closeout-2026-11-24.md` (tạo khi bắt đầu thực hiện) |
| API và guard cần đối chiếu | `src/backend/HTTTHD.Api/Identity/Authentication/AuthEndpoints.cs`, `Accounts/AccountEndpoints.cs`, `Roles/RoleEndpoints.cs`, `Audit/AuditEndpoints.cs`, `Authorization/RequirePermissionFilter.cs` |
| UI cần kiểm tra | `src/frontend/src/features/auth/`, `users/`, `roles/`, `users-preview/` (preview chỉ để đối chiếu, không dùng nghiệm thu) |
| Test tự động liên quan | `tests/backend/HTTTHD.Tests/Identity/`, `src/frontend/src/features/auth/*.test.ts*`, `users/*.test.ts*`, `roles/*.test.ts*` |

## Review Focus

1. Thiếu hoặc `null` mảng `roles`/`permissions` phải trả `400` và giữ nguyên DB/audit; `[]` mới thu hồi toàn bộ. Kiểm ở Task 4.
2. Thu hồi quyền trong khi tab khác đang mở phải đổi kết quả API ở request tiếp theo và UI không cho tiếp tục thao tác trái quyền. Kiểm ở Task 4 và 6.
3. Khóa rồi mở tài khoản không được làm cookie cũ hợp lệ trở lại. Kiểm ở Task 4 và 7.
4. Form tạo tài khoản ở viewport thấp/mobile vẫn phải tới được footer bằng chuột và bàn phím khi có lỗi. Kiểm ở Task 5.
5. Audit `before/after` phải khớp DB và không lộ mật khẩu/hash/token. Kiểm ở Task 7.

---

### Task 1: Chốt mốc kiểm tra và sổ bằng chứng

**Issue:** Theo dõi chung; không đóng issue nào ở bước này. **Người chính:** TV1. **Đầu ra:** Một bảng ghi HEAD, CI, môi trường, fixture, ca thử, người rà và link MR/issue.

**Files:** Create `docs/qa/us20-closeout-2026-11-24.md`; read `docs/qa/us20-automated-check-2026-11-24.md`, `docs/qa/us20-follow-up-2026-11-13.md`.

- [ ] Ghi `git rev-parse HEAD`, `git status -sb` và pipeline tương ứng; xác nhận worktree sạch trước khi chạy.
- [ ] Tạo bảng tám issue với tiêu chí bàn giao đúng mô tả GitLab, người chính/phối hợp theo hai sheet XLSM và cột bằng chứng còn thiếu; không chép trạng thái `Chưa bắt đầu` của bảng gốc thành trạng thái GitLab hiện tại.
- [ ] Ghi môi trường QA cô lập và quy tắc loại bí mật khỏi ảnh/log. Kiểm tra `git diff --check` sau khi thêm tài liệu.
- [ ] Cập nhật issue tương ứng khi có bằng chứng; không tạo nhánh cho các task chưa bắt đầu.

### Task 2: Chốt hợp đồng API T03.3

**Issue:** [#7](https://gitlab.com/ntuancuong2005/httthd/-/work_items/7). **Người chính:** TV3; **rà soát:** TV4, TV2, TV1. **Phụ thuộc:** Task 1.

**Files:** Modify `docs/requirements/t03-3-api-contract.md`; inspect four endpoint files in File Map and `src/backend/HTTTHD.Api/Identity/README.md`.

- [ ] Đối chiếu từng route, body, mã HTTP/lỗi, quyền và thứ tự guard với source trên HEAD mới; ghi sai khác cụ thể vào #7 nếu có.
- [ ] Bỏ mô tả mốc `db2ac39c` như thể đó là bản cuối; ghi HEAD/CI đã kiểm. Giữ sáu quyết định nghiệp vụ ngày 13/11; nếu source lệch hợp đồng, mở ca test đỏ rồi sửa trong MR riêng trước khi chốt tài liệu.
- [ ] Kiểm `git diff --check` và CI tài liệu/code liên quan; đưa bản đối chiếu cho TV3/TV4 xác nhận trong #7.
- [ ] Chỉ đóng #7 sau khi có xác nhận và link MR/tài liệu cuối.

### Task 3: Chốt T13 và T15.1 theo hợp đồng mới

**Issues:** [#20](https://gitlab.com/ntuancuong2005/httthd/-/work_items/20), [#22](https://gitlab.com/ntuancuong2005/httthd/-/work_items/22). **Người chính:** TV5 cho T13, TV1 cho T15.1; **rà soát:** TV2/TV1 và TV2/TV5 tương ứng. **Phụ thuộc:** Task 2.

**Files:** Modify `docs/requirements/t13-test-plan-and-test-cases.md`, `docs/requirements/t15-1-user-guide-acceptance-script.md`.

- [ ] Với #20, kiểm đủ nhóm login đúng/sai, Locked, chưa đăng nhập, dữ liệu sai, thiếu quyền, đổi quyền; mỗi ca phải có input, bước và expected HTTP/UI/DB/audit. Sửa câu `chờ nhóm chốt T03.3` ở `TC-ACC-06` vì lý do mở khóa đã được chốt là tùy chọn.
- [ ] Với #20, phân biệt ca đã viết và kết quả đã chạy; giữ `TC-SEC-03`, AC-15/AC-20 ở trạng thái chờ phân hệ chủ quản. TV2/TV1 ghi xác nhận trên #20 trước khi đóng.
- [ ] Với #22, cập nhật mốc code và thứ tự thao tác theo hợp đồng cuối; kiểm từng bước liên kết UC/AC, quyền, kết quả mong đợi và trường hợp thiếu quyền. TV2/TV5 rà bản nháp và chạy thử lướt luồng trước khi đóng #22; kết quả nghiệm thu đầy đủ thuộc Task 8.
- [ ] Chạy `git diff --check`; kiểm liên kết nội bộ tới hợp đồng, Use Case, ma trận và QA; gắn MR đã merge hoặc tài liệu cuối vào hai issue.

### Task 4: Kiểm hiệu lực quyền và trạng thái tài khoản

**Issue:** [#23](https://gitlab.com/ntuancuong2005/httthd/-/work_items/23). **Người chính:** TV3; **rà soát:** TV2, TV4, TV5. **Phụ thuộc:** Task 1–3.

**Files:** Inspect `src/backend/HTTTHD.Api/Identity/Roles/RoleAdminService.cs`, `Accounts/AccountAdminService.cs`, `Authorization/RequirePermissionFilter.cs`; tests `tests/backend/HTTTHD.Tests/Identity/Roles/RoleAdminPostgresTests.cs`, `tests/backend/HTTTHD.Tests/Identity/AccountAdminPostgresTests.cs`, `tests/backend/HTTTHD.Tests/Identity/Authorization/RequirePermissionHttpTests.cs`; modify only if a reproducible defect is found. Record results in `docs/qa/us20-closeout-2026-11-24.md`.

- [ ] Trên DB QA sạch, tạo hai vai trò và hai profile trình duyệt; dùng cùng cookie để chứng minh hợp quyền, gỡ vai trò, cấp/thu hồi quyền (`403 → 200 → 403`), khóa/mở và cookie cũ vẫn `401`.
- [ ] Gửi thiếu/`null`/`[]` cho hai body gán; xác nhận HTTP, DB và audit theo Review Focus 1. Thử thiếu quyền và ghi lên `ADMIN`/chính mình.
- [ ] Nếu kết quả lệch, thêm test hồi quy đỏ đúng lớp, sửa nhỏ nhất và chạy lại test rồi toàn suite; đưa qua MR/CI trước vòng QA cuối.
- [ ] TV4/TV5 xác nhận UI và API nhất quán, gắn log đã loại bí mật vào #23; đóng sau khi #21 xác nhận phần hồi quy liên quan.

### Task 5: Nghiệm thu UI đăng nhập và quản lý người dùng

**Issue:** [#17](https://gitlab.com/ntuancuong2005/httthd/-/work_items/17). **Người chính:** TV4; **rà soát:** TV5, TV2. **Phụ thuộc:** Task 4 và Figma T04.1/T04.4 truy cập được.

**Files:** Inspect `src/frontend/src/features/auth/`, `src/frontend/src/features/users/`, `src/frontend/src/features/users-preview/usersPreview.css`, `docs/ui/figma-guidelines.md`; record in `docs/qa/us20-closeout-2026-11-24.md`.

- [ ] Mở các frame Figma T04.1/T04.4 và UI thật `/`; ghi bảng sai khác về bố cục, copy, trạng thái tải/rỗng/lỗi. Nếu Figma không mở được, ghi rõ blocker vào #17, không kết luận “khớp Figma”.
- [ ] Kiểm desktop 1280×720 và mobile 390×844, zoom 100%, Tab/Shift+Tab/Escape, focus modal, scroll form sáu lỗi và footer, tạo/tìm/lọc/phân trang, khóa/mở/reset. Kiểm không có thao tác sửa thông tin tài khoản theo AC-22.
- [ ] Ghi ảnh đã loại bí mật, HTTP và kết quả từng ca. Với lỗi tái hiện được, thêm test phù hợp, sửa trong MR nhỏ rồi kiểm lại đúng viewport/keyboard và `pnpm test -- --maxWorkers=1`, `pnpm build`.
- [ ] TV5/TV2 xác nhận sai khác đã sửa hoặc được chấp nhận; đóng #17 sau MR/CI và bằng chứng UI.

### Task 6: Nghiệm thu UI vai trò và phân quyền

**Issue:** [#18](https://gitlab.com/ntuancuong2005/httthd/-/work_items/18). **Người chính:** TV4; **rà soát:** TV5, TV2. **Phụ thuộc:** Task 4–5 và Figma T04.2/T04.3 truy cập được.

**Files:** Inspect `src/frontend/src/features/roles/`, `docs/ui/figma-guidelines.md`; record in `docs/qa/us20-closeout-2026-11-24.md`.

- [ ] Đối chiếu Figma T04.2/T04.3 với UI thật: danh mục/tạo/sửa vai trò, drawer gán nhiều vai trò, quyền hợp, ma trận quyền và xác nhận lưu. Ghi blocker nếu không có quyền xem Figma.
- [ ] Kiểm desktop/mobile, keyboard và focus; thực hiện gán/gỡ, cấp/thu hồi, trạng thái tải/lỗi/thiếu quyền; thu hồi quyền khi tab khác đang mở rồi xác nhận API/UI cập nhật ở request tiếp theo.
- [ ] Với lỗi tái hiện được, thêm test frontend hoặc HTTP phù hợp, sửa qua MR, chạy `pnpm test -- --maxWorkers=1`, `pnpm build` và CI; ghi ảnh/log sạch bí mật.
- [ ] TV5/TV2 xác nhận sai khác đã sửa hoặc được chấp nhận; đóng #18 sau bằng chứng UI.

### Task 7: Hồi quy từng phần và chốt T14.1

**Issue:** [#21](https://gitlab.com/ntuancuong2005/httthd/-/work_items/21). **Người chính:** TV5; **rà soát:** TV2, TV3, TV4, TV1. **Phụ thuộc:** Task 3–6.

**Files:** Modify `docs/qa/us20-partial-results.md`, `docs/qa/us20-regression-results.md`; use `docs/requirements/t13-test-plan-and-test-cases.md` and `docs/qa/us20-closeout-2026-11-24.md`.

- [ ] Chạy `dotnet test HTTTHD.slnx --configuration Release -m:1` với PostgreSQL 17 QA cô lập, rồi trong `src/frontend` chạy `pnpm test -- --maxWorkers=1` và `pnpm build`; ghi HEAD, pipeline, số ca đạt/lỗi/bỏ qua. Không chép lại số 116/66 từ vòng cũ thành kết quả mới.
- [ ] Chạy ma trận T13 trên API/UI thật cho auth/phiên, account, role/permission, audit; ghi input đã ẩn bí mật, HTTP/body, DB/audit trước–sau, viewport và ảnh. Kiểm Review Focus 2, 3, 5.
- [ ] Mỗi lỗi có mã duy nhất, bước tái hiện, người xử lý, MR sửa và kết quả chạy lại. Chỉ đánh dấu ca đã thực chạy; AC-15/AC-20 vẫn chờ workflow/hồ sơ.
- [ ] TV5 tổng hợp bằng chứng từng phần, TV2/TV3/TV4 xác nhận phần của mình, TV1 chốt #21 sau khi tài liệu phản ánh HEAD cuối.

### Task 8: Chạy thử bộ bài, nghiệm thu và đóng bàn giao

**Issue:** [#26](https://gitlab.com/ntuancuong2005/httthd/-/work_items/26). **Người chính:** TV1; **rà soát:** TV2, TV3, TV4, TV5. **Phụ thuộc:** Task 2–7; #25 đóng nhưng không thay bằng chứng ở Task 7.

**Files:** Modify `docs/requirements/t15-2-demo-handoff.md`, `docs/requirements/t15-1-user-guide-acceptance-script.md`, `docs/qa/us20-regression-results.md`, `README.md` nếu có sai lệch; inspect `docs/requirements/t15-2-demo-presentation-script.md`.

- [ ] Dựng DB nghiệm thu sạch và bootstrap Admin bằng cấu hình tạm; xác nhận seed 6 vai trò/35 quyền, không mang fixture `qa.live13`/`QA_LIVE_13` sang DB này. Không xóa DB demo đang được dùng.
- [ ] Chạy trọn 12 bước T15.1 trên UI/API thật với hai profile, đối chiếu audit; ghi commit, môi trường, ảnh desktop/mobile, defect và kết quả sửa/chạy lại vào QA hồi quy.
- [ ] Tập demo theo script T15.2; cập nhật README/hướng dẫn với trạng thái code cuối, nêu giới hạn audit UI, AI mẫu và AC-15/AC-20. TV1/TV2/TV5 ghi thời điểm và kết luận nghiệm thu.
- [ ] Xác nhận mọi MR sửa đã merge vào `main`, CI backend/frontend đạt và source branch ngắn hạn đã xử lý theo workflow. Gắn liên kết bằng chứng vào #26, rồi mới đóng #26.

## Thứ tự và điều kiện dừng

`#7 → #20 → #22 → #23 → #17/#18 → #21 → #26`. Task 5 và 6 có thể kiểm độc lập sau Task 4, nhưng cùng DB QA cần fixture tách riêng. Nếu Figma không truy cập được hoặc người rà soát chưa xác nhận, giữ issue tương ứng mở và ghi blocker cụ thể; các task khác vẫn tiếp tục.

**Ước lượng để phân công, không phải hạn đã chốt:** Task 1–3 khoảng 0,5–1 ngày làm việc; Task 4–6 khoảng 1–2 ngày tùy defect và quyền Figma; Task 7–8 khoảng 1–2 ngày nếu không phát hiện lỗi mới. Cập nhật lại sau vòng QA đầu.
