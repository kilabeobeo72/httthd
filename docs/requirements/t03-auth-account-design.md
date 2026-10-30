# T03.2 — Thiết kế lớp và trình tự cho hai nhóm Use Case đầu

**Phạm vi:** UC-01, UC-02, UC-03 (xác thực) và UC-04, UC-05, UC-07, UC-08 (tài khoản). Đây là phần thiết kế của T03.2 cho hai nhóm đầu, chưa phải toàn bộ T03.2 và chưa phải chức năng đã lập trình.

**Phân công theo `QTKD_DATH.xlsm`, sheet `Công việc` và `Phân công`:** Quy (TV2) phụ trách T03.2; Dương (TV3) và Kiên (TV4) phối hợp. Bản này cần được nhóm đối chiếu với thiết kế dữ liệu, API và giao diện trước khi nghiệm thu.

## Căn cứ

- `QTKD_DATH.pdf`: nghiệp vụ quản trị hệ thống và yêu cầu sơ đồ UML class/sequence, nhật ký/truy vết.
- `QTKD_DATH.xlsm`: T03.2 phụ thuộc T01.2, T02, T03.1 và phải phù hợp thiết kế nghiệp vụ, dữ liệu, lập trình.
- [Đặc tả Use Case](use-cases.md), [quy tắc và tiêu chí nghiệm thu](us-rules-acceptance.md), [ma trận quyền T02](role-permission-matrix.md), [đối chiếu T03.1](t03-auth-account-traceability.md).
- `README.md` và `src/backend/HTTTHD.Api/Data/AppDbContext.cs`: code/migration hiện tại chỉ có luồng hội thoại mẫu. Các lớp và cổng dữ liệu US bên dưới là **đề xuất thiết kế**, chưa tồn tại trong code hoặc schema.

## Sản phẩm

| File | Nội dung |
| --- | --- |
| [Sơ đồ lớp](../uml/us-auth-account-classes.puml) | Mô hình lớp nghiệp vụ và các lớp điều phối/cổng dữ liệu đề xuất. `Role`/`Permission` chỉ là tham chiếu T02 để kiểm tra quyền và gán vai trò ban đầu; chưa thiết kế đầy đủ nhóm UC vai trò/quyền. |
| [Trình tự xác thực](../uml/us-auth-sequences.puml) | Ba sơ đồ riêng cho UC-01, UC-02, UC-03. |
| [Trình tự tài khoản](../uml/us-account-sequences.puml) | Bốn sơ đồ riêng cho UC-04, UC-05, UC-07, UC-08. |

| UC | Tương tác chính | Quy tắc/AC cần kiểm tra |
| --- | --- | --- |
| UC-01 | Xác thực username/email, kiểm tra `Locked`, hợp quyền ban đầu để hiển thị, tạo phiên `Normal`/`Restricted` và ghi nhật ký đăng nhập | `US-AUTH-01/02`, `US-PWD-03`, `AC-01/02/03/04/18/19` |
| UC-02 | Thu hồi phiên hiện tại kể cả `Restricted`, xóa dữ liệu phiên client | `US-AUTH-02`, `AC-05` |
| UC-03 | Kiểm tra mật khẩu hiện tại và chính sách mật khẩu mới; lưu hash, tắt cờ, thu hồi mọi phiên, audit trong một giao dịch | `US-PWD-01/02/03/05`, `US-AUDIT-01`, `AC-09/17/19/21` |
| UC-04 | Kiểm tra `USER_VIEW` hiện hành; phân trang 10, tìm/lọc, projection an toàn, che CCCD | `US-ACC-02`, `AC-05/06/08/22` |
| UC-05 | Kiểm tra cả `USER_CREATE` và `ROLE_ASSIGN`, tính hợp lệ/duy nhất, vai trò thường, hash, tạo Active với cờ đổi mật khẩu và audit nguyên tử | `US-ACC-01/02/03`, `US-PWD-03/04/05`, `AC-07/08/16/17/18/19/21/22` |
| UC-07 | `USER_LOCK`; xác nhận hoặc hủy; khóa có lý do và thu hồi mọi phiên, hoặc mở khóa không khôi phục phiên; audit | `US-ACC-02`, `US-PERM-01`, `AC-04/08/11/16/18` |
| UC-08 | `USER_RESET_PASSWORD`; nếu Locked thì cảnh báo và xác nhận; lưu hash mới, chuyển Active, bật cờ, thu hồi mọi phiên, audit nguyên tử | `US-PWD-01/02/03/04/05`, `AC-08/10/16/17/18/21` |

