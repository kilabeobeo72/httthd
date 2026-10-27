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

## Quy tắc GitLab

Khi quản lý Issue, milestone, board, nhánh và Merge Request cho US, làm theo `docs/gitlab-workflow.md`. Không tạo sẵn nhánh cho task chưa bắt đầu.
