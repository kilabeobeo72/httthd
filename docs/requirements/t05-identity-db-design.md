# T05: thiết kế CSDL và dữ liệu khởi tạo US

**Phạm vi:** thêm cấu trúc người dùng, vai trò, quyền, phiên và audit vào `AppDbContext` hiện có. Migration chỉ thêm bảng US, giữ nguyên hai bảng hội thoại mẫu. Chưa triển khai API T06–T12.

## Mô hình

- `UserAccounts`: username không chứa `@`, email hợp lệ, họ tên, CCCD 12 số, điện thoại 10 số, password hash, `Active`/`Locked`, cờ bắt buộc đổi mật khẩu, cờ Admin khởi tạo và thời điểm tạo. Username và email dùng PostgreSQL `citext` để unique/lookup không phân biệt hoa thường; input được trim ở API/seed. CCCD, điện thoại unique.
- `Roles`, `Permissions`: mã bất biến và tên/mô tả. Quyền có cờ `RequiresContext` cho các quyền cần kiểm tra người phụ trách/workflow ở vai trò nghiệp vụ; Admin được xem toàn bộ theo T02. `UserRoles`, `RolePermissions` có khóa ghép, FK. Không dựa vào quyền lưu trong phiên.
- `AuthSessions`: chỉ lưu SHA-256 token dạng hex, không lưu token rõ; loại `Normal`/`Restricted`, cờ nhớ phiên, thời điểm cấp/hết hạn/thu hồi. Ràng buộc hết hạn sau thời điểm cấp và phiên hạn chế không được nhớ. Thời hạn 8 giờ/7 ngày do T06 tạo phiên; DB lưu mốc tuyệt đối.
- `AuditRecords`: actor có thể rỗng khi hệ thống khởi tạo; `TargetType`/`TargetId` định danh đối tượng đích là tài khoản, vai trò hoặc đối tượng khác, `TargetAccountId` giúp FK/tra cứu tài khoản; action, UTC, before/after JSON và reason. Audit writer T12 chỉ thêm record, không ghi mật khẩu, hash hoặc token.

## Seed

Seed sáu vai trò gốc, toàn bộ mã quyền T02 và các liên kết trong ma trận ban đầu. Dùng mã ổn định; nếu đã có mã/quan hệ thì không cập nhật cấu hình hiện hữu. Bootstrap Admin chỉ tạo một lần khi chưa có Admin khởi tạo. Lấy username, email, họ tên, CCCD, SĐT và mật khẩu từ biến môi trường; password được băm bằng `PasswordHasher<object>` tương thích T06. Không đặt mật khẩu mẫu trong repo. Thiếu cấu hình khi chưa có Admin thì báo lỗi rõ.

## Kiểm chứng

Migration trên DB trắng và DB đã có demo; seed lần một/lần hai; case-insensitive uniqueness; username chứa `@`; password chỉ có hash; seed lại giữ thay đổi vận hành. Không chạy migration trên DB người dùng khi chưa xác định đó là DB thử nghiệm.
