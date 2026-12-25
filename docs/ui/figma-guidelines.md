# Hướng dẫn UI và Figma cho US quản lý người dùng

**Gói A — luồng màn hình ngày 25/12/2026.** Chi tiết hợp đồng có khu vực Vòng đời hợp đồng để tra thời hạn thực tế, mở bản sửa, lập phụ lục hoặc đề nghị hủy theo quyền. Màn phụ lục có nhóm ngày áp dụng, thời hạn, điều khoản thanh toán và dịch vụ. Màn yêu cầu hủy hiển thị lý do và ngày dự kiến. Cả hai màn dùng lại tiến độ duyệt và nội dung đã trình, mở được từ danh sách Việc cần duyệt. Xem [thiết kế F2/F3](../requirements/f2-f3-contract-lifecycle-design.md).

Nguồn nghiệp vụ là [đề bài](../requirements/QTKD_DATH.pdf), kế hoạch `QTKD_DATH.xlsm` (sheet `Công việc`, `Phân công`), [Use Case](../requirements/use-cases.md) và [quy tắc đã chốt](../requirements/us-rules-acceptance.md). Luồng hội thoại/AI trong bộ khung ban đầu chỉ là mẫu kỹ thuật, không phải màn hình của US này.

## Link Figma nộp lại

- [US01](https://www.figma.com/design/QDdVmLmezpImYHRJeq0Yxk/Untitled?node-id=0-1&t=5tw0UUW4gQLYgMGq-1)
- [US03](https://www.figma.com/design/qWVmQ3ycilKQXIgcYdMeAX/Untitled?node-id=0-1&t=8MafHCdFaYL4c7xg-1)

## Thiết kế đang tham chiếu

| Task | Figma | Giao diện trong repository |
| --- | --- | --- |
| T04.4 đăng nhập | [Màn đăng nhập](https://www.figma.com/design/fyAYUBnTLKRm3fB3kXkkOL/Untitled?node-id=0-1) | `src/frontend/src/features/auth/` — đăng nhập, ghi nhớ phiên, đổi mật khẩu. |
| T04.1 quản lý người dùng | [Màn quản lý tài khoản](https://www.figma.com/design/ZGKVyD75yJDA4nhbxzQ1nA/Untitled?node-id=0-1) | `src/frontend/src/features/users-preview/` — bản xem trước dùng dữ liệu giả lập. |
| T04.2 quản lý vai trò | [Danh mục và biểu mẫu vai trò](https://www.figma.com/design/aftEngHVMDK0EFzrNZXMn3/Untitled?t=TM21dMurPnaX4Y4r-1) | `src/frontend/src/features/roles/` — danh mục, tạo và sửa vai trò. |
| T04.3 gán vai trò và cấp quyền | [Gán vai trò và ma trận quyền](https://www.figma.com/design/aftEngHVMDK0EFzrNZXMn3/Untitled?node-id=0-1&t=23ZcYIeN9ywbUw5b-1) | `src/frontend/src/features/roles/` — drawer gán vai trò, xem trước quyền hợp, ma trận và xác nhận lưu. |

Font Inter (gồm tiếng Việt), màu, focus và khoảng cách dùng chung ở `src/frontend/src/shared/styles/`; icon và điều khiển dùng chung ở `src/frontend/src/shared/ui/`. Màn quản lý cần có danh sách, tìm kiếm theo họ tên/username/email/CCCD/SĐT, lọc trạng thái và vai trò, phân trang 10 hàng, che CCCD; hộp thoại tạo, khóa/mở khóa và reset mật khẩu. Theo [US-ACC-02](../requirements/us-rules-acceptance.md), **không có thao tác sửa thông tin tài khoản** dù kế hoạch T04.1/T10 ban đầu có nhắc “sửa”. API/UI hiện tạo tài khoản trước, rồi gán nhiều vai trò không gồm `ADMIN` bằng thao tác riêng có quyền `ROLE_ASSIGN`; người yêu cầu đã chốt giữ luồng hai bước này ngày 13/11/2026.

Khi review, kiểm tra trạng thái trống, đang tải, lỗi tải và kết quả thao tác; kiểm tra desktop/mobile, cuộn ngang bảng trên màn hẹp, focus bàn phím và nội dung hộp thoại. Bản xem trước tại `?preview=users` chỉ minh họa UI, không đọc tài khoản thật hoặc lưu thay đổi. Luồng đăng nhập demo và các giới hạn được ghi trong [bàn giao T10](../requirements/t10-user-management-ui-handoff.md).

Hai link T04.2/T04.3 lấy từ bình luận bàn giao của TV5 ở [issue #9](https://gitlab.com/ntuancuong2005/httthd/-/work_items/9) và [issue #10](https://gitlab.com/ntuancuong2005/httthd/-/work_items/10). Bình luận mô tả danh mục 6 vai trò, biểu mẫu tạo/sửa, drawer gán nhiều vai trò với quyền hợp, ma trận quyền theo phân hệ và xác nhận lưu. Ngày 24/11 đã mở canvas T04.3 trên Edge và đối chiếu cấu trúc chính với UI chạy thật theo [sổ bằng chứng](../qa/us20-closeout-2026-11-24.md); chưa rà đủ trạng thái, prototype và giá trị pixel trong Inspect. TV5/TV2 vẫn cần xác nhận trước khi nghiệm thu T10/T11.
