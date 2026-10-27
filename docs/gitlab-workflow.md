# Quy tắc làm việc trên GitLab cho US

## Nguồn và phạm vi

- Kế hoạch gốc: `docs/requirements/QTKD_DATH.xlsm`, sheet `Công việc` và `Phân công`.
- Đề bài tổng thể: `docs/requirements/QTKD_DATH.pdf`.
- GitLab Issue là nơi cập nhật tiến độ hằng ngày. Không cập nhật trạng thái song song ở bảng tính; chỉ sửa kế hoạch gốc khi nhóm quyết định đổi phân công hoặc hạn.

## Issue và board

- Mỗi mã task trong bảng kế hoạch tương ứng một Issue: `[T06] Lập trình API đăng nhập và xác thực người dùng`.
- Mỗi Issue có một người chính, hạn, milestone của sprint, tiêu chí bàn giao và phụ thuộc. Người phối hợp được ghi trong mô tả hoặc nhắc tới khi cần rà soát.
- Một board `US` dùng `Open → Doing → Review → Closed`. `Review` chỉ dùng khi có kết quả cần người khác kiểm tra; việc hoàn tất không cần rà soát riêng có thể đóng trực tiếp.
- Chỉ đóng Issue khi có bằng chứng bàn giao: Merge Request đã merge, link tài liệu/Figma, hoặc kết quả kiểm thử. Không đóng chỉ vì đã hết thời gian dự kiến.
- Nếu bị chặn, ghi ngắn gọn trong Issue: đang chờ gì, ai cung cấp và khi nào cần. Người chính vẫn chịu trách nhiệm theo dõi.

## Nhánh và Merge Request

- `main` là nhánh chung để chạy và nghiệm thu. Không tạo nhánh cố định theo người hoặc theo sprint.
- Chỉ tạo nhánh khi bắt đầu sửa file trong repository. Tạo từ `main` mới nhất và đặt tên `<số-Issue>-<mã-task>-<mô-tả-ngắn>`, ví dụ `12-t06-login-auth`.
- Một nhánh/Merge Request nên chứa một phần bàn giao có thể rà soát. Một Issue về Figma hoặc kiểm thử ngoài repository không cần nhánh.
- Merge Request trỏ vào `main`, liên kết Issue và ghi cách kiểm tra. Dùng `Closes #<số-Issue>` khi merge đồng nghĩa với hoàn tất task; nếu còn việc, chỉ liên kết Issue mà chưa tự đóng.
- Người phối hợp hoặc người được giao rà soát kiểm tra kết quả; code cần CI build/test đạt trước khi merge. Xóa nhánh ngắn hạn sau khi merge.

## Nhịp theo dõi

- Mỗi người cập nhật Issue của mình khi bắt đầu, khi cần rà soát và khi hoàn tất; ghi ngay nếu bị chặn.
- Nhóm trưởng xem board hằng ngày, ưu tiên việc đến hạn và phụ thuộc đang chặn người khác. Sprint 1 cần chốt ngày 28/10/2026; toàn bộ bài nộp ngày 06/11/2026.
