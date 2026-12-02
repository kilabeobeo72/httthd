# T15.2 — bàn giao tài liệu, nghiệm thu và demo US-20

**Lượt kiểm mới 29/11/2026:** [Báo cáo kiểm tra tám issue còn mở](../qa/us20-closeout-2026-11-29.md) ghi 116/116 test backend, 67/67 test frontend, build và smoke API trên DB QA riêng đều đạt ở `67cf364`. Người yêu cầu quyết định đóng US-20 về mặt quản lý tiến độ; vòng UI/Figma trực tiếp và xác nhận nhóm vẫn thiếu, không được trình bày như đã nghiệm thu kỹ thuật.

**Trạng thái 24/11/2026:** Hồ sơ bàn giao đang chuẩn bị, **chưa nghiệm thu hoặc chốt demo**. Trên `main` tại `63b08f59`, [pipeline #3107610286](https://gitlab.com/ntuancuong2005/httthd/-/pipelines/3107610286) đạt cả backend và frontend; bài [API HTTP trên DB QA sạch](../qa/us20-closeout-2026-11-24.md) đã chạy lại đạt. Một số luồng Edge đã được kiểm, gồm sửa lỗi drawer vai trò trong [MR !27](https://gitlab.com/ntuancuong2005/httthd/-/merge_requests/27). Chưa chạy đủ 12 bước T15.1 trên UI thật hoặc đối chiếu toàn bộ Figma. Người chốt: TV1; cần TV2/TV5 và cả nhóm xác nhận sau hồi quy. Không đóng #26 khi thiếu kết quả ở các mục dưới.

## Bộ tài liệu

| Nội dung | Tài liệu | Tình trạng 24/11/2026 |
| --- | --- | --- |
| Đề bài và kế hoạch gốc | `QTKD_DATH.pdf`, `QTKD_DATH.xlsm` (sheet `Công việc`, `Phân công`) | Đã đọc; bảng kế hoạch gốc không dùng làm trạng thái task hiện hành |
| Phạm vi, Use Case, quy tắc, ma trận | [Phạm vi](us-scope.md), [Use Case](use-cases.md), [AC-01–26](us-rules-acceptance.md), [vai trò/quyền](role-permission-matrix.md) | Có trong repo; `AC-15`/`AC-20` chờ phân hệ khác |
| API và kiểm thử | [T03.3](t03-3-api-contract.md), [T13](t13-test-plan-and-test-cases.md) | Đã đối chiếu lại source tại `c10980c`; người yêu cầu chốt giữ 6 quyết định ngày 13/11, chờ TV3/TV4 và TV2/TV1 review tài liệu mới |
| Chạy hệ thống và UI | [README](../../README.md), [frontend README](../../src/frontend/README.md), [Figma/UI](../ui/figma-guidelines.md) | API chạy trên DB QA riêng, frontend test/build đạt; chưa có ảnh UI thật đối chiếu Figma |
| Kịch bản và kết quả | [Lời dẫn thuyết trình và demo](t15-2-demo-presentation-script.md), [phân vai từng người](../demo/README.md), [T15.1](t15-1-user-guide-acceptance-script.md), [QA từng phần](../qa/us20-partial-results.md), [hồi quy](../qa/us20-regression-results.md), [sổ bằng chứng](../qa/us20-closeout-2026-11-24.md) | Có lời dẫn, CI `main` và smoke API đạt, một phần UI Edge đã kiểm; chờ chạy đủ 12 bước, ảnh, đối chiếu Figma và TV5/TV1 xác nhận |

## Kịch bản demo trên DB sạch

1. Tạo DB thử nghiệm trống, đặt cấu hình bootstrap Admin qua biến môi trường tạm và khởi động API. Chỉ công bố username giả dùng cho demo; người chạy tự nhập mật khẩu, không đưa vào repo, ảnh hoặc log. Quan sát migration và seed 6 vai trò/35 quyền/Admin; khởi động lại để kiểm tra seed không ghi đè dữ liệu thay đổi.
2. Khởi động frontend Vite theo README, dùng đúng hostname `127.0.0.1`; trình duyệt A cho Admin, B cho người dùng thường. Đăng nhập Admin, đổi mật khẩu lần đầu, đăng nhập lại. Quan sát `kind:restricted → normal` và cookie phiên không lộ ra UI.
3. Ở màn người dùng: tìm/lọc/phân trang, tạo tài khoản thường, thử dữ liệu thiếu/trùng, xác nhận không có sửa thông tin tài khoản và Admin chỉ xem. Gán hai vai trò bằng thao tác riêng, gỡ một vai trò. Quan sát audit qua API.
4. Ở màn vai trò: xem 6 vai trò, tạo vai trò thử, sửa tên/mô tả, cấp rồi thu hồi `ROLE_VIEW`; trên cùng cookie B gọi `GET /api/roles` trước/sau để thấy `403 → 200 → 403`, không đăng nhập lại. Thử gọi API bị thiếu quyền trực tiếp.
5. Khóa tài khoản với lý do, kiểm tra phiên B cũ `401`; mở khóa và xác nhận phiên cũ vẫn `401`, đăng nhập mới được. Reset mật khẩu, kiểm tra bắt buộc đổi và audit không chứa bí mật. Đăng xuất một phiên, kiểm tra phiên khác còn sống; đổi mật khẩu thu hồi mọi phiên.
6. Trình bày ma trận AC trong [hồi quy](../qa/us20-regression-results.md). Ghi rõ `AC-15`/`AC-20` chờ workflow/hồ sơ, API hội thoại/AI là mẫu kỹ thuật. Không gọi hai AC đó là đạt nhờ demo quyền chức năng.

## Bằng chứng phải gắn trước khi đóng #26

- Commit `main` cuối, MR đã merge và pipeline backend/frontend đạt; test PostgreSQL không bị skip, build frontend đạt.
- Bảng kết quả T14.1/T14.2 có fixture, HTTP/UI/DB/audit, ảnh desktop/mobile đã bỏ cookie/mật khẩu, danh sách defect và lần chạy lại.
- Link Figma T04.1–T04.4 đã ghi trong [hướng dẫn UI](../ui/figma-guidelines.md), trong đó T04.2/T04.3 lấy từ bình luận bàn giao issue #9/#10. TV5/TV2 cần mở file, đối chiếu frame/Inspect và UI thật, rồi ghi sai khác đã sửa hoặc lý do chấp nhận.
- T03.3 ghi quyết định, người/ngày chốt; TV2/TV5 duyệt T13/T15.1; TV1/TV2/TV5 xác nhận bộ bàn giao và thời điểm demo.

Hiện các bằng chứng cuối trên chưa đầy đủ; file này là checklist bàn giao có thể rà soát, không phải tuyên bố hoàn thành task. Database `qa_us20_20261124150304317` là fixture smoke đã thao tác, không dùng thay DB demo/ nghiệm thu sạch của bước 1.
