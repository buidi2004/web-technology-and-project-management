# UI M2 2.0 — Tailwind/Radix, DTHU-compatible

Tailwind CSS và Vite plugin 4.3.5, radix-ui 1.8.1, Lucide 1.72.0. React 19.2.0, Router 7.18.7, TypeScript 5.9.3, Vite 7.3.8 tương thích. Source UI không clone repository nhóm; đây là token bridge và feature M2 để host ghép vào bộ UI chung.

tokens.css dùng tên semantic của DTHU: primary #00568c, foreground #16202b, sidebar #003a61, muted-foreground #586573, border #d7dee6. Legacy --text/--line/--error là aliases. Tailwind @theme ánh xạ semantic colors; components dùng utility classes/data-slot. dthu.css chỉ điều chỉnh shell và vị trí Radix portal; local feature CSS giữ bố cục hồ sơ/CV. Host có thể cung cấp token/component tương đương thay wrapper, không import thêm UI kit cạnh tranh.

| Phần | Yêu cầu |
| --- | --- |
| ProfilePage | Form/readonly identity, skills/preferences, dirty/saving/stale/error/success; checklist focus đúng trường |
| CvsPage | Quota/filter/page/upload/default/archive/delete, usage status, private preview/download |
| CvPicker | Controlled, active-only, retry/empty/disabled, preview không thay selection |
| Radix Modal | Focus trap, accessible Title, Escape/backdrop bị chặn khi busy, restore focus bất đồng bộ, nested preview chỉ đóng lớp trên |
| Shell | Sidebar mobile inert/focus isolation/Escape/resize; skip link và native form semantics |
| PDF | Fetch auth/no-store, Blob URL, abort/revoke, download fallback; không static URL/token query |

Kiểm tại 360/768/1366px, keyboard/tab/focus, labels, loading/error/empty/disabled. Ảnh ui-* dùng HTTP fixture; live-m2-* dùng API/SQL Server thật. Native PDF plugin được kiểm bằng ảnh, test DOM kiểm file bytes/blob/lifecycle. Không dùng checklist completion để chặn apply; profileComplete vẫn theo nghiệp vụ. Module links chưa có trong standalone là mục chưa khả dụng; host nhóm gắn route thật.

## UI 2.2

Thông báo nháp tách khỏi toast lưu API; nháp pending yêu cầu khôi phục/bỏ trước khi sửa tiếp. Preview dùng dialog DTHU 780px tối đa, cuộn trong modal trên mobile, focus/Escape theo Radix. Tên CV riêng có tên tệp gốc kèm theo; ghi chú riêng tối đa hai dòng ở card và đọc/sửa đầy đủ trong dialog. CvPicker có nhãn riêng nhưng callback giữ CvRef gốc.
