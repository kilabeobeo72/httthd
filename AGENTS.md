# Hướng dẫn làm việc với HTTTHD

## Tài liệu nguồn

Trước khi phân tích yêu cầu hoặc sửa chức năng nghiệp vụ, đọc cả hai file trong repository:

- `docs/requirements/QTKD_DATH.pdf`: đề bài tổng thể về hệ thống quản trị kinh doanh logistics, các quy trình và quy tắc nghiệp vụ.
- `docs/requirements/QTKD_DATH.xlsm`: kế hoạch nhóm cho US (quản lý người dùng và phân quyền), gồm phân công, công việc, phụ thuộc và lịch thực hiện. Chỉ đọc nội dung bảng tính; không chạy macro.

Dùng đường dẫn trong repository thay vì yêu cầu người dùng gửi lại hai file. Nếu một file bị thiếu hoặc không đọc được, báo rõ file nào.

## Trạng thái dự án

`README.md` mô tả bộ khung kỹ thuật hiện có. API hội thoại và AI Agent đang là luồng mẫu để kiểm tra .NET, PostgreSQL và tích hợp AI; không coi đó là phần đã triển khai của nghiệp vụ trong PDF hoặc US.

Khi làm US, đối chiếu đề bài tổng thể với sheet `Công việc` và `Phân công` trong bảng kế hoạch. Bắt đầu từ phạm vi, Use Case, ma trận vai trò/quyền và tiêu chí nghiệm thu; sau đó mới chốt schema, hợp đồng API và triển khai. Không tự đánh dấu task hoàn thành nếu chưa có kết quả thực tế.

Trước khi sửa code, kiểm tra source, migration/schema và test liên quan. Nếu tài liệu và hiện trạng mâu thuẫn hoặc thiếu quyết định nghiệp vụ quan trọng, nêu điểm chưa rõ để người dùng chốt. Chỉ sửa đúng phạm vi được giao và báo cáo file đã đổi cùng kết quả kiểm thử.

## Quy tắc bắt buộc về nội dung hiển thị cho người dùng

Áp dụng cho mọi màn hình, kể cả phần quản trị, tiêu đề, nút, nhãn, ô nhập, bảng, bộ lọc, hộp thoại, thông báo, nội dung khi chưa có dữ liệu, chú thích, văn bản hỗ trợ đọc màn hình và tệp xuất cho người dùng.

- Chỉ dùng tiếng Việt có dấu, tự nhiên và nhất quán theo nghiệp vụ. Không xen tiếng Anh, không ghi song ngữ, không để nguyên tên trạng thái, vai trò hoặc quyền do hệ thống trả về. Cùng một khái niệm phải dùng cùng một cách gọi.
- Không hiển thị mã kỹ thuật, mã chức năng, mã lỗi, tên trường nội bộ, tên gói phát triển, đường dẫn hệ thống hay nội dung lỗi thô. Chuyển chúng thành tên hoặc thông báo tiếng Việt. Nếu gặp giá trị lạ, dùng nội dung trung tính như “Chưa xác định”, không hiện giá trị gốc.
- Giữ mã nghiệp vụ cần để tra cứu và đối soát như mã khách hàng, số hợp đồng, số chứng từ. Không tự dịch hoặc sửa tên riêng, dữ liệu người dùng nhập hay thông tin trên chứng từ.
- Không đưa bối cảnh trình diễn, thử nghiệm, bài tập, phân công nhóm, tiến độ phát triển hoặc ghi chú dành cho lập trình viên lên giao diện. Không thêm lời chào, lời giới thiệu hay câu mô tả mục đích màn hình.
- Không viết câu chỉ dẫn thao tác, lời nhắc kiểu “Vui lòng…”, “Hãy…”, “Bấm vào đây…” hoặc đoạn giải thích cách sử dụng. Đặt tên nút bằng hành động ngắn, nhãn bằng tên thông tin cần nhập. Không lặp lại nhãn trong ô nhập.
- Thông báo chỉ nêu kết quả, tình trạng hoặc nguyên nhân nghiệp vụ cụ thể. Giữ cảnh báo về hậu quả khi xác nhận thao tác quan trọng. Không kèm hướng dẫn sử dụng hoặc chi tiết kỹ thuật.

| Vị trí | Cách viết |
| --- | --- |
| Trạng thái hợp đồng | Đang hiệu lực |
| Nút lưu | Lưu bản nháp |
| Danh sách trống | Chưa có bảng giá |
| Sai đơn vị | Đơn vị sản lượng không khớp với bảng giá đã duyệt. |
| Thiếu dữ liệu | Chưa có sản lượng đã xác nhận cho từng khoảng giá. |
| Xác nhận thu hồi | Sau khi thu hồi, nhân viên này không còn được nhập sản lượng cho hợp đồng. |

Trước khi bàn giao thay đổi giao diện, rà soát cả dữ liệu trả về, trạng thái trống, lỗi, trường hợp thiếu quyền và hộp thoại xác nhận. Kiểm thử theo nội dung tiếng Việt thực tế. Không đổi mã nội bộ hoặc quy tắc nghiệp vụ chỉ để thay cách hiển thị.

## Quy tắc GitLab

Khi quản lý Issue, milestone, board, nhánh và Merge Request cho US, làm theo `docs/gitlab-workflow.md`. Không tạo sẵn nhánh cho task chưa bắt đầu.
