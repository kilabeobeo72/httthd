# T03.1 — Đối chiếu hai nhóm Use Case đầu

**Issue:** [#5 — Vẽ Use Case Diagram và luồng nghiệp vụ](https://gitlab.com/ntuancuong2005/httthd/-/work_items/5)

**Phụ trách theo kế hoạch:** Quy (TV2), giữ nguyên trên Issue #5.
**Soạn hai nhóm UC đầu:** Cường (TV1), theo phân công trong cuộc trao đổi.
**Rà soát:** Quy (TV2), Dương (TV3), Kiên (TV4).
**Trạng thái tài liệu:** Bản bàn giao để nhóm rà soát; chưa coi là nghiệm thu T03.1.

## Căn cứ và ranh giới

- Đề bài tổng thể: `QTKD_DATH.pdf`, mục Quản trị hệ thống và nhật ký/truy vết; kế hoạch: `QTKD_DATH.xlsm`, sheet `Công việc` và `Phân công`, dòng T03.1.
- Phạm vi và đặc tả đã merge: [T01.1](us-scope.md), [T01.2](use-cases.md), [T01.3](us-rules-acceptance.md), [T02](role-permission-matrix.md). Các sơ đồ hội thoại cũ trong `docs/uml` chỉ là mẫu kỹ thuật.
- Nhóm 1 gồm `UC-01` đăng nhập, `UC-02` đăng xuất, `UC-03` tự đổi mật khẩu. Nhóm 2 gồm `UC-04` xem/tìm kiếm, `UC-05` tạo, `UC-07` khóa/mở, `UC-08` Admin reset mật khẩu. Không có `UC-06` hoặc sửa thông tin tài khoản.
- Ba tác nhân con người: khách chưa đăng nhập, người dùng nội bộ và Admin. Admin là người dùng nội bộ có quyền quản trị. Hệ thống thực hiện băm, kiểm tra quyền, thu hồi phiên và ghi audit; không phải tác nhân con người thứ tư.
- T03.1 mô tả hành vi quan sát được. Cấu trúc token, cache, schema, đường dẫn API và mã lỗi chi tiết thuộc T03.2/T03.3 hoặc task lập trình. API hội thoại hiện tại không đại diện cho US.

## Bảng đối chiếu UC

| Nhóm / UC | Tác nhân; tiền điều kiện | Điều kiện quyền | Luồng chính và trạng thái sau cùng | Quy tắc | AC |
| --- | --- | --- | --- | --- | --- |
| 1 / `UC-01` Đăng nhập | Khách chưa đăng nhập; có tài khoản hợp lệ | Không yêu cầu quyền trước đăng nhập | Username hoặc email + mật khẩu hợp lệ cho phiên thường. Tài khoản mới/reset chỉ nhận phiên hạn chế để đổi mật khẩu. Sai thông tin/Locked không có phiên. | `US-AUTH-01/02`, `US-PWD-03`, `US-ADMIN-01` | `AC-01/02/03/04/18/19` |
| 1 / `UC-02` Đăng xuất | Người dùng nội bộ có phiên thường hoặc phiên hạn chế | Xác thực phiên; không cần quyền vai trò riêng | Xác nhận đăng xuất, vô hiệu hóa phiên hiện tại, xóa dữ liệu phiên ở client, trở về đăng nhập. Request dùng phiên đó bị `401`. | `US-AUTH-02` | `AC-05` |
| 1 / `UC-03` Tự đổi mật khẩu | Người dùng nội bộ có phiên thường hoặc phiên hạn chế chưa thu hồi; tài khoản đang `Active`; biết mật khẩu hiện tại | `AUTH_CHANGE_PASSWORD` là khả năng nền của tài khoản đã xác thực, kể cả chưa có vai trò; tài khoản `Locked` bị chặn ở request tiếp theo | Kiểm tra mật khẩu hiện tại, mật khẩu mới và xác nhận; băm/lưu, xóa cờ bắt buộc đổi, thu hồi mọi phiên cũ; đăng nhập lại bằng mật khẩu mới. | `US-PWD-01/02/03/05`, `US-AUTH-02`, `US-AUDIT-01` | `AC-04/09/17/19/21` |
| 2 / `UC-04` Xem/tìm kiếm | Admin có phiên thường hợp lệ/chưa thu hồi; tài khoản Admin đang `Active` | `USER_VIEW`; phiên hạn chế và tài khoản `Locked` không được dùng API này | Danh sách phân trang, tìm kiếm/lọc; dữ liệu hiển thị không chứa mật khẩu/hash/token; CCCD che một phần theo T01.2. Không có thao tác sửa thông tin; API sửa tương ứng không được xử lý. Thiếu quyền `403`. | `US-ACC-02`, `US-AUTH-02` | `AC-05/06/08/22` |
| 2 / `UC-05` Tạo tài khoản | Admin có phiên thường hợp lệ/chưa thu hồi; tài khoản Admin đang `Active`; vào từ UC-04 | `USER_CREATE`; phiên hạn chế/tài khoản `Locked` bị từ chối; đích chỉ là tài khoản thường, không cấp `ADMIN` | Kiểm tra trường bắt buộc, định dạng, duy nhất và mật khẩu tạm; băm/lưu tài khoản `Active`, bật cờ đổi mật khẩu, gán các vai trò ban đầu đã chọn và ghi audit. Yêu cầu lỗi không tạo tài khoản. | `US-ACC-01/02/03`, `US-AUTH-02`, `US-PWD-03/04/05`, `US-ADMIN-01`, `US-AUDIT-01` | `AC-07/08/16/17/18/19/21/22` |
| 2 / `UC-07` Khóa/mở | Admin có phiên thường hợp lệ/chưa thu hồi; tài khoản Admin đang `Active`; đích là tài khoản thường | `USER_LOCK`; phiên hạn chế/tài khoản `Locked` bị từ chối | Khóa cần lý do, chuyển `Locked`, thu hồi mọi phiên; request sau đó bị từ chối. Mở khóa chuyển `Active` nhưng chỉ phiên đăng nhập mới dùng được; cả hai thao tác ghi audit. | `US-ACC-02`, `US-AUTH-02`, `US-PERM-01`, `US-ADMIN-01`, `US-AUDIT-01` | `AC-04/08/11/16/18` |
| 2 / `UC-08` Admin reset | Admin có phiên thường hợp lệ/chưa thu hồi; tài khoản Admin đang `Active`; đích là tài khoản thường | `USER_RESET_PASSWORD`; phiên hạn chế hoặc tài khoản Admin `Locked` bị từ chối | Admin tự đặt mật khẩu tạm đạt chuẩn; băm/lưu, bật cờ đổi mật khẩu, đồng thời chuyển tài khoản đích `Locked` sang `Active` nếu cần, thu hồi mọi phiên cũ và ghi audit trạng thái trước/sau không chứa bí mật. Sau đó người dùng đăng nhập mới bằng mật khẩu tạm và chỉ nhận phiên hạn chế để đổi mật khẩu. | `US-PWD-01/02/03/04/05`, `US-AUTH-02`, `US-ADMIN-01`, `US-AUDIT-01` | `AC-08/10/16/17/18/21` |

## Các nhánh bắt buộc trong sơ đồ

| Nhánh | Kết quả cần thể hiện |
| --- | --- |
| Thiếu thông tin đăng nhập | Báo trường thiếu ở client, không gửi yêu cầu; không tạo phiên. |
| Username/email không tồn tại hoặc mật khẩu sai | Một thông báo xác thực chung, không lộ thành phần sai; không tạo phiên. |
| Mật khẩu đúng nhưng tài khoản `Locked` | Từ chối đăng nhập; mọi request có phiên cũ cũng bị từ chối. |
| `require_password_change = true` | Phiên hạn chế chỉ cho đổi mật khẩu/đăng xuất; không vào chức năng khác. Đổi xong phải đăng nhập lại. |
| Đăng xuất hoặc đổi/reset mật khẩu | Phiên bị thu hồi không dùng lại được; đổi/reset thu hồi **tất cả** phiên cũ của tài khoản. |
| Tài khoản thiếu quyền quản lý | API trả `403`, không thay đổi dữ liệu; chưa có phiên hợp lệ trả `401`. |
| Phiên hạn chế hoặc tài khoản đang `Locked` gọi API quản lý trực tiếp | Từ chối request, không hiển thị/đổi dữ liệu; mã phản hồi cụ thể ghi trong hợp đồng API T03.3. Sau khi mở khóa phải đăng nhập mới. |
| Tạo tài khoản trùng username/email/CCCD/SĐT hoặc mật khẩu yếu | Nêu trường cần sửa, không lưu tài khoản, không thay đổi phiên đang hợp lệ. Email hợp lệ ngoài Gmail được chấp nhận. |
| Tạo/reset/khóa tài khoản Admin hoặc cấp vai trò `ADMIN` qua US | Từ chối; Admin ban đầu chỉ có trong dữ liệu khởi tạo và tự đổi mật khẩu được. |
| Khóa thiếu lý do hoặc trạng thái đích đã đạt | Không đổi trạng thái hoặc phiên; báo điều kiện chưa đạt/trạng thái hiện tại. |
| Reset tài khoản thường đang `Locked` | Popup cảnh báo reset sẽ đồng thời mở khóa. Chỉ khi toàn bộ kết quả reset được bảo đảm mới chuyển sang `Active`, thu hồi mọi phiên cũ, bật cờ bắt buộc đổi mật khẩu và ghi audit. Hủy hoặc lỗi ở bất kỳ bước nào không để lại thay đổi từng phần. |
| Audit khi tạo/reset/khóa/mở/đổi mật khẩu | Có người thực hiện, thời điểm, đối tượng, trạng thái trước/sau phù hợp; không chứa mật khẩu rõ, hash hoặc token. |

## Bàn giao và điểm cần rà soát

- Sơ đồ Use Case: `../uml/us-auth-use-cases.puml`, `../uml/us-account-use-cases.puml`.
- Luồng nghiệp vụ: `../uml/us-auth-flows.puml`, `../uml/us-account-flows.puml`.
- **Quy:** rà ranh giới UC và vai trò tác nhân.
- **Dương:** đối chiếu bước nghiệp vụ với hợp đồng API T03.3, đặc biệt phân biệt `401`/`403` và quyền `USER_*`.
- **Kiên:** kiểm tra trạng thái form, danh sách, thông báo lỗi và điểm chuyển hướng phục vụ giao diện.
- **Cường:** chốt quyết định nghiệp vụ còn mở với TV1 và cập nhật Issue #5.
- **Điểm cần chốt ở T03.3:** Khi chọn vai trò ban đầu trong UC-05, yêu cầu `ROLE_ASSIGN` bổ sung hay chỉ `USER_CREATE`? T02 cấp cả hai cho Admin, nhưng cần ghi rõ trong hợp đồng API. Không tự mở rộng quyền trong T03.1.
- **Đã chốt với TV1 ngày 30/10/2026:** UC-08 reset thành công đồng thời mở khóa tài khoản thường đang `Locked`; lần đăng nhập mới bằng mật khẩu tạm chỉ được vào luồng đổi mật khẩu. UC-07 vẫn cho phép mở khóa trực tiếp không cần reset.
- **Ghi chú nguồn:** Đầu tài liệu T01.3 còn câu mô tả bản rà soát/MR cũ dù các Issue phụ thuộc đã Closed; dùng các quy tắc/AC đã ghi trong tài liệu và yêu cầu TV1 xác nhận lại câu trạng thái khi rà soát.

## Kiểm tra bản vẽ

- PlantUML 1.2024.3; `-checkonly` cho cả bốn file `.puml` kết thúc mã 0.
- Render PNG bằng `java -jar <plantuml.jar> -tpng -o <render-folder> <4 file .puml>`; đã mở và kiểm tra đủ chín sơ đồ/luồng, gồm quan hệ `<<extend>>`, chữ tiếng Việt, nhánh và bố cục.
- `git diff --check` chạy trước commit local.
