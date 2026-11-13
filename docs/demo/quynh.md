# Quỳnh (TV5) — Figma, test case và kiểm thử

**Thời lượng:** 3–4 phút, sau Quy. **Theo kế hoạch:** T04.1–T04.4 thiết kế bốn nhóm màn hình; T13 viết test case/dữ liệu; T14.1 kiểm thử từng phần; T14.2 hồi quy tổng thể. TV5 còn phối hợp rà quy tắc/AC và UI. Xem [bảng phân vai](README.md).

## Chuẩn bị màn hình

Mở [hướng dẫn Figma/UI](../ui/figma-guidelines.md), bốn file Figma bên dưới, [AC](../requirements/us-rules-acceptance.md), [T13](../requirements/t13-test-plan-and-test-cases.md), [QA từng phần](../qa/us20-partial-results.md) và [QA hồi quy](../qa/us20-regression-results.md). Kiểm tra quyền truy cập Figma trước buổi nói; nếu không mở được file, chỉ đưa link bàn giao và nói rõ chưa đối chiếu frame/Inspect.

| Task | Link mở khi trình bày | Điểm cần chỉ trên thiết kế, nếu frame thực sự hiển thị |
| --- | --- | --- |
| T04.4 | [Đăng nhập](https://www.figma.com/design/fyAYUBnTLKRm3fB3kXkkOL/Untitled?node-id=0-1) | Trường định danh/mật khẩu, hiển thị mật khẩu, ghi nhớ phiên, lỗi và trạng thái đang xử lý. |
| T04.1 | [Quản lý tài khoản](https://www.figma.com/design/ZGKVyD75yJDA4nhbxzQ1nA/Untitled?node-id=0-1) | Danh sách, tìm/lọc, tạo tài khoản, khóa/mở, reset, trạng thái trống/tải/lỗi. |
| T04.2 | [Danh mục vai trò](https://www.figma.com/design/aftEngHVMDK0EFzrNZXMn3/Untitled?t=TM21dMurPnaX4Y4r-1) | Danh sách, chi tiết, tạo và sửa tên/mô tả vai trò. |
| T04.3 | [Gán vai trò và ma trận quyền](https://www.figma.com/design/aftEngHVMDK0EFzrNZXMn3/Untitled?node-id=0-1&t=23ZcYIeN9ywbUw5b-1) | Drawer gán vai trò, quyền hợp, cấp/thu hồi quyền và xác nhận lưu. |

## Kịch bản nói và chỉ màn hình

| Mốc | Màn hình/thao tác | Lời nói có thể đọc | Bằng chứng cần chỉ |
| --- | --- | --- | --- |
| 0:00–1:25 | Bốn link trong `figma-guidelines.md`; mở lần lượt T04.4 → T04.1 → T04.2 → T04.3 | “Từ Use Case, chúng tôi chia giao diện theo bốn nhóm: xác thực, tài khoản, vai trò và gán vai trò/cấp quyền. Với mỗi nhóm, tôi kiểm tra cả màn chính và trạng thái lỗi, trống, đang tải, xác nhận. Thiết kế là đầu vào để Kiên tích hợp UI thật.” | Chỉ frame thật nếu mở được; nếu không, dùng bảng link và nói đây là danh mục file bàn giao. |
| 1:25–2:00 | Mở phần ghi chú của `figma-guidelines.md` | “Có hai điểm đã chốt khác với chữ trong kế hoạch ban đầu: US không sửa thông tin tài khoản; tạo tài khoản xong mới gán vai trò. Link vai trò T04.2/T04.3 được ghi từ bàn giao issue #9/#10. Việc so sánh pixel và Inspect với UI còn cần thực hiện.” | Ranh giới thiết kế và phần chưa xác minh. |
| 2:00–2:50 | `t13-test-plan-and-test-cases.md`, một ca xác thực, một ca quyền, một ca audit | “T13 chuyển AC thành ca có tiền điều kiện, dữ liệu, bước chạy, kết quả mong đợi. Ví dụ đăng nhập sai không tạo phiên; thiếu quyền bị API từ chối; đổi quyền có hiệu lực với cùng cookie; audit không lộ mật khẩu.” | Chỉ `TC-AUTH-03`, `TC-ROLE-05`/`TC-SEC-02`, `TC-AUD-01`. |
| 2:50–3:40 | `us20-regression-results.md`, bảng AC | “Bộ test tự động đã chạy cho backend, frontend và PostgreSQL. Bảng này tách kết quả tự động khỏi phần còn cần chạy UI thật, đối chiếu Figma, HTTP/DB/audit và xác nhận TV5/TV1. AC-15, AC-20 chờ phân hệ khác. Tôi không đánh dấu đạt toàn bộ khi chưa có biên bản chạy cuối.” | Chỉ cột “Còn cần trước khi đánh dấu đạt”; nêu ca `TC-ACC-12` fault injection còn thiếu nếu được hỏi. |

## Nếu trực tiếp ghi kết quả trong buổi demo

Ghi commit `main`, phiên bản trình duyệt, DB thử nghiệm, dữ liệu giả, bước T15.1, kết quả **thực thấy**, mã HTTP, ảnh đã che bí mật, lỗi và người sửa. Với lỗi, ghi bước tái hiện và chạy lại sau sửa. Bài nói có thể chỉ vào [T15.1](../requirements/t15-1-user-guide-acceptance-script.md); không đổi kết quả kỳ vọng thành “đạt” chỉ vì người trình bày thao tác thành công một lần.

## Khi bị hỏi

- **“Figma đã khớp UI 100% chưa?”** “Chưa có bằng chứng mở file và đối chiếu trực quan/Inspect cuối cùng trong hồ sơ QA. Tôi sẽ ghi chênh lệch khi kiểm tra bản chạy thật.”
- **“Test tự động xanh thì đủ nghiệm thu chưa?”** “Chưa. Cần kiểm tra giao diện, luồng trên hai profile, API/DB/audit và xác nhận của người phụ trách.”
- **“Màn audit ở đâu?”** “T12.2 hiện có API tra cứu; frontend chưa có màn audit riêng.”

**Câu chuyển:** “Sau thiết kế và cách kiểm tra, Dương sẽ chỉ cấu trúc dữ liệu, các endpoint và cơ chế kiểm tra quyền thực thi.”
