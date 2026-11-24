# US-20 — kiểm tra tự động trên main ngày 24/11/2026

**Mã nền:** `0777381` trên `main`, sau khi cập nhật từ GitLab. **Phạm vi:** test tự động và build trong worktree `main`; đây không phải biên bản nghiệm thu T14.2 hay xác nhận của TV5/TV1.

| Kiểm tra | Kết quả quan sát |
| --- | --- |
| Backend `dotnet test HTTTHD.slnx --configuration Release --no-restore -m:1` với PostgreSQL 17 thử nghiệm | 116 đạt, 0 lỗi, 0 bỏ qua sau khi thêm năm ca phân quyền. DB thử được tạo riêng theo test. Có cảnh báo NU1900 do không truy cập được chỉ mục kiểm tra lỗ hổng NuGet; build/test vẫn exit 0. |
| Frontend `pnpm test -- --maxWorkers=1` | 66 đạt, 0 lỗi sau khi nâng giới hạn thời gian của ca preview có nhiều thao tác từ 5 lên 15 giây. Trước sửa, ca này timeout khi chạy cả suite nhưng đạt khi chạy riêng. |
| Frontend `pnpm build` | TypeScript và Vite build đạt sau thay đổi; cần chạy lại ở pipeline cho commit cuối. |

Năm ca PostgreSQL mới kiểm tra: phần tử `null` trong danh sách quyền hoặc vai trò bị từ chối bằng lỗi nhập liệu; mảng quyền/vai trò thiếu hoặc `null` không xóa tập đã gán; cùng một vai trò gửi bằng mã và ID chỉ được gán một lần. Các yêu cầu bị từ chối giữ nguyên dữ liệu và audit. Hai ca phần tử `null` đã thất bại với `NullReferenceException` trước sửa; ca trùng vai trò thất bại với lỗi EF Core trùng khóa; hai ca thiếu mảng trước sửa trả thành công và xóa dữ liệu.

**Còn cần nghiệm thu:** hồi quy UI/API trên commit cuối và DB sạch; đối chiếu Figma, keyboard/mobile, các ca âm và audit `before/after` theo `us20-follow-up-2026-11-13.md`. AC-15/AC-20 cần triển khai và kiểm thử tại workflow/hồ sơ. Không đánh dấu các tiêu chí đó đạt chỉ từ bộ test US-20.
