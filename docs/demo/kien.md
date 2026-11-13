# Kiên (TV4) — API vai trò/quyền và giao diện demo trực tiếp

**Thời lượng:** 7–9 phút, sau Dương. **Theo kế hoạch:** T08 API vai trò, quyền, gán vai trò; T10 giao diện đăng nhập và quản lý người dùng; T11 giao diện vai trò/phân quyền; phối hợp backend, Figma và kiểm thử. T06 xác thực do Cường chính, T07 tài khoản do Dương chính; Kiên trình bày **tích hợp UI với các API ấy**. Xem [bảng phân vai](README.md).

## Chuẩn bị trước khi chia sẻ màn hình

1. Theo [README](../../README.md), chạy DB/API và `pnpm dev`; mở **UI thật** ở `http://127.0.0.1:5173/`. Không trình bày `?preview=users` như chức năng thật vì nó dùng dữ liệu giả.
2. Profile A đăng nhập Admin bằng phiên thường sau khi đã đổi mật khẩu bootstrap. Profile B để trống để đăng nhập nhân viên vừa tạo. Chuẩn bị dữ liệu định danh giả, không trùng: username, email, họ tên, CCCD 12 số, số điện thoại 10 số; chuẩn bị mật khẩu tạm riêng, không hiển thị trên slide/ảnh. Vai trò thử dùng mã duy nhất dạng `DEMO_ROLE_01` (hoặc tăng số khi chạy lại), tên dễ đọc.
3. Mở Network với cột URL/status, ẩn request body, cookie và Authorization. Để Dương chỉ mã HTTP nếu người xem hỏi. Không dùng production DB. Nếu đã có `DEMO_ROLE_01`, đổi mã trước khi bắt đầu để tránh lỗi trùng ngoài kịch bản.
4. Mở [Figma/UI](../ui/figma-guidelines.md), [T15.1](../requirements/t15-1-user-guide-acceptance-script.md) và [T03.3](../requirements/t03-3-api-contract.md) ở tab khác để tra cứu; Quỳnh sẽ đối chiếu test case/AC khi cần.

## Bước demo và lời dẫn

