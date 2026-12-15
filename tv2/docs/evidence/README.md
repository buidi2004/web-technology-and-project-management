# Evidence hiện hành và lịch sử

Hiện hành M2 2.0/SQL Server: sqlserver/m2-api.trx, sqlserver/coverage.cobertura.xml, backend-sqlserver-check.log, coverage.json, vitest.json, playwright.json, npm-audit.json, nuget-audit*.json, nuget-sqlserver-audit.log, original-word-integrity.json, fresh-package.json và summary.json. TEST-REPORT.md được sinh từ các kết quả này.

Root m2-api.trx, backend-check.log và diagnostic.trx thuộc lịch sử MySQL 1.1; diagnostic.trx ghi lỗi cũ đã sửa. Các folder coverage có GUID/tên container là output từng lượt test, không dùng để tự suy ra kết quả hiện hành. Coverage canonical được chọn theo attachment của TRX hiện tại. ZIP MySQL cũ trong delivery giữ toàn bộ mã/evidence cũ để đối chiếu.

Ảnh ui-* dùng HTTP fixtures; live-m2-* dùng API/SQL Server thật ở lần hiện hành; scalar-sqlserver.png là API docs. Các báo cáo chỉ chứng minh phạm vi đã chạy, không thay chữ ký/review hoặc nghiệm thu project tích hợp.
