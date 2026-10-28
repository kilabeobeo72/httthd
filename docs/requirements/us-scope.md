# Phạm vi nghiệp vụ US

**Công việc:** T01.1 — Quản lý người dùng và phân quyền
**Trạng thái:** Bản phạm vi nền để nhóm rà soát và chốt trong Sprint 1 (27–28/10/2026).

US cung cấp danh tính người dùng và quyền truy cập chức năng cho hệ thống quản trị kinh doanh. Các phân hệ hợp đồng, bảng giá, sản lượng, thanh toán và phê duyệt sẽ sử dụng kết quả xác thực/phân quyền này khi được triển khai. Phạm vi ở đây là phần quản lý người dùng và quyền; việc xử lý hồ sơ nghiệp vụ thuộc các phần việc khác.

## Mục tiêu

- Người dùng nội bộ đăng nhập và hệ thống xác định được tài khoản đang thao tác.
- Quản trị viên quản lý tài khoản, vai trò, quyền và việc gán vai trò cho tài khoản.
- API từ chối truy cập khi chưa xác thực, tài khoản bị khóa hoặc người dùng thiếu quyền tương ứng.
- Các thay đổi quan trọng về tài khoản và phân quyền có thể truy vết được.
- Nhóm có một phạm vi chung làm đầu vào cho đặc tả Use Case (T01.2), ma trận quyền (T02), sơ đồ nghiệp vụ (T03.1), thiết kế dữ liệu và API.

## Tác nhân và ranh giới trách nhiệm

| Tác nhân | Nhu cầu trong US |
| --- | --- |
| Người chưa đăng nhập | Gửi thông tin đăng nhập; nhận kết quả thành công hoặc lỗi phù hợp. Không sử dụng API cần xác thực. |
| Người dùng nội bộ | Đăng nhập, xác định tài khoản hiện hành, tự đổi mật khẩu và sử dụng chức năng được cấp quyền. |
| Quản trị hệ thống | Tạo/sửa/khóa/mở tài khoản, đặt lại mật khẩu cho người dùng; quản lý vai trò, quyền và việc gán vai trò; tra cứu dấu vết thay đổi thuộc US. |
| Người được giao xử lý hồ sơ | Vẫn là người dùng nội bộ, nhưng quyền thực hiện **bước phê duyệt hiện tại** còn phụ thuộc vào người được giao ở workflow, không chỉ vào vai trò. |

Đề bài nêu các bộ phận Kinh doanh, Khai thác, Kế toán, Pháp chế, Ban Giám đốc và Quản trị hệ thống. Đây là các nhóm người dùng tham chiếu để T02 lập ma trận quyền; không mặc định mỗi bộ phận tương ứng đúng một vai trò kỹ thuật.

## Chức năng nằm trong phạm vi

| Nhóm chức năng | Kết quả mong đợi |
| --- | --- |
| Đăng nhập và tài khoản hiện hành | Kiểm tra thông tin đăng nhập, xử lý sai thông tin/tài khoản khóa, trả kết quả xác thực và xác định người đang thao tác. |
| Đổi/đặt lại mật khẩu (đề xuất) | Người dùng đã đăng nhập tự đổi mật khẩu; Admin đặt lại mật khẩu khi cấp mới hoặc người dùng quên mật khẩu. Không có luồng tự gửi email quên mật khẩu. |
| Quản lý tài khoản | Danh sách, tìm kiếm, tạo, sửa và khóa/mở khóa tài khoản; kiểm tra dữ liệu đầu vào và quyền của người thao tác. |
| Quản lý vai trò | Danh sách, tạo, sửa và xem vai trò để nhóm có thể quản lý quyền theo vai trò. |
| Gán vai trò | Gán hoặc gỡ vai trò của người dùng; phản ánh quyền hiện hành theo quy tắc được chốt ở T02/T01.3. |
| Quản lý quyền | Xem quyền, cấp hoặc thu hồi quyền theo vai trò; dùng cơ chế kiểm tra quyền chung ở các API thuộc US. |
| Nhật ký | Ghi người thực hiện, thời điểm và thay đổi quan trọng với tài khoản, vai trò, quyền và quan hệ gán vai trò. |
| Giao diện và kiểm thử | Màn đăng nhập, người dùng, vai trò, phân quyền và đổi/đặt lại mật khẩu; kiểm thử luồng thành công, lỗi, thiếu xác thực và thiếu quyền. |

