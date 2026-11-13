# Kịch bản thuyết trình và demo US quản lý người dùng, phân quyền

**Bản dùng để tập trình bày, ngày 13/11/2026.** Thời lượng gợi ý: 15–18 phút (7 phút giới thiệu, 8–11 phút thao tác). Người trình bày thay dữ liệu và tên tài khoản mẫu theo môi trường chạy. Tài liệu này là lời dẫn; [T15.1](t15-1-user-guide-acceptance-script.md) là bảng bước kiểm thử/ghi kết quả nghiệm thu.

Nếu chia phần nói cho Quy, Quỳnh, Dương và Kiên, dùng [bộ lời dẫn theo từng người](../demo/README.md) (gợi ý 19–24 phút, gồm mở/kết của Cường).

## 1. Chuẩn bị trước buổi trình bày

- Mở sẵn [đề bài PDF](QTKD_DATH.pdf), [kế hoạch XLSM](QTKD_DATH.xlsm) ở hai sheet `Công việc` và `Phân công`, [phạm vi US](us-scope.md), [Use Case](use-cases.md), [quy tắc và AC](us-rules-acceptance.md), [ma trận vai trò/quyền](role-permission-matrix.md), [UML](../uml/), [hợp đồng API](t03-3-api-contract.md), [Figma/UI](../ui/figma-guidelines.md), [T13](t13-test-plan-and-test-cases.md) và [kết quả hồi quy](../qa/us20-regression-results.md). Mở bốn link Figma từ tài liệu UI bằng tài khoản có quyền xem file. Nếu file không mở được, chỉ trình bày link và mô tả đã bàn giao; không nhận là đã đối chiếu thiết kế.
- Chạy PostgreSQL thử nghiệm, API và frontend theo [README](../../README.md) và [frontend README](../../src/frontend/README.md). Mở giao diện thật tại `http://127.0.0.1:5173/`; **không dùng** `?preview=users` làm bằng chứng vì đó là dữ liệu giả lập. Kiểm tra `/health` và đăng nhập trước khi bắt đầu.
- Dùng hai profile trình duyệt: A cho Admin, B cho nhân viên. Đổi mật khẩu bootstrap Admin trước buổi demo và đăng nhập lại bằng phiên thường. Chuẩn bị tên đăng nhập, email, CCCD, số điện thoại **giả và duy nhất** cho một tài khoản mới; mật khẩu tạm nhập riêng, không đưa lên slide, ảnh, log hoặc repository. Để sẵn một vai trò thử có thể chỉnh hoặc dùng mã vai trò mới duy nhất, ví dụ `DEMO_ROLE_01`.
- Mở sẵn công cụ HTTP/Network để quan sát mã phản hồi khi cần. Che giá trị cookie và mật khẩu khi chia sẻ màn hình. Sau mỗi thao tác có thể đối chiếu audit qua `GET /api/audit` với phiên Admin; **chưa có màn hình audit frontend**.
- Kiểm tra lại thao tác trên bản chạy thật trước ngày demo. [T15.2](t15-2-demo-handoff.md) và [QA hồi quy](../qa/us20-regression-results.md) vẫn chờ đối chiếu UI/Figma và xác nhận của TV2/TV5/TV1; không gọi buổi trình bày này là nghiệm thu hoàn tất.

## 2. Lời dẫn theo thứ tự trình bày

### 0:00–1:30 — Đề bài và lý do chọn US

**Màn hình:** Trang đầu đề bài PDF, sau đó sheet `Công việc` của XLSM.

**Nói:** “Đề bài là hệ thống quản trị kinh doanh cho doanh nghiệp logistics. Dữ liệu khách hàng, hợp đồng, phụ lục, bảng giá, sản lượng và thanh toán trước đây rời rạc nên hệ thống cần quản lý tập trung, có phê duyệt và lưu vết. Nhóm chọn US **quản lý người dùng và phân quyền** làm phần nền: xác định ai được đăng nhập, ai được quản lý tài khoản, ai được dùng từng chức năng trước khi các phân hệ nghiệp vụ dùng chung cơ chế này. Trong kế hoạch nhóm, các việc đi từ phạm vi, Use Case, quy tắc, ma trận quyền, thiết kế, giao diện đến triển khai và kiểm thử.”

