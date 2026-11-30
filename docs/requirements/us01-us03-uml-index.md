# Danh mục UML nghiệp vụ US-01 và US-03

Các sơ đồ là **đặc tả dự thảo**, không phải bằng chứng chức năng đã triển khai. Mã UC và điều kiện chi tiết nằm trong [US-01](us01/use-cases.md), [US-03](us03/use-cases.md); quy tắc và phần bàn giao ghi trong hai tài liệu phạm vi. Sơ đồ lớp là mô hình **khái niệm**, không áp đặt schema. Các mũi tên sau `Draft` ở sơ đồ trạng thái hợp đồng biểu thị bàn giao sang US khác, không xác nhận luồng đó đã có.

| US | Loại | Sơ đồ và nội dung |
| --- | --- | --- |
| 01 | Use Case | [6 UC và quan hệ tác nhân/quyền](../uml/us01-customer-use-cases.puml) |
| 01 | Hoạt động, một hình/UC | [UC01-01](../uml/us01-uc01-01-list-activity.puml), [UC01-02](../uml/us01-uc01-02-detail-activity.puml), [UC01-03](../uml/us01-uc01-03-create-activity.puml), [UC01-04](../uml/us01-uc01-04-update-activity.puml), [UC01-05](../uml/us01-uc01-05-suspend-activity.puml), [UC01-06](../uml/us01-uc01-06-reactivate-activity.puml) |
| 01 | Trình tự | [Tạo](../uml/us01-customer-sequence.puml), [tra cứu](../uml/us01-customer-lookup-sequence.puml), [sửa/tạm ngưng](../uml/us01-customer-update-sequence.puml), [kích hoạt lại](../uml/us01-customer-reactivate-sequence.puml) |
| 01 | Trạng thái | [Active và Suspended](../uml/us01-customer-states.puml) |
| 03 | Use Case | [8 UC và quan hệ tác nhân/quyền](../uml/us03-contract-use-cases.puml) |
| 03 | Hoạt động, một hình/UC | [UC03-01](../uml/us03-uc03-01-list-activity.puml), [UC03-02](../uml/us03-uc03-02-detail-activity.puml), [UC03-03](../uml/us03-uc03-03-create-activity.puml), [UC03-04](../uml/us03-uc03-04-update-activity.puml), [UC03-05](../uml/us03-uc03-05-upload-activity.puml), [UC03-06](../uml/us03-uc03-06-download-activity.puml), [UC03-07](../uml/us03-uc03-07-replace-activity.puml), [UC03-08](../uml/us03-uc03-08-delete-activity.puml) |
| 03 | Trình tự | [Tạo Draft](../uml/us03-contract-sequence.puml), [tra cứu](../uml/us03-contract-lookup-sequence.puml), [sửa](../uml/us03-contract-update-sequence.puml), [tải lên/xem PDF](../uml/us03-contract-attachment-sequence.puml), [thay/xóa PDF](../uml/us03-contract-attachment-change-sequence.puml) |
| 03 | Trạng thái | [Vòng đời Draft và workflow](../uml/us03-contract-states.puml), [khả năng sử dụng khi khách hàng tạm ngưng](../uml/us03-contract-operational-states.puml) |
| 01+03 | Lớp khái niệm | [Khách hàng, hợp đồng, tệp, tài khoản, lịch sử](../uml/us01-us03-domain-classes.puml) |

**Tổng:** 29 sơ đồ nguồn PlantUML: 14 hoạt động tương ứng 14 UC, 2 Use Case tổng quan, 9 trình tự, 3 trạng thái và 1 lớp khái niệm. Cấu trúc một sơ đồ hoạt động cho mỗi UC khớp cách US-20 trình bày luồng nghiệp vụ. Sơ đồ trạng thái vận hành tách việc tạm dừng do khách hàng khỏi vòng đời hợp đồng.

Xem [bộ hình SVG đã render](us01-us03-uml-gallery.md). Khi sửa `.puml`, cần render lại SVG tương ứng để hình và nguồn khớp nhau.