## Ràng buộc xuyên suốt

- `CurrentAccessPolicy` kiểm tra phiên, trạng thái `Active` và quyền hiệu lực **trên từng request**. Tài khoản `Locked` phủ quyết mọi quyền; phiên đã thu hồi không dùng lại. Phiên `Restricted` chỉ vào UC-03 hoặc UC-02. `AUTH_CHANGE_PASSWORD` là khả năng nền của tài khoản đã xác thực, kể cả chưa có vai trò. Hợp quyền ở UC-01 chỉ phục vụ hiển thị ban đầu, không thay thế kiểm tra quyền hiện hành.
- Thiếu phiên hợp lệ dẫn tới từ chối xác thực; có phiên thường hợp lệ nhưng thiếu quyền quản lý dẫn tới `403`. Mã phản hồi chi tiết cho các trạng thái khác thuộc hợp đồng API T03.3.
- Các thao tác ghi account/session/audit trong sơ đồ dùng `UnitOfWork` để thể hiện yêu cầu **hoặc hoàn tất toàn bộ, hoặc không để lại thay đổi từng phần**. Khả năng dùng cùng một giao dịch PostgreSQL cho ba loại bản ghi là đề xuất kỹ thuật cần TV3 kiểm tra khi chốt schema/API.
- `AuditRecord` là bản ghi thêm mới, chỉ chứa metadata an toàn; tuyệt đối không lưu mật khẩu hiện tại/tạm/mới, hash hoặc token. UC-08 ghi cả trạng thái trước/sau để thấy việc mở khóa; UC-07 ghi lý do khóa.
- `UserAccount` không chứa mật khẩu rõ. `AccountListItem` là projection an toàn cho UC-04, che CCCD và không mang hash/token. Các ràng buộc duy nhất username, email, CCCD, SĐT phải được bảo đảm cả khi hai yêu cầu tạo đồng thời.
- US không tạo, khóa, reset tài khoản Admin hoặc gán vai trò `ADMIN`. Không có UC-06 hay luồng sửa thông tin tài khoản. Không đưa các sơ đồ hội thoại mẫu đang có trong `docs/uml` vào phạm vi US.

## Điểm cần chốt trước T03.3/lập trình

**Đã chốt với TV1 ngày 30/10/2026:** UC-05 khi tạo tài khoản và gán vai trò ban đầu cần đồng thời `USER_CREATE` và `ROLE_ASSIGN`.

1. **Giao dịch và lưu phiên:** cần thống nhất bảng phiên có thể thu hồi, ràng buộc unique, biên giao dịch account/session/audit và cách chống thay đổi trạng thái/quyền giữa bước kiểm tra với commit. Thiết kế đề xuất lưu phiên có thể thu hồi trong PostgreSQL; đây chưa phải schema được duyệt.
2. **Hợp đồng API T03.3:** đường dẫn, payload, mã lỗi chi tiết và cơ chế xác nhận reset Locked cần được chốt. Trước khi commit reset phải kiểm tra lại phiên/quyền, target và trạng thái trong cùng luồng ghi để tránh dùng xác nhận cũ.

## Kiểm tra

Render và kiểm tra cú pháp PlantUML cho đủ hai sơ đồ lớp và bảy sơ đồ trình tự. Đối chiếu từng nhánh lỗi, quyền, trạng thái, phiên và audit với bảng trên trước khi bàn giao cho Quy/Dương/Kiên rà soát.
