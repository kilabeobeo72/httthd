# Quy tắc chung và tiêu chí nghiệm thu US (T01.3)

**Công việc:** T01.3 — Quản lý người dùng và phân quyền
**Trạng thái:** Bản rà soát để TV1, TV2 và TV5 chốt; các quyết định ở cuối tài liệu chưa được coi là đã xác nhận.
**Phạm vi:** Tài khoản, xác thực, vai trò, quyền chức năng và nhật ký thuộc US. Quy tắc của hồ sơ logistics chỉ được dùng để xác định ranh giới phân quyền.

## Căn cứ và phụ thuộc

- Đề bài `QTKD_DATH.pdf`: mục 2, 4.7, 4.10 và APR-01 ở mục 5.4.
- Kế hoạch `QTKD_DATH.xlsm`, sheet `Công việc` và `Phân công`: T01.3 do TV1 phụ trách, TV2/TV5 phối hợp; đầu vào là T01.1, T01.2 và T02.
- Phạm vi T01.1: `us-scope.md` tại commit `181d226` (MR !1 đã merge vào `main`).
- Use Case T01.2: `use-cases.md` tại commit `e607360`; bản sửa đang rà soát ở MR !4 (`f66c2fe`).
- Ma trận T02: `role-permission-matrix.md` tại commit `bd14fb8`; bản sửa đang rà soát ở MR !3 (`b84da82`).

T01.1 đã có trên `main`. T01.2 và T02 vẫn đang được rà soát ở MR !4/!3; các tiêu chí phụ thuộc cần được đối chiếu lại sau khi hai MR đó được chấp nhận.

Quyết định mới cho T01.3 giới hạn **quản lý tài khoản** của Admin ở xem danh sách, tạo, reset mật khẩu, khóa và mở khóa tài khoản thường; không sửa thông tin tài khoản. T01.1 đã được merge qua MR !1; sheet `Công việc` và các Issue triển khai còn gộp sửa với khóa/mở tài khoản, cần đối chiếu lại trước khi chốt kế hoạch.

## Quy tắc đã xác nhận từ T01.1 và đề bài