**Chỉ rõ phạm vi:** “Ở đây ‘đăng ký’ là **Admin tạo tài khoản cho nhân viên**, sau đó gán vai trò riêng. US hiện không có người dùng tự đăng ký công khai. Phần AI hội thoại trong bộ khung là ví dụ tích hợp kỹ thuật, không phải nghiệp vụ logistics đã hoàn thành.”

### 1:30–4:00 — Tài liệu nghiệp vụ đã soạn

**Màn hình:** Mở lần lượt `us-scope.md`, `use-cases.md`, `us-rules-acceptance.md`, `role-permission-matrix.md`.

**Nói:** “Từ đề bài tổng thể, nhóm tách phạm vi US thành bốn nhóm: xác thực và phiên; tài khoản và mật khẩu; vai trò và quyền; nhật ký thao tác. Use Case mô tả tác nhân, tiền điều kiện, luồng chính và ngoại lệ. Bộ quy tắc và AC-01 đến AC-26 cho biết phải kiểm tra kết quả nào. Ma trận quyền liên kết sáu vai trò gốc — Admin, Kinh doanh, Khai thác, Kế toán, Pháp chế, Ban Giám đốc — với quyền chức năng.”

**Chỉ một quy tắc cụ thể:** “Một nhân viên có thể giữ nhiều vai trò; quyền hiệu lực là hợp quyền của các vai trò. Khóa tài khoản phủ quyết toàn bộ quyền và thu hồi phiên cũ. Chúng tôi phân biệt quyền chức năng `APPROVAL_ACTION` với quyền duyệt một hồ sơ cụ thể: ở phân hệ phê duyệt, người thao tác còn phải là assignee của bước hiện tại theo APR-01.”

**Chuyển ý:** “Từ các quy tắc này mới chốt UML, schema và hợp đồng API; các thao tác demo cuối buổi đều có Use Case và AC tương ứng trong [T15.1](t15-1-user-guide-acceptance-script.md).”

### 4:00–5:30 — Thiết kế UML, API và Figma

