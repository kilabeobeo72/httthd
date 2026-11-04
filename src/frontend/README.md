# Khung frontend

Thư mục này dành cho giao diện US quản lý người dùng và phân quyền. Công nghệ frontend chưa được chốt, nên hiện chỉ có khung thư mục:

| Thư mục | Trách nhiệm dự kiến |
| --- | --- |
| `src/app/` | Khởi tạo ứng dụng và điều hướng. |
| `src/features/auth/` | Đăng nhập và đổi mật khẩu. |
| `src/features/users/` | Danh sách, tạo, khóa/mở khóa và đặt lại mật khẩu tài khoản. |
| `src/features/roles/` | Vai trò, gán vai trò và cấp/thu hồi quyền. |
| `src/shared/` | API client và thành phần giao diện dùng chung. |

Khi nhóm chọn framework, khởi tạo project frontend tại đây và bổ sung lệnh build/test vào CI.