| Mã | Quy tắc | Nguồn |
| --- | --- | --- |
| `US-ACC-01` | Tài khoản mới có tên đăng nhập, email hợp lệ, họ tên, CCCD, số điện thoại và mật khẩu. Tên đăng nhập không chứa `@` để phân biệt với email khi đăng nhập; email hợp lệ không bị giới hạn ở `@gmail.com`; mật khẩu không lưu dạng rõ. | T01.1, mục “Thông tin cần quản lý” và quyết định người dùng ngày 10/11/2026 về định danh đăng nhập |
| `US-ACC-02` | Trong phân hệ quản lý tài khoản, Admin được xem danh sách, tạo, reset mật khẩu, khóa và mở khóa tài khoản thường. Không có thao tác sửa thông tin tài khoản qua US. | Quyết định người dùng xác nhận cho T01.3; T01.1 được đồng bộ ở MR !1 |
| `US-ACC-03` | Khi tạo tài khoản, tên đăng nhập, email, CCCD và số điện thoại phải duy nhất. Không đặt quy tắc “mật khẩu duy nhất giữa các tài khoản”; mật khẩu chỉ được kiểm tra theo chính sách độ mạnh khi cấp/đổi/reset. | Quyết định người dùng về CCCD/số điện thoại duy nhất; định danh đăng nhập không được mơ hồ |
| `US-AUTH-01` | Người dùng đăng nhập bằng tên đăng nhập **hoặc** email và mật khẩu. Giá trị có `@` chỉ được tra theo email; giá trị không có `@` chỉ được tra theo tên đăng nhập. Sai thông tin hoặc tài khoản bị khóa không được đăng nhập thành công. | T01.1, mục “Quyết định đã xác nhận” và quyết định người dùng ngày 10/11/2026 |
| `US-AUTH-02` | API cần xác thực từ chối người chưa đăng nhập; API cần quyền từ chối người đã đăng nhập nhưng thiếu quyền. Tài khoản đang khóa không được tiếp tục sử dụng API được bảo vệ. | T01.1, mục “Quy tắc nền” |
| `US-AUTH-03` | Ô “Ghi nhớ phiên làm việc” trên màn hình đăng nhập là lựa chọn tự nguyện, mặc định bỏ chọn. Khi chọn và đăng nhập thành công vào phiên thường, người dùng vẫn đăng nhập sau khi đóng rồi mở lại trình duyệt, tối đa 7 ngày liên tiếp tính từ thời điểm đăng nhập; hoạt động trong phiên không gia hạn mốc này. Khi bỏ chọn, lần mở trình duyệt mới không tự khôi phục đăng nhập và phiên server hết hạn sau tối đa 8 giờ từ lúc đăng nhập, không gia hạn theo hoạt động. Mọi phiên, kể cả phiên được ghi nhớ, hết hiệu lực khi đổi/reset mật khẩu hoặc khóa tài khoản; đăng xuất kết thúc phiên hiện tại. Phiên hạn chế để bắt buộc đổi mật khẩu không được ghi nhớ. Không lưu mật khẩu để thực hiện tính năng này. | Quyết định người dùng ngày 10/11/2026 cho ô trên Figma T04.4 và thời hạn phiên thường không ghi nhớ; UC-01/02/03 và `US-PWD-02` |
| `US-PWD-01` | Người dùng đã đăng nhập được tự đổi mật khẩu; Admin được đặt lại mật khẩu cho người dùng. US không có luồng tự khôi phục qua email. | T01.1, mục “Phạm vi” và “Quyết định đã xác nhận” |
| `US-PWD-02` | Sau khi đổi hoặc Admin reset mật khẩu, tất cả phiên xác thực đã cấp trước đó cho tài khoản bị thu hồi; người dùng cần đăng nhập lại bằng mật khẩu mới. | Quyết định người dùng xác nhận cho T01.3 |
| `US-PWD-03` | Tài khoản thường mới được cấp hoặc vừa được Admin reset phải đổi mật khẩu ở lần đăng nhập tiếp theo trước khi sử dụng các chức năng khác. Reset đồng thời chuyển tài khoản thường đang `Locked` sang `Active`; tài khoản đang `Active` giữ nguyên trạng thái. | Quyết định người dùng xác nhận cho T01.3 và quyết định reset đồng thời mở khóa ngày 30/10/2026 |
| `US-PWD-04` | Khi tạo/reset tài khoản thường, Admin tự đặt mật khẩu tạm và bàn giao cho người dùng; không có luồng tự gửi email khôi phục. Không ghi mật khẩu tạm dưới dạng rõ vào DB, audit hoặc dữ liệu trả về ngoài bước bàn giao cần thiết. | Quyết định người dùng xác nhận cho T01.3; T01.1 loại luồng email tự khôi phục |
| `US-PWD-05` | Mật khẩu khi cấp mới, Admin reset hoặc người dùng tự đổi phải có ít nhất 8 ký tự, gồm chữ hoa, chữ thường và chữ số. | Quyết định người dùng xác nhận cho T01.3 |
| `US-ADMIN-01` | Tài khoản Admin ban đầu được đưa trực tiếp vào DB với mật khẩu băm và các trường bắt buộc. US không cung cấp chức năng tạo, sửa, khóa, reset mật khẩu hoặc gán/gỡ vai trò `ADMIN` cho các tài khoản Admin khác; Admin ban đầu vẫn được tự đổi mật khẩu của mình. | Quyết định người dùng xác nhận cho T01.3; T01.1 yêu cầu có Admin ban đầu và không lưu mật khẩu dạng rõ |
| `US-ROLE-01` | Vai trò ban đầu gồm Admin, Kinh doanh, Khai thác, Kế toán, Pháp chế và Ban Giám đốc. Một tài khoản có thể có nhiều vai trò. US hỗ trợ xem, tạo, sửa vai trò; gán/gỡ vai trò không phải `ADMIN` cho tài khoản thường và cấp/thu hồi quyền theo vai trò. | T01.1, mục “Chức năng nằm trong phạm vi”; giới hạn Admin theo quyết định T01.3 |
| `US-ROLE-02` | Quyền chức năng có hiệu lực của tài khoản nhiều vai trò là hợp của quyền thuộc các vai trò đó; trạng thái khóa vẫn phủ quyết toàn bộ quyền. | Quyết định người dùng chấp nhận đề xuất D-06/T02 |
| `US-PERM-01` | Khóa/mở khóa tài khoản, gán/gỡ vai trò và cấp/thu hồi quyền có hiệu lực ngay, kể cả với phiên đang hoạt động. Request sau khi khóa bị từ chối; mở khóa cho phép đăng nhập mới nhưng không khôi phục phiên đã vô hiệu hóa. Kiểm tra quyền trên request tiếp theo dùng trạng thái tài khoản và tập quyền hiện hành. | T01.1, mục “Quyết định đã xác nhận” |
| `US-PERM-02` | Quyền chức năng không tự cấp quyền xử lý một hồ sơ cụ thể. Người approve/reject/request revision còn phải là người được giao ở bước hiện tại; không được duyệt nhảy bước hoặc duyệt lại bước đã hoàn thành. | T01.1 và APR-01/APR-02 của đề bài |
| `US-VIEW-01` | Admin được xem hồ sơ của từng phân hệ. Nhân sự nghiệp vụ chỉ được xem hồ sơ mình phụ trách hoặc được giao xử lý; danh sách và chi tiết đều phải áp dụng điều kiện này. | Quyết định người dùng xác nhận cho T01.3; trường phân công cụ thể do phân hệ sở hữu hồ sơ chốt |
| `US-AUDIT-01` | Tạo/reset/khóa/mở khóa tài khoản và thay đổi quan trọng với vai trò, quyền, gán vai trò phải truy vết được người thực hiện, thời điểm, đối tượng và nội dung trước/sau phù hợp. | T01.1, mục “Nhật ký”; đề bài mục 4.10; phạm vi tài khoản theo quyết định T01.3 |

