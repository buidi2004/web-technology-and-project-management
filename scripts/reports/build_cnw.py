# -*- coding: utf-8 -*-
"""Build Report 2: BÁO CÁO HỌC PHẦN CÔNG NGHỆ WEB (target >50 dense A4 pages)."""
from __future__ import annotations

import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from common import (
    ESC, PRS_DATA, ROOT, TEAM_MEMBERS, base_css, build_cover, callout,
    compile_two_pass_pdf, figure, kpi_grid, load_author_stats,
    load_branch_only_commits, load_ci_jobs, load_endpoints, load_entities,
    load_git_commits, render_toc_page, svg_author_bar_chart,
    svg_blockchain_seq, svg_cicd_dag, svg_clean_arch, svg_context_diagram,
    svg_deploy_topology, svg_erd_core, svg_git_branch_flow,
    svg_internship_lifecycle, svg_load_chart, svg_mcp_arch, svg_ocr_pipeline,
    svg_rag_pipeline, table_html,
)
from extra_sections import cnw_extra_chapters

OUT_PDF = ROOT / "docs/exports/BaoCao_CongNgheWeb_DThU_2026_2027.pdf"


def ch_block(kicker: str, title: str, inner_html: str) -> str:
    return f'<div class="chapter-break"><div class="chapter-kicker">{ESC(kicker)}</div><h1 class="chapter-title">{ESC(title)}</h1>{inner_html}</div>'


def h2(code: str, title: str) -> str:
    return f'<h2 class="sec-title">{ESC(code)} {ESC(title)}</h2>'


def h3(title: str) -> str:
    return f'<h3 class="sub-title">{ESC(title)}</h3>'


def load_code_snippet(rel_path: str, start: int = 1, end: int = 40) -> str:
    p = ROOT / rel_path
    if not p.exists():
        return "// file not found"
    lines = p.read_text(encoding="utf-8").splitlines()
    return ESC("\n".join(f"{i:3d} | {lines[i-1]}" for i in range(max(1, start), min(len(lines), end) + 1)))


def load_file_inventory(rel_dir: str, exts: tuple[str, ...]) -> list[list[str]]:
    base = ROOT / rel_dir
    rows = []
    for p in sorted(base.rglob("*")):
        if not p.is_file() or p.suffix not in exts:
            continue
        if any(x in p.parts for x in ("node_modules", "bin", "obj", "dist", "__pycache__")):
            continue
        lc = len(p.read_text(encoding="utf-8", errors="ignore").splitlines())
        rows.append([str(p.relative_to(ROOT)), str(lc)])
    return rows


