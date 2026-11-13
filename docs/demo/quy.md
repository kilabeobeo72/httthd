# Quy (TV2) — nghiệp vụ chi tiết, ma trận quyền và UML

**Thời lượng:** 3–4 phút, sau phần mở của Cường. **Theo kế hoạch:** T01.2 Use Case, T02 ma trận vai trò/quyền, T03.1 Use Case Diagram và luồng, T03.2 Class/Sequence Diagram; phối hợp rà T01.3, T03.3, Figma và nghiệm thu. Xem [bảng phân vai](README.md).

## Chuẩn bị màn hình

Mở [phạm vi US](../requirements/us-scope.md), [Use Case](../requirements/use-cases.md), [quy tắc/AC](../requirements/us-rules-acceptance.md), [ma trận quyền](../requirements/role-permission-matrix.md), [sơ đồ Use Case xác thực](../uml/us-auth-use-cases.puml), [sơ đồ Use Case tài khoản](../uml/us-account-use-cases.puml), [sơ đồ vai trò/quyền](../uml/us-role-permission-use-cases.puml), [sơ đồ trình tự xác thực](../uml/us-auth-sequences.puml) và [truy vết sơ đồ](../requirements/t03-role-audit-traceability.md). Nếu máy có PlantUML, mở bản render; nếu không, dùng file nguồn và chỉ các tác nhân/mũi tên chính.

## Kịch bản nói và chỉ màn hình

| Mốc | Màn hình/thao tác | Lời nói có thể đọc | Kết luận cần để người xem thấy |
| --- | --- | --- | --- |
| 0:00–0:40 | `us-scope.md`, phần mục tiêu/phạm vi | “US được chọn làm nền cho các phân hệ logistics: xác định tài khoản, phiên và quyền chức năng. Phần này bao gồm đăng nhập, cấp tài khoản nội bộ, mật khẩu, vai trò, phân quyền và lưu vết; không bao gồm tự đăng ký công khai hay CRUD hợp đồng, thanh toán.” | Ranh giới của US rõ ràng. |
| 0:40–1:35 | `use-cases.md`, mục UC-01, UC-05, UC-10/11 | “Mỗi Use Case ghi tác nhân, tiền điều kiện, luồng chính, ngoại lệ. Ví dụ, Admin tạo tài khoản thường ở UC-05 nhưng việc gán vai trò là UC-11 riêng. UC-10 cấp/thu hồi quyền trên vai trò; một tài khoản có thể nhận nhiều vai trò.” | Người xem hiểu luồng hai bước và ngoại lệ. |
| 1:35–2:25 | `role-permission-matrix.md`, phần quyền US và bảng vai trò | “Chúng tôi chuẩn hóa quyền theo mã chức năng như `USER_CREATE`, `ROLE_ASSIGN`, `PERM_ASSIGN`. Sáu vai trò gốc có tập quyền khác nhau. Quyền hiệu lực của một người là hợp quyền các vai trò, nhưng tài khoản bị khóa không được dùng quyền.” | Ma trận là căn cứ cấp quyền và kiểm thử, không chỉ là danh sách tên vai trò. |
| 2:25–3:10 | Một sơ đồ Use Case và một Sequence/Flow | “Sơ đồ nối tác nhân với chức năng; sơ đồ trình tự đi qua UI, API, kiểm tra phiên/quyền và dữ liệu. Ngoại lệ đăng nhập sai, tài khoản khóa, phiên hạn chế và thiếu quyền được phản ánh trong luồng.” | Tài liệu thiết kế có truy vết tới hành vi demo. |
| 3:10–3:45 | `us-rules-acceptance.md`, AC-15/20 | “Quyền `APPROVAL_ACTION` mới là quyền chức năng. Để duyệt một hồ sơ cụ thể còn phải là người được giao bước hiện tại theo APR-01. Tương tự, phạm vi xem hồ sơ do phân hệ sở hữu hồ sơ thực thi. Vì thế AC-15 và AC-20 cần kiểm thử tích hợp, chưa thể kết luận từ US này.” | Không đánh đồng quyền theo vai trò với quyền trên từng hồ sơ. |

## Khi bị hỏi

- **“Đăng ký ở đâu?”** “Trong phạm vi này Admin tạo tài khoản và bàn giao mật khẩu tạm; người dùng đổi mật khẩu ở lần đăng nhập đầu. Không có form tự đăng ký công khai.”
- **“Admin có thể sửa mọi tài khoản không?”** “Admin ban đầu là tài khoản bootstrap được bảo vệ. US không có thao tác sửa thông tin tài khoản; Admin có thể xem, tạo tài khoản thường, khóa/mở và reset theo quyền.”
- **“Vai trò có đủ để duyệt hợp đồng không?”** “Chưa. Ngoài `APPROVAL_ACTION`, phân hệ workflow còn kiểm tra assignee và trạng thái bước.”

**Câu chuyển:** “Từ ma trận và luồng này, Quỳnh thiết kế bốn nhóm màn hình Figma và bộ ca kiểm thử để đối chiếu từng tiêu chí.”

**Lưu ý về bằng chứng:** Kế hoạch XLSM ghi người chính và tiêu chí bàn giao; nó không phải báo cáo tiến độ hiện tại. Không nói mọi sơ đồ đã được TV2 nghiệm thu cuối nếu chưa có xác nhận trong Issue/MR.