Quyền xem/sửa hồ sơ khách hàng, hợp đồng, bảng giá, sản lượng, BTT, phê duyệt và ký điện tử trong T02 là dữ liệu phân quyền tham chiếu. US không triển khai nghiệp vụ của các phân hệ này. Phạm vi API ngoài US phải dùng xác thực ở đợt đầu vẫn là quyết định mở của T01.1.

## Tiêu chí nghiệm thu chức năng

Các ca dưới đây dùng dữ liệu mẫu có ít nhất một Admin hoạt động, hai tài khoản nội bộ, một tài khoản bị khóa và hai vai trò có tập quyền khác nhau. `401` là chưa có phiên xác thực hợp lệ; `403` là đã xác thực nhưng không có quyền chức năng. Hợp đồng lỗi cụ thể được T03.3 thống nhất.

| Mã | Điều kiện / thao tác | Kết quả cần quan sát | Quy tắc |
| --- | --- | --- | --- |
| `AC-01` | Tài khoản hoạt động nhập đúng tên đăng nhập và mật khẩu. | Đăng nhập thành công; xác định đúng tài khoản hiện hành. | `US-AUTH-01` |
| `AC-02` | Cùng tài khoản nhập đúng email và mật khẩu. | Kết quả xác thực và định danh giống `AC-01`. Email domain doanh nghiệp hợp lệ và Gmail đều được chấp nhận. | `US-ACC-01`, `US-AUTH-01` |
| `AC-03` | Nhập sai tên đăng nhập/email hoặc sai mật khẩu. | Không tạo phiên; trả lỗi xác thực, không tiết lộ thành phần nào sai. | `US-AUTH-01` |
| `AC-04` | Nhập đúng thông tin của tài khoản bị khóa. | Không tạo phiên; tài khoản không vào được chức năng được bảo vệ. | `US-AUTH-01`, `US-AUTH-02` |
| `AC-05` | Gọi trực tiếp API cần xác thực khi chưa đăng nhập hoặc phiên không hợp lệ. | Bị từ chối (`401`); không tạo thay đổi dữ liệu. | `US-AUTH-02` |
| `AC-06` | Tài khoản đã đăng nhập gọi API có quyền mà tài khoản thiếu. | Bị từ chối (`403`); không tạo thay đổi dữ liệu. | `US-AUTH-02` |
| `AC-07` | Admin tạo tài khoản thiếu trường bắt buộc, tên đăng nhập chứa `@`, nhập email sai định dạng, mật khẩu không đạt chuẩn hoặc trùng tên đăng nhập/email/CCCD/số điện thoại. | Không lưu tài khoản; chỉ rõ trường cần sửa. Email hợp lệ ngoài `@gmail.com` không bị từ chối vì domain. | `US-ACC-01`, `US-ACC-03`, `US-PWD-05` |
| `AC-08` | Người dùng không có quyền gọi API tạo/reset/khóa/mở khóa tài khoản; Admin thực hiện cùng thao tác hợp lệ với tài khoản thường. | Yêu cầu thiếu quyền bị từ chối; các thao tác của Admin thành công và có audit. | `US-ACC-02`, `US-AUTH-02`, `US-AUDIT-01` |
| `AC-09` | Người dùng đã đăng nhập đổi mật khẩu với mật khẩu hiện tại đúng; sau đó thử phiên cũ, mật khẩu cũ và mới. | Mọi phiên cũ bị từ chối; mật khẩu mới dùng được, mật khẩu cũ không dùng được; không lộ mật khẩu trong dữ liệu trả về hoặc audit. | `US-PWD-01`, `US-PWD-02` |
| `AC-10` | Admin reset mật khẩu tài khoản thường đang `Locked` hoặc `Active`, tự đặt và bàn giao mật khẩu tạm; người dùng thử phiên cũ và đăng nhập bằng thông tin mới. Kiểm tra cả trường hợp xử lý reset bị lỗi. | Reset thành công đưa tài khoản về `Active` (nếu trước đó `Locked`); mật khẩu tạm đạt chuẩn; mọi phiên cũ bị từ chối; mật khẩu cũ không còn xác thực được; lần đăng nhập bằng mật khẩu tạm chỉ vào luồng đổi mật khẩu; không phát sinh email khôi phục tự động. Audit reset ghi trạng thái trước/sau, không chứa bí mật. Reset lỗi không để lại thay đổi từng phần ở mật khẩu, cờ, trạng thái, phiên hoặc audit. | `US-PWD-01`–`US-PWD-05`, `US-AUDIT-01` |
| `AC-11` | Admin nhập lý do và khóa tài khoản thường đang có phiên; người dùng gửi request tiếp theo, rồi Admin mở khóa và người dùng đăng nhập lại. | Sau khi khóa, request bị từ chối ngay; sau khi mở khóa, đăng nhập mới bằng thông tin hợp lệ thành công nhưng phiên cũ không được khôi phục; cả hai thao tác có audit, bản ghi khóa có lý do. | `US-ACC-02`, `US-PERM-01`, `US-AUDIT-01` |
| `AC-12` | Admin xem, tạo và sửa vai trò; người thiếu quyền thực hiện các thao tác tương tự. | Admin thấy thông tin vai trò đã lưu; người thiếu quyền bị từ chối. Thay đổi được ghi audit. | `US-ROLE-01`, `US-AUDIT-01` |
| `AC-13` | Gán hai vai trò không phải `ADMIN` có quyền khác nhau cho cùng tài khoản thường, sau đó gỡ một vai trò. | Trước khi gỡ tài khoản có hợp các quyền được gán; request tiếp theo sau khi gỡ không còn quyền chỉ đến từ vai trò đã gỡ. | `US-ROLE-01`, `US-ROLE-02`, `US-PERM-01` |
| `AC-14` | Admin cấp rồi thu hồi một quyền của vai trò khi người giữ vai trò đang đăng nhập. | Request kế tiếp của người đó được phép sau khi cấp và bị từ chối sau khi thu hồi; không cần chờ phiên hết hạn. | `US-PERM-01` |
| `AC-15` | Người có quyền chức năng phê duyệt nhưng không phải assignee bước hiện tại gửi approve/reject/request revision. | Bị từ chối; hồ sơ và bước duyệt không đổi. Người được giao đúng bước mới có thể tiếp tục theo quy tắc workflow. | `US-PERM-02` |
| `AC-16` | Thực hiện tạo/reset/khóa/mở khóa tài khoản thường, tạo/sửa vai trò, gán/gỡ vai trò, cấp/thu hồi quyền. | Tra cứu được người thao tác, thời điểm, đối tượng và thay đổi tương ứng; bản ghi lịch sử không bị mất khi dữ liệu hiện tại thay đổi. | `US-AUDIT-01` |
| `AC-17` | Tra cứu audit của thao tác đổi/đặt lại mật khẩu. | Không có mật khẩu cũ/mới, mật khẩu tạm, hash hay token trong nội dung trước/sau hoặc dữ liệu trả về. | Đề xuất bảo mật từ MR !4 |
| `AC-18` | Khởi tạo DB từ dữ liệu ban đầu, đăng nhập bằng tài khoản Admin đó; thử tạo/quản lý Admin khác hoặc gán vai trò `ADMIN` qua chức năng US. | Admin ban đầu tồn tại với mật khẩu băm và đăng nhập được; các thao tác quản lý Admin khác không được cung cấp hoặc bị từ chối. Admin ban đầu tự đổi mật khẩu được. | `US-ADMIN-01` |
| `AC-19` | Tạo tài khoản thường mới và đăng nhập lần đầu bằng mật khẩu được cấp. | Chỉ được vào luồng đổi mật khẩu; sau khi đổi thành công và đăng nhập lại mới sử dụng được chức năng khác. | `US-PWD-03`, `US-PWD-02` |
| `AC-20` | Gọi API danh sách/chi tiết hồ sơ của một phân hệ bằng Admin, nhân sự được giao xử lý và người không phụ trách. | Admin xem được hồ sơ; nhân sự phụ trách chỉ thấy hồ sơ được giao; người không phụ trách không xem được chi tiết và không thấy hồ sơ đó trong danh sách. | `US-VIEW-01` |
| `AC-21` | Tạo/reset tài khoản hoặc tự đổi mật khẩu với chuỗi dưới 8 ký tự, thiếu chữ hoa, thiếu chữ thường hoặc thiếu chữ số. | Từng trường hợp bị từ chối; mật khẩu hiện hành, cờ bắt buộc đổi, trạng thái tài khoản và phiên hợp lệ không bị thay đổi bởi yêu cầu thất bại. | `US-PWD-05` |
| `AC-22` | Admin tìm thao tác sửa thông tin tài khoản trong UI/API của US. | UI không cung cấp thao tác; yêu cầu trực tiếp tương ứng không được xử lý và thông tin tài khoản giữ nguyên. | `US-ACC-02` |
| `AC-23` | Để trống ô ghi nhớ, đăng nhập thành công; đóng rồi mở lại trình duyệt và truy cập trang cần xác thực. Giữ trình duyệt mở và thử ở trước/sau mốc 8 giờ từ lúc đăng nhập. | Không tự khôi phục sau khi đóng/mở; khi còn mở, phiên hợp lệ trước mốc 8 giờ và hết hạn từ mốc đó. | `US-AUTH-03` |
| `AC-24` | Chọn ô ghi nhớ, đăng nhập thành công vào phiên thường; đóng rồi mở lại trình duyệt trước mốc 7 ngày và thử lại sau mốc 7 ngày tính từ lần đăng nhập. | Trước mốc được tiếp tục phiên hợp lệ; từ mốc 7 ngày yêu cầu xác thực lại, dù trước đó vẫn hoạt động. | `US-AUTH-03`, `US-AUTH-02` |
| `AC-25` | Đăng nhập có ghi nhớ rồi lần lượt đăng xuất, đổi/reset mật khẩu hoặc bị khóa; thử dùng phiên cũ. Sau mở khóa thử lại phiên cũ. | Phiên bị thu hồi bị từ chối ở request tiếp theo; mở khóa không khôi phục phiên cũ. Đăng xuất chỉ kết thúc phiên hiện tại, còn đổi/reset/khóa thu hồi mọi phiên của tài khoản. | `US-AUTH-03`, `US-PWD-02`, `US-PERM-01` |
| `AC-26` | Chọn ô ghi nhớ rồi đăng nhập bằng mật khẩu tạm của tài khoản bắt buộc đổi mật khẩu. | Chỉ có phiên hạn chế để đổi mật khẩu; đóng/mở trình duyệt không tự khôi phục phiên hạn chế. Sau đổi mật khẩu phải đăng nhập lại và tự chọn ghi nhớ nếu muốn. | `US-AUTH-03`, `US-PWD-03` |

