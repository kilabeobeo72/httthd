# US-20 — hồi quy tổng thể và nghiệm thu

**Trạng thái:** Đang thực hiện; chưa có xác nhận TV5/TV1, chưa phải biên bản đạt. **Nguồn ca:** [T13](../requirements/t13-test-plan-and-test-cases.md). **Mốc kiểm mới nhất:** `fe05e343` trên `main` ngày 24/11/2026; [pipeline #3107716640](https://gitlab.com/ntuancuong2005/httthd/-/pipelines/3107716640) đạt. Các kết quả từ `63b08f59`, `c10980c` và `db2ac39c` bên dưới được giữ theo đúng mốc lịch sử. Xem [sổ bằng chứng hiện tại](us20-closeout-2026-11-24.md).

| Vòng 24/11/2026 trên `c10980c` | Kết quả thực chạy | Còn thiếu |
| --- | --- | --- |
| Backend Release với PostgreSQL 17 | 116/116 đạt, 0 lỗi, 0 bỏ qua; NU1900 do chỉ mục NuGet không truy cập được | Chạy lại sau MR cuối và CI tương ứng |
| Frontend Vitest và build | 66/66 đạt (10 file); build TypeScript/Vite đạt | CI và lượt UI/browser thật |
| API HTTP trên DB QA mới | `403→200→403` cùng cookie; body gán thiếu/`null`/phần tử `null` trả 400 và không đổi tập quyền/vai trò hoặc số audit; `[]` thu hồi; khóa/mở không phục hồi cookie; audit không lộ mật khẩu thử | Full ma trận T13, ảnh desktop/mobile, Figma, so từng `before/after` với DB và người rà |

| Lượt tiếp tục trên `63b08f59` | Kết quả thực chạy | Còn thiếu |
| --- | --- | --- |
| CI `main` | Pipeline `#3107610286`: backend và frontend đều đạt | Người phụ trách rà kết quả nghiệp vụ |
| Smoke API trên DB `qa_us20_20261124162346732` | Đạt toàn bộ chuỗi đăng nhập, cấp/thu hồi vai trò và quyền cùng cookie, input sai, khóa/mở và audit; không lưu mật khẩu/cookie vào repo | Các biến thể T13 chưa nằm trong smoke và so từng `before/after` với DB |
| UI thật trên Edge | Phiên đổi mật khẩu đầu, danh sách tài khoản, bảo vệ Admin, drawer vai trò và lưu SALES đã quan sát; lỗi CSS drawer sửa ở [MR !27](https://gitlab.com/ntuancuong2005/httthd/-/merge_requests/27). Figma T04.3 đã tải và đối chiếu cấu trúc chính; form tạo tài khoản viewport 429×805 cuộn được và báo sáu lỗi bắt buộc | Các màn/trạng thái còn lại, responsive nhiều viewport, bàn phím, T15.1 đủ 12 bước và xác nhận TV5/TV1 |

| Lượt API trên `fe05e343` | Kết quả thực chạy | Còn thiếu |
| --- | --- | --- |
| CI `main` | Pipeline `#3107716640`: backend/frontend đều đạt | Xác nhận nghiệp vụ của người phụ trách |
| Smoke mở rộng trên DB `qa_us20_20261124172619808` | Đạt đăng nhập email/sai/Locked, phiên restricted, Origin lạ, tạo trùng/sai, reset Active/Locked, hai phiên bị thu hồi sau đổi mật khẩu, logout độc lập/lặp lại, audit reset `Locked → Active`; các ca gán/thu hồi quyền cũ vẫn đạt | UI cho từng bước T15.1, DB trước–sau trực tiếp ở mọi ca và người rà |

## Môi trường và dữ liệu

Lượt T10 ngày 24/11 trên Edge InPrivate, viewport 1310×731: gửi form đăng nhập trống đã phát hiện dòng lỗi mật khẩu chồng hàng ghi nhớ phiên. Sửa vị trí lỗi trong `PasswordField`, liên kết mô tả với input; kiểm lại trực tiếp thấy hai dòng lỗi ở đúng dưới từng ô và checkbox tách riêng. Frontend Vitest **67/67** (10 file), `pnpm build` đạt. Đây là kiểm tra một ca UI, không thay xác nhận nghiệm thu T15.1.

- PostgreSQL 17 Alpine cô lập; backend xUnit tạo và xóa DB riêng từng test. DB `httthd_us20_demo` được tạo riêng để khởi động API và seed Admin giả, không dùng production. API khởi động được trên `http://localhost:5000`, Vite trên `http://127.0.0.1:5173` (13/11/2026). Không lưu credential hay cookie trong tài liệu.
- Đã xác minh một phần thao tác UI trực tiếp trên Edge, ghi ở [sổ bằng chứng](us20-closeout-2026-11-24.md) và [bản sửa drawer](us20-role-drawer-fix-2026-11-24.md); chưa chạy đủ kịch bản T15.1 trên UI thật. T04.1 và danh mục T04.2 từng hiển thị; T04.3 đã đối chiếu cấu trúc chính với UI, chưa rà hết trạng thái/prototype, T04.4 hoặc Inspect. Không dùng preview dữ liệu giả làm bằng chứng.
- Lệnh build frontend: `tsc -b` đạt; `vite build` đạt trên nhánh. Backend sau ca T09.2 và sửa header cache đạt 111/111, 0 skip với PostgreSQL test. Frontend riêng sau ca refresh quyền đạt 66/66. Cần CI và lần chạy cuối trên `main` sau merge.

## Ma trận AC và kết quả thực chạy

`Tự động` là bằng chứng test đã chạy, **không đồng nghĩa nghiệm thu UI hay liên phân hệ**. Mọi dòng dưới đây vẫn chờ TV5 đối chiếu HTTP/UI/DB/audit theo [kịch bản T15.1](../requirements/t15-1-user-guide-acceptance-script.md) trên commit cuối, rồi TV1 xác nhận.

| AC | Ca theo T13 | Kết quả hiện có | Còn cần trước khi đánh dấu đạt |
| --- | --- | --- | --- |
| 01 | `TC-AUTH-01` | Test auth tự động đạt trong suite | UI login thật, response/cookie |
| 02 | `TC-AUTH-02` | Test auth tự động đạt | Username/email trên UI/API |
| 03 | `TC-AUTH-03` | Test auth tự động đạt | Thông báo lỗi và không tạo phiên |
| 04 | `TC-AUTH-04`, `TC-ACC-05` | Test auth/account tự động đạt | Login khóa, cookie cũ, DB/audit |
| 05 | `TC-SEC-01`, `TC-AUTH-08` | Test guard tự động đạt | API trực tiếp và hai profile |
| 06 | `TC-SEC-02` | Test guard tự động đạt | Thiếu quyền trên UI/API, DB không đổi |
| 07 | `TC-ACC-03`, `09`, `10` | Test validation/duplicate tự động đạt | Form và payload lỗi đủ biến thể |
| 08 | `TC-SEC-02`, `TC-ACC-02`, `05`–`08` | Test account/guard tự động đạt | Quyền thao tác theo role, UI thật |
| 09 | `TC-AUTH-06` | Test đổi mật khẩu tự động đạt | Hai profile và audit |
| 10 | `TC-ACC-07`, `08`, `12` | Test reset Active/Locked tự động đạt; chưa có ca fault injection tương ứng `TC-ACC-12` | Chạy lỗi có kiểm soát và đối chiếu rollback toàn giao dịch |
| 11 | `TC-ACC-05`, `06` | Test account tự động + HTTP cùng cookie đạt | Khóa/mở từ UI, audit |
| 12 | `TC-ROLE-01`–`03`, `TC-SEC-02` | Test role tự động đạt | UI/Figma và quyền từng nút |
| 13 | `TC-ROLE-04`, `TC-SEC-03` | HTTP cùng cookie + DB đạt cho gán/gỡ trong US | Hai vai trò, quyền nghiệp vụ ngoài US cần phân hệ chủ quản |
| 14 | `TC-ROLE-05` | HTTP cùng cookie `403→200→403`, audit DB đạt | UI cấp/thu hồi và phiên tab khác |
| 15 | Kiểm thử workflow riêng | Chưa có phân hệ workflow để chạy | Chủ workflow kiểm tra assignee bước duyệt |
| 16 | `TC-AUD-01` và ca ghi audit | Test audit DB tự động đạt | Tra cứu API và đối chiếu từng thay đổi |
| 17 | `TC-AUD-01` | Test audit không lộ bí mật tự động đạt | Rà response/DB sau demo |
| 18 | `TC-ACC-04`, `TC-ROLE-06` | Test Admin protection tự động đạt | UI không mở thao tác Admin, API trực tiếp |
| 19 | `TC-ACC-02`, `TC-AUTH-05`, `TC-SEC-04` | Test restricted tự động đạt | UI đổi lần đầu, cookie browser |
| 20 | Kiểm thử hồ sơ riêng | Chưa có phân hệ hồ sơ để chạy | Chủ hồ sơ kiểm tra phạm vi xem theo người phụ trách |
| 21 | `TC-AUTH-07`, `TC-ACC-10`, `11` | Test password policy tự động đạt | Form/HTTP/DB cho từng biến thể |
| 22 | `TC-ACC-13` | Không có route sửa trong source | Thử UI/API trực tiếp, DB/audit không đổi |
| 23 | `TC-SESSION-01` | Backend thời hạn 8 giờ tự động đạt | Đóng/mở profile không ghi nhớ |
| 24 | `TC-SESSION-02` | Backend thời hạn 7 ngày tự động đạt | Đóng/mở profile ghi nhớ |
| 25 | `TC-SESSION-03` | Backend logout/thu hồi và lock cùng cookie đạt | Nhiều profile, reset/đổi mật khẩu qua UI |
| 26 | `TC-SESSION-04` | Backend restricted không ghi nhớ tự động đạt | Đóng/mở profile, login lại sau đổi mật khẩu |

## Ghi lần chạy cuối

Điền sau khi MR được merge: commit `main`, pipeline, lệnh/exit code, fixture, profile và kích thước desktop/mobile, bảng kết quả HTTP/UI/DB/audit từng ca, ảnh/log đã loại bỏ bí mật, danh sách issue lỗi và kết quả chạy lại. Chỉ đánh dấu AC đạt sau khi có bằng chứng thực chạy đúng lớp cần kiểm tra. `AC-15`/`AC-20` giữ trạng thái chờ phân hệ chủ quản. Lượt 24/11 ở trên chưa có xác nhận TV5/TV1.
