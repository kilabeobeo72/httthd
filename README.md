# HTTTHD

Bộ khung dự án Web API trung tính, dùng .NET 10/C#, PostgreSQL và AI Agent. `HTTTHD` chỉ là tên thư mục; mô hình hội thoại là luồng mẫu để kiểm tra hệ thống từ đầu đến cuối.

## Cấu trúc

- `src/backend/HTTTHD.Api`: API .NET, dịch vụ hội thoại mẫu, client AI và EF Core. Khung `Identity/` dành cho US quản lý người dùng và phân quyền.
- `src/frontend`: khung giao diện cho đăng nhập, người dùng, vai trò và phân quyền; chưa chọn framework.
- `tests/backend/HTTTHD.Tests`: kiểm thử backend. `tests/frontend` là chỗ dành cho kiểm thử giao diện khi khởi tạo frontend.
- `docs/uml`: use case, class diagram, sequence diagram bằng PlantUML.
- `docs/ui`: nguyên tắc UI và prototype trong Figma.
- `.gitlab-ci.yml`: pipeline build và test trên GitLab.

## Chạy nhanh

Yêu cầu: .NET SDK 10 và Docker. Từ thư mục gốc:

```powershell
docker compose up -d db
dotnet run --project src/backend/HTTTHD.Api --launch-profile http
```

API chạy tại `http://localhost:5000`. Migration PostgreSQL được áp dụng khi ứng dụng khởi động. Để chạy cả API trong Docker: `docker compose up --build` và dùng `http://localhost:5080`.

### Cấu hình AI Agent

Đặt các biến môi trường `Agent__ApiKey`, `Agent__Model` và tùy chọn `Agent__BaseUrl` cho ứng dụng .NET. Với Docker Compose, sao chép `.env.example` thành `.env` rồi điền `AGENT_API_KEY`, `AGENT_MODEL`, `AGENT_BASE_URL`. Không đưa `.env` hoặc khóa API vào Git.

Agent gọi giao diện `POST /chat/completions` tương thích OpenAI. Nếu chưa cấu hình khóa hoặc model, API trả HTTP 503 để báo rõ Agent chưa sẵn sàng.

### Thử API

```powershell
Invoke-RestMethod http://localhost:5000/health
$result = Invoke-RestMethod http://localhost:5000/api/agent/chat -Method Post -ContentType 'application/json' -Body '{"message":"Xin chào"}'
$result
Invoke-RestMethod "http://localhost:5000/api/conversations/$($result.conversationId)"
```

Gửi `conversationId` cùng `message` ở lần gọi tiếp theo để dùng lịch sử cũ. Nội dung tin nhắn tối đa 4000 ký tự. Trong môi trường Development, OpenAPI JSON tại `/openapi/v1.json`.

## Kiểm thử và GitLab

```powershell
dotnet test HTTTHD.slnx
dotnet build HTTTHD.slnx
```

Repository Git đã được khởi tạo trong thư mục này. Tạo project trên GitLab, thêm remote rồi push khi bạn có URL:

```powershell
git remote add origin <gitlab-project-url>
git push -u origin main
```

CI chạy restore, build và test. Chưa có bước deploy vì chưa có môi trường đích.

## Phát triển tiếp

Thay mô hình hội thoại mẫu bằng thực thể nghiệp vụ khi phạm vi sản phẩm được chốt. Thêm xác thực/phân quyền, quản lý secret, giới hạn truy cập API và quan sát hệ thống trước khi triển khai thật. Thiết kế màn hình theo [nguyên tắc Figma](docs/ui/figma-guidelines.md).