def build_html(toc_entries) -> str:
    commits_dev = load_git_commits(non_merge=True, all_refs=False)
    commits_branch = load_branch_only_commits()
    author_stats = load_author_stats(all_refs=True)
    ci_jobs = load_ci_jobs()
    endpoints = load_endpoints()
    entities = load_entities()
    toc_html = render_toc_page(toc_entries)

    # Full file inventories add genuine engineering depth for reviewers
    be_files = load_file_inventory("backend/src", (".cs",))
    fe_files = load_file_inventory("frontend/src", (".ts", ".tsx"))
    mb_files = load_file_inventory("mobile/src", (".ts", ".tsx"))
    test_files = load_file_inventory("backend/tests", (".cs", ".py", ".mjs", ".js"))

    # ---------------- Front matter ----------------
    exec_summary = ch_block(
        "Tổng quan kiến trúc & phương pháp",
        "TÓM TẮT KỸ THUẬT VÀ NGĂN XẾP CÔNG NGHỆ",
        f"""
        <p>Báo cáo học phần <b>Công nghệ Web</b> trình bày chi tiết thiết kế kiến trúc, cấu trúc mã nguồn, cơ sở dữ liệu, giao diện web/mobile, hợp đồng thông minh Blockchain, trợ lý ảo Hybrid RAG, phân hệ OCR/Vision trên GPU không lưu dữ liệu, tối ưu hiệu năng, kiểm thử bảo mật và đường ống triển khai tự động (<b>CI/CD 11 tầng / 22 job</b>) của <b>Hệ thống Quản lý &amp; Đăng ký Thực tập Sinh viên Trường Đại học Đồng Tháp (DThU)</b>.</p>
        {kpi_grid([
            (".NET 10", "Backend Clean Arch", f"{len(endpoints)} API · {len(entities)} Entities"),
            ("React 19", "Frontend Vite 8", "77,17 kB gzip · light mode"),
            ("3 AI/BC", "Stack chuyên biệt", "Modal OCR · Gemini RAG · EVM"),
            ("22 job", "GitHub Actions DAG", "VPS + Netlify HTTPS Live"),
        ])}
        {h2("0.1", "Ngăn xếp công nghệ chính xác theo tệp cấu hình (.csproj / package.json)")}
        {table_html(
            ["Tầng hệ thống", "Công nghệ & phiên bản thực tế", "Vai trò & tệp cấu hình"],
            [
                ["Backend API", ".NET 10 · ASP.NET Core Minimal API · JwtBearer 10.0.16 · OpenApi 10.0.16 · Scalar 3.5.0", "backend/src/Internship.Api/Internship.Api.csproj"],
                ["Application Layer", "FluentValidation 12.2.0 · EF Core 10.0.16 · 18 Services · BackgroundService", "backend/src/Internship.Application/"],
                ["Infrastructure", "EF Core SqlServer 10.0.16 · Nethereum.Web3 7.1.0 · PdfPig 0.1.16 · Qdrant REST · SMTP", "backend/src/Internship.Infrastructure/"],
                ["Frontend Web", "React 19.3.1 · Vite 8.3.6 · TypeScript ~7.0.2 · Tailwind CSS 4.3.5 · Radix UI 1.8.1 · Router 7.18.5 · oxlint 1.90.0", "frontend/package.json"],
                ["Mobile App", "Expo ~58.0.25 · React Native 0.88.1 · expo-router · expo-camera · expo-secure-store", "mobile/package.json"],
                ["Cơ sở dữ liệu", "SQL Server 2022 (mcr.microsoft.com/mssql/server:2022-latest, 29 bảng, 298 users live)", "docker-compose.prod.yml"],
                ["Vector DB (RAG)", "Qdrant v1.13.4 HNSW Cosine (768d Gemini / 1024d local fallback, 36 tài liệu / 105 vector)", "docker-compose.prod.yml"],
                ["LLM (Chat only)", "Google Gemini (gemini-3.5-flash-lite + gemini-embedding-001) — CHỈ dùng cho RAG Chatbot", "GeminiProviders.cs"],
                ["OCR / Vision (P1)", "Modal.com Serverless GPU (L4 → T4, Qwen3.5-4B BF16/FP16, min=0, zeroRetention=true)", "ai-worker/modal_worker.py"],
                ["Blockchain", "Solidity ^0.8.24 + OpenZeppelin 5.x AccessControl · Hardhat EVM (31337 live) / Amoy (80002)", "backend/contracts/InternshipRegistry.sol"],
                ["Testing & QA", "xUnit 2.9.3 · EF Core InMemory · Hardhat (34) · Python E2E (78) · k6/Python Load (5.000 req)", "backend/tests/"],
                ["CI/CD & Hosting", "GitHub Actions (11 tầng / 22 job) · GHCR · ZCloudViet VPS · Netlify CDN Proxy /api", ".github/workflows/ci.yml, netlify.toml"],
            ],
            col_widths=["18%", "52%", "30%"],
            caption="Bảng 0.1. Ngăn xếp công nghệ thực tế đối chiếu trực tiếp từ mã nguồn (02/01/2027)"
        )}
        {h2("0.2", "Phân tách ranh giới công nghệ AI & Blockchain trên Live Production")}
        {callout(
            "Nguyên tắc kiến trúc Zero-Mock & tách biệt dịch vụ",
            "<ul><li><b>Không có class mock trong mã nguồn production</b> (CI job <code>2C</code> quét chặn tự động).</li>"
            "<li><b>Modal GPU (<code>OCR_PROVIDER=modal</code>):</b> đảm nhiệm 100% OCR/Vision giấy tiếp nhận, GPKD và PDF scan. Tuyệt đối <b>không</b> dùng Gemini cho OCR production.</li>"
            "<li><b>Gemini (<code>gemini-3.5-flash-lite</code>):</b> đảm nhiệm duy nhất sinh câu trả lời RAG Chatbot từ ngữ cảnh Qdrant HNSW + dữ liệu SQL theo quyền.</li>"
            "<li><b>Hardhat EVM (<code>chainId: 31337</code>, <code>BLOCKCHAIN_SIM=false</code>):</b> vận hành smart contract thật trong container nội bộ VPS (cổng 8545 không mở ra internet).</li></ul>",
            tone="ok",
        )}
        {h2("0.3", "Tóm lược đóng góp kỹ thuật của 5 thành viên")}
        {table_html(
            ["TV", "Thành viên", "Trọng tâm kỹ thuật", "Sản phẩm mã nguồn / kiểm thử chính"],
            [
                ["TV1", "Bùi Dĩ (Nhóm trưởng)", "Thực tập, Theo dõi, Blockchain, RAG, OCR, DevOps", "68 API, InternshipRegistry.sol, Qdrant+Gemini, Modal GPU, CI 22 job, VPS"],
                ["TV2", "Phạm Văn Tú", "Auth JWT, Tài khoản, Hồ sơ CV & Đợt thực tập", "AuthService, AccountService, PeriodService, Reset SMTP, E2E 8/8"],
                ["TV3", "Phạm Minh Chiến", "Doanh nghiệp, Tin tuyển dụng & Offer 72h (BA-TV3)", "RowVersion quota, Company/JobPost/ApplicationService, PR #2"],
                ["TV4", "Nguyễn Phi Long", "Portal, FileService, Audit, Mobile (BA-TV4) & TV3", "BoundedReadStream 8 loại, PublicPortalCache, Expo SDK 58, E2E 41/41"],
                ["TV5", "Nam", "Rubric 4 vai trò, Thông báo, Dashboard & 500 CCU", "ScoringCalculator, EvaluationService, Email Outbox, E2E 15/15"],
            ],
            col_widths=["7%", "20%", "31%", "42%"],
            caption="Bảng 0.2. Tóm tắt phân công kỹ thuật thực tế theo 5 thành viên"
        )}
        """
    )

    # ---------------- Ch 1: System Architecture ----------------
    ch1 = ch_block(
        "Chương 1 · Tổng quan kiến trúc",
        "1. KIẾN TRÚC TỔNG THỂ, CLEAN ARCHITECTURE VÀ BẢN ĐỒ MÃ NGUỒN",
        f"""
        {h2("1.1", "Sơ đồ ngữ cảnh C4 (Context & System Boundaries)")}
        {figure(svg_context_diagram(), "Hình 1.1. Sơ đồ ngữ cảnh C4 và 5 dịch vụ tích hợp bên ngoài của hệ thống DThU")}
        <p>Hệ thống được thiết kế theo mô hình <b>Frontend SPA độc lập + Mobile App + RESTful Minimal API (.NET 10)</b>. Mọi luồng nghiệp vụ đòi hỏi độ trễ cao (gửi email SMTP, ghi giao dịch Blockchain, trích xuất OCR trên GPU Modal) đều được tách sang <b><code>BackgroundService</code> bất đồng bộ</b> chạy nền, đảm bảo phản hồi HTTP API luôn nhanh (<code>&lt; 100 ms</code>) và không bao giờ chạm ngưỡng timeout <code>26 s</code> của Netlify proxy.</p>

        {h2("1.2", "Kiến trúc phân lớp Clean Architecture (.NET 10 Solution)")}
        {figure(svg_clean_arch(), "Hình 1.2. Kiến trúc 4 tầng Internship.slnx và kết nối với Web/Mobile/AI/Blockchain")}
        <ul>
          <li><b><code>Internship.Domain</code>:</b> Lõi nghiệp vụ thuần không phụ thuộc EF Core/HTTP; chứa <b>{len(entities)} entity</b>, enum trạng thái, <code>PeriodConfig</code> và <code>ScoringCalculator</code> (quy tắc <code>BR-11/12/14/23/27</code>).</li>
          <li><b><code>Internship.Application</code>:</b> Chứa <b>18 service nghiệp vụ</b> (Auth, Account, Period, Company, JobPost, Application, Internship, Tracking, Evaluation, Notification, Dashboard, Portal, File, Blockchain, KnowledgeBase, RagChat, DocumentExtraction), abstraction interface, DTO, validator (<code>FluentValidation</code>) và cache (<code>PublicPortalCache</code>, <code>RagQueryCache</code>).</li>
          <li><b><code>Internship.Infrastructure</code>:</b> Triển khai EF Core 10 SQL Server, <code>DbSeeder</code>, <code>LocalFileStorage</code>, <code>JwtService</code>, <code>GmailSmtpEmailSender</code>, <code>PolygonAmoyBlockchainGateway</code> / <code>SimulatedBlockchainGateway</code>, <code>QdrantVectorStore</code>, <code>GeminiProviders</code>, <code>ModalDocumentExtractionProvider</code>, <code>DisabledDocumentExtractionProvider</code>, <code>PdfTextInspector</code> và các Background Workers.</li>
          <li><b><code>Internship.Api</code>:</b> Điểm vào HTTP Minimal API (<code>Program.cs</code>, <code>Endpoints.cs</code> với <b>{len(endpoints)} route</b>), cấu hình JWT Bearer, CORS, Rate Limiting, OpenAPI/Scalar và <code>ExceptionHandlingMiddleware</code>.</li>
        </ul>

        {h2("1.3", "Quy mô cấu trúc mã nguồn (thống kê tự động)")}
        {table_html(
            ["Phân vùng mã nguồn", "Số file", "Tổng dòng mã (ước tính từ file)", "Ghi chú kiến trúc"],
            [
                ["backend/src (*.cs)", str(len(be_files)), f"{sum(int(r[1]) for r in be_files):,}", "4 tầng Clean Architecture + Workers"],
                ["frontend/src (*.ts, *.tsx)", str(len(fe_files)), f"{sum(int(r[1]) for r in fe_files):,}", "Feature-based + dthu-ui + lazy routes"],
                ["mobile/src (*.ts, *.tsx)", str(len(mb_files)), f"{sum(int(r[1]) for r in mb_files):,}", "Expo SDK 58 + QR Camera Scanner"],
                ["backend/tests (*.cs, *.py, *.mjs, *.js)", str(len(test_files)), f"{sum(int(r[1]) for r in test_files):,}", "Unit + E2E SQL + Security + Load"],
                ["backend/contracts (InternshipRegistry.sol)", "1", "112", "OpenZeppelin 5.x AccessControl"],
                ["ai-worker/*.py", "3", "482", "modal_worker (349) · test (68) · benchmark (65)"],
            ],
            col_widths=["32%", "11%", "22%", "35%"],
            caption="Bảng 1.1. Thống kê quy mô tệp và dòng mã toàn repository (không tính thư mục build/vendor)"
        )}
        """
    )

    # ---------------- Ch 2: Backend API, Auth & Security ----------------
    ch2 = ch_block(
        "Chương 2 · Backend API & bảo mật",
        "2. KIẾN TRÚC BACKEND ASP.NET CORE 10, XÁC THỰC JWT VÀ BẢO MẬT",
        f"""
        {h2("2.1", "Cơ chế middleware, xác thực JWT và thu hồi phiên (SessionRevision)")}
        <p>Thứ tự pipeline thực tế trong <code>Program.cs</code> bảo đảm mọi request đi qua: <b>(1) <code>UseResponseCompression()</code></b> → <b>(2) <code>ExceptionHandlingMiddleware</code></b> (bắt ngoại lệ nghiệp vụ + <code>BadHttpRequestException → 400</code>, ẩn stacktrace ở Production) → <b>(3) <code>UseCors()</code></b> (chỉ cho phép origin cấu hình như <code>https://dthu-internship.netlify.app</code> kèm <code>WithExposedHeaders("Content-Disposition")</code>) → <b>(4) <code>UseAuthentication()</code> (JWT Bearer)</b> → <b>(5) <code>UseAuthorization()</code></b> → <b>(6) <code>UseRateLimiter()</code></b> (đã gỡ lệnh gọi trùng để tối ưu tải 5.000 req) → <b>(7) <code>MapGet("/health")</code> &amp; <code>MapApi()</code></b>.</p>
        {table_html(
            ["Cơ chế bảo mật", "Triển khai kỹ thuật cụ thể", "Rủi ro được chặn (OWASP API)"],
            [
                ["JWT Access + Refresh", "Access Token 30 phút, Refresh Token 7 ngày; kiểm chữ ký HMAC-SHA256, Issuer, Audience, ClockSkew chặt", "API2: Broken Authentication"],
                ["Thu hồi phiên tức thời", "Mỗi User có trường SessionRevision; đổi MK hoặc khóa tài khoản tăng revision → JWT cũ trả 401 ngay", "Stolen/stale token reuse"],
                ["Khóa tạm đăng nhập sai", "5 lần đăng nhập sai liên tiếp → khóa tạm 15 phút; Giáo vụ mở khóa được từ Admin", "Brute-force password"],
                ["Reset mật khẩu SMTP", "Token một lần hiệu lực 20 phút, lưu băm; đổi MK thành công làm mất hiệu lực link cũ", "Account takeover"],
                ["Chống IDOR theo bản ghi", "Kiểm tra owner/CompanyId/LecturerId/ReviewerId trực tiếp trong từng Service trước khi trả/ghi", "API1: BOLA / IDOR"],
                ["Upload File hardening", "Path.GetFileName, 8 category whitelist, BoundedReadStream, SHA-256, magic-bytes check", "Path traversal / malware"],
                ["Anti-enumeration", "POST /job-posts/{id}/close của DN khác trả 404 thay vì 403 để không lộ sự tồn tại ID", "Information disclosure"],
            ],
            col_widths=["23%", "52%", "25%"],
            caption="Bảng 2.1. Các lớp bảo mật trọng yếu trên ASP.NET Core 10 Backend"
        )}

        {h2("2.2", "Bảng ánh xạ ngoại lệ nghiệp vụ → HTTP Status Code")}
        {table_html(
            ["Loại lỗi / Ngoại lệ", "HTTP Status", "Hành vi phản hồi JSON chuẩn", "Ví dụ thực tế"],
            [
                ["ValidationException / BadHttpRequestException", "400 Bad Request", "Thông báo tiếng Việt rõ ràng + chi tiết trường", "JSON sai, consent=false, thiếu giấy phép"],
                ["UnauthorizedAccess / Token invalid", "401 Unauthorized", "Không tiết lộ lý do nội bộ chi tiết", "JWT sai chữ ký, hết hạn, tài khoản bị khóa"],
                ["ForbiddenException", "403 Forbidden", "Từ chối đúng nguyên tắc least privilege", "SV gọi /certificates/issue, HR VNG đọc FPT"],
                ["NotFoundException / GUID không tồn tại", "404 Not Found", "Anti-enumeration cho tài nguyên nhạy cảm", "GUID rỗng, đóng tin DN khác"],
                ["ConflictException", "409 Conflict", "Gợi ý tải lại dữ liệu mới nhất trên UI", "Hết chỉ tiêu BR-22, vượt 3 job OCR, điểm đợt Closed"],
                ["ServiceUnavailable (thiếu SMTP/Provider)", "503 Service Unavailable", "Phản hồi sạch, không crash API lõi", "SMTP chưa cấu hình hoặc GPU tạm ngắt"],
            ],
            col_widths=["29%", "16%", "28%", "27%"],
            caption="Bảng 2.2. Chuẩn hóa hợp đồng lỗi HTTP tại ExceptionHandlingMiddleware"
        )}

        {h2("2.3", "Xử lý bất đồng bộ bằng BackgroundService (4 Worker nền)")}
        {table_html(
            ["Worker", "Chu kỳ / Cơ chế", "Trách nhiệm xử lý nền", "Cơ chế an toàn khi restart"],
            [
                ["BlockchainWorker", "Quét hàng đợi mỗi 15 s", "Đọc bản ghi Queued → gọi issue()/revoke() trên EVM 31337 → lưu txHash, blockNumber", "Kiểm tra recordId trên chuỗi tránh ghi trùng"],
                ["DocumentExtractionWorker", "Tuần tự maxItems = 1", "Đọc tệp OCR → Array.Clear sau khi gửi → gọi Modal GPU → Validate MST/Flags", "RecoverStaleProcessingJobsAsync tự phục hồi job kẹt"],
                ["NotificationEmailWorker", "Quét Outbox nền", "Gửi email thông báo & reset MK qua Gmail SMTP, đếm lượt retry", "Lưu trạng thái Failed → Admin bấm Retry trên UI"],
                ["MaintenanceWorker", "Chu kỳ 5 phút (delay 20 s)", "Gọi MaintenanceService.RunAsync: ExpireOffersAsync, Job.ExpireAsync, RefreshStatusesAsync, RemindLogsAsync, LockReportsAsync", "Điều kiện trạng thái nguyên tử tránh ghi đè quyết định SV"],
            ],
            col_widths=["24%", "18%", "33%", "25%"],
            caption="Bảng 2.3. Bốn tiến trình nền bảo vệ hiệu năng API trước tác vụ I/O nặng"
        )}
        """
    )

    # ---------------- Ch 3: Database SQL Server & EF Core ----------------
    ent_rows = [[e["name"], e["file"], str(e["prop_count"]), e["sample_props"]] for e in entities]
    ch3 = ch_block(
        "Chương 3 · Cơ sở dữ liệu & EF Core 10",
        "3. KIẾN TRÚC CƠ SỞ DỮ LIỆU SQL SERVER 2022 VÀ 29 THỰC THỂ",
        f"""
        {h2("3.1", "Sơ đồ quan hệ thực thể (ERD) theo 8 nhóm nghiệp vụ")}
        {figure(svg_erd_core(), "Hình 3.1. Sơ đồ ERD tổng hợp 29 thực thể chia theo 5 thành viên sở hữu")}

        {h2("3.2", "Danh mục đầy đủ 29 thực thể trong Internship.Domain/Entities")}
        {table_html(
            ["Tên Entity", "Tệp nguồn", "Số trường", "Các thuộc tính chính"],
            ent_rows,
            col_widths=["22%", "26%", "10%", "42%"],
            small=True,
            caption=f"Bảng 3.1. Danh sách toàn bộ {len(entities)} entity trích xuất tự động từ mã nguồn Domain"
        )}

        {h2("3.3", "Ràng buộc toàn vẹn, giao dịch đồng thời & tối ưu truy vấn")}
        <ul>
          <li><b>Khóa duy nhất nghiệp vụ:</b> <code>COMPANIES(tax_code, branch_code)</code>, <code>WEEKLY_LOGS(internship_id, week_no)</code>, <code>APPLICATIONS(job_post_id, student_id)</code> (cho phép nộp lại khi đã rút đơn, giữ nguyên lịch sử sự kiện).</li>
          <li><b>Kiểm soát đồng thời lạc quan (Optimistic Concurrency):</b> <code>JobPost.RowVersion</code> (SQL <code>rowversion</code>) chặn tuyệt đối tình huống hai sinh viên bấm xác nhận suất cuối cùng thời điểm; transaction bao trọn cả <i>cập nhật quota → rút đơn khác → tạo Internship SystemOffer → ghi thông báo</i>.</li>
          <li><b>Chỉ mục tổng hợp &amp; projection 0-Include:</b> Tự động tạo các composite index qua <code>EnsureMissingIndexesAsync</code> cho bảng <code>Internships</code>, <code>WeeklyLogs</code>, <code>Reports</code>, <code>DocumentExtractionJobs</code> (4 composite index) giúp truy vấn benchmark 105 lượt trên SQL Server đạt <code>avg = 3,28 ms, P95 = 5,84 ms</code>.</li>
          <li><b>Dữ liệu thực tế đã seed trên VPS (<code>DbSeeder.cs</code>):</b> <b>298 tài khoản</b> (30 SV <code>sv001–sv030</code>, 20 GV <code>gv001–gv020</code>, 239 DN trong đó 236 đã xác thực, 8 Mentor DN, 1 Admin), <b>64 tin tức</b>, <b>60 ảnh</b>, <b>304+ tin tuyển dụng</b>, <b>26 hồ sơ thực tập đủ mọi trạng thái</b>, <b>15 điểm đã chốt</b> (tỷ lệ đạt 93,3%), <b>36 tài liệu KB</b>.</li>
        </ul>
        """
    )

    # ---------------- Ch 4: Frontend React 19 & Mobile Expo ----------------
    ch4 = ch_block(
        "Chương 4 · Frontend Web & Mobile Expo",
        "4. KIẾN TRÚC FRONTEND REACT 19, MOBILE EXPO VÀ ĐỒNG BỘ BE ↔ FE",
        f"""
        {h2("4.1", "Kiến trúc React 19 + Vite 8 + Tailwind v4 + dthu-ui")}
        <p>Frontend được tổ chức theo cấu trúc <b>feature-based</b> trong <code>frontend/src/features/</code> (<code>public</code>, <code>auth</code>, <code>student</code>, <code>lecturer</code>, <code>employer</code>, <code>admin</code>, <code>dashboard</code>, <code>shared</code>). Các quyết định kỹ thuật trọng tâm:</p>
        <ul>
          <li><b>Code splitting với <code>React.lazy</code>:</b> Giảm dung lượng bundle JS chính từ <code>316 kB</code> gzip xuống <b><code>77,17 kB</code> gzip (−75,6%)</b>; thời gian <code>tsc -b &amp;&amp; vite build</code> chỉ <b><code>1,31 s</code></b>, <code>oxlint src</code> <b>0 Error</b>.</li>
          <li><b>Giao diện sáng mặc định (<code>PR #6</code>, <code>25759f2</code>):</b> Chốt <code>data-theme="light"</code> làm mặc định, tắt tự động chuyển dark mode theo hệ điều hành để đồng bộ nhận diện Trường Đại học Đồng Tháp.</li>
          <li><b>Lớp API &amp; State tập trung:</b> <code>lib/api.ts</code> chuẩn hóa header JWT Bearer, refresh token, tải tệp nhị phân có xác thực (<code>downloadFile</code> đọc <code>Content-Disposition</code>), còn <code>data/store.tsx</code> quản lý trạng thái phiên, thông báo và toast lỗi qua helper <code>track()</code>.</li>
          <li><b>Nhãn động &amp; trạng thái tải UX:</b> Trang xác minh <code>/xac-minh</code>, bảng <code>/app/chung-nhan</code> và thẻ <code>/app/chung-nhan-cua-toi</code> hiển thị nhãn EVM động theo <code>chainId</code>, địa chỉ <code>contractAddress</code> đầy đủ và skeleton loading ngắn (<code>fbfb8f0</code>).</li>
        </ul>

        {h2("4.2", "Khắc phục triệt để 59 mục Audit BE ↔ FE (docs/chuyen-de/loi-md-59.md)")}
        {table_html(
            ["Nhóm lỗi", "Vấn đề phát hiện khi audit", "Giải pháp đã triển khai & Commit"],
            [
                ["A — Thiếu UI cho API BE", "Email Outbox failed/retry, OCR stats, Company Dashboard, Company detail, KB detail chưa nối UI", "Thêm thẻ Email Outbox + Retry (AdminStatsPage), thẻ OCR Việt hóa + byTask (0780b28), nối /dashboard/company (5e8306c, d666d8c)"],
                ["B — Cắt field / sai logic", "mapApplication/mapInternship cắt field, thiếu 5 trường PeriodConfig, đếm sai Chờ công bố, hiện GUID ECFAE258", "Bổ sung đầy đủ DTO, hiện 5 cấu hình đợt, lọc scoreLocked && !published (69613cb), đổi GUID → TTTN/TTCS (1e32dc8, 68a21dc)"],
                ["B — Fallback giả", "recruitment.ts tự điền size/MST/address giả; offerExpiresAt tự cộng +72h; portal default 100%", "Xóa sạch toàn bộ dữ liệu fallback bịa; hiện trạng thái trống/chưa có đúng dữ liệu BE (5e8306c)"],
                ["C — Nuốt lỗi API", "loadSessionData, companyMembers, kbStats, extractCompanyProof nuốt lỗi im lặng", "Bọc try/catch + track() surfacing toast lỗi + console.warn rõ ràng (d666d8c)"],
                ["Khác (Hardcode clock & types)", "daysLeft() dùng mốc cứng 2026-12-10; lỗi TS2739 ở store.tsx; thiếu import formatDateTime", "Chuyển sang Date.now() + NaN guard (f684bd8), sửa 4d8636a & df034a1 → PR #10 30/30 PASS"],
            ],
            col_widths=["21%", "38%", "41%"],
            caption="Bảng 4.1. Tổng kết khắc phục đợt audit BE ↔ FE ngày 02/01/2027"
        )}

        {h2("4.3", "Ứng dụng Mobile Expo SDK 58 (mobile/)")}
        <p>Phân hệ Mobile do <b>TV4 (Nguyễn Phi Long)</b> phát triển gồm <b>{len(mb_files)} file TypeScript/TSX</b> chạy trên Expo SDK 58 &amp; React Native 0.88.1, chia sẻ chung REST API Backend với Web:</p>
        <ul>
          <li>Sử dụng <code>expo-router</code> điều hướng theo file, <code>expo-secure-store</code> lưu JWT an toàn trên thiết bị, <code>expo-camera</code> quét mã QR xác minh chứng nhận trực tiếp qua <code>/api/public/verify/&#123;recordId&#125;</code>.</li>
          <li>Được bảo vệ tự động trong CI/CD bằng job <b><code>1C. Mobile (Expo TypeScript)</code></b> (commit <code>533b958</code>) để đảm bảo thay đổi API backend không làm gãy type phía mobile.</li>
        </ul>

        {h2("4.4", "Đánh giá khả năng tiếp cận (WCAG 2.2) & Responsive")}
        <p>Toàn bộ luồng trọng yếu đã được kiểm thử responsive ở cả kích thước máy tính (<code>1440 × 900</code>) và điện thoại di động (<code>390 × 844</code>), giữ tương phản màu rõ ở giao diện sáng mặc định, label biểu mẫu đầy đủ, thông báo lỗi đi kèm văn bản tiếng Việt (không chỉ dùng màu đỏ), và trạng thái loading/empty nhất quán.</p>
        """
    )

    # ---------------- Ch 5: Detailed Engineering per 5 Members ----------------
    ch5 = ch_block(
        "Chương 5 · Thiết kế kỹ thuật theo 5 thành viên",
        "5. CHI TIẾT DỊCH VỤ, API & LUỒNG XỬ LÝ CỦA 5 THÀNH VIÊN",
        f"""
        {h2("5.1", "TV1 — Bùi Dĩ (Nhóm trưởng): Thực tập & Theo dõi quá trình")}
        <p>Dịch vụ lõi <code>InternshipService</code> và <code>TrackingService</code> quản lý 30 API, 6 bảng CSDL và 12 màn hình đa vai trò. Luồng trạng thái chặt chẽ kiểm soát đồng thời <b><code>BR-09/10/11/12/13/22/23/24/26</code></b>:</p>
        {figure(svg_internship_lifecycle(), "Hình 5.1. Máy trạng thái vòng đời hồ sơ thực tập do TV1 điều phối")}
        <ul>
          <li><b>Tối ưu SQL 0-JOIN:</b> <code>AuthorizeReadAsync</code> kiểm quyền trực tiếp bằng SQL projection, giảm <code>P50</code> endpoint <code>/logs</code> <code>20,6%</code> xuống <code>1,96 ms</code>.</li>
          <li><b>Đổi/hủy 2 cấp (<code>BR-13</code>):</b> Sinh viên gửi yêu cầu kèm <code>PayloadJson</code> camelCase → GVHD duyệt cấp 1 → Giáo vụ duyệt cấp 2 và bảo toàn nguyên vẹn nhật ký tuần cũ.</li>
          <li><b>Hoàn chỉ tiêu tự động (<code>BR-22</code>):</b> Khi hủy/từ chối hồ sơ <code>SystemOffer</code>, backend giảm <code>AcceptedCount</code> và mở lại <code>JobPostStatus.Open</code> nếu tin còn hạn.</li>
        </ul>

        {h2("5.2", "TV2 — Phạm Văn Tú: Auth, Account, Hồ sơ CV & PeriodConfig")}
        <p>Quản lý 4 bảng (<code>Users</code>, <code>StudentProfiles</code>, <code>LecturerProfiles</code>, <code>InternshipPeriods</code>) và 4 dịch vụ (<code>AuthService</code>, <code>AccountService</code>, <code>PeriodService</code>, <code>JwtService</code>). Điểm nổi bật: <b>khóa tạm 15p sau 5 lần sai</b>, <b>SessionRevision</b> thu hồi JWT ngay, <b>import SV/GV bỏ BOM CSV</b> (<code>e42b6aa</code>), <b>siết đóng đợt UTC</b> chặn đóng khi còn <code>NeedsRevision/Approved/chưa công bố</code>.</p>

        {h2("5.3", "TV3 — Phạm Minh Chiến (BA-TV3): Doanh nghiệp, Tuyển dụng & Offer 72h")}
        <p>Quản lý 4 bảng (<code>Companies</code>, <code>CompanyMembers</code>, <code>JobPosts</code>, <code>Applications</code>) với giao dịch nguyên tử <code>AcceptOfferAsync</code> sử dụng <code>JobPost.RowVersion</code> chống race condition khi nhiều sinh viên nhận suất cuối cùng lúc, kết hợp <code>RecruitmentAccess</code> cách ly dữ liệu theo <code>CompanyId</code>.</p>

        {h2("5.4", "TV4 — Nguyễn Phi Long (BA-TV4 + TV3 hardening): Portal, FileService, Audit & Mobile")}
        <p>Quản lý 5 bảng (<code>Attachments</code>, <code>PortalNews</code>, <code>GalleryPhotos</code>, <code>FormTemplates</code>, <code>AuditLogs</code>), Mobile Expo và đóng góp thêm bản vá Offer terms UTC / khóa nháp / CV guard cho TV3 (<code>116ee26</code>, <code>2b1bd61</code>). Lớp <code>FileService</code> dùng <code>BoundedReadStream</code> kiểm soát 8 category upload, chống giả mạo <code>Content-Length</code>, tính băm <code>SHA-256</code> và tự dọn tệp dở khi lỗi.</p>

        {h2("5.5", "TV5 — Nam: Rubric, Evaluation, Outbox Email & Dashboard")}
        <p>Quản lý <code>Evaluations</code>, <code>Notifications</code>, <code>NotificationEmailOutbox</code>. <code>ScoringCalculator</code> xử lý trọng số động từng đợt (TTCS <code>40/20/40</code>, TTTN <code>30/30/40</code>), giữ 2 chữ số thập phân từng tiêu chí và làm tròn điểm tổng <code>half-up</code>. <code>UnlockAsync</code> bắt buộc lý do, ghi <code>AuditLog</code> và kích hoạt thu hồi chứng nhận <code>BR-19</code> ở <code>BlockchainService</code>. <code>DashboardService</code> được tối ưu SQL và nối API <code>email-outbox/failed</code> + <code>retry</code> lên giao diện Admin.</p>
        """
    )

    # ---------------- Ch 6: Blockchain Hardhat EVM 31337 ----------------
    sol_code = load_code_snippet("backend/contracts/InternshipRegistry.sol", 1, 58)
    ch6 = ch_block(
        "Chương 6 · Blockchain & Chứng nhận số",
        "6. HỆ THỐNG BLOCKCHAIN (INTERNSHIPREGISTRY.SOL & HARDHAT EVM 31337)",
        f"""
        {h2("6.1", "Nguyên tắc thiết kế & kiến trúc hợp đồng thông minh")}
        <p>Blockchain trong hệ thống đóng vai trò <b>sổ cái chống sửa đổi chứng nhận (tamper-evident registry)</b>: tuyệt đối <b>không lưu thông tin cá nhân (PII)</b> lên chuỗi (<code>BR-18</code>). Chỉ ghi bộ đôi <code>recordId (bytes32)</code> ngẫu nhiên và <code>dataHash (bytes32 = SHA-256)</code> của file chứng nhận JSON/PDF.</p>
        {figure(svg_blockchain_seq(), "Hình 6.1. Trình tự cấp chứng nhận bất đồng bộ từ API → Queue → Worker → Hardhat EVM 31337")}
        <pre>{sol_code}</pre>
        <p style="font-size:8pt;color:#475569;margin-top:-1.5mm"><i>Trích đoạn backend/contracts/InternshipRegistry.sol (dòng 1–58, Solidity ^0.8.24 + OpenZeppelin AccessControl).</i></p>

        {h2("6.2", "So sánh môi trường Polygon Amoy (80002) vs Live Hardhat EVM (31337)")}
        {table_html(
            ["Thông số kỹ thuật", "Polygon Amoy Testnet (Tham chiếu cũ)", "Hardhat EVM nội bộ VPS (Live 02/01/2027)"],
            [
                ["Cờ cấu hình backend", "BLOCKCHAIN_SIM=false (cần POL thật/faucet)", "BLOCKCHAIN_SIM=false (EVM thật 100%, miễn phí)"],
                ["ChainId & RPC", "80002 · Public RPC (thỉnh thoảng rate-limit)", "31337 · http://internship-hardhat:8545 (mạng nội bộ)"],
                ["Địa chỉ Contract", "0xE0454e4131E3e579e899E355371E3E7578180ef1", "0x5FbDB2315678afecb367f032d93F642f64180aa3 (2.855 B)"],
                ["Ví phát hành (ISSUER_ROLE)", "0x67151f22a6a64fC5C0D8d8E18149557b0caE3CB1", "0xf39Fd6e51aad88F6F4ce6aB8827279cffFb92266 (đã cấp DB)"],
                ["Phí gas & độ trễ", "Phụ thuộc faucet POL test & block công khai", "10.000 ETH test sẵn · gasUsed 95.822–95.834 · tức thời"],
                ["Bảo mật cổng mạng", "Internet public", "Cổng 8545 KHÔNG mở ra ngoài internet"],
            ],
            col_widths=["25%", "37%", "38%"],
            caption="Bảng 6.1. Đối chiếu hai cấu hình Blockchain của dự án"
        )}

        {h2("6.3", "Kết quả kiểm chứng Live Zero-Mock (15 bản ghi on-chain thật)")}
        <ul>
          <li><b>Phân bổ 15 bản ghi (block 18):</b> <code>12</code> <code>Certificate Confirmed</code> (<code>SV001</code>, <code>SV006–SV014</code>, <code>SV015</code> mới, <code>SV017</code>), <code>1</code> <code>Certificate Revoked</code> (<code>SV015</code> cũ), <code>1</code> <code>FinalReportHash Confirmed</code> (<code>SV012</code>) và <code>1</code> <code>EvaluationHash Confirmed</code> (<code>SV012</code>).</li>
          <li><b>Độ chính xác xác minh SHA-256:</b> <code>11/11</code> receipt thật (<code>status=0x1</code>), <code>11/11</code> tải JSON chứng nhận <code>HTTP 200</code>, <b><code>12/12</code> file gốc verify <code>Valid</code></b>, <b><code>12/12</code> file thêm 1 dấu cách phát hiện <code>Mismatch</code></b>, <code>5/5</code> kiểm tra bảo mật/RBAC/IDOR PASS.</li>
          <li><b>Mẫu kiểm tra công khai trên <code>/xac-minh</code> (đã xác nhận live 02/01/2027 qua Netlify HTTPS):</b></li>
        </ul>
        {table_html(
            ["Kịch bản", "RecordId (rút gọn hiển thị đầy đủ mã)", "txHash", "Kết quả live"],
            [
                ["SV012 Hợp lệ", "42f19f7848b583d5af06c17d026fe081eda7541890ed8b8af1c3cef5ddef85a4", "0x358995afc98e9c8acac201815829dd1266f874f0aa31412e1b6ea5810b2c38d0", "200 · Valid (31337)"],
                ["SV015 Đã thu hồi", "4607b2d08283fe2d73adf97622cdf41ee7964378de8654ca1302f84128c1e866", "0x74b614f68e9697a1f461bbe16e24009f7a2d9074af1cb049e7a830a63d2006e8", "200 · Revoked + Lý do"],
                ["SV015 Cấp lại", "a34cf67d1e41574f1f20b61e596c9981073f98327d225f5b46778ef51677916b", "0xab3cd5a61be25db8e5be8a05e31524bde17d6b2d8b3d6a2fb91bc2f1114f76ef", "200 · Valid (31337)"],
            ],
            col_widths=["15%", "34%", "35%", "16%"],
            small=True,
            caption="Bảng 6.2. Các bản ghi Blockchain thật để hội đồng xác minh trực tuyến"
        )}
        """
    )

    # ---------------- Ch 7: Hybrid RAG Chatbot ----------------
    ch7 = ch_block(
        "Chương 7 · Trợ lý ảo Hybrid RAG Chatbot",
        "7. KIẾN TRÚC RAG CHATBOT (QDRANT v1.13.4 + GEMINI 3.5 FLASH-LITE)",
        f"""
        {h2("7.1", "Pipeline truy xuất lai (Hybrid Dense + BM25 + RRF + Guard)")}
        {figure(svg_rag_pipeline(), "Hình 7.1. Luồng xử lý câu hỏi Hybrid RAG có chống Prompt Injection và Fallback an toàn")}
        <p>Hệ thống không dùng LLM trả lời tự do mà buộc đi qua chuỗi <b>7 bước xác định</b> trong <code>RagChatService.cs</code>:</p>
        <ol>
          <li><b>Pre-Retrieval Security Guard (<code>0 ms</code>):</b> Chặn Prompt Injection, jailbreak và yêu cầu vượt quyền trước khi chạm kho vector hay DB.</li>
          <li><b>Query Expansion &amp; Multi-turn:</b> Chuẩn hóa viết tắt/không dấu tiếng Việt (<code>sv</code>, <code>cntt</code>, <code>khmt</code>, <code>tcnh</code>, <code>sptin</code>, <code>ttcs</code>, <code>tttn</code>, <code>cty</code>) và kết hợp ngữ cảnh câu hỏi trước.</li>
          <li><b>Normalized Answer Cache:</b> Tra cứu khóa chuẩn hóa ngay trước truy xuất, đạt độ trễ <b><code>0,86–1,17 ms</code></b> khi hit cache.</li>
          <li><b>Hybrid Retrieval:</b> Kết hợp <b>Qdrant v1.13.4 HNSW Cosine</b> (<code>768d</code> với <code>gemini-embedding-001</code>, fallback <code>1024d</code> local hash) + <b>Okapi BM25</b> (<code>k1=1.5, b=0.75</code>) trộn bằng <b>RRF (<code>k=60</code>)</b>, <code>top_k = 5</code>, <code>MinScore = 0.28</code> và <b>Per-Document Diversity Cap (<code>maxPerDoc = 2</code>)</b>.</li>
          <li><b>Business Context (Read-only SQL):</b> Truy xuất dữ liệu thực tập/tin tuyển dụng/điểm theo đúng <code>Role + UserId</code> người hỏi (không rò rỉ dữ liệu SV/DN khác).</li>
          <li><b>Generation:</b> Sinh câu trả lời bằng <b>Gemini <code>gemini-3.5-flash-lite</code></b> (<code>thinkingLevel = "minimal"</code>) — <b>tuyệt đối chỉ dùng cho Chatbot</b>; tự fallback sang <code>AnswerComposer</code> trích xuất nếu mất mạng hoặc gặp HTTP 429.</li>
          <li><b>Citation &amp; Telemetry:</b> Đính kèm trích dẫn bấm được (<code>citations_json</code>), câu hỏi gợi ý nối tiếp, <code>vectorBackend</code>, <code>latencyMs</code>, <code>fromCache</code>, <code>mode</code>.</li>
        </ol>

        {h2("7.2", "Kho tri thức, ma trận RBAC 5 vai trò & kết quả kiểm chứng")}
        {table_html(
            ["Chỉ số / Kịch bản", "Giá trị đo thực tế", "Môi trường & Ghi chú"],
            [
                ["Số tài liệu chuẩn", "36 tài liệu (26 core + 10 KbMarkdown)", "Tự đồng bộ & reindex khi Admin sửa/ẩn"],
                ["Số vector Qdrant HNSW", "105 vector (768d Cosine)", "Container internship-qdrant (23,6 MiB / 512 MiB)"],
                ["Admin KB Benchmark", "20/20 PASS (100%) · Avg 334,47 ms", "Đủ 5 vai trò, viết tắt sâu, Injection, Multi-turn"],
                ["Stress Live 5 vai trò", "30/30 PASS (100%) · P50 1.870 ms", "0 HTTP 5xx, Cache hit 0,92–1,17 ms"],
                ["Live Browser E2E (Netlify)", "grounded=true · ~1,4 s", "Kiểm trực tiếp cả 4 vai trò admin/gv001/sv006/hr"],
            ],
            col_widths=["28%", "34%", "38%"],
            caption="Bảng 7.1. Thông số vận hành thực tế của phân hệ RAG Chatbot"
        )}
        """
    )

    # ---------------- Ch 8: OCR Modal GPU ----------------
    modal_snip = load_code_snippet("ai-worker/modal_worker.py", 1, 32)
    ch8 = ch_block(
        "Chương 8 · OCR & Vision Zero-Mock (Modal GPU)",
        "8. PHÂN HỆ OCR & TRÍCH XUẤT GIẤY TỜ (MODAL GPU L4 → T4, QWEN3.5-4B)",
        f"""
        {h2("8.1", "Kiến trúc Worker GPU không lưu dữ liệu & 3 chế độ provider")}
        {figure(svg_ocr_pipeline(), "Hình 8.1. Pipeline OCR P1 Zero-Mock chạy nền trên Modal GPU, không chạm timeout 26s của Netlify")}
        <p>Thiết kế tuân thủ chặt chẽ nguyên tắc <b>không mock trong production</b> (đã xóa hẳn <code>MockDocumentExtractionProvider.cs</code> khỏi <code>backend/src/</code>). Chỉ tồn tại 3 provider rõ ràng:</p>
        {table_html(
            ["Provider", "Lớp triển khai", "Vai trò & Hành vi"],
            [
                ["modal (Live VPS)", "ModalDocumentExtractionProvider.cs", "Gọi HTTPS đồng bộ bảo vệ Proxy Auth tới GPU L4→T4 (Qwen3.5-4B BF16/FP16), Content-Length tường minh, zeroRetention=true"],
                ["disabled (Mặc định)", "DisabledDocumentExtractionProvider.cs", "Fail-closed sạch (HTTP 400 cho P1.1, bỏ qua P1.2, vẫn bóc text digital PDF bằng PdfPig CPU)"],
                ["gemini (Tùy chọn dự phòng)", "GeminiVisionDocumentExtractionProvider.cs", "KHÔNG bật trên production hiện tại; giữ sẵn phòng khi cần chuyển đổi chủ động"],
            ],
            col_widths=["23%", "33%", "44%"],
            caption="Bảng 8.1. Ba provider trích xuất tài liệu Zero-Mock"
        )}
        <pre>{modal_snip}</pre>
        <p style="font-size:8pt;color:#475569;margin-top:-1.5mm"><i>Trích đoạn ai-worker/modal_worker.py (dòng 1–32, thiết kế zero-retention, min_containers=0, scaledown_window=60).</i></p>

        {h2("8.2", "Tối ưu RAM cho VPS 4 GB & kết quả chạy thật trên Live VPS")}
        <ul>
          <li><b>Tối ưu RAM &amp; chống kẹt:</b> <code>DocumentExtractionWorker</code> xử lý <code>maxItems = 1</code> + gọi <code>Array.Clear(bytes)</code> ngay sau khi gửi → RAM <code>internship-api</code> chỉ đỉnh <code>189,9 MiB</code>; <code>RecoverStaleProcessingJobsAsync</code> tự khôi phục job kẹt khi CI/CD redeploy container; giới hạn <code>MaxActiveJobsPerUser = 3</code> chống spam credit GPU.</li>
          <li><b>Kiểm chứng live (<code>GET /api/extractions/stats</code> &amp; SQL Server):</b> <b>5 job <code>BusinessLicense</code> thật</b> từ đăng ký doanh nghiệp mới, <code>pendingJobs = 0</code>, <code>failedJobs = 0</code>, <code>avgLatencyMs = 11.703,2 ms</code> (<code>11.645–11.779 ms</code>), trích xuất đúng MST, từ chối bịa tên/địa chỉ/đại diện khi thiếu chữ (gắn cờ <code>MISSING_NAME → NeedsReview</code>), bấm <i>Quét lại</i> hit <b>cache SHA-256</b> tức thời; hiển thị thẻ Việt hóa + <code>byTask</code> trên <code>/app/thong-ke</code>.</li>
          <li><b>Bộ kiểm thử P1:</b> <code>12</code> unit test mới (<code>234/234</code> toàn Backend), <code>6/6</code> <code>ai-worker/test_worker_logic.py</code>, <b><code>11/11</code> <code>acceptance_p1_ocr.py</code></b> (consent 400, 5 cờ mismatch/MST/địa chỉ, 5/5 RBAC/IDOR, retry 500, GPU down 503 vẫn không ảnh hưởng API lõi).</li>
        </ul>
        """
    )

    # ---------------- Ch 9: Performance, Security & QA ----------------
    ch9 = ch_block(
        "Chương 9 · Hiệu năng, bảo mật & QA",
        "9. TỐI ƯU HIỆU NĂNG 5.000 REQUEST, BẢO MẬT SEC-01..14 VÀ MCP",
        f"""
        {h2("9.1", "Tối ưu PublicPortalCache & kết quả đo tải 5.000 request (100 CCU)")}
        <p>Điểm nghẽn lớn nhất phát hiện khi đo tải 9 endpoint thực tế (<code>load_test_5000req.py</code>) là <code>GET /api/public/portal</code> (<code>460.574 bytes</code> JSON đồ thị 234 doanh nghiệp) bị <code>System.Text.Json</code> serialize lại từ đầu trên mỗi request. Nhóm đã bổ sung cache <b><code>byte[]</code> UTF-8 JSON đã serialize</b> trả thẳng qua <code>Results.Bytes(...)</code> và gỡ lệnh gọi trùng <code>UseRateLimiter()</code>.</p>
        {figure(svg_load_chart(), "Hình 9.1. Biểu đồ so sánh hiệu năng trước và sau tối ưu (5.000 request, 100 CCU, 0 lỗi 5xx)")}
        {table_html(
            ["Chỉ số tải", "Trước tối ưu", "Sau tối ưu", "Thay đổi"],
            [
                ["Tỷ lệ thành công", "5.000 / 5.000 (200 OK)", "5.000 / 5.000 (200 OK)", "0 lỗi 5xx"],
                ["Tổng thời lượng", "7,98 s", "6,97 s", "−12,7%"],
                ["Throughput (RPS)", "626,9 req/s", "717,4 req/s", "+14,4%"],
                ["Độ trễ trung bình (Avg)", "139,91 ms", "137,61 ms", "−1,6%"],
                ["Phân vị P95 (SLA < 500 ms)", "710,17 ms (chưa đạt)", "356,92 ms (ĐẠT SLA)", "−49,7%"],
                ["Phân vị P99", "839,11 ms", "625,14 ms", "−25,5%"],
                ["Riêng /api/public/portal", "P50 686,81 ms · P95 863,68 ms", "Nhanh hơn 6,9× Avg / −78% P95", "Đột phá lớn nhất"],
            ],
            col_widths=["28%", "25%", "27%", "20%"],
            caption="Bảng 9.1. Số liệu thực đo trước/sau tối ưu tải 5.000 request (báo cáo 26/12/2026)"
        )}

        {h2("9.2", "Tóm tắt kiểm thử bảo mật SEC-01..SEC-14 (14/14 PASS)")}
        <p>Bộ kiểm thử <code>acceptance_security_edge_cases.py</code> kiểm tra toàn diện SQLi/XSS (6 API), biên GUID/enum/pagination (<code>Clamp ≤ 500</code>), upload cấm (<code>.exe/.html/.svg</code>, path traversal, magic bytes), JWT giả/thiếu Bearer (6/6 <code>401</code>), IDOR chéo doanh nghiệp VNG↔FPT (<code>403/404</code>), biên Blockchain, 5 luồng <code>publish</code> song song (<code>5×204</code>), điểm biên (<code>-0.01/10.01</code>), CMS ImageUrl, CORS preflight và cách ly <code>/applications/company</code> — <b>14/14 PASS, 0 lỗi 500</b>.</p>

        {h2("9.3", "Công cụ phát triển MCP (dthu-ui)")}
        {figure(svg_mcp_arch(), "Hình 9.2. Sơ đồ MCP dthu-ui hỗ trợ lập trình UI (phân biệt rõ với AI runtime)")}
        """
    )

    # ---------------- Ch 10: DevOps, CI/CD 22 Jobs & Deployment ----------------
    ci_rows = [[j["stage"], f"<code>{ESC(j['id'])}</code>", ESC(j["name"]), ESC(j["needs"] or "—"), f"L{j['line']}"] for j in ci_jobs]
    ch10 = ch_block(
        "Chương 10 · DevOps, Git, CI/CD & Triển khai",
        "10. DOCKER, NETLIFY PROXY, GIT VÀ CI/CD 11 TẦNG / 22 JOB",
        f"""
        {h2("10.1", "Kiến trúc triển khai Production (Netlify + ZCloudViet VPS)")}
        {figure(svg_deploy_topology(), "Hình 10.1. Hạ tầng triển khai thực tế: Netlify CDN Proxy /api → VPS 4 container Docker")}
        <pre>{load_code_snippet("netlify.toml", 1, 25)}</pre>
        <p style="font-size:8pt;color:#475569;margin-top:-1.5mm"><i>Toàn bộ cấu hình netlify.toml định tuyến /api/* về VPS trước SPA fallback /* → /index.html.</i></p>

        {h2("10.2", "Đường ống CI/CD 11 tầng / 22 job (.github/workflows/ci.yml)")}
        {figure(svg_cicd_dag(), "Hình 10.2. Sơ đồ DAG đầy đủ 11 tầng / 22 job của GitHub Actions")}
        {table_html(
            ["Tầng", "Job ID", "Tên hiển thị", "Phụ thuộc (needs)", "Dòng"],
            ci_rows,
            col_widths=["11%", "21%", "30%", "31%", "7%"],
            small=True, raw_cells=True,
            caption=f"Bảng 10.1. Đặc tả toàn bộ {len(ci_jobs)} job tự động hóa CI/CD"
        )}

        {h2("10.3", "Quy trình Git phân nhánh & đóng góp 5 thành viên")}
        {figure(svg_git_branch_flow(), "Hình 10.3. Luồng Git branch → develop → PR → main → auto back-sync")}
        {figure(svg_author_bar_chart(author_stats), "Hình 10.4. Thống kê commit non-merge theo 5 thành viên (all refs)")}
        """
    )

    # ---------------- Appendix A: ALL 149 API Endpoints ----------------
    ep_rows = [[str(i), e["method"], e["path"], e["auth"], f"L{e['line']}"] for i, e in enumerate(endpoints, 1)]
    app_a = ch_block(
        "Phụ lục A · Hợp đồng REST API đầy đủ",
        f"PHỤ LỤC A. DANH MỤC TOÀN BỘ {len(endpoints)} ENDPOINT API (ENDPOINTS.CS)",
        f"""
        <p>Danh mục dưới đây được <b>trích xuất tự động bằng bộ phân tích tĩnh</b> từ <code>backend/src/Internship.Api/Endpoints/Endpoints.cs</code> tại commit <code>f051d0e</code> (tổng <b>{len(endpoints)} route</b>). Việc sinh tự động đảm bảo tài liệu luôn khớp 100% mã nguồn thực tế.</p>
        {table_html(["#", "Method", "Đường dẫn API", "Quyền", "Dòng"], ep_rows, col_widths=["6%", "10%", "60%", "15%", "9%"], small=True)}
        """
    )

    # ---------------- Appendix B: Code Inventory & Git Summary ----------------
    pr_rows = [[p[0], p[1], p[2], p[3], p[4], p[5]] for p in PRS_DATA]
    dev_rows = [[c["sha"], c["date"], c["author"], c["subject"]] for c in commits_dev[:45]]
    app_b = ch_block(
        "Phụ lục B · Danh mục mã nguồn, PR & Git",
        "PHỤ LỤC B. DANH MỤC FILE BACKEND/FRONTEND, 11 PR VÀ COMMIT TIÊU BIỂU",
        f"""
        {h2("B.1", "Danh sách 11 Pull Request (GitHub)")}
        {table_html(["PR", "Trạng thái", "Tác giả", "Luồng nhánh", "Ngày merge", "Nội dung"], pr_rows, col_widths=["6%", "14%", "15%", "19%", "11%", "35%"], small=True)}
        {h2("B.2", "45 commit non-merge gần nhất trên develop (mới → cũ)")}
        {table_html(["SHA", "Ngày", "Tác giả", "Thông điệp commit"], dev_rows, col_widths=["9%", "12%", "17%", "62%"], small=True)}
        {h2("B.3", f"Danh mục rút gọn tệp mã nguồn Backend ({len(be_files)} file C#)")}
        {table_html(["Đường dẫn tệp", "Dòng"], be_files, col_widths=["84%", "16%"], small=True)}
        """
    )

    # ---------------- Appendix C: Frontend & Mobile Inventory ----------------
    app_c = ch_block(
        "Phụ lục C · Danh mục Frontend & Mobile",
        "PHỤ LỤC C. DANH MỤC TỆP GIAO DIỆN WEB (REACT 19) VÀ MOBILE (EXPO)",
        f"""
        {h2("C.1", f"Toàn bộ tệp Frontend Web ({len(fe_files)} file TS/TSX)")}
        {table_html(["Đường dẫn tệp", "Dòng"], fe_files, col_widths=["84%", "16%"], small=True)}
        {h2("C.2", f"Toàn bộ tệp Mobile Expo ({len(mb_files)} file TS/TSX)")}
        {table_html(["Đường dẫn tệp", "Dòng"], mb_files, col_widths=["84%", "16%"], small=True)}
        """
    )

    # ---------------- References & Conclusion ----------------
    refs = ch_block(
        "Tài liệu tham khảo & kết luận",
        "TÀI LIỆU THAM KHẢO VÀ KẾT LUẬN KỸ THUẬT",
        f"""
        {h2("", "Tài liệu tham khảo (đánh số liên tục [1]–[16])")}
        <div class="refs">
          <p>[1] Nhóm dự án DThU. <i>BA_He_thong_Quan_ly_Thuc_tap.md</i> (Phiên bản 1.6, 02/01/2027) và <i>docs/README.md</i>.</p>
          <p>[2] Nhóm dự án DThU. Bộ báo cáo 5 thành viên (<i>docs/ba/</i>, <i>docs/bao-cao/</i>) và chuyên đề (<i>docs/chuyen-de/</i>).</p>
          <p>[3] Microsoft. <i>ASP.NET Core Minimal APIs &amp; JWT Bearer Authentication (.NET 10)</i>. https://learn.microsoft.com/en-us/aspnet/core/</p>
          <p>[4] Microsoft. <i>Entity Framework Core 10 — Handling Concurrency Conflicts</i>. https://learn.microsoft.com/en-us/ef/core/saving/concurrency</p>
          <p>[5] React Team. <i>React 19 Documentation</i>. https://react.dev/</p>
          <p>[6] Vite &amp; Tailwind CSS. <i>Vite 8 &amp; Tailwind CSS v4 Documentation</i>. https://vite.dev/ · https://tailwindcss.com/docs</p>
          <p>[7] Expo &amp; React Native. <i>Expo SDK 58 &amp; Router Documentation</i>. https://docs.expo.dev/</p>
          <p>[8] OpenZeppelin. <i>Contracts 5.x AccessControl</i> &amp; Hardhat. https://docs.openzeppelin.com/contracts/5.x/access-control</p>
          <p>[9] Nethereum. <i>Nethereum 7.1 .NET Ethereum Integration</i>. https://docs.nethereum.com/</p>
          <p>[10] Qdrant. <i>Vector Database &amp; HNSW Indexing</i>. https://qdrant.tech/documentation/</p>
          <p>[11] Google AI for Developers. <i>Gemini API &amp; Embeddings</i>. https://ai.google.dev/gemini-api/docs</p>
          <p>[12] Modal Labs. <i>Serverless GPU &amp; Webhook Proxy Auth</i>. https://modal.com/docs/guide/webhook-proxy-auth</p>
          <p>[13] GitHub. <i>GitHub Actions Workflow Syntax</i>. https://docs.github.com/en/actions/reference/workflows-and-actions/workflow-syntax</p>
          <p>[14] Docker &amp; Netlify. <i>Docker Compose in Production &amp; Netlify Rewrites/Proxies</i>.</p>
          <p>[15] OWASP. <i>API Security Top 10 (2023)</i> &amp; <i>ASVS</i>. https://owasp.org/API-Security/</p>
          <p>[16] W3C &amp; MCP. <i>WCAG 2.2</i> (https://www.w3.org/TR/WCAG22/) · <i>MCP Architecture 2024-11-05</i>.</p>
        </div>

        {h2("", "Kết luận kỹ thuật")}
        <p>Hệ thống đã chứng minh tính khả thi và độ chín kỹ thuật trên toàn bộ các lớp của học phần <b>Công nghệ Web</b> hiện đại: <b>Clean Architecture .NET 10 ({len(endpoints)} API, {len(entities)} entity)</b>, <b>React 19 + Vite 8 + Mobile Expo</b>, <b>SQL Server 2022 tối ưu tải 5.000 request (P95 356,92 ms)</b>, <b>Blockchain Hardhat EVM 31337 thật (15 bản ghi on-chain)</b>, <b>Hybrid RAG Chatbot (Qdrant 105 vector + Gemini 3.5 Flash-Lite)</b>, <b>OCR Zero-Mock trên Modal GPU (Qwen3.5-4B)</b> và <b>CI/CD 11 tầng / 22 job</b> triển khai live trên Netlify &amp; VPS.</p>
        """
    )

    body = (
        build_cover(
            "CÔNG NGHỆ WEB",
            "Kiến trúc Clean Architecture .NET 10 · React 19 + Expo · SQL Server 2022 · Qdrant RAG · Modal GPU OCR · Hardhat EVM 31337 · CI/CD 22 job",
            "<b>Mã nguồn:</b> github.com/buidi2004/web-technology-and-project-management &nbsp;|&nbsp; <b>Live:</b> dthu-internship.netlify.app",
        )
        + exec_summary
        + toc_html
        + ch1 + ch2 + ch3 + ch4 + ch5 + ch6 + ch7 + ch8 + ch9 + ch10
        + app_a + app_b + app_c + cnw_extra_chapters() + refs
    )
    return f"""<!DOCTYPE html><html lang="vi"><head><meta charset="utf-8"><title>Báo cáo Công nghệ Web — DThU</title><style>{base_css("Hệ thống quản lý & đăng ký thực tập DThU · Công nghệ web")}</style></head><body>{body}</body></html>"""


