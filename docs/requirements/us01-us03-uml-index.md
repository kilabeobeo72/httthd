# Danh mục UML nghiệp vụ US-01 và US-03

Các sơ đồ là **đặc tả dự thảo**, không phải bằng chứng chức năng đã triển khai. Mã UC và điều kiện chi tiết nằm trong [US-01](us01/use-cases.md), [US-03](us03/use-cases.md); quy tắc chưa chốt ghi trong hai tài liệu phạm vi. Sơ đồ lớp là mô hình **khái niệm**, không áp đặt schema. Các mũi tên sau `Draft` ở sơ đồ trạng thái hợp đồng biểu thị bàn giao sang US khác, không xác nhận luồng đó đã có.

| US | Loại | Sơ đồ và nội dung |
| --- | --- | --- |
| 01 | Use Case | [5 UC và quan hệ tác nhân/quyền](../uml/us01-customer-use-cases.puml) |
| 01 | Hoạt động | [Tra cứu danh sách/chi tiết](../uml/us01-customer-lookup-activity.puml), [tạo/cập nhật](../uml/us01-customer-maintain-activity.puml), [tạm ngưng](../uml/us01-customer-suspend-activity.puml) |
| 01 | Trình tự | [Tạo](../uml/us01-customer-sequence.puml), [tra cứu](../uml/us01-customer-lookup-sequence.puml), [sửa/tạm ngưng](../uml/us01-customer-update-sequence.puml) |
| 01 | Trạng thái | [Active và Suspended](../uml/us01-customer-states.puml) |
| 03 | Use Case | [6 UC và quan hệ tác nhân/quyền](../uml/us03-contract-use-cases.puml) |
| 03 | Hoạt động | [Tra cứu](../uml/us03-contract-lookup-activity.puml), [tạo/sửa Draft](../uml/us03-contract-maintain-activity.puml), [tải lên/xem PDF](../uml/us03-contract-attachment-activity.puml) |
| 03 | Trình tự | [Tạo Draft](../uml/us03-contract-sequence.puml), [tra cứu](../uml/us03-contract-lookup-sequence.puml), [sửa](../uml/us03-contract-update-sequence.puml), [tải lên/xem PDF](../uml/us03-contract-attachment-sequence.puml) |
| 03 | Trạng thái | [Draft và các trạng thái workflow bàn giao](../uml/us03-contract-states.puml) |
| 01+03 | Lớp khái niệm | [Khách hàng, hợp đồng, tệp, tài khoản, lịch sử](../uml/us01-us03-domain-classes.puml) |

**Tổng:** 18 sơ đồ nguồn PlantUML. Mỗi sơ đồ có một mục đích đọc riêng; luồng phân quyền, dữ liệu, trạng thái và ngoại lệ được đối chiếu với bảng UC và tiêu chí nghiệm thu. Các tệp `.puml` là nguồn để render hình UML khi xem trong GitLab/PlantUML.

Xem [bộ hình SVG đã render](us01-us03-uml-gallery.md). Khi sửa `.puml`, cần render lại SVG tương ứng để hình và nguồn khớp nhau.
