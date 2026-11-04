# Khung US-20: người dùng và phân quyền

Các thư mục dưới đây dành cho mã nguồn US-20 trong project API hiện có:

| Thư mục | Trách nhiệm dự kiến |
| --- | --- |
| `Authentication/` | Đăng nhập, đổi mật khẩu, phiên đăng nhập và tài khoản hiện hành. |
| `Accounts/` | Danh sách, tìm kiếm, tạo, khóa/mở khóa và đặt lại mật khẩu tài khoản thường. |
| `Roles/` | Vai trò, danh mục quyền và gán/gỡ vai trò, cấp/thu hồi quyền. |
| `Authorization/` | Kiểm tra xác thực và quyền có hiệu lực trên từng request. |
| `Audit/` | Lưu vết thay đổi tài khoản, vai trò và quyền. |

Lớp lưu trữ và migration vẫn đặt dưới `Data/` theo cấu trúc hiện tại. Test US-20 đặt trong `tests/backend/HTTTHD.Tests/Identity/` theo các nhóm tương ứng. Khung này chưa triển khai chức năng hoặc chốt schema, hợp đồng API.
