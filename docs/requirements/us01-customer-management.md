# US-01 — Quản lý thông tin khách hàng

**Trạng thái:** đặc tả nghiệp vụ đã cập nhật theo các quyết định người yêu cầu; chưa xác nhận chức năng đã triển khai hoặc nghiệm thu.

## 1. Mục tiêu và phạm vi

Nhân viên Kinh doanh quản lý một hồ sơ khách hàng thống nhất để dùng khi lập hợp đồng và các hồ sơ phát sinh sau này. US-01 gồm danh sách, tìm kiếm, xem chi tiết, tạo, cập nhật, tạm ngưng và kích hoạt lại khách hàng. Kích hoạt lại là phần bổ sung người yêu cầu đã chốt sau đề bài gốc. Không xóa vật lý khách hàng; không triển khai tra cứu hợp đồng, bảng giá hoặc bảng thanh toán theo khách hàng khi các phân hệ đó chưa có dữ liệu thật.

Nguồn: `QTKD_DATH.pdf` mục 4.1; bảng `Danh_gia_US_26_10.xlsx` dòng US-01 do người dùng cung cấp (chưa được theo dõi trong repository); `role-permission-matrix.md`. Sheet `Công việc` và `Phân công` trong `QTKD_DATH.xlsm` là kế hoạch của US-20, không phân công hay đặt hạn cho US-01.

## 2. Tác nhân và quyền

| Tác nhân | Hành vi |
| --- | --- |
| `SALES` có `CUSTOMER_MANAGE` | Tạo khách hàng; sửa, tạm ngưng và kích hoạt lại khách hàng mình phụ trách. |
| Người có `CUSTOMER_VIEW` | Xem danh sách/chi tiết khách hàng mình phụ trách hoặc được giao xử lý. |
| `ADMIN` có `CUSTOMER_VIEW` | Xem toàn bộ khách hàng; ma trận hiện hành không cấp `CUSTOMER_MANAGE` cho Admin. |
| Chưa đăng nhập/thiếu quyền | Không truy cập dữ liệu; API trả lỗi xác thực/phân quyền. |

Chỉ kiểm tra mã quyền là chưa đủ. API danh sách phải lọc theo người phụ trách, và API chi tiết/sửa/tạm ngưng phải kiểm tra quyền theo đối tượng. **Đã chốt:** người tạo là người phụ trách ban đầu; chỉ người đó sửa/tạm ngưng, Admin xem được mọi hồ sơ. US-01 chưa có luồng chuyển người phụ trách. Người dùng được giao xử lý từ workflow sẽ được tính khi có phân hệ đó.

## 3. Dữ liệu nghiệp vụ

Một khách hàng có ID kỹ thuật lưu DB, mã nghiệp vụ `KH-YYYY-000001` do hệ thống sinh, tên, mã số thuế, địa chỉ, người đại diện, thông tin liên hệ, trạng thái `Active` hoặc `Suspended`, người phụ trách, thời điểm tạo/cập nhật. ID kỹ thuật và mã nghiệp vụ là hai định danh khác nhau. Không dùng trạng thái tài khoản của US-20 làm trạng thái khách hàng.

**Đã chốt:** tên và mã số thuế bắt buộc; MST lưu dạng chuỗi để giữ số 0 đầu, bỏ khoảng trắng trước khi so trùng; mã nghiệp vụ do hệ thống sinh, duy nhất và tách khỏi ID kỹ thuật. Địa chỉ, người đại diện và liên hệ tùy chọn khi tạo. Đề bài không quy định độ dài MST; không tự áp thêm giới hạn này.

## 4. Use Case

Danh mục chính thức gồm **UC01-01 tra cứu danh sách, UC01-02 xem chi tiết, UC01-03 tạo, UC01-04 cập nhật, UC01-05 tạm ngưng và UC01-06 kích hoạt lại**. Luồng chính, ngoại lệ, hậu điều kiện, truy vết nghiệm thu và sơ đồ riêng cho từng UC ở [đặc tả Use Case US-01](us01/use-cases.md).

### Tóm tắt nghiệp vụ

- Tiền điều kiện: phiên hợp lệ và có `CUSTOMER_VIEW`.
- Luồng chính: mở danh sách, tìm theo mã/tên/mã số thuế, lọc trạng thái, phân trang; mở chi tiết một bản ghi được phép xem.
- Ngoại lệ: bản ghi không tồn tại hoặc không thuộc phạm vi xem không lộ thông tin; phiên hết hạn/thiếu quyền bị chặn ở backend.
- Kết quả: dữ liệu chỉ thuộc phạm vi được phép, có tổng số bản ghi tương ứng với cùng điều kiện lọc.

### Tạo khách hàng (UC01-03)

