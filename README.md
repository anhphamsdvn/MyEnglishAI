# MyEnglishAI

Ứng dụng tự học tiếng Anh cá nhân: giao tiếp hằng ngày, tiếng Anh công sở và phỏng vấn IT Manager. Từ vựng và tiến độ học lưu trong database SQLite trên máy. Mặc định ứng dụng không gọi Claude API và không tốn phí.

## Chạy ứng dụng

```powershell
powershell -ExecutionPolicy Bypass -File .\run.ps1
```

Mở http://localhost:5076. Nhấn `Ctrl+C` để dừng. Script dùng .NET 10 SDK trong `.dotnet/`, và tự cài vào đó nếu máy chưa có.

## Chức năng

| Trang | Nội dung | Cần AI |
|---|---|---|
| Tổng quan | Chuỗi ngày học, từ cần học hôm nay, tiến độ theo chủ đề | Không |
| Ôn tập | Flashcard lặp lại ngắt quãng, tối đa 10 từ mới mỗi ngày | Không |
| Từ vựng | IPA Mỹ, nghĩa, gợi ý phát âm, collocation, ví dụ, nghe phát âm | Không |
| Bảng chữ cái | Tên và âm của 26 chữ cái, công cụ đánh vần tên/email từng chữ | Không |
| Đánh vần | 36 quy tắc ghép âm, tách từ thành từng âm, bài nghe và viết | Không |
| Nhóm từ | 16 họ từ, từ đồng nghĩa/trái nghĩa, thêm từ vào ôn tập | Không |
| Gốc từ | 15 tiền tố, gốc từ và hậu tố (inter-, port, -ship...), suy ra nghĩa của nhiều từ | Không |
| Crazy English | 25 bài đọc to theo 4 vòng (chậm, tự nhiên, nhanh, một hơi), 10 đoạn văn học thuộc, phản xạ Việt - Anh, câu tự thêm, ghi âm nghe lại, tiến độ từng bài | Không |
| Kiểm tra | Chọn nghĩa, chọn từ, gõ từ | Không |
| Hội thoại AI | 9 tình huống nhập vai, góp ý từng câu | Có, mặc định tắt |
| Luyện viết AI | Chấm điểm, sửa lỗi, giải thích bằng tiếng Việt | Có, mặc định tắt |

Phát âm dùng giọng đọc `en-US` của trình duyệt. Microsoft Edge thường có giọng tự nhiên nhất. Bản ghi âm ở trang Crazy English chỉ nằm trong trình duyệt, không được lưu hay gửi đi.

## Thêm từ vựng

Có sẵn 90 từ. Thêm từ ở trang Từ vựng bằng một trong hai cách:

- **Tự nhập** từng từ.
- **Nhập file CSV:** tải file mẫu trên trang, điền bằng Excel, lưu dạng "CSV UTF-8" rồi chọn file. Cột `topic` nhận `daily`, `office` hoặc `interview`; các collocation cách nhau bằng dấu `|`. Từ đã có được bỏ qua, dòng lỗi được liệt kê để sửa.

## Bật tính năng AI (không bắt buộc)

AI mặc định tắt. Để dùng, đổi `Claude:Enabled` thành `true` trong `src/MyEnglishAI.Web/appsettings.json`, chọn một trong hai cách đăng nhập dưới đây, rồi khởi động lại ứng dụng:

1. Đăng nhập bằng [ant CLI](https://platform.claude.com/docs/en/cli-sdks-libraries/cli/quickstart): `ant auth login`
2. Tạo API key trong Claude Console và lưu vào biến môi trường của Windows:

```powershell
$key = Read-Host "API key"
[Environment]::SetEnvironmentVariable("ANTHROPIC_API_KEY", $key, "User")
```

Mở cửa sổ PowerShell mới để biến có hiệu lực. Không ghi key vào `appsettings.json` hay commit key vào git. Trình duyệt không bao giờ nhận được key.

Mỗi lần dùng AI đều tính phí vào tài khoản Claude Console. Model mặc định là `claude-opus-5-6`; đổi ở mục `Claude:Model` trong `src/MyEnglishAI.Web/appsettings.json`. Bài viết và hội thoại được gửi tới Claude API, vì vậy đừng nhập thông tin mật của công ty.

## Dữ liệu

Database SQLite nằm ở `%LOCALAPPDATA%\MyEnglishAI\myenglish.db`. Dừng ứng dụng rồi sao chép file này để sao lưu. Đổi vị trí bằng `ConnectionStrings:Default`.

Ứng dụng dành cho một người dùng trên máy cá nhân và không có đăng nhập. Đừng mở nó ra mạng ngoài.

## Phát triển

Kiến trúc và database: [docs/architecture.md](docs/architecture.md).

```powershell
$env:DOTNET_ROOT = "$PWD\.dotnet"; $env:PATH = "$PWD\.dotnet;$env:PATH"
dotnet test
dotnet tool restore
dotnet ef migrations add TenMigration -p src/MyEnglishAI.Infrastructure -s src/MyEnglishAI.Infrastructure -o Persistence/Migrations
```

Migration được áp dụng tự động khi ứng dụng khởi động.
