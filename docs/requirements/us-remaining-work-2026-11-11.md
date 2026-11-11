# Công việc còn lại của US quản lý người dùng và phân quyền

**Cập nhật:** 11/11/2026

**Phạm vi:** US quản lý người dùng và phân quyền của hệ thống quản trị kinh doanh logistics. Đây là danh sách bàn giao và phụ thuộc, không phải xác nhận trạng thái Issue trên GitLab.

## Cách đọc trạng thái

- **Đã có trên `main`:** tài liệu phạm vi, Use Case, quy tắc/tiêu chí nghiệm thu và ma trận vai trò/quyền. API hội thoại và AI Agent trong `README.md` chỉ là bộ khung kỹ thuật.
- **Đã có trên nhánh/MR, chờ rà soát và tích hợp:** migration/seed T05, API đăng nhập T06, giao diện đăng nhập và bản xem trước quản lý tài khoản, kế hoạch test T13, một phần tài liệu/sơ đồ T03.2. Có mã hoặc MR chưa đồng nghĩa với task đã hoàn tất.
- **Chưa có chức năng chạy thật:** API quản lý tài khoản, API vai trò/quyền, guard quyền chung, audit thay đổi tài khoản/vai trò/quyền và giao diện quản lý vai trò/quyền. Màn quản lý tài khoản hiện dùng dữ liệu giả lập; các nút ghi chưa lưu DB.
- Sheet `Công việc` của XLSM vẫn ghi `Chưa bắt đầu` cho mọi dòng và không phản ánh tiến độ hiện tại. Theo [quy tắc GitLab](../gitlab-workflow.md), Issue/board là nơi cập nhật tiến độ; chỉ đóng Issue sau khi có bằng chứng bàn giao. Trạng thái Issue và CI chưa được xác minh trong lần cập nhật này.

`origin/main` tại thời điểm kiểm tra là `52f0256`; các nhánh T05/T06/T13 và nhánh demo vẫn tồn tại trên remote. Cần kiểm tra lại trước khi merge vì trạng thái có thể thay đổi.

## Việc cần hoàn thành theo thứ tự phụ thuộc