| Mốc | Thao tác của Kiên | Lời nói gợi ý | Kết quả phải kiểm tra |
| --- | --- | --- | --- |
| 0:00–0:45 | Profile A: vào `/`, mở phần Người dùng và Vai trò. | “Frontend React/TypeScript lấy phiên từ API và hiện màn theo quyền hiệu lực. Login và đổi mật khẩu gọi API xác thực; trang chính dùng dữ liệu thật từ PostgreSQL qua `/api`.” | Admin vào được hai màn; không có token trong local storage. |
| 0:45–1:50 | Người dùng: tìm/lọc một tài khoản; tạo tài khoản thường mới với dữ liệu giả. | “Admin cấp tài khoản nội bộ. Form kiểm tra thông tin bắt buộc; API còn kiểm tra và trả lỗi trùng/sai định dạng. Tài khoản vừa tạo Active, bắt buộc đổi mật khẩu, nhưng **chưa có vai trò**.” | Hàng mới xuất hiện; nếu nhập sai/trùng, có thông báo và dữ liệu không được tạo. Không thao tác trên hàng Admin vì Admin được bảo vệ. |
| 1:50–3:00 | Vai trò: xem danh mục; tạo vai trò thử; mở ma trận và cấp duy nhất `ROLE_VIEW` cho vai trò thử. | “T08 quản lý vai trò và quyền. Vai trò mới chưa được cấp quyền; chúng tôi chọn một mã quyền có sẵn trong danh mục. Thao tác cấp quyền lên vai trò được API kiểm tra `PERM_ASSIGN`.” | Vai trò xuất hiện, `ROLE_VIEW` được lưu; không thay đổi vai trò `ADMIN`. |
| 3:00–3:50 | Về Người dùng: mở drawer **Gán vai trò** cho tài khoản mới, chọn vai trò thử và lưu. | “Tạo tài khoản và gán vai trò là hai bước riêng. Drawer cho xem tập quyền hiệu lực khi có nhiều vai trò. API từ chối gán vai trò `ADMIN` hoặc sửa tài khoản Admin.” | Vai trò thử hiện trên tài khoản; quyền hiệu lực có `ROLE_VIEW`. |
| 3:50–5:00 | Profile B: đăng nhập bằng mật khẩu tạm, đổi mật khẩu khi bị yêu cầu, đăng nhập lại; mở màn Vai trò. | “Lần đầu là phiên hạn chế, chỉ cho đổi mật khẩu. Sau khi đổi, cookie cũ bị thu hồi; đăng nhập mới có phiên thường. Bây giờ nhân viên xem được vai trò nhờ `ROLE_VIEW`.” | Có màn đổi mật khẩu trước khi vào chức năng; sau đăng nhập lại, mở được danh mục vai trò hoặc `GET /api/roles` là `200`. |
| 5:00–6:05 | Profile A: mở ma trận vai trò thử, bỏ `ROLE_VIEW`, lưu. Profile B: tải lại hoặc gọi `GET /api/roles` bằng phiên cũ. | “Thu hồi quyền có hiệu lực ở request kế tiếp, không cần đăng xuất. UI cập nhật quyền hiển thị, còn server trả `403` nếu gọi thẳng API.” | Profile B không còn truy cập hợp lệ; `GET /api/roles` trả `403` vì tài khoản demo chỉ có vai trò thử, không giữ `ROLE_ASSIGN`. |
| 6:05–7:15 | Profile A: khóa tài khoản mới với lý do; Profile B tải lại. Profile A mở khóa; Profile B thử phiên cũ rồi đăng nhập mới. | “Khóa tài khoản làm phiên cũ mất hiệu lực ngay (`401`). Mở khóa cho phép đăng nhập mới nhưng không khôi phục phiên cũ.” | Status/cảnh báo đúng; cookie B cũ vẫn `401` sau mở khóa. |
| 7:15–8:00 | Profile A: chỉ logout. Dương có thể mở audit API hoặc Cường chuyển sang kết luận. | “Chuỗi thao tác đã nối Figma, UI, API, kiểm tra quyền và audit. Kết quả demo được Quỳnh ghi vào ca kiểm thử tương ứng.” | Logout kết thúc phiên A; không công bố mật khẩu/cookie. |

## Tình huống minh họa thêm nếu còn thời gian

- Gán hai vai trò cho cùng nhân viên, chỉ ra quyền hợp; gỡ một vai trò và xem quyền mất ở request kế tiếp.
- Thử đăng nhập bằng username rồi email, nhập sai mật khẩu hoặc dùng tài khoản khóa để chỉ thông báo lỗi. Không lặp nhiều lần trên tài khoản Admin thật.
- Admin reset mật khẩu nhân viên: mọi phiên cũ vô hiệu, lần đăng nhập bằng mật khẩu tạm lại phải đổi. Dùng dữ liệu test và che toàn bộ mật khẩu.
- Với vai trò chỉ có `ROLE_VIEW`, xác nhận nút tạo/sửa/cấp quyền không hiện; gọi trực tiếp API ghi phải bị `403`.

## Nếu có lỗi khi demo

Giữ nguyên lỗi, ghi thao tác/mã HTTP và đưa Quỳnh đối chiếu [T13](../requirements/t13-test-plan-and-test-cases.md). Chuyển sang bước kế tiếp chỉ khi trạng thái dữ liệu còn rõ; không nhận kết quả mong đợi là kết quả đã chạy. UI audit chưa có, nên dùng `GET /api/audit` với Admin ở phần Dương. Hai tiêu chí AC-15/AC-20 thuộc tích hợp workflow/hồ sơ, không minh họa bằng màn phân quyền hiện tại.

**Câu kết để giao Cường:** “Em đã demo luồng từ cấp tài khoản đến thay đổi quyền và khóa phiên trên giao diện thật. Cường sẽ tổng kết phần đã có bằng chứng và phần còn chờ nghiệm thu.”
