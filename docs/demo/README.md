# Bộ lời dẫn demo US-20 theo người trình bày

**Bản tập trình bày ngày 13/11/2026.** Phân công lấy từ `QTKD_DATH.xlsm`, sheet `Phân công` và `Công việc`. Đây là **phạm vi được giao trong kế hoạch**, không phải xác nhận mỗi người đã tự viết toàn bộ code/tài liệu hoặc đã nghiệm thu xong. Trạng thái thực chạy đối chiếu ở [QA từng phần](../qa/us20-partial-results.md), [QA hồi quy](../qa/us20-regression-results.md) và [bàn giao T15.2](../requirements/t15-2-demo-handoff.md).

| Thứ tự | Người | Phần nói và trình diễn | Thời lượng gợi ý | Tài liệu riêng |
| --- | --- | --- | --- | --- |
| Mở đầu | Cường (TV1) | Đề bài, lý do chọn US, giới thiệu nhóm | 1 phút | [Kịch bản tổng](../requirements/t15-2-demo-presentation-script.md) |
| 1 | Quy (TV2) | Use Case, quy tắc, ma trận quyền, UML và ranh giới US | 3–4 phút | [Lời dẫn Quy](quy.md) |
| 2 | Quỳnh (TV5) | Figma, test case, cách đánh giá và trạng thái QA | 3–4 phút | [Lời dẫn Quỳnh](quynh.md) |
| 3 | Dương (TV3) | CSDL, API tài khoản, kiểm tra quyền, hiệu lực quyền và audit | 4–5 phút | [Lời dẫn Dương](duong.md) |
| 4 | Kiên (TV4) | API vai trò/quyền và demo giao diện thật xuyên suốt | 7–9 phút | [Lời dẫn Kiên](kien.md) |
| Kết | Cường (TV1) | Tổng kết minh chứng và phần chờ nghiệm thu | 1 phút | [Kịch bản tổng](../requirements/t15-2-demo-presentation-script.md) |

## Handoff và dữ liệu chung

1. Dùng một DB thử nghiệm, frontend thật ở `http://127.0.0.1:5173/`, hai profile trình duyệt A (Admin) và B (nhân viên). Người vận hành chuẩn bị Admin đã đổi mật khẩu bootstrap, cùng dữ liệu định danh giả, duy nhất. Không đưa mật khẩu hoặc cookie vào slide/ảnh.
2. Quy kết ở ma trận quyền và chuyển câu: “Thiết kế giao diện và cách kiểm tra các quy tắc này do Quỳnh trình bày.” Quỳnh kết ở test case rồi chuyển sang Dương: “Bây giờ xem dữ liệu và API thực thi các quy tắc.” Dương kết ở mã phản hồi 401/403 và audit rồi chuyển sang Kiên: “Kiên sẽ thao tác cùng luồng trên giao diện thật.”
3. Kiên thao tác tài khoản/vai trò trên DB thử nghiệm. Dương có thể chỉ HTTP response trong Network hoặc công cụ API; Quỳnh đối chiếu mã test case/AC. Tránh để hai người cùng sửa dữ liệu demo gây sai trạng thái.
4. Sau buổi demo, ghi kết quả thực tế vào bảng T15.1/QA. Pipeline xanh và test tự động không thay cho kiểm thử UI/Figma hoặc chữ ký nghiệm thu. `AC-15`/`AC-20` chờ phân hệ workflow/hồ sơ; audit hiện có API, chưa có màn frontend; AI/hội thoại là mẫu kỹ thuật.

## Cửa sổ cần mở trước

- [Đề bài PDF](../requirements/QTKD_DATH.pdf), [kế hoạch XLSM](../requirements/QTKD_DATH.xlsm), [phạm vi US](../requirements/us-scope.md), [Use Case](../requirements/use-cases.md), [AC](../requirements/us-rules-acceptance.md), [ma trận vai trò/quyền](../requirements/role-permission-matrix.md).
- [Figma/UI](../ui/figma-guidelines.md), [UML](../uml/), [hợp đồng API](../requirements/t03-3-api-contract.md), [T13 test case](../requirements/t13-test-plan-and-test-cases.md), [T15.1 nghiệm thu](../requirements/t15-1-user-guide-acceptance-script.md), [README chạy hệ thống](../../README.md).
- Trang UI thật và Network. Có thể mở [MR !22](https://gitlab.com/ntuancuong2005/httthd/-/merge_requests/22) để chỉ bằng chứng CI khi truy cập được; không dùng `?preview=users` làm bằng chứng chức năng thật.