`AC-15` là tiêu chí tích hợp với workflow; US chỉ cung cấp điều kiện quyền chức năng. Test của workflow phải xác nhận thêm assignee và trạng thái bước theo APR-01/APR-02, không dùng vai trò làm điều kiện duy nhất.

## Quyết định chuyển sang phân hệ tương ứng

| Mã | Điểm cần chốt | Nơi chốt |
| --- | --- | --- |
| `D-04` | Người phụ trách tạo BTT có bắt buộc thuộc Kế toán không; ai được gửi ký điện tử. Quyền xem của Admin và nhân sự phụ trách đã được xác nhận ở `US-VIEW-01`. | Hợp đồng API và kiểm thử của phân hệ thanh toán/ký điện tử; T02 giữ ô quyền thao tác ở trạng thái đề xuất. |
| `D-05` | Những API ngoài US cần xác thực ở đợt đầu. | Hợp đồng API từng phân hệ ở T03.3; API hội thoại/AI hiện tại chỉ là luồng mẫu kỹ thuật. |

Các quy tắc và tiêu chí US ở trên đã có quyết định nghiệp vụ để TV2/TV5 rà soát và dùng cho schema, hợp đồng API và kiểm thử. `D-04`/`D-05` không chặn các tiêu chí thuộc US. Chỉ đánh dấu T01.3 hoàn thành khi MR được merge và kết quả bàn giao được người rà soát xác nhận.
