# Ghép M2 2.0 vào project nhóm

M2 là thư viện .NET 10/EF Core 10 cho SQL Server 2022 và React feature module. Phạm vi bàn giao là M2 cùng khung/ports/fixtures, không phát triển hoặc nối M1/M3/M4/M5 thật. Hai Word gốc không đổi; các khác biệt công nghệ được ghi trong TECHNOLOGY-UPDATE.

## Backend và transaction

1. Tham chiếu api/Students.csproj bằng host net10.0; dùng EF Core và SqlServer provider 10.0.16 tương thích. Host net9.0 không tham chiếu trực tiếp thư viện net10.0. Không mang Oracle MySQL provider vào host mới.
2. AppDbContext chung implements IStudentsDbContext. Map các DbSet về entity M2 đã hợp nhất với schema nhóm, gọi modelBuilder.ConfigureStudents(). Không đăng ký DbContext production thứ hai. Không giữ hai profile/CV tables cạnh tranh với main.
3. Đăng ký IStudentsDbContext về cùng scoped AppDbContext, AddStudentsModule(StudentsOptions), IUserReadPort và IApplicationReadPort thật. TV1 quản migration chain; map profile.user_id -> auth user và applications.cv_id -> student_cvs.id bằng NO ACTION/RESTRICT.

    services.AddScoped<IStudentsDbContext>(sp => sp.GetRequiredService<AppDbContext>());
    services.AddStudentsModule(new StudentsOptions(configuration["Students:StorageRoot"]!));
    app.MapStudentsModule();

4. Dùng UseStudentsErrors hoặc gộp các mapping lỗi vào middleware chung. FluentValidation được module đăng ký; lỗi giữ 400 VALIDATION_ERROR/ErrorDto, details là dictionary field -> messages. Keep ThrowOnBadRequest=true để JSON/model binding sai cũng dùng ErrorDto. Đặt authentication/authorization/rate limiting trước endpoints.
5. JWT thật phải cung cấp userId/role/account ACTIVE/tokenVersion theo chính sách nhóm. Policy mặc định yêu cầu STUDENT. Nếu main dùng role khác, chuẩn hóa claims hoặc policy ở host cùng owner; guard UI không cấp quyền backend. IUserReadPort đọc mã SV và khóa account theo ID đã sắp xếp trong transaction chung. IApplicationReadPort đọc reference qua cùng connection/transaction.

M2 mutations mở READ COMMITTED và giữ UPDLOCK,HOLDLOCK trên account -> profile -> CV. HOLDLOCK bảo vệ cả key-range khi profile chưa tồn tại. M4 mở transaction chung theo thứ tự account(s) -> employer -> post -> profile -> CV -> application -> confirmation; lock ports không tự mở/commit transaction. Đọc lại state/version bằng query không tracking cũ; numeric BIGINT version là EF concurrency token, không tự thay bằng SQL rowversion byte[] vì sẽ đổi API expectedVersion. Lỗi SQL FK 547 khi delete trả CV_IN_USE và rollback; deadlock 1205/lock timeout 1222/command timeout -2 trả RETRY_LATER, không tự retry upload khi chưa rõ commit.

Mapping SQL Server: uniqueidentifier, nvarchar, date/DateOnly, datetime2(6) UTC. FileKey unique, owner/archived index, default FK được clear trước delete cùng transaction. Host có thể đăng ký TimeProvider trước AddStudentsModule; module không ghi đè clock.

## File, API và Scalar

Giới hạn file 5MiB, 3 active, 50MiB gồm archived. Giới hạn request 6MiB để chừa multipart overhead. Storage ngoài webroot; parser/extension/MIME/signature, private key và metadata-aware durable cleanup giữ nguyên. Archived owner vẫn preview/download; CV referenced không delete. IApplicationReadPort không trả application IDs cho usage API.

Default prefix /api/v1 và DTO hiện có giữ nguyên. Main đang dùng /api và ProblemDetails: TV1/consumer cần thống nhất adapter/proxy hoặc một lần đổi contract có version, không copy đè endpoint/middleware hiện có. Bản này chưa tự đổi các contract liên module.

Host có thể đưa Scalar.AspNetCore vào Development và serve contract contracts/v1/openapi.m2.json. DevHost đã có /scalar/ và /openapi/v1.json, assets được Scalar phục vụ cục bộ. Canonical document mô tả JWT tích hợp; harness cần thêm X-Dev-User khi thử request. Không đưa dev identity vào OpenAPI production. Group host dùng certificate hợp lệ; TrustServerCertificate=True trong Compose chỉ dành database local demo.

