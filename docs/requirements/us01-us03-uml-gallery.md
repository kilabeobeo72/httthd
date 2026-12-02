# Bộ hình UML US-01 và US-03

Hình SVG được render từ [29 sơ đồ PlantUML](us01-us03-uml-index.md). Mỗi UC có một sơ đồ hoạt động riêng. Đây là luồng nghiệp vụ dự thảo, không phải kết quả nghiệm thu chức năng.

## US-01 — Khách hàng

### Use Case

![Use Case khách hàng](../uml/rendered/us01-customer-use-cases.svg)

### UC01-01 — Tìm và lọc danh sách

![UC01-01 tìm khách hàng](../uml/rendered/us01-uc01-01-list-activity.svg)

### UC01-02 — Xem chi tiết

![UC01-02 xem khách hàng](../uml/rendered/us01-uc01-02-detail-activity.svg)

### UC01-03 — Tạo khách hàng

![UC01-03 tạo khách hàng](../uml/rendered/us01-uc01-03-create-activity.svg)

### UC01-04 — Cập nhật khách hàng

![UC01-04 cập nhật khách hàng](../uml/rendered/us01-uc01-04-update-activity.svg)

### UC01-05 — Tạm ngưng khách hàng

![UC01-05 tạm ngưng khách hàng](../uml/rendered/us01-uc01-05-suspend-activity.svg)

### UC01-06 — Kích hoạt lại khách hàng

![UC01-06 kích hoạt lại khách hàng](../uml/rendered/us01-uc01-06-reactivate-activity.svg)

### Trình tự tạo

![Tạo khách hàng](../uml/rendered/us01-customer-sequence.svg)

### Trình tự tra cứu

![Trình tự tra cứu khách hàng](../uml/rendered/us01-customer-lookup-sequence.svg)

### Trình tự sửa và tạm ngưng

![Trình tự sửa và tạm ngưng khách hàng](../uml/rendered/us01-customer-update-sequence.svg)

### Trình tự kích hoạt lại

![Trình tự kích hoạt lại khách hàng](../uml/rendered/us01-customer-reactivate-sequence.svg)

### Trạng thái khách hàng

![Trạng thái khách hàng](../uml/rendered/us01-customer-states.svg)

## US-03 — Hợp đồng nháp

### Use Case

![Use Case hợp đồng](../uml/rendered/us03-contract-use-cases.svg)

### UC03-01 — Tìm và lọc hợp đồng

![UC03-01 tìm hợp đồng](../uml/rendered/us03-uc03-01-list-activity.svg)

### UC03-02 — Xem chi tiết hợp đồng

![UC03-02 xem hợp đồng](../uml/rendered/us03-uc03-02-detail-activity.svg)

### UC03-03 — Tạo hợp đồng Draft

![UC03-03 tạo Draft](../uml/rendered/us03-uc03-03-create-activity.svg)

### UC03-04 — Cập nhật hợp đồng

![UC03-04 cập nhật hợp đồng](../uml/rendered/us03-uc03-04-update-activity.svg)

### UC03-05 — Tải PDF lên

![UC03-05 tải PDF lên](../uml/rendered/us03-uc03-05-upload-activity.svg)

### UC03-06 — Xem hoặc tải PDF xuống

![UC03-06 xem PDF](../uml/rendered/us03-uc03-06-download-activity.svg)

### UC03-07 — Thay PDF

![UC03-07 thay PDF](../uml/rendered/us03-uc03-07-replace-activity.svg)

### UC03-08 — Xóa PDF

![UC03-08 xóa PDF](../uml/rendered/us03-uc03-08-delete-activity.svg)

### Trình tự tạo Draft

![Tạo Draft](../uml/rendered/us03-contract-sequence.svg)

### Trình tự tra cứu

![Trình tự tra cứu hợp đồng](../uml/rendered/us03-contract-lookup-sequence.svg)

### Trình tự sửa

![Trình tự sửa hợp đồng](../uml/rendered/us03-contract-update-sequence.svg)

### Trình tự tải lên và xem PDF

![Trình tự tệp PDF](../uml/rendered/us03-contract-attachment-sequence.svg)

### Trình tự thay và xóa PDF

![Trình tự thay và xóa PDF](../uml/rendered/us03-contract-attachment-change-sequence.svg)

### Trạng thái và bàn giao workflow

![Trạng thái hợp đồng](../uml/rendered/us03-contract-states.svg)

### Tạm dừng khả năng sử dụng theo khách hàng

![Tạm dừng hợp đồng theo khách hàng](../uml/rendered/us03-contract-operational-states.svg)

## Mô hình khái niệm US-01 và US-03

![Lớp nghiệp vụ khách hàng và hợp đồng](../uml/rendered/us01-us03-domain-classes.svg)
