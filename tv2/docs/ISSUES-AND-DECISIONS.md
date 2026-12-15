# Issues, quyết định và việc chờ phối hợp

Cập nhật hiện hành 13/12/2026: M2 2.0 dùng SQL Server/EF 10.0.16, FluentValidation, Scalar, Radix/Tailwind và coverlet theo yêu cầu người dùng. Các mục MySQL/FIX-02/FIX-07 bên dưới là lịch sử bản 1.1, không phải provider hiện hành.

| ID | Loại | Nội dung | Owner / trạng thái |
| --- | --- | --- | --- |
| DEP-01 | Điểm ghép cho nhóm | Đã đọc main 92fbbb2; contract/schema/UI nhóm và consumer sign-off chưa được ghép trong gói M2 | Ngoài phạm vi gói TV2; có khung và hợp đồng bàn giao, không chặn hoàn thành TV2 |
| DEP-02 | Điểm ghép cho nhóm | M1 JWT/identity/lock thật và M4 application read port thật do owner cung cấp khi ghép | Ngoài phạm vi gói TV2; adapter Development đã có, guard vẫn chặn fake khi release |
| CR-M2-01 | Đề xuất tích hợp | Namespace/interface merging, nullable CvContent, CvPicker props và catalog HTTP adapter | TV1+TV2+TV4+TV5; CHỜ REVIEW, không giả phê duyệt |
| CR-M2-02 | Lịch sử bản 1.1 | Oracle MySQL provider/EF/PdfPig đã thử nghiệm trong bản cũ | Được thay bằng CR-M2-03; ZIP MySQL cũ bảo toàn |
| ENV-01 | Môi trường | Windows Application Control chặn DLL/AppHost tự build | Đã chạy test trong container Linux, không tắt policy Windows |
| ENV-02 | Môi trường | ỔC hết chỗ, Docker data disk read-only/lỗi attach; browser download ENOSPC | Đã phục hồi Docker, chuyển dependencies/output sangD và dùng Edge; SDK Linux chính thức kiểm SHA512, mount read-only cục bộ do image cũ có file rỗng |
| FIX-01 | Defect đã sửa | JSON Page phải là `page` thay vì `pageNumber` | TV2; sửa JsonPropertyName, có assertion API |
| FIX-02 | Defect đã sửa | Timestamp MySQL DateTime đọc ra unspecified | TV2; conversion UTC và assertion Z |
| FIX-03 | Defect đã sửa | includeArchived nhận True nhưng lọc false | TV2; bool.TryParse kết quả dùng thống nhất |
| FIX-04 | Defect đã sửa | Nếu ack commit upload không rõ, bù trừ có thể xóa bytes hợp lệ | TV2; hàng đợi xóa kiểm metadata, không xóa mù |
| FIX-05 | Defect đã sửa | Picker callback thay đổi gây fetch lại, radio group trùng tên | TV2; callback ref + useId cho group |
| FIX-06 | Accessibility | Dấu * không thuộc tên truy cập, selector test dùng accessible role/name | TV2; label + aria-hidden star, UI tests |
| FIX-07 | Defect đã sửa qua MySQL thật | DATE của Oracle provider trả DateTime, đọc DateOnly gây InvalidCast | TV2; explicit converter, 41 test backend đạt sau sửa |
| FIX-08 | Defect đã sửa | Cleanup job lỗi I/O có thể chặn những job phía sau | TV2; bắt lỗi từng job, test retry và không starvation |
| FIX-09 | Security dependencies | Audit ban đầu14 advisories, gồm high/critical; Vitest3 vẫn giữ tinypool dễ bị advisory | TV2; router7.18.7, Vite7.3.8, Vitest4.1.12, typescript-eslint8.75.0, AJV8.20.0; audit sau sửa0 |
| FIX-10 | Script integration | PowerShell multipart mặc định octet-stream bị API PDF từ chối | TV2; seed dùng application/pdf rõ ràng, chạy lặp đã kiểm chứng |
| FIX-11 | Accessibility | Sidebar mobile đóng vẫn có thể nhận focus | TV2; inert khi đóng, focus trap khi mở, Escape và resize trả lại trạng thái đúng; browser regression |
| FIX-12 | Forms | Retry trong form mặc định gửi submit và modal mất focus qua busy/rerender | TV2; nút type=button, giữ lifecycle focus gốc; Vitest regression |
| FIX-13 | Tích hợp clock | Module ghi đè TimeProvider của host | TV2; TryAddSingleton, kiểm tra clock của host được giữ |