TOC_MARKERS = [
    ("CHƯƠNG", "1. KIẾN TRÚC TỔNG THỂ, CLEAN ARCHITECTURE VÀ BẢN ĐỒ MÃ NGUỒN", True),
    ("CHƯƠNG", "2. KIẾN TRÚC BACKEND ASP.NET CORE 10, XÁC THỰC JWT VÀ BẢO MẬT", True),
    ("CHƯƠNG", "3. KIẾN TRÚC CƠ SỞ DỮ LIỆU SQL SERVER 2022 VÀ 29 THỰC THỂ", True),
    ("CHƯƠNG", "4. KIẾN TRÚC FRONTEND REACT 19, MOBILE EXPO VÀ ĐỒNG BỘ BE ↔ FE", True),
    ("CHƯƠNG", "5. CHI TIẾT DỊCH VỤ, API & LUỒNG XỬ LÝ CỦA 5 THÀNH VIÊN", True),
    ("CHƯƠNG", "6. HỆ THỐNG BLOCKCHAIN (INTERNSHIPREGISTRY.SOL & HARDHAT EVM 31337)", True),
    ("CHƯƠNG", "7. KIẾN TRÚC RAG CHATBOT (QDRANT v1.13.4 + GEMINI 3.5 FLASH-LITE)", True),
    ("CHƯƠNG", "8. PHÂN HỆ OCR & TRÍCH XUẤT GIẤY TỜ (MODAL GPU L4 → T4, QWEN3.5-4B)", True),
    ("CHƯƠNG", "9. TỐI ƯU HIỆU NĂNG 5.000 REQUEST, BẢO MẬT SEC-01..14 VÀ MCP", True),
    ("CHƯƠNG", "10. DOCKER, NETLIFY PROXY, GIT VÀ CI/CD 11 TẦNG / 22 JOB", True),
    ("", "PHỤ LỤC A. DANH MỤC TOÀN BỘ 149 ENDPOINT API (ENDPOINTS.CS)", True),
    ("", "PHỤ LỤC B. DANH MỤC FILE BACKEND/FRONTEND, 11 PR VÀ COMMIT TIÊU BIỂU", True),
    ("", "PHỤ LỤC C. DANH MỤC TỆP GIAO DIỆN WEB (REACT 19) VÀ MOBILE (EXPO)", True),
    ("", "PHỤ LỤC D. PHÂN TÍCH API THEO 5 THÀNH VIÊN & TRÍCH ĐOẠN MÃ NGUỒN", True),
    ("", "PHỤ LỤC E. TRÍCH ĐOẠN CẤU HÌNH PRODUCTION, CI/CD, GPU & SOLIDITY", True),
    ("", "TÀI LIỆU THAM KHẢO VÀ KẾT LUẬN KỸ THUẬT", True),
]


if __name__ == "__main__":
    pages = compile_two_pass_pdf(build_html, OUT_PDF, TOC_MARKERS, "dthu_cnw_v2")
    print(f"GENERATED: {OUT_PDF} -> {pages} pages ({OUT_PDF.stat().st_size // 1024} KB)")
