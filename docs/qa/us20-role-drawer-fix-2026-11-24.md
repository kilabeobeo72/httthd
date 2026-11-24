# US-20: kiểm tra giao diện gán vai trò trên Edge (24/11/2026)

- Nền kiểm tra: `main` tại `c22dec57`, PostgreSQL 17 trong database QA cô lập `qa_us20_live_20261124`, dữ liệu tài khoản giả. API chạy ở `127.0.0.1:5000`, Vite ở `127.0.0.1:5173`.
- Lỗi thấy trên Edge: trong màn Quản lý người dùng, bấm gán vai trò cho tài khoản thường thì nội dung bảng xuất hiện ở cuối trang, không có lớp phủ và không có kiểu trình bày. Nguyên nhân: `UserRoleAssignDrawer` dùng các class trong `roleManagement.css` nhưng tuyến Quản lý người dùng không tải CSS này; CSS trước đó chỉ được nhập bởi màn Quản lý vai trò.
- Sửa: nhập `roleManagement.css` ngay tại `UserRoleAssignDrawer.tsx` để thành phần có kiểu khi được mở từ màn Quản lý người dùng.
- Kiểm lại trên Edge: bảng mở ở mép phải với lớp phủ; chọn SALES cho tài khoản QA cho xem trước 17 quyền; lưu báo thành công; danh sách hiện vai trò Kinh doanh. Màn Quản lý vai trò vẫn hiển thị 6 vai trò, 1 vai trò được bảo vệ, 2 nhân sự đã phân vai trò.
- Kiểm tra tự động sau sửa: `pnpm build` đạt; 12/12 ca trong `UserRoleAssignDrawer.test.tsx` và `UserManagement.test.tsx` đạt; `git diff --check` sạch. Trước sửa, baseline của `main` đạt 116/116 backend và 66/66 frontend; thay đổi này chỉ là CSS import, chưa chạy lại toàn bộ backend.

Đây là bằng chứng sửa lỗi giao diện T11 (#18), chưa thay thế các ca Figma, responsive, bàn phím và xác nhận của thành viên phụ trách để đóng toàn bộ issue.