Không có Git repository trong thư mục đầu vào nên không tạo commit/PR giả. Planned hours/actual hours, người review, chữ ký và CR approval do nhóm ghi thực tế. Nhiệm vụ M2.1–M2.4 là mã phân công từ baseline; không tự coi là issue tracker thật.

Nâng cấp 1.1 do người dùng yêu cầu: bốn cải tiến UX (preview, dirty guard, usage status, checklist). Usage là API bổ sung, không thay CvRef/ports/schema và không trả thông tin đơn; DELETE vẫn kiểm lại trong transaction. Guard dùng data router; hướng dẫn ghép được cập nhật. PDF dùng trình xem gốc của browser, có download fallback; đã kiểm ảnh PDF hiển thị trên Edge, test tự động xác nhận protected bytes/blob và lifecycle, không đọc nội dung bên trong plugin native.


| ID | Nội dung 2.0 | Actual |
| --- | --- | --- |
| CR-M2-03 | Người dùng yêu cầu SQL Server, .NET/EF 10, Tailwind/Radix, Scalar, FluentValidation và coverage ngày 13/12/2026 | Đã triển khai trong M2; không tự phê duyệt baseline toàn nhóm |
| FIX-14 | SqlClient kéo PKCS 9.0.4 có advisory | Pin PKCS 10.0.16; SDK/runtime/EF cập nhật servicing; audit không bị tắt |
| FIX-15 | Restore focus của Radix là bất đồng bộ | Regression đợi focus thật, modal lồng và scroll lock được kiểm |
| QA-2.0 | SQL Server thật, numeric version, async coverage, Scalar/local assets | Xem TEST-REPORT và evidence/summary.json |

## CR-M2-2.1 — 14/12/2026

Người dùng yêu cầu năm học 1–4/Khác (ghi chú tùy chọn), tỉnh → thành phố/khu vực, và bỏ lưu trữ CV. Đã triển khai xuyên UI/API/SQL Server, contract/fixtures và test. Quyền phê duyệt mở rộng đến từ yêu cầu trong phiên làm việc, không chỉnh Word gốc. Xem PROFILE-CV-UPDATE-2.1.md và TEST-REPORT.md.

## CR-M2-2.2 — 15/12/2026

Người dùng yêu cầu triển khai ba đề xuất: nháp, tên/ghi chú CV riêng, xem trước hồ sơ. Đã thực hiện trong phạm vi M2. OwnerCvDto tách khỏi shared CvRef; cả C# ports lẫn callback CvPicker lọc metadata riêng. Nháp thuộc browser/owner và cần M1 logout hook khi ghép. Bản xem trước dùng biểu mẫu hiện tại, không phải trang công khai hoặc bước nộp đơn. Word gốc giữ nguyên. Xem PROFILE-TOOLS-2.2 và TEST-REPORT.

## Rà soát 2.2.1 trước GitHub — 15/12/2026

Sửa nháp cũ sống lại khi undo toàn bộ và false dirty khi đảo thứ tự lựa chọn dạng tập hợp. Thêm regression unit và browser flow; giữ contract API/ports/Word gốc. Bàn giao toàn bộ M2 dưới tv2/ trên branch TV2 từ TV4, không thay nghiệp vụ các module đã có. Xem GITHUB-HANDOVER và TEST-REPORT.