Các chức năng trên là phạm vi nghiệp vụ. T01.2 sẽ mô tả tiền điều kiện, luồng chính và ngoại lệ của từng Use Case; T02 chốt từng quyền cụ thể; T03.3 chốt hợp đồng API. Tài liệu này không cố định endpoint, bảng dữ liệu hay công nghệ phiên đăng nhập.

## Thông tin cần quản lý

| Nhóm thông tin | Nội dung tối thiểu ở mức nghiệp vụ |
| --- | --- |
| Tài khoản | Mã định danh; bắt buộc có tên đăng nhập, địa chỉ email hợp lệ, họ tên, CCCD, số điện thoại và mật khẩu; trạng thái hoạt động/bị khóa, thời điểm tạo và cập nhật. Mật khẩu không được lưu dưới dạng rõ. |
| Vai trò | Mã định danh, tên, mô tả và trạng thái sử dụng nếu nhóm cần. |
| Quyền | Mã quyền, ý nghĩa/chức năng được phép thực hiện; danh mục quyền được T02 và thiết kế API thống nhất. |
| Gán quyền | Quan hệ người dùng–vai trò và vai trò–quyền, gồm dữ liệu cần thiết để xác định quyền có hiệu lực. |
| Nhật ký | Người thao tác, thời điểm, đối tượng, hành động, trạng thái hoặc giá trị trước/sau và ghi chú khi cần. |

## Quy tắc nền và phần ngoài phạm vi

- Tài khoản bị khóa không đăng nhập thành công. API cần xác thực phải từ chối người chưa đăng nhập; API cần quyền phải từ chối người thiếu quyền. T01.3 xác định chi tiết hành vi và tiêu chí nghiệm thu.
- Quyền chức năng và quyền xử lý một bước phê duyệt là hai điều kiện khác nhau. Theo APR-01 của đề bài, người có vai trò phù hợp nhưng không được giao ở bước hiện tại vẫn không được duyệt hồ sơ. US quản lý quyền chức năng; workflow quản lý người được giao và thứ tự bước.
- US không triển khai CRUD khách hàng, hợp đồng, phụ lục, bảng giá, sản lượng hay thanh toán; cũng không triển khai luồng phê duyệt, ký điện tử và thông báo của các hồ sơ đó.
- Luồng tự khôi phục/quên mật khẩu qua email, đăng nhập một lần, xác thực nhiều yếu tố và tích hợp hệ thống danh tính ngoài chưa có trong kế hoạch US. Đề xuất thêm tự đổi mật khẩu và Admin đặt lại mật khẩu trong phạm vi US.
- API hội thoại/AI hiện có là bộ khung kỹ thuật, chưa phải chức năng quản lý người dùng hay phân quyền. Việc áp dụng xác thực cho API mẫu này cần quyết định ở hợp đồng API, không tự giả định trong T01.1.

## Quyết định đã xác nhận và điểm còn mở để bàn giao