- Tiền điều kiện: phiên hợp lệ, `CUSTOMER_MANAGE`, dữ liệu theo quy tắc đã chốt.
- Luồng chính: nhập thông tin, xác nhận; hệ thống kiểm tra dữ liệu và trùng, tạo `Active`, gán người phụ trách ban đầu, ghi audit.
- Ngoại lệ: thiếu/sai trường, trùng định danh, request đồng thời tạo trùng; không tạo bản ghi hoặc audit nửa chừng.
- Kết quả: khách hàng xuất hiện trong danh sách của người phụ trách sau khi tải lại.

### Cập nhật khách hàng (UC01-04)

- Tiền điều kiện: `CUSTOMER_MANAGE` và người thao tác phụ trách khách hàng.
- Luồng chính: mở chi tiết, sửa các trường thông tin, lưu; hệ thống ghi giá trị trước/sau và thời điểm cập nhật.
- Ngoại lệ: sai dữ liệu, trùng định danh, không thuộc phạm vi thao tác; dữ liệu cũ giữ nguyên.
- Kết quả: danh sách và chi tiết phản ánh giá trị mới.

### Tạm ngưng khách hàng (UC01-05)

- Tiền điều kiện: phiên hợp lệ, `CUSTOMER_MANAGE`, đúng người phụ trách và khách hàng đang `Active`.
- Luồng chính: xác nhận tạm ngưng, đổi sang `Suspended` và ghi audit; vẫn tra cứu được lịch sử.
- Ngoại lệ: đã tạm ngưng hoặc không có quyền; không ghi thêm thay đổi.
- **Đã chốt:** chặn lập hợp đồng mới cho khách hàng `Suspended`; hợp đồng cũ **tạm dừng khả năng sử dụng**, giữ nguyên trạng thái vòng đời, vẫn lưu và xem được. Chặn thao tác phát sinh trong thời gian tạm dừng; không chuyển `Cancelled`/`Expired` chỉ vì khách hàng tạm ngưng.

### Kích hoạt lại khách hàng (UC01-06)

- Tiền điều kiện: chủ hồ sơ có `CUSTOMER_MANAGE`, khách hàng `Suspended`.
- Luồng chính: nhập lý do, xác nhận; chuyển `Active`, ghi audit khách hàng và sự kiện cho từng hợp đồng liên quan. Chỉ bỏ tạm dừng đối với hợp đồng còn hợp lệ theo trạng thái/thời hạn.
- Ngoại lệ: thiếu lý do, sai quyền hoặc khách hàng đã `Active` thì từ chối kích hoạt lại. Hợp đồng `Cancelled`/`Expired` không được tiếp tục nhưng không làm hỏng thao tác kích hoạt lại khách hàng.

## 5. Tiêu chí nghiệm thu

| Mã | Ca kiểm tra | Kết quả cần thấy |
| --- | --- | --- |
| CUS-AC-01 | Kinh doanh tạo khách hàng hợp lệ | Lưu DB với ID kỹ thuật và mã nghiệp vụ tự sinh riêng, xem lại được qua UI/API, có người phụ trách và audit. |
| CUS-AC-02 | Thiếu tên/MST hoặc MST trùng sau chuẩn hóa | Lỗi cụ thể; không sinh bản ghi/audit mới. |
| CUS-AC-03 | Tìm kiếm, lọc, phân trang | Kết quả và tổng số chỉ gồm khách hàng được phép xem. |
| CUS-AC-04 | Kinh doanh sửa/tạm ngưng khách hàng mình phụ trách | Trạng thái/dữ liệu đổi và lưu vết trước/sau; hợp đồng liên quan tạm dừng theo CUS-AC-07. |
| CUS-AC-05 | Người không phụ trách gọi danh sách/chi tiết/sửa trực tiếp | Không thấy hồ sơ hoặc không thay đổi được dữ liệu. |
| CUS-AC-06 | Admin xem; người chưa đăng nhập hoặc thiếu quyền thao tác | Admin xem toàn bộ; các request còn lại bị chặn đúng ở API. |
| CUS-AC-07 | Tạm ngưng khách hàng có hợp đồng Draft/Active | Hợp đồng cũ vẫn xem được, giữ trạng thái vòng đời, nhưng tạm dừng sử dụng; không lập hợp đồng mới. |
| CUS-AC-08 | Hai request tạo trùng MST hoặc tạm ngưng đồng thời | Chỉ một thay đổi hợp lệ và một audit tương ứng; không có dữ liệu từng phần. |
| CUS-AC-09 | Chủ hồ sơ kích hoạt lại khách hàng với lý do | Khách hàng về `Active`, audit đúng; chỉ hợp đồng còn hợp lệ được tiếp tục. |

## 6. Bàn giao

Tài liệu nghiệp vụ được bàn giao để rà soát phạm vi, Use Case, ma trận quyền, quy tắc và tiêu chí nghiệm thu cùng các quyết định còn mở. Việc triển khai sau đó mới cần schema/API, giao diện, kiểm thử UI–API–DB và CI; tài liệu này không xác nhận US-01 đã hoàn thành chức năng.