| Thứ tự | Task, người chính | Kết quả còn cần bàn giao | Phụ thuộc và điều kiện kiểm tra |
| --- | --- | --- | --- |
| 1 | **T03.3 — TV3 Dương**; TV4, TV2, TV1 phối hợp | Hợp đồng API thống nhất cho xác thực, tài khoản, vai trò, quyền và audit: endpoint, request/response, phân trang, lỗi trường, `401`/`403`, quyền và đối tượng đích. | Dựa trên T01.2, T01.3, T02. Chốt thời hạn phiên bắt buộc đổi mật khẩu đang tạm dùng 30 phút, origin production, quyền cần khi tạo tài khoản kèm vai trò và ranh giới bảo vệ API ngoài US. Hợp đồng phải được frontend/backend cùng dùng trước khi nối chức năng mới. |
| 2 | **T05 — TV3 Dương**, TV4 phối hợp; **T06 — TV1 Cường**, TV3/TV4/TV5 phối hợp | Rà soát, chạy CI, tích hợp migration/seed và xác thực từ các MR hiện có vào `main`; xử lý xung đột hoặc lỗi tích hợp phát sinh. | T05 có [MR !12](https://gitlab.com/ntuancuong2005/httthd/-/merge_requests/12), T06 có [MR !13](https://gitlab.com/ntuancuong2005/httthd/-/merge_requests/13), bản tích hợp demo có [MR !14](https://gitlab.com/ntuancuong2005/httthd/-/merge_requests/14). Chạy migration và seed trên DB trắng và DB đã có dữ liệu; seed chạy lại không ghi đè mật khẩu đã đổi hoặc cấu hình vai trò. Đối chiếu các MR để không merge trùng phần bàn giao. |
| 3 | **T09.1 — TV3 Dương**, TV4/TV5/TV1 phối hợp | Cơ chế kiểm tra phiên, trạng thái tài khoản và quyền dùng chung cho API thuộc US. | Cần T06 và T02. Request thiếu/phiên vô hiệu trả `401`; phiên hợp lệ nhưng thiếu quyền trả `403`; phiên bắt buộc đổi mật khẩu chỉ được đổi mật khẩu/đăng xuất. Bảo vệ bằng backend, không chỉ ẩn nút ở frontend. |
| 4 | **T07 — TV3 Dương**, TV4/TV5 phối hợp; **T12.1 — TV3 Dương**, TV5 phối hợp | API danh sách/tìm kiếm/phân trang, tạo, reset mật khẩu, khóa/mở khóa tài khoản thường; audit tạo/reset/khóa/mở. | Cần T05, T06, T03.3, T09.1. Kiểm tra trường bắt buộc, unique username/email/CCCD/SĐT, mật khẩu tạm, cấm quản lý Admin qua US; khóa/reset thu hồi phiên. Thay đổi dữ liệu, thu hồi phiên và audit cùng transaction; lỗi không để thay đổi từng phần. **Không triển khai sửa thông tin tài khoản** theo phạm vi đã chốt. |
| 5 | **T08 — TV4 Kiên**, TV3/TV5 phối hợp; **T12.2 — TV3 Dương**, TV4/TV5 phối hợp | API xem/tạo/sửa vai trò, xem danh mục quyền, gán/gỡ vai trò, cấp/thu hồi quyền; audit các thay đổi vai trò/quyền. | Cần T05, T03.3, T09.1; T12.2 cần T12.1. Một tài khoản có thể mang nhiều vai trò; quyền là hợp quyền của các vai trò. Không cấp/gỡ `ADMIN` hoặc quản lý Admin khác qua US. Audit tra cứu được theo actor, đối tượng, hành động và thời gian, không chứa mật khẩu/hash/token. |
| 6 | **T10 — TV4 Kiên**, TV5/TV2 phối hợp | Hoàn thiện giao diện đăng nhập và quản lý người dùng: thay 13 bản ghi giả lập bằng API T07, bật thao tác thật theo quyền, trạng thái tải/lỗi/rỗng và phản hồi sau khi ghi. | Cần Figma T04.4/T04.1, T03.3, T06, T07 và guard T09.1. Bản xem trước hiện có trong [MR !14](https://gitlab.com/ntuancuong2005/httthd/-/merge_requests/14) chỉ chứng minh bố cục/luồng minh họa; không dùng làm bằng chứng hoàn thành T10. Kiểm tra desktop/mobile, font/CSS chung và so khớp Figma. |
| 7 | **T11 — TV4 Kiên**, TV5/TV2 phối hợp | Giao diện vai trò, gán vai trò và phân quyền, nối API T08; chỉ hiện hành động phù hợp với quyền nhưng vẫn dựa vào backend để bảo vệ. | Cần Figma T04.2/T04.3, T08 và T10. Kiểm tra cấp/thu hồi quyền, gán/gỡ vai trò, thông báo lỗi và trạng thái dữ liệu sau thao tác. |
| 8 | **T09.2 — TV3 Dương**, TV2/TV4/TV5 phối hợp | Hoàn thiện hiệu lực ngay của thay đổi quyền và trạng thái tài khoản trong các phiên đang mở. | Cần T08, T09.1 và phản hồi T14.1. Kiểm thử request kế tiếp sau gán/gỡ vai trò, cấp/thu hồi quyền, khóa/mở khóa, đổi/reset mật khẩu. Không dùng quyền đã nhúng cố định trong cookie/token làm nguồn quyết định. |
| 9 | **T13, T14.1, T14.2 — TV5 Quỳnh**, nhóm phối hợp theo sheet `Công việc` | Hoàn thiện test case/dữ liệu, kiểm thử từng phần, sau đó kiểm thử tổng thể và hồi quy sau sửa lỗi; lưu kết quả và lỗi còn mở. | T13 đã có [nhánh kế hoạch/MR !11](https://gitlab.com/ntuancuong2005/httthd/-/merge_requests/11), chưa thay thế kết quả chạy test. T14.1 cần API/UI tương ứng; T14.2 cần T14.1, T09.2, T11, T12.2. Đối chiếu `AC-01`–`AC-22` trong [quy tắc nghiệm thu](us-rules-acceptance.md); `AC-15` về assignee và `AC-20` về phạm vi xem hồ sơ phải kiểm thử cùng phân hệ workflow/hồ sơ, không tự coi US đã đáp ứng. |
| 10 | **T15.1, T15.2 — TV1 Cường**, TV2/TV5 và toàn nhóm phối hợp | Hướng dẫn nghiệp vụ, kịch bản nghiệm thu; sau T14.2 cập nhật README, hướng dẫn chạy DB/API/frontend, tài khoản demo, giới hạn seed, bằng chứng test và kịch bản demo cuối. | T15.1 dựa vào T01.2/T01.3/T02; T15.2 chờ T15.1 và T14.2. Tài liệu phải khớp chức năng thực tế, không trình bày màn giả lập như chức năng đã hoàn thiện. |

## Thiết kế và tài liệu cần đối chiếu trước khi đóng Issue

| Task | Người chính | Việc cần kiểm tra |
| --- | --- | --- |
| **T03.1/T03.2** | TV2 Quy | Sơ đồ Use Case, class, sequence và traceability đã có bản nháp/nhánh; TV2 rà đúng Use Case, quy tắc và mã thực tế, lấy review, merge và cập nhật Issue. T03.2 có [MR !15](https://gitlab.com/ntuancuong2005/httthd/-/merge_requests/15). |
| **T04.1/T04.4** | TV5 Quỳnh | File [quản lý người dùng](https://www.figma.com/design/ZGKVyD75yJDA4nhbxzQ1nA/Untitled?node-id=0-1) và [đăng nhập](https://www.figma.com/design/fyAYUBnTLKRm3fB3kXkkOL/Untitled?node-id=0-1) đã được dùng cho bản demo. TV5/TV2/TV4 đối chiếu màn chạy, trạng thái lỗi và responsive rồi xác nhận bàn giao trên Issue. |
| **T04.2/T04.3** | TV5 Quỳnh | Xác minh file Figma và trạng thái Issue cho màn vai trò, gán vai trò, cấp quyền. Nếu thiếu thiết kế hoặc trạng thái thao tác, hoàn thiện trước T11. Chưa ghi link Figma vì chưa xác minh được nguồn. |

Các tài liệu T01.1/T01.2/T01.3/T02 đã có trong repository và là đầu vào cho các việc trên. Khi rà soát phát hiện sai lệch với [PDF đề bài](QTKD_DATH.pdf), [kế hoạch gốc](QTKD_DATH.xlsm) hoặc UI/API, cập nhật đúng tài liệu sở hữu và liên kết Issue; không tự đánh dấu task đã hoàn thành chỉ vì file tồn tại.

## Mốc bàn giao đề xuất

1. **Khóa interface:** T03.3 được TV1–TV4 xác nhận; rà soát T05/T06 và tích hợp `main` với DB demo chạy được.
2. **Backend quản trị:** T09.1 → T07/T12.1 và T08/T12.2 → T09.2; mỗi MR có test PostgreSQL, CI và bằng chứng `401`/`403`/audit.
3. **Giao diện:** T10 dùng API thật; T11 dùng API vai trò/quyền và Figma đã xác nhận. Không dùng preview data trong đường chạy nghiệm thu.
4. **Nghiệm thu:** T13/T14 ghi kết quả theo AC, sửa và chạy lại; T15 cập nhật tài liệu và demo từ bản trên `main`.

## Nguồn đối chiếu

- [Đề bài tổng thể](QTKD_DATH.pdf), đặc biệt phạm vi quản trị hệ thống, phân quyền theo ngữ cảnh và nhật ký.
- [Kế hoạch nhóm](QTKD_DATH.xlsm), sheet `Công việc` và `Phân công` (chỉ đọc, không chạy macro).
- [Phạm vi US](us-scope.md), [Use Case](use-cases.md), [quy tắc và tiêu chí nghiệm thu](us-rules-acceptance.md), [ma trận vai trò/quyền](role-permission-matrix.md).
- [Bàn giao T10 ở nhánh demo](https://gitlab.com/ntuancuong2005/httthd/-/merge_requests/14), [quy tắc GitLab](../gitlab-workflow.md).
