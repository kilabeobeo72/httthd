# Nguyên tắc UI và prototype trong Figma

Chưa tạo file Figma vì dự án chưa có nghiệp vụ cụ thể. Khi thiết kế, dùng luồng hội thoại mẫu dưới đây làm điểm bắt đầu và đổi tên/luồng theo sản phẩm thật.

## UI

1. Tạo trang **Foundations**: màu, kiểu chữ, khoảng cách, lưới và trạng thái focus; bảo đảm tương phản và khả năng dùng bàn phím.
2. Tạo component có biến thể cho nút, ô nhập, thẻ tin nhắn, trạng thái tải, lỗi và trạng thái rỗng. Dùng Auto Layout và tên lớp rõ nghĩa.
3. Thiết kế desktop và mobile cho ba trạng thái: hội thoại mới, đang trả lời, hội thoại có lịch sử. Hiển thị rõ phản hồi AI và thông báo khi Agent chưa được cấu hình/không sẵn sàng.
4. Quy định chiều dài tin nhắn tối đa 4000 ký tự theo API. Không đặt API key hoặc dữ liệu thật trong file thiết kế.

## Prototype

1. Nối luồng **mở màn hình → nhập câu hỏi → gửi → trạng thái tải → phản hồi → xem lịch sử**.
2. Thêm nhánh lỗi: tin nhắn trống, hội thoại không tồn tại, AI Provider không sẵn sàng.
3. Dùng cùng component giữa các màn hình và ghi chú endpoint tương ứng ở phần mô tả frame.
4. Kiểm tra prototype bằng bàn phím và ở kích thước mobile; bàn giao link Figma, component và hành vi từng trạng thái khi có file chính thức.
