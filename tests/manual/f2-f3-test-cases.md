# Nghiệm thu Gói A

Nguồn đối chiếu gồm [thiết kế F2/F3 đã duyệt](../../docs/requirements/f2-f3-contract-lifecycle-design.md), [bàn giao F1/F6](../../docs/requirements/phase1-integration-handoff.md) và [đề bài](../../docs/requirements/QTKD_DATH.pdf), mục 4.2–4.3 và 5.1.

## Chuẩn bị

Chạy hệ thống theo [README](../../README.md) với PostgreSQL thử nghiệm. Tạo hoặc dùng các tài khoản Kinh doanh, Pháp chế, Ban Giám đốc và Admin. Cho các tài khoản hoàn tất đổi mật khẩu lần đầu. Trong Cấu hình phê duyệt, Admin xuất bản quy trình cho `Contract` và `ContractAddendum` gồm Kinh doanh, Pháp chế, Ban Giám đốc. Với `ContractCancellation`, chọn Ban Giám đốc làm người duyệt. Gán người cụ thể còn quyền cho từng bước.

| Ca | Thao tác | Kết quả cần thấy |
| --- | --- | --- |
| A-01 | Lập hợp đồng nháp có PDF. Trình duyệt, ghi góp ý Pháp chế và yêu cầu sửa có lý do. Sửa hợp đồng và trình lại. | Cùng mã hợp đồng, thêm lượt duyệt. Lượt cũ vẫn tải được tệp và xem được góp ý. |
| A-02 | Từ chối hợp đồng và bấm tạo bản sửa. Thử lại cùng thao tác. Mở hai hồ sơ từ liên kết vòng đời và xóa bản sao PDF trên bản mới. | Chỉ một bản nháp với mã mới. Tệp ở bản gốc và lượt duyệt cũ vẫn mở được. Người duyệt bản gốc không xem được bản sửa khi chưa được giao. |
| A-03 | Duyệt hợp đồng đến ngày bắt đầu. Tạm ngưng rồi kích hoạt lại khách hàng. | Hồ sơ chỉ có hiệu lực khi đủ ngày và khách hàng hoạt động. Các thao tác phát sinh bị chặn khi khách hàng tạm ngưng. |
| A-04 | Lập phụ lục đổi thời hạn, điều khoản thanh toán, đơn giá và thêm dịch vụ. Hoàn tất các bước duyệt. | Inbox mở đúng loại hồ sơ. Ngày áp dụng thực tế được hiển thị sau duyệt. Tra ngày trước và đúng mốc áp dụng cho thấy hai bộ điều khoản tương ứng. |
| A-05 | Trình hai phụ lục cùng ngày, cùng sửa điều khoản thanh toán. Duyệt cái thứ nhất rồi duyệt cái thứ hai. | Phụ lục thứ hai bị chặn ở bước cuối. Người duyệt có thể yêu cầu sửa với lý do. |
| A-06 | Duyệt phụ lục gia hạn trong ngày cuối hợp đồng, có ngày áp dụng liền sau. | Hợp đồng tiếp tục `Active` và đã có thời hạn mới từ ngày nối tiếp. Hợp đồng kết thúc mà không có gia hạn hợp lệ chuyển `Expired`. |
| A-07 | Khi hợp đồng còn nhiều ngày hiệu lực, lập yêu cầu hủy với lý do. Thử tài khoản ngoài Ban Giám đốc. Duyệt đúng người và tra hồ sơ trước, đúng ngày hủy. | Người ngoài bước không duyệt được. Hợp đồng giữ hiệu lực đến trước ngày hủy. Từ ngày hủy chuyển `Cancelled` và vẫn đọc được lịch sử. |
| A-08 | Trình phụ lục và gửi lại cùng khóa thao tác. Duyệt bằng cùng khóa lặp. | Chỉ một lượt và một quyết định được lưu. |
| A-09 | Chạy tác vụ vòng đời nhiều lần qua cùng mốc kích hoạt, hết hạn hoặc hủy. | Chỉ một sự kiện và một bản ghi audit cho mỗi lần chuyển trạng thái. |

## Dữ liệu mẫu bàn giao điểm ghép F6

Giả sử hợp đồng còn hiệu lực suốt tháng 1/2027 và phụ lục đã duyệt thay đổi giá dịch vụ `KHO`, đơn vị `ngày`, từ 15/01/2027. Hàm tra ngày 14/01 trả điều khoản trước mốc. Từ 15/01 hàm trả giá phụ lục và ID nguồn. Khi giả lập hai xác nhận sản lượng cho 01–14/01 và 15–31/01, F6 có đủ ranh giới để tính theo hai dòng. Nếu chỉ có tổng 01–31/01, cần xác nhận lại theo từng đoạn trước khi ghép nguồn thật. Đây là dữ liệu mẫu bàn giao cho B/F6.