- **Đã chốt:** Cho phép đăng nhập bằng tên đăng nhập hoặc email.
- **Đã chốt:** Có tài khoản Admin được khởi tạo ban đầu. Cách cấp thông tin đăng nhập ban đầu và người được phép quản lý các Admin khác cần đặc tả thêm.
- **Đã chốt:** Khóa/mở tài khoản, gán/gỡ vai trò và cấp/thu hồi quyền có hiệu lực ngay lập tức, kể cả với phiên đang hoạt động. T01.3 xác định cách kiểm tra hiệu lực này.
- **Đã chốt:** Vai trò ban đầu gồm Admin, Kinh doanh, Khai thác, Kế toán, Pháp chế và Ban Giám đốc. Một tài khoản có thể có nhiều vai trò; T02 xác định quyền cụ thể và cách tổng hợp quyền.
- **Đã chốt:** Khi tạo tài khoản, bắt buộc có email, họ tên, CCCD, số điện thoại, tên đăng nhập và mật khẩu.
- **Đề xuất điều chỉnh:** Chấp nhận mọi địa chỉ email hợp lệ, gồm domain doanh nghiệp và Gmail dùng khi demo, thay cho giới hạn @gmail.com.
- **Đề xuất bổ sung:** Người dùng tự đổi mật khẩu, Admin đặt lại mật khẩu. T01.2/T01.3 đặc tả cách xác minh, cấp lại và xử lý phiên đăng nhập cũ.
- **Còn mở:** Phạm vi API ngoài US cần dùng xác thực ở đợt đầu. Tạm ghi là chưa xác định; từng phân hệ sẽ chốt khi đặc tả API, không tự coi API mẫu hiện có là API nghiệp vụ của US.

TV1 chốt phạm vi và các quyết định chung với TV2. TV2 dùng bản đã thống nhất để đặc tả Use Case, ma trận quyền và sơ đồ; TV5 đối chiếu tiêu chí chấp nhận. Chỉ đánh dấu T01.1 hoàn thành khi nhóm xác nhận phạm vi, không chỉ khi tài liệu được đưa lên GitLab.

## Căn cứ

- [Đề bài quản trị kinh doanh](QTKD_DATH.pdf): mục 2, 4.7, 4.10 và quy tắc APR-01 ở mục 5.4.
- [Kế hoạch nhóm](QTKD_DATH.xlsm): sheet `Phân công` và `Công việc`, các task T01.1, T01.2, T01.3, T02, T03.1 cùng nhóm triển khai Sprint 2.
- Mã nguồn hiện tại: `src/HTTTHD.Api/Program.cs`, `Data/AppDbContext.cs` và migrations mới chứa luồng hội thoại mẫu, chưa có mô hình tài khoản/vai trò/quyền.

## Ghi chú WS2 đã xác nhận (tham chiếu cho phân quyền)

Nguồn: ảnh ghi chú WS2 do nhóm cung cấp và các điểm được xác nhận ngày 28/10/2026. BTT là bảng thanh toán. Đây là bối cảnh của các phân hệ hợp đồng, sản lượng và thanh toán; T01.1 chỉ ghi nhận những ràng buộc cần được xét khi đặc tả quyền ở T02.

- Chỉ người phụ trách được tạo BTT. Quyền chức năng cần được kiểm tra cùng việc người đó có phụ trách hồ sơ tương ứng hay không.
- Một hợp đồng có thể có nhiều kỳ thanh toán; khi tạo hợp đồng cho phép chọn số kỳ.
- Sản lượng phải được đối soát và chốt trước khi dùng để lập BTT.
- Áp dụng VAT 10% và làm tròn 2 số. Ghi chú chưa chỉ rõ đại lượng/khâu làm tròn; đặc tả thanh toán cần xác định điều này.
- Bộ phận Khai thác thực hiện bước gửi duyệt đối soát.
- Luồng prototype: từ Hợp đồng, liệt kê các hợp đồng đến kỳ thanh toán; chọn hợp đồng để vào BTT. BTT liệt kê chi tiết và chỉ ra sản lượng nào cần rà soát.
- Phần demo tập trung vào một US; ghi chú chưa chỉ rõ US được chọn.

T02 cần thể hiện quyền tạo BTT và quyền gửi duyệt đối soát cùng điều kiện người phụ trách/bộ phận Khai thác. Việc tính tiền, chốt sản lượng và triển khai giao diện BTT thuộc các phần việc ngoài US.
