# Kế hoạch kiểm thử US-01 và US-03 sau MR !35

**Trạng thái:** Đang thực hiện. Vòng đối chiếu Figma có kết quả ban đầu trong [báo cáo giao diện](us01-us03-figma-review.md); các ca nghiệp vụ đã chạy thực tế qua UI/API/DB được phân biệt trong [báo cáo kết quả](us01-us03-e2e-results.md). Chưa nghiệm thu cả hai vòng do phần UI còn mở.

**Mốc mã nguồn:** `main` sau [MR !35](https://gitlab.com/ntuancuong2005/httthd/-/merge_requests/35), merge commit `52e17d63e40b6aa02fd0793a61215dea18ab3cd8`.

**Thứ tự bắt buộc:** Đối chiếu giao diện với Figma → xử lý sai khác → kiểm thử nghiệp vụ end to end.

## Nguồn và phạm vi

- Thiết kế: [Figma US-01](https://www.figma.com/design/QDdVmLmezpImYHRJeq0Yxk/Untitled?node-id=0-1) và [Figma US-03](https://www.figma.com/design/qWVmQ3ycilKQXIgcYdMeAX/Untitled?node-id=0-1), theo [danh mục Figma](../ui/figma-guidelines.md).
- Nghiệp vụ: [tiêu chí US-01](../requirements/us01/rules-acceptance.md), [tiêu chí US-03](../requirements/us03/rules-acceptance.md), Use Case và ma trận vai trò/quyền trong cùng các thư mục.
- Giao diện cần kiểm: `src/frontend/src/features/customers/` và `src/frontend/src/features/contracts/`, cùng shell/điều hướng dùng chung.
- [Pipeline #3152301259](https://gitlab.com/ntuancuong2005/httthd/-/pipelines/3152301259) đã đạt hai job build/test. Kết quả CI là mốc kỹ thuật, không thay thế đối chiếu Figma hoặc nghiệm thu thao tác thật.
- Chỉ kiểm thử chức năng đã triển khai. Submit, duyệt, yêu cầu chỉnh sửa và các trạng thái do US-14/15/05 tạo sẽ ghi **Chưa thể chạy** khi chưa có workflow tương ứng; không suy ra đạt từ giao diện hoặc test tự động.

## Chuẩn bị chung

1. Dùng bản `main` mới nhất trong worktree sạch, không trộn với thay đổi cục bộ. Ghi SHA, ngày kiểm, phiên bản trình duyệt và môi trường vào báo cáo.
2. Mở hai file Figma, xác nhận quyền xem và liệt kê frame/prototype của từng màn. Ghi URL frame, kích thước thiết kế và trạng thái được mô tả. Nếu không mở được, ghi blocker cụ thể; chưa kết luận giao diện khớp và chưa chuyển sang vòng end to end.
3. Chạy frontend và API theo README với PostgreSQL/kho PDF QA riêng. Dùng dữ liệu thử có thể đặt lại; không dùng dữ liệu sản xuất hoặc màn `?preview=users` làm bằng chứng.
4. Chuẩn bị tối thiểu: Admin chỉ đọc, nhân viên A là người phụ trách, nhân viên B ngoài phạm vi; khách hàng `Active` và `Suspended`; hợp đồng `Draft` có/không có PDF; PDF hợp lệ và các tệp lỗi cho vòng end to end. Che cookie, mật khẩu và thông tin nhạy cảm trong ảnh/log.

## Vòng 1 — Đối chiếu giao diện với Figma

### 1.1 Lập bản đồ màn hình

| Nhóm | Màn/trạng thái cần ghép với frame Figma |
| --- | --- |
| US-01 khách hàng | Danh sách, tìm/lọc/phân trang, chi tiết, tạo, sửa, xác nhận tạm ngưng, kích hoạt lại có lý do. |
| US-03 hợp đồng | Danh sách, tìm/lọc, chi tiết, tạo/sửa Draft, danh sách PDF, tải lên, thay, xóa và các hộp thoại xác nhận. |
| Cả hai | Trống, đang tải, lỗi tải/lưu, lỗi theo trường, thành công, thiếu quyền và dữ liệu dài. |

### 1.2 So ảnh và tương tác

1. Chụp Figma và UI ở cùng kích thước frame desktop. Kiểm thêm viewport hẹp tương ứng frame mobile nếu có; tối thiểu thử một viewport điện thoại và một viewport desktop thực tế. Không áp so pixel cho viewport mà Figma không thiết kế; đánh giá khả năng dùng và bố cục responsive ở đó.
2. So cấu trúc màn hình, thứ tự thông tin, kích thước vùng, khoảng cách, font, màu, icon, nhãn, nội dung trợ giúp và trạng thái nút. Ghi rõ khác biệt là lỗi triển khai hay thay đổi có chủ đích so với Figma.
3. Thao tác từng form/hộp thoại: mở/đóng, focus đầu tiên, Tab/Shift+Tab, Enter/Escape, thông báo lỗi, trạng thái đang xử lý và phản hồi thành công. Kiểm cuộn và không che nút quan trọng ở màn hẹp.
4. Lập bảng sai khác gồm: mã màn/frame, link Figma, ảnh UI, viewport, điều kiện dữ liệu, mô tả sai khác, mức độ `P0/P1/P2`, đề xuất xử lý và người xác nhận. Không ghi “khớp” cho frame hoặc trạng thái chưa nhìn thấy.
5. Với sai khác cần sửa: ghi cách tái hiện, mức độ và kết quả xử lý trong báo cáo QA và tổng hợp trong cuộc trò chuyện theo yêu cầu người dùng; không tạo Issue mới. Gửi MR đúng phạm vi và chạy lại build/test. Chụp lại UI sau sửa và đối chiếu cùng frame/viewport.

**Điều kiện kết thúc vòng 1:** mọi màn và trạng thái có trong Figma đã được kiểm hoặc ghi rõ blocker; không còn sai khác `P0/P1` chưa xử lý; sai khác còn lại có quyết định chấp nhận của người phụ trách Figma/nghiệp vụ. Lưu kết quả và ảnh/link bằng chứng trong báo cáo `docs/qa/us01-us03-figma-review.md`.

## Vòng 2 — Kiểm thử nghiệp vụ end to end

Chỉ bắt đầu sau lượt đối chiếu Figma ban đầu và khi sai khác P0/P1 của màn cần kiểm đã được xử lý. Có thể chạy ca kỹ thuật trong khi các sai khác P2 hoặc xác nhận cuối của người phụ trách Figma còn mở, nhưng không gọi đó là nghiệm thu toàn vòng. Mỗi ca chạy qua giao diện thật, kiểm mã/trả lời API khi cần và đối chiếu dữ liệu PostgreSQL, tệp PDF, audit. Ghi đầu vào, người dùng, bước thao tác, kết quả mong đợi/thực tế, ảnh/log đã che bí mật, trạng thái `Đạt`, `Lỗi` hoặc `Chưa thể chạy`.

| Nhóm ca | Công việc cần làm | Tiêu chí nguồn |
| --- | --- | --- |
| Khách hàng: dữ liệu | Tạo hợp lệ; kiểm mã `KH-YYYY-000001`, người phụ trách, MST giữ số 0 đầu; thử thiếu/trùng MST và request đồng thời. | `CUS-AC-01/02/08` |
| Khách hàng: truy cập | Tìm/lọc/phân trang bằng Admin, A, B; gọi trực tiếp API ngoài phạm vi/chưa đăng nhập; kiểm 401/403/404 và tổng số không lộ dữ liệu. | `CUS-AC-03/05/06` |
| Khách hàng: trạng thái | Sửa, tạm ngưng, tải lại, thử tạm ngưng lần hai; kích hoạt lại có/thiếu lý do; kiểm dữ liệu và audit trước/sau. | `CUS-AC-04/07/09` |
| Hợp đồng: Draft | Tạo/sửa cho khách hàng Active; kiểm mã, giá trị nguyên dương không vượt số an toàn, đồng tiền, kỳ thanh toán, ngày hiệu lực, trường bắt buộc và khách hàng không đổi sau tạo. | `CTR-AC-01/02/03` |
| Hợp đồng: truy cập | Danh sách/chi tiết theo Admin, A, B; thử đọc/sửa ngoài phạm vi và truy cập tệp qua API; kiểm tổng số và nội dung không lộ. | `CTR-AC-03/05` |
| PDF | Tải, xem/tải xuống, thay, xóa; thử tệp rỗng, giả MIME, quá 10 MB, tệp thứ 11, người không có quyền và lỗi lưu; kiểm metadata, tệp vật lý, audit. | `CTR-AC-06/08/09/10` |
| Liên kết US-01/03 | Tạm ngưng khách hàng có Draft và hợp đồng khác nếu môi trường tạo được trạng thái đó; kiểm hồ sơ cũ còn xem được, thao tác phát sinh bị chặn, trạng thái vòng đời không đổi; kích hoạt lại và kiểm điều kiện tiếp tục. | `CUS-AC-07/09`, `CTR-AC-07/11` |
| Phụ thuộc workflow | Ghi rõ phần không thể chạy khi chưa có US-14/15/05; không tạo trạng thái giả trong DB để gọi đó là nghiệm thu end to end. | `CTR-AC-04/07/09/10/11` phần phụ thuộc |

1. Lỗi phát hiện được ghi trong báo cáo QA và tổng hợp trong cuộc trò chuyện với bước tái hiện, dữ liệu thử, kết quả mong đợi/thực tế, ảnh hoặc log, mức độ và người xử lý; không tạo Issue mới.
2. Sau mỗi bản sửa, chạy lại ca lỗi cùng các ca liên quan; ghi SHA của bản sửa và kết quả kiểm lại. Không tự đánh dấu ca hoàn thành nếu chưa có bằng chứng.
3. Báo cáo cuối trong `docs/qa/us01-us03-e2e-results.md` có ma trận từng mã `CUS-AC`/`CTR-AC`, tổng số đạt/lỗi/chưa thể chạy, link bằng chứng và danh sách tồn đọng. Người phụ trách nghiệp vụ/QA xác nhận trước khi gọi là nghiệm thu.

## Điều kiện bàn giao

- Lượt đối chiếu Figma ban đầu diễn ra trước vòng end to end; nghiệm thu cuối cần vòng Figma hoàn tất với bằng chứng theo từng frame/trạng thái đã kiểm.
- Mọi ca end to end trong phạm vi đã triển khai có kết quả thực chạy; lỗi chặn đã sửa và kiểm lại; ca phụ thuộc được ghi rõ lý do chưa chạy.
- Báo cáo phân biệt CI, kiểm thử giao diện và nghiệm thu nghiệp vụ. Tuân thủ [quy trình GitLab](../gitlab-workflow.md) cho nhánh và MR phát sinh; theo yêu cầu người dùng, không mở Issue mới cho đợt QA này.