## Frontend

Host dùng data router createBrowserRouter/RouterProvider. Import ProfilePage, CvsPage, CvPicker, CvPreviewDialog hoặc studentRoutes từ features/students. UnsavedChangesGuard dùng useBlocker nên BrowserRouter thuần không đủ.

    configureApi({getAccessToken:()=>authStore.accessToken,onUnauthorized:()=>authStore.clear()});
    // Session được đọc từ auth provider thật trong component StudentArea:
    const router=createBrowserRouter([{element:<StudentArea/>,children:studentRoutes}]);
    // StudentArea bọc Outlet bằng RequireStudent; dùng một RouterProvider duy nhất.

Client mặc định /api/v1, JWT trong memory và xử lý ErrorDto. Host map session/claims, không thay bằng localStorage chỉ vì client main đang dùng. Đổi/logout user phải unmount protected subtree. Giữ safeReturnUrl để từ chối URL ngoài/scheme-relative/backslash/control chars.

Styles: Tailwind 4 plugin đã cấu hình ở web/vite.config.ts. Import styles.css, tokens.css và shared/components/dthu.css tương ứng hoặc ánh xạ vào stylesheet chung. tokens.css dùng tên/màu DTHU (background/foreground/primary/muted-foreground/sidebar/ring). Shared components có data-slot; Modal dùng Radix Dialog. Feature page CSS vẫn giữ bố cục và responsive riêng để không viết lại toàn bộ UI kit. Khi ghép, dùng bộ token/component của host hoặc wrapper ui.tsx tương đương, không import hai resets hay hai bộ sidebar. Lucide 1.72.0; React 19.2.0 và Router 7.18.7 giữ vì đáp ứng peer dependencies. Không bắt buộc nâng Vite/TypeScript để dùng Tailwind/Radix.

CvPicker controlled value/onChange, optional disabled/defaultCvId/onLoaded; chỉ active, preview không đổi lựa chọn, selection biến mất thì onChange(null). M4 remount/key lúc mở ApplyDialog để lấy danh sách mới, submit kiểm lại owner/active trong transaction. Radix preview modal lồng giữ focus lớp ngoài; Escape chỉ đóng lớp trên. Blob fetch có auth, abort/revoke khi đóng, không token trong URL. Nếu host có CSP, cho frame-src blob:. Checklist dùng router/focus; không thay profileComplete.

## Gate của nhóm sau bàn giao

Map/migration chung -> adapters auth/reference thật -> contract/UI review -> test SQL Server/concurrency -> M4 download CV theo policy đơn/apply-vs-archive -> M5 matching -> E2E auth thật. TV1 kiểm migration và consumer sign-off; không dùng EnsureCreated harness làm migration release. Bộ test M2 độc lập không thay cho nghiệm thu năm module.

## Bổ sung 2.1

Trước khi chạy mã 2.1 trên DB đã có, thêm hai cột nullable theo [script SQL](../contracts/sqlserver/20261214-profile-preferences.sql); DevHost standalone Development tự áp dụng script idempotent. Không dùng EnsureCreated để thay migration của host chung. Input/DTO thêm yearOfStudyOther/preferredLocations tùy chọn, yearOfStudy=0 cho Khác, catalog cities và endpoint POST /students/me/cvs/{id}/restore. Ports matching vẫn theo tỉnh. Xem [quy tắc và tương thích client cũ](PROFILE-CV-UPDATE-2.1.md).

## Bổ sung 2.2

Áp dụng [hai cột metadata nullable](../contracts/sqlserver/20261215-cv-metadata.sql) trên DB đã có trước khi chạy mã mới; DevHost Development standalone tự áp dụng script idempotent. API owner-list dùng OwnerCvDto (CvRef + displayName/privateNote), endpoint PUT /students/me/cvs/{id}/metadata yêu cầu đủ các trường nullable và expectedVersion. CvRef/ICvReadPort không thêm metadata; CvPicker lọc onLoaded về CvRef. Host dùng RequireStudent hoặc StudentOwnerProvider với ID từ auth store, gọi clearProfileDraft(userId) khi logout/xóa dữ liệu cục bộ. Xem [chi tiết 2.2](PROFILE-TOOLS-2.2.md).
