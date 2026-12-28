# Nghiệm thu Gói C — F7 (Ký điện tử) & F8 (Phát hành & Lưu trữ)

Nguồn đối chiếu gồm [thiết kế F7/F8](../../docs/requirements/f7-f8-signing-issuance-design.md), [bàn giao giai đoạn 1](../../docs/requirements/phase1-integration-handoff.md) và [đề bài](../../docs/requirements/QTKD_DATH.pdf), mục 4.8–4.10.

## Chuẩn bị

Chạy hệ thống với PostgreSQL thử nghiệm theo [README](../../README.md). Admin xuất bản quy trình phê duyệt cho `Contract`, `ContractAddendum` hoặc `PaymentStatement`. Chuẩn bị ít nhất một tài khoản có quyền `ESIGN_REQUEST` (`ACCOUNTING` hoặc `BOD`) và một tài khoản không có quyền `ESIGN_REQUEST` (ví dụ `SALES` hoặc `LEGAL`) để kiểm tra phân quyền.

| Ca | Thao tác | Kết quả cần thấy |
| --- | --- | --- |
| C-01 | Mở **Ký & phát hành** với hợp đồng/bảng thanh toán mới ở trạng thái `Draft` hoặc `PendingApproval`. | Hồ sơ chưa duyệt không xuất hiện trong danh sách sẵn sàng ký; gọi trực tiếp API tạo phiên ký bị chặn (`409`). |
| C-02 | Duyệt hợp đồng đến `Approved` / `Active` (có tệp PDF hợp lệ). Nhấn **Tạo yêu cầu ký** kèm tên và email người ký. | Tạo phiên `KS-YYYY-000001` ở trạng thái `Chờ gửi ký` (`WaitingToSend`), sau ~1–2 giây Outbox tự chuyển sang `Đang ký` (`Signing`) và cấp `MOCK-KS-...-A1`. Ghi nhận `SIGNING_REQUESTED` và `SIGNING_DISPATCHED`. |
| C-03 | Với phiên chưa `Signed`, thử gọi phát hành chính thức. | Hệ thống từ chối phát hành (`APR-07`); nút phát hành không khả dụng cho tới khi phiên chuyển sang `Ký thành công` (`Signed`). |
| C-04 | Dùng giả lập thất bại (hoặc tạo phiên mới với email chứa `+fail-dispatch`) để đẩy phiên sang `Ký thất bại` (`Failed`), sau đó nhấn **Gửi lại phiên ký**. | Phiên về `Failed` kèm lý do và `SIGNING_FAILED`, hồ sơ gốc giữ nguyên `Approved`/`Active`. Nhấn **Gửi lại** tăng `Số lần thử` lên `2`, phát sinh `MOCK-KS-...-A2` và `SIGNING_RETRIED`. |
| C-05 | Giả lập callback `Signed` (hoặc gửi webhook tới `/api/signing/webhook` kèm HMAC `X-ESign-Signature` hợp lệ) và thử gửi lại cùng `CallbackEventId`. | Lần 1 chuyển phiên sang `Ký thành công` (`Signed`), lưu `SignedArtifactHash`, ghi `SIGNING_COMPLETED`. Lần 2 với cùng `CallbackEventId` được xử lý idempotent không tạo trùng trạng thái; sai chữ ký trả `401`. |
| C-06 | Khi phiên ở trạng thái `Signed`, nhấn **Phát hành bản chính thức** (`PH-YYYY-000001`) rồi bấm **Xem trước PDF chính thức** và **Tải bản chính thức**. | Cấp số phát hành `PH-YYYY-000001`, hiển thị tệp `PH-YYYY-000001-...pdf` và chuỗi `SHA-256`, ghi `DOCUMENT_ISSUED` và `DocumentIssued`. Tải file về đúng định dạng `application/pdf` (`200 OK`). |
| C-07 | Mở lại chi tiết hồ sơ (`Hợp đồng`, `Phụ lục` hoặc `Thanh toán`) đã ký & phát hành. | Khối **Ký điện tử & phát hành** nhúng trong trang chi tiết hiển thị đồng bộ `Đã phát hành (PH-...)`, `KS-...`, `Số lần thử`, `SHA-256` và các liên kết xem/tải bản chính thức. |
| C-08 | Mở phiên ký đang `WaitingToSend` hoặc `Signing`, thực hiện hủy phiên có lý do; đồng thời kiểm tra khi hợp đồng hoặc phiếu hủy thanh toán chuyển `Cancelled`. | Hủy thủ công hoặc tự động chuyển phiên mở về `Cancelled` và ghi `SIGNING_CANCELLED`. Với tài khoản không có `ESIGN_REQUEST`, thao tác tạo/ký/phát hành bị chặn (`403`). |
