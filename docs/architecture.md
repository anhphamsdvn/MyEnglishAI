# Kiến trúc

```
Web (ASP.NET Core MVC) ──> Application ──> Domain
        └─> Infrastructure ──> Application
```

| Project | Trách nhiệm |
|---|---|
| `MyEnglishAI.Domain` | Entity và thuật toán ôn tập (`ReviewCard`). Không phụ thuộc project nào. |
| `MyEnglishAI.Application` | Nghiệp vụ, kiểm tra dữ liệu nhập, interface cho database và AI. |
| `MyEnglishAI.Infrastructure` | EF Core/SQLite, dữ liệu mẫu, Claude API (`ClaudeEnglishCoach`). |
| `MyEnglishAI.Web` | Controller, View Razor và view model. Controller chỉ gọi service của Application. |
| `MyEnglishAI.Tests` | Unit test và test service với SQLite trong bộ nhớ. |

## Database

| Bảng | Nội dung |
|---|---|
| `VocabularyItems` | Từ vựng; `NormalizedWord` là duy nhất; collocation và ví dụ lưu dạng JSON |
| `ReviewCards` | Trạng thái ôn tập, 1-1 với từ vựng |
| `StudyLogs` | Nhật ký học, nguồn tính chuỗi ngày và tỉ lệ đúng; giữ lại khi xóa từ |
| `WritingSubmissions` | Bài viết, điểm và các lỗi (JSON) |
| `ConversationSessions`, `ConversationMessages` | Hội thoại và góp ý |
| `AlphabetLetters` | 26 chữ cái: tên chữ, các âm và từ mẫu (JSON) |
| `SpellingPatterns` | Quy tắc đánh vần; mỗi từ lưu cụm chữ và âm tương ứng (JSON) |
| `WordFamilies` | Họ từ và từ liên quan (JSON) |
| `WordParts` | Tiền tố, gốc từ, hậu tố và các từ suy ra được (JSON) |
| `SpeakingDrills` | Bài đọc to và đoạn văn học thuộc; từ cần nhấn nằm giữa hai dấu `*` (JSON); số lần đã luyện. Một dòng `Kind = Custom` chứa câu của người học |
| `SeedBatches` | Các bộ từ và bài học có sẵn đã nạp, để từ đã xóa không xuất hiện lại |

## Quyết định chính

- **AI mặc định tắt** (`Claude:Enabled = false`). Khi tắt, giao diện ẩn các chức năng AI và `ClaudeEnglishCoach` từ chối trước khi tạo kết nối.
- **Bộ từ có sẵn** là file JSON nhúng trong Infrastructure, mỗi file nạp vào database một lần. Muốn thêm bộ mới, tạo file mới và khai báo trong `DatabaseInitializer`; đừng sửa file đã phát hành.
- **Bài phát âm** (`pronunciation.json`, `word-parts-and-drills.json`, `speaking-drills-2.json`) chỉ đọc, trừ tiến độ và các câu người học tự thêm. Thêm một từ trong nhóm từ hoặc gốc từ sẽ sao chép nó sang `VocabularyItems` qua `VocabularyService`, nên nó được ôn tập như từ tự nhập.
- **Lặp lại ngắt quãng:** biến thể SM-2. Khoảng cách bắt đầu 1 rồi 3 ngày, sau đó nhân với hệ số dễ; tối đa 365 ngày. "Quên" đưa từ về đầu và ôn lại trong ngày.
- **MVC, không dùng Blazor.** Mọi POST có antiforgery token và chuyển hướng sau khi lưu. Lỗi nhập liệu do `UserErrorFilter` hiển thị.
- **Session** (trong bộ nhớ) chỉ giữ bài kiểm tra đang làm và thứ tự các từ vừa quên; kết quả học luôn ghi vào database.
- **`IDbContextFactory`:** mỗi thao tác dùng một `DbContext` ngắn hạn riêng.
- **AI trả JSON theo schema** (structured outputs). Từ do AI soạn phải được người học xem lại và qua kiểm tra dữ liệu trước khi lưu.
- **AI lỗi thì không lưu gì**, nên có thể gửi lại an toàn.
- **Fallback:** nếu bộ lọc an toàn của model từ chối, API có thể tự chuyển sang model dự phòng.