**Màn hình:** Cho xem một sơ đồ Use Case trong [`docs/uml`](../uml/), lướt [hợp đồng API](t03-3-api-contract.md), rồi mở lần lượt các link ở [hướng dẫn Figma/UI](../ui/figma-guidelines.md): [đăng nhập](https://www.figma.com/design/fyAYUBnTLKRm3fB3kXkkOL/Untitled?node-id=0-1), [quản lý tài khoản](https://www.figma.com/design/ZGKVyD75yJDA4nhbxzQ1nA/Untitled?node-id=0-1), [danh mục vai trò](https://www.figma.com/design/aftEngHVMDK0EFzrNZXMn3/Untitled?t=TM21dMurPnaX4Y4r-1), [gán vai trò và ma trận quyền](https://www.figma.com/design/aftEngHVMDK0EFzrNZXMn3/Untitled?node-id=0-1&t=23ZcYIeN9ywbUw5b-1).

**Nói:** “Sơ đồ Use Case và các luồng xác thực, tài khoản, vai trò, audit giúp nối nghiệp vụ với API. Figma có bốn phần tương ứng: đăng nhập/đổi mật khẩu; danh sách và thao tác tài khoản; danh mục vai trò; gán vai trò và ma trận quyền. Khi đối chiếu với hệ thống chạy thật, chúng tôi kiểm tra cả luồng thao tác, trạng thái lỗi/trống, quyền hiển thị và giao diện trên kích thước màn hình khác nhau.”

**Lưu ý khi trình bày:** Link Figma T04.2/T04.3 được ghi từ bình luận bàn giao issue #9/#10. Tài liệu hiện **chưa xác nhận đã mở và so sánh trực quan/Inspect các frame**; chỉ nói “thiết kế đã bàn giao theo link”, không khẳng định UI khớp pixel.

### 5:30–7:00 — Phần đã xây dựng và cách kiểm tra

**Màn hình:** README, cấu trúc `src/backend`/`src/frontend`, T13 và trang pipeline [MR !22](https://gitlab.com/ntuancuong2005/httthd/-/merge_requests/22) nếu truy cập được.

**Nói:** “Backend dùng .NET và PostgreSQL, có migration/seed danh tính, API đăng nhập, tài khoản, vai trò/quyền và tra cứu audit. Frontend React/TypeScript dùng API thật qua `/api`. Hệ thống kiểm tra quyền ở API trên từng request; UI chỉ hiện thao tác phù hợp với quyền. Quyền được **cấp hoặc thu hồi từ danh mục quyền đã định nghĩa**, không tạo mã quyền tùy ý trên giao diện. Tài liệu T13 mô tả test case; MR !22 đã được merge vào `main`, pipeline nhánh và pipeline `main` đã đạt kiểm tra tự động. Kết quả tự động chưa thay cho kiểm thử UI/Figma và xác nhận nghiệm thu thủ công.”

**Chuyển sang demo:** “Bây giờ tôi đi một kịch bản xuyên suốt: Admin đăng nhập, tạo tài khoản nhân viên, tạo vai trò và cấp quyền, gán vai trò, rồi kiểm tra quyền có hiệu lực và việc khóa tài khoản.”

## 3. Demo trực tiếp trên hệ thống thật

| Thời điểm | Thao tác trên màn hình | Lời nói gợi ý và kết quả cần thấy | Căn cứ |
| --- | --- | --- | --- |
| 7:00–8:00 | Profile A: Admin đăng nhập tại `/`; mở trang quản lý. | “Tài khoản đầu tiên do hệ thống bootstrap. Lần đầu phải đổi mật khẩu rồi đăng nhập lại. Phiên thường đưa người dùng đến chức năng theo quyền; client không hiện token.” Nếu muốn minh họa, chỉ **nói** về tùy chọn ghi nhớ, không cần chờ 7 ngày để kiểm chứng. | UC-01/03; AC-01/02/19/23/26 |
| 8:00–9:15 | Trang **Người dùng**: tìm/lọc một bản ghi; bấm tạo tài khoản thường, nhập dữ liệu giả hợp lệ và lưu. | “Admin cấp tài khoản nhân viên. Tài khoản mới ở trạng thái Active, chưa tự có vai trò và phải đổi mật khẩu tạm ở lần đăng nhập đầu. Đây là luồng cấp tài khoản nội bộ, không phải form tự đăng ký.” Chỉ ra thông báo nếu thử một trường trùng/không hợp lệ, rồi dùng dữ liệu hợp lệ. | UC-04/05; AC-07/08/16/19/21 |
| 9:15–10:30 | Trang **Vai trò**: xem sáu vai trò gốc, tạo `DEMO_ROLE_01` hoặc mã duy nhất khác; chọn quyền `ROLE_VIEW` trong ma trận và lưu. | “Vai trò mới ban đầu chưa có quyền. Admin cấp một quyền chức năng có sẵn cho vai trò thử; không thay đổi mã `ADMIN`. Danh mục seed có 35 quyền để các phân hệ tham chiếu.” | UC-09/10/13; AC-12/14/18 |
| 10:30–11:30 | Trở lại tài khoản vừa tạo; mở gán vai trò, chọn vai trò thử và lưu. | “Tạo tài khoản và gán vai trò là **hai thao tác riêng**. Một người có thể có nhiều vai trò và hệ thống tính hợp quyền. UI cho xem quyền hiệu lực trước khi lưu nếu drawer hiện phần này.” | UC-11; AC-13/18 |
| 11:30–12:30 | Profile B: nhân viên mới đăng nhập bằng mật khẩu tạm; đổi mật khẩu; đăng nhập lại, mở màn Vai trò hoặc gọi `GET /api/roles`. | “Phiên đầu bị hạn chế vào bước đổi mật khẩu. Sau khi đổi và đăng nhập lại, quyền `ROLE_VIEW` cho phép xem vai trò. API tự kiểm tra quyền, kể cả khi người dùng gọi trực tiếp.” | UC-01/03/09; AC-06/19/26 |
| 12:30–13:30 | Profile A: bỏ `ROLE_VIEW` khỏi `DEMO_ROLE_01`, lưu. Profile B: tải lại/gọi lại `GET /api/roles` bằng **cùng phiên**. | “Thu hồi quyền có hiệu lực ở request tiếp theo, không cần đăng xuất rồi đăng nhập. API chuyển từ `200` sang `403`; UI ẩn hoặc chặn thao tác theo quyền cập nhật.” Nếu trình diễn cả chiều cấp quyền, thử trước khi cấp để thấy chuỗi `403 → 200 → 403`. | UC-10; AC-06/14 |
| 13:30–14:45 | Profile A: khóa tài khoản nhân viên với lý do. Profile B: gọi API hoặc tải lại. Profile A mở khóa; Profile B thử phiên cũ rồi đăng nhập mới. | “Khóa làm phiên cũ mất hiệu lực ngay: `401`. Mở khóa cho phép đăng nhập mới nhưng không khôi phục cookie đã bị thu hồi.” Không hiển thị hay sao chép cookie lên màn hình. | UC-07; AC-04/11/25 |
| 14:45–16:00 | Profile A: xem audit qua `GET /api/audit` và chỉ vài sự kiện tạo tài khoản, gán vai trò, cấp/thu hồi quyền, khóa/mở khóa; sau đó đăng xuất. | “Nhật ký ghi ai làm gì, với đối tượng nào và thời điểm nào, không chứa mật khẩu. Hiện phần tra cứu audit là API; chưa có màn hình audit trên frontend.” Kết thúc bằng phiên Admin đã đăng xuất. | UC-02/12; AC-16/17/25 |

**Nếu ít thời gian:** Giữ các bước đăng nhập → tạo tài khoản → tạo/cấp quyền cho vai trò → gán vai trò → thu hồi quyền cùng phiên → khóa tài khoản. Reset mật khẩu, tìm/lọc nâng cao, nhiều vai trò và đăng xuất nhiều phiên trình bày bằng [T15.1](t15-1-user-guide-acceptance-script.md), rồi chạy khi người xem yêu cầu.

**Nếu một thao tác live lỗi:** Ghi mã phản hồi và bước lỗi, không sửa dữ liệu trình diễn ngay trên màn hình bằng cách bỏ qua kiểm tra. Chuyển sang test case tương ứng trong T13/T15.1 và [QA hồi quy](../qa/us20-regression-results.md), nói rõ phần nào mới có bằng chứng tự động và phần nào cần chạy lại. Không dùng ảnh preview hoặc kết quả mong đợi thay cho kết quả thực tế.

## 4. Lời kết

**Nói:** “Demo vừa đi qua chuỗi đăng nhập, cấp tài khoản nội bộ, thiết lập vai trò/quyền, áp dụng quyền ngay khi thay đổi, khóa phiên và kiểm tra audit. Bộ tài liệu nối từ đề bài, Use Case và ma trận đến Figma, UML, API, test case và kết quả kiểm tra. Phần cần chốt tiếp là đối chiếu Figma với UI thật và nghiệm thu thủ công của nhóm. Hai tiêu chí `AC-15` về assignee bước duyệt và `AC-20` về phạm vi xem hồ sơ cần kiểm thử trong các phân hệ workflow/hồ sơ khi tích hợp; không kết luận chúng đạt từ demo phân quyền này.”

**Tài liệu trả lời khi được hỏi sâu:** [T15.1 – bước nghiệm thu](t15-1-user-guide-acceptance-script.md), [T15.2 – checklist bàn giao](t15-2-demo-handoff.md), [T13 – test case](t13-test-plan-and-test-cases.md), [T03.3 – hợp đồng API](t03-3-api-contract.md), [QA từng phần](../qa/us20-partial-results.md), [QA hồi quy](../qa/us20-regression-results.md).
