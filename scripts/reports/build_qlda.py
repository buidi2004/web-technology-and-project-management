# -*- coding: utf-8 -*-
"""Build Report 1: BÁO CÁO HỌC PHẦN QUẢN LÝ DỰ ÁN (target 52-62 dense A4 pages)."""
from __future__ import annotations

import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from common import (
    ESC, PRS_DATA, ROOT, TEAM_MEMBERS, badge, base_css, build_cover, callout,
    compile_two_pass_pdf, figure, kpi_grid, load_author_stats,
    load_branch_only_commits, load_ci_jobs, load_endpoints, load_entities,
    load_git_commits, render_toc_page, svg_author_bar_chart, svg_change_control,
    svg_cicd_dag, svg_clean_arch, svg_context_diagram, svg_deploy_topology,
    svg_gantt_16w, svg_git_branch_flow, svg_internship_lifecycle, svg_load_chart,
    svg_mcp_arch, svg_ocr_pipeline, svg_rag_pipeline, svg_use_case, svg_wbs_tree,
    table_html,
)
from extra_sections import qlda_extra_chapters

OUT_PDF = ROOT / "docs/exports/BaoCao_QuanLyDuAn_DThU_2026_2027.pdf"


def ch_header(kicker: str, title: str) -> str:
    return f'<div class="chapter-break"><div class="chapter-kicker">{ESC(kicker)}</div><h1 class="chapter-title">{ESC(title)}</h1></div>'


def ch_block(kicker: str, title: str, inner_html: str) -> str:
    return f'<div class="chapter-break"><div class="chapter-kicker">{ESC(kicker)}</div><h1 class="chapter-title">{ESC(title)}</h1>{inner_html}</div>'


def h2(code: str, title: str) -> str:
    return f'<h2 class="sec-title">{ESC(code)} {ESC(title)}</h2>'


def h3(title: str) -> str:
    return f'<h3 class="sub-title">{ESC(title)}</h3>'


def build_html(toc_entries) -> str:
    commits_dev = load_git_commits(non_merge=True, all_refs=False)
    commits_merge = load_git_commits(non_merge=False, all_refs=False)
    commits_branch = load_branch_only_commits()
    author_stats = load_author_stats(all_refs=True)
    ci_jobs = load_ci_jobs()
    endpoints = load_endpoints()
    entities = load_entities()

    toc_markers_html = render_toc_page(toc_entries)

    # ---------------- Front matter: Summary & Method ----------------
    exec_summary = ch_block(
        "Tổng quan điều hành",
        "TÓM TẮT VÀ PHƯƠNG PHÁP THỰC HIỆN",
        f"""
        <p>Báo cáo học phần <b>Quản lý Dự án</b> trình bày toàn bộ quy trình lập kế hoạch, tổ chức nhóm <b>5 thành viên</b>, quản trị phạm vi, tiến độ, chi phí, rủi ro, thay đổi, chất lượng, cấu hình mã nguồn <b>Git</b>, đường ống tự động <b>CI/CD 11 tầng / 22 job</b> và vận hành thực tế (<b>Live Production</b>) cho <b>Hệ thống Web và Mobile Quản lý &amp; Đăng ký Thực tập Sinh viên Trường Đại học Đồng Tháp (DThU)</b>.</p>
        {kpi_grid([
            ("5 TV", "Quy mô nhóm", "Đủ 5 báo cáo & nhánh Git"),
            (f"{len(commits_dev)}+{len(commits_branch)}", "Commit non-merge", f"{len(commits_merge)} merge · 11 PR"),
            ("22 job", "CI/CD DAG 11 tầng", "4 check bảo vệ main"),
            ("298 user", "Dữ liệu live VPS", "15 bản ghi BC · 5 OCR thật"),
        ])}
        {h2("0.1", "Điểm khác biệt và nguồn dữ liệu đối chiếu")}
        <p>Khác với các bản nháp kế hoạch ban đầu (mốc BA v1.5 ngày 16/12/2026), ấn bản cập nhật ngày <b>02/01/2027 (BA v1.6)</b> được biên soạn trực tiếp từ <b>4 nguồn bằng chứng kiểm chứng được</b> trong kho mã nguồn <code>buidi2004/web-technology-and-project-management</code>:</p>
        {table_html(
            ["Nguồn bằng chứng", "Đường dẫn / Định danh", "Nội dung đối chiếu", "Mức độ tin cậy"],
            [
                ["BA tổng thể & 5 BA chi tiết", "BA_He_thong_Quan_ly_Thuc_tap.md (v1.6), docs/ba/BA_ThanhVien1..5.md", "Mục tiêu, vai trò, 28 quy tắc BR-01..BR-28, API contract, cấu trúc nhóm 5 thành viên", "Đường cơ sở nghiệp vụ"],
                ["5 Báo cáo nghiệm thu & 4 chuyên đề", "docs/bao-cao/*.md, docs/chuyen-de/*.md", "Số liệu unit test, E2E SQL Server 2022, tải 5.000 req, security 14/14, OCR P1, audit BE↔FE", "Bằng chứng kiểm thử"],
                ["Lịch sử Git & GitHub PR", f"git log ({len(commits_dev)} commit develop, {len(commits_branch)} commit nhánh phụ, PR #1–#11)", "Ai làm gì, thời điểm bàn giao, revert quyết định kiến trúc, merge tích hợp liên nhóm", "Bằng chứng cấu hình"],
                ["Hạ tầng CI/CD & Live Production", ".github/workflows/ci.yml, docker-compose.prod.yml, netlify.toml, VPS 180.93.154.231", "22 job tự động, container RAM thực tế, Modal GPU OCR, Gemini RAG Qdrant, Hardhat EVM 31337", "Bằng chứng vận hành"],
            ],
            col_widths=["22%", "30%", "31%", "17%"],
            caption="Bảng 0.1. Bốn nguồn bằng chứng đối chiếu trong báo cáo Quản lý Dự án"
        )}
        {h2("0.2", "Nguyên tắc phân biệt ranh giới công nghệ & trạng thái")}
        {callout(
            "Ranh giới kiến trúc vận hành thực tế (02/01/2027)",
            "<ul><li><b>OCR / Vision (P1):</b> Chạy duy nhất trên <b>Modal GPU (L4 → T4)</b> với model <code>qwen3.5-4b-bf16</code> (<code>OCR_PROVIDER=modal</code>, <code>zeroRetention=true</code>), tuyệt đối <b>không</b> dùng Gemini cho OCR production.</li>"
            "<li><b>RAG Chatbot (Trợ lý ảo):</b> <b>Gemini <code>gemini-3.5-flash-lite</code></b> chỉ dùng cho luồng hỏi đáp RAG kết hợp <b>Qdrant v1.13.4 HNSW</b> (<code>36</code> tài liệu / <code>105</code> vector).</li>"
            "<li><b>Blockchain (Chứng nhận số):</b> Production vận hành <b>Hardhat EVM thật (<code>chainId: 31337</code>, <code>BLOCKCHAIN_SIM=false</code>)</b> tại <code>0x5FbDB231...0aa3</code> với <code>15</code> bản ghi on-chain thật. Polygon Amoy (<code>80002</code>) được giữ làm tham chiếu testnet công khai tùy chọn.</li>"
            "<li><b>An toàn bí mật:</b> Báo cáo tuyệt đối không chứa mật khẩu, API key, token truy cập hay private key.</li></ul>",
            tone="ok",
        )}
        {h2("0.3", "Danh mục ký hiệu viết tắt & cấu trúc báo cáo")}
        {table_html(
            ["Ký hiệu", "Ý nghĩa đầy đủ", "Ký hiệu", "Ý nghĩa đầy đủ"],
            [
                ["TTCS / TTTN", "Thực tập công sở / Thực tập tốt nghiệp", "RBAC / IDOR", "Phân quyền theo vai trò / Truy cập đối tượng trái phép"],
                ["GVHD / GVPB", "Giảng viên hướng dẫn / Giảng viên phản biện", "RAG / HNSW", "Sinh tăng cường truy xuất / Chỉ mục vector HNSW"],
                ["DN / NTD", "Doanh nghiệp / Nhà tuyển dụng", "OCR / VLM", "Nhận dạng ký tự quang học / Mô hình ngôn ngữ thị giác"],
                ["BR-xx", "Quy tắc nghiệp vụ (Business Rule) chuẩn BA", "CI/CD / DAG", "Tích hợp & triển khai liên tục / Đồ thị có hướng không chu trình"],
                ["EVM / SHA-256", "Máy ảo Ethereum / Hàm băm mật mã 256-bit", "P50 / P95 / P99", "Phân vị độ trễ 50%, 95%, 99% (SLA tải)"],
                ["WBS / RACI", "Cấu trúc phân rã công việc / Ma trận trách nhiệm", "CCB / EVM*", "Hội đồng kiểm soát thay đổi / Quản trị giá trị đạt được"],
            ],
            col_widths=["15%", "35%", "16%", "34%"],
            caption="Bảng 0.2. Danh mục từ viết tắt sử dụng xuyên suốt tài liệu"
        )}
        <p style="font-size:8.5pt;color:#475569"><i>Ghi chú:</i> Trong Chương 1–10, mọi số liệu kế hoạch/giả định (như đơn giá giờ công minh họa) đều được ghi rõ nhãn <b>[Giả định]</b> để tách biệt với số liệu đo thực tế từ mã nguồn, CI/CD và VPS <b>[Thực đo]</b>.</p>
        """
    )

    # ---------------- Chapter 1: Context, Scope, Stakeholders, RACI ----------------
    ch1 = ch_block(
        "Chương 1 · Quản trị bối cảnh & phạm vi",
        "1. BỐI CẢNH, MỤC TIÊU, PHẠM VI VÀ CÁC BÊN LIÊN QUAN",
        f"""
        {h2("1.1", "Bối cảnh thực tiễn và bài toán quản lý tại Khoa")}
        <p>Tại Trường Đại học Đồng Tháp (DThU), công tác tổ chức <b>Thực tập công sở (TTCS)</b> và <b>Thực tập tốt nghiệp (TTTN)</b> liên quan đồng thời đến năm nhóm chủ thể: sinh viên, giảng viên hướng dẫn/phản biện, doanh nghiệp tiếp nhận, giáo vụ Khoa và khách/bên xác minh văn bằng. Khi triển khai bằng giấy tờ rời rạc, Google Form, bảng tính Excel và email cá nhân, quy trình phát sinh bốn nhóm vấn đề quản trị cốt lõi:</p>
        <ul>
          <li><b>Trùng lặp và phân mảnh dữ liệu:</b> Mã sinh viên, thông tin doanh nghiệp và trạng thái đơn nằm ở nhiều tệp độc lập, buộc giáo vụ phải đối chiếu thủ công bằng tay trước mỗi mốc chốt danh sách.</li>
          <li><b>Khó kiểm soát điều kiện tiên quyết:</b> Việc xét ngưỡng tín chỉ (TTCS <code>≥ 70 TC</code>, TTTN <code>≥ 110 TC</code> và đã đạt TTCS) cùng hạn nộp báo cáo/nhật ký dễ sai sót khi khối lượng sinh viên tăng.</li>
          <li><b>Thiếu truy vết &amp; khả năng chống sửa đổi chứng nhận:</b> Giấy chứng nhận dạng bản giấy hoặc file PDF thông thường không có cơ chế xác minh tức thời cho bên tuyển dụng thứ ba.</li>
          <li><b>Áp lực giải đáp quy chế lặp đi lặp lại:</b> Hầu hết câu hỏi đầu đợt xoay quanh điều kiện đăng ký, hạn nộp, quy tắc đổi nơi thực tập và cách tính điểm Rubric — hoàn toàn có thể tự động hóa qua trợ lý ảo có trích dẫn nguồn.</li>
        </ul>
        {figure(svg_context_diagram(), "Hình 1.1. Sơ đồ ngữ cảnh hệ thống và 5 hệ thống tích hợp bên ngoài", "Đối chiếu trực tiếp từ mã nguồn và cấu hình Live Production VPS 180.93.154.231 (02/01/2027).")}

        {h2("1.2", "Mục tiêu dự án và thước đo giá trị (KPI quản trị)")}
        {table_html(
            ["Mã KPI", "Mục tiêu quản trị", "Công thức / Chỉ tiêu định lượng", "Kết quả / Trạng thái hiện tại [Thực đo]"],
            [
                ["KPI-01", "Bao phủ quy trình đầu–cuối", "Số luồng nghiệp vụ số hóa từ Mở đợt → Cấp chứng nhận / Tổng 8 giai đoạn BA", "8/8 giai đoạn hoàn tất, 149 API endpoint, 29 bảng SQL"],
                ["KPI-02", "Độ chính xác quy tắc & kiểm thử", "Tỷ lệ PASS của Unit Test, Smart Contract, E2E SQL Server và Security", "234/234 xUnit · 34/34 Hardhat · 6/6 Py · 78/78 E2E · 14/14 Sec"],
                ["KPI-03", "Hiệu năng & chịu tải ngày cao điểm", "P95 < 500 ms, tỷ lệ lỗi 5xx = 0% ở kịch bản 5.000 request / 100 CCU", "P95 356,92 ms (−49,7%), 0 lỗi 5xx, RPS 717,4 (+14,4%)"],
                ["KPI-04", "Chứng nhận số không lưu PII", "100% file gốc verify Valid, 100% file sửa 1 byte phát hiện Mismatch", "15 bản ghi Hardhat EVM 31337 · 12/12 Valid · 12/12 Mismatch"],
                ["KPI-05", "Trợ lý ảo RAG có trích dẫn & RBAC", "Benchmark 20 kịch bản đạt 100%, không rò rỉ dữ liệu chéo vai trò", "20/20 Benchmark · 30/30 Live Gemini · 105 vector Qdrant"],
                ["KPI-06", "OCR giấy tờ zero-mock & an toàn", "0 class mock trong src/, 0 PII trong log, cache hit tức thời SHA-256", "5 job BusinessLicense thật · avg 11,7 s · 0 mock · 0 PII"],
            ],
            col_widths=["10%", "23%", "35%", "32%"],
            caption="Bảng 1.1. Hệ thống chỉ tiêu KPI quản trị dự án và kết quả đo kiểm chứng"
        )}

        {h2("1.3", "Phạm vi trong và ngoài dự án (Scope Statement)")}
        {table_html(
            ["Hạng mục trong phạm vi (In-Scope)", "Hạng mục ngoài phạm vi GĐ1 (Out-of-Scope)", "Cơ chế kiểm soát trượt phạm vi (Scope Creep)"],
            [
                ["Quản lý đợt TTCS/TTTN, cấu hình trọng số, tín chỉ & thời hạn theo JSON từng đợt (<code>PeriodConfig</code>).", "Tự động đồng bộ điểm sang hệ thống quản lý đào tạo chính thức của trường.", "Mọi đề xuất mới phải tạo Issue/PR riêng, đánh giá tác động DB/API và duyệt bởi Nhóm trưởng."],
                ["Sàn tuyển dụng, xác thực DN (kèm OCR GPKD), ứng tuyển, phỏng vấn, Offer 72h & hoàn chỉ tiêu <code>BR-22</code>.", "Ký hợp đồng lao động điện tử hoặc xử lý chi trả lương/phụ cấp trực tuyến.", "Áp dụng ranh giới rõ trong BA v1.6 §1.3; giữ schema sẵn mở rộng cho GĐ2."],
                ["Theo dõi đề cương, nhật ký tuần, báo cáo cuối, yêu cầu đổi/hủy nơi thực tập 2 cấp (<code>BR-13</code>), lịch họp.", "Quản lý toàn bộ khóa luận tốt nghiệp học thuật dài hạn ngoài thực tập.", "Tách riêng loại đợt <code>TTCS</code>/<code>TTTN</code> qua enum và cấu hình độc lập."],
                ["Chấm Rubric 4 vai trò, thông báo web + Gmail SMTP outbox, Portal tin tức/ảnh, Mobile Expo, Blockchain & RAG.", "Giao dịch tiền mã hóa, thu phí gas người dùng cuối hoặc ứng dụng native Swift/Kotlin riêng.", "Khóa ký chỉ nằm ở backend signer; ví nội bộ Hardhat 31337 miễn phí 100% cho học phần."],
            ],
            col_widths=["36%", "32%", "32%"],
            raw_cells=True,
            caption="Bảng 1.2. Tuyên bố phạm vi dự án và kiểm soát thay đổi phạm vi"
        )}

        {h2("1.4", "Phân tích các bên liên quan & Ca sử dụng chính")}
        {figure(svg_use_case(), "Hình 1.2. Sơ đồ ca sử dụng tổng quát theo 5 nhóm tác nhân hệ thống")}
        {table_html(
            ["Bên liên quan", "Mối quan tâm chính", "Quyền hạn dữ liệu & nghiệp vụ", "Kênh giao tiếp / Xác nhận"],
            [
                ["Sinh viên (Student)", "Rõ điều kiện tín chỉ, ứng tuyển nhanh, nhắc hạn nhật ký, xem điểm & tải QR", "Chỉ đọc/sửa hồ sơ của chính mình; che điểm chưa công bố (BR-16)", "Web, Mobile Expo, Thông báo, Chatbot"],
                ["Giảng viên (Lecturer)", "Danh sách SV hướng dẫn/phản biện, duyệt đề cương, chấm Rubric công bằng", "Chỉ xem SV được phân công; khóa phiếu sau khi nộp", "Web, Email nhắc hạn, Chatbot GV"],
                ["Nhà tuyển dụng (CompanyMember)", "Đăng tin, lọc CV có consent, phỏng vấn, gửi Offer 72h, đánh giá TTS", "Cách ly tuyệt đối theo CompanyId (chống IDOR chéo DN)", "Web Workspace DN, Email, Chatbot NTD"],
                ["Giáo vụ / Khoa (Admin)", "Quản trị đợt, xác thực DN/tin, duyệt hồ sơ, công bố điểm, cấp chứng nhận", "Toàn quyền nghiệp vụ + AuditLogs + quản lý tri thức RAG & OCR stats", "Admin Portal, Email Outbox, AuditLogs"],
                ["Khách / Bên xác minh", "Xem cổng thông tin, tin tuyển dụng mở, kiểm tra chứng nhận thật/giả/thu hồi", "Chỉ đọc dữ liệu công khai; không truy cập PII chưa công bố", "Trang chủ, /xac-minh, Chatbot công khai"],
            ],
            col_widths=["18%", "27%", "30%", "25%"],
            caption="Bảng 1.3. Hồ sơ các bên liên quan và phạm vi quyền hạn"
        )}

        {h2("1.5", "Ma trận phân trách nhiệm RACI giữa 5 thành viên")}
        <p>Ký hiệu: <b>R</b> (Responsible — trực tiếp thực hiện), <b>A</b> (Accountable — chịu trách nhiệm phê duyệt cuối), <b>C</b> (Consulted — tham vấn kỹ thuật), <b>I</b> (Informed — được thông báo khi thay đổi). Mọi điểm tích hợp chéo giữa 5 thành viên đều đi qua Git branch riêng, review PR và cổng CI/CD tự động.</p>
        {table_html(
            ["Gói công việc / Quyết định", "TV1 (Bùi Dĩ)", "TV2 (P.V. Tú)", "TV3 (P.M. Chiến)", "TV4 (N.P. Long)", "TV5 (Nam)"],
            [
                ["1. Kiến trúc tổng thể, BA v1.6 & điều phối Git/CI", "A / R", "C", "C", "C", "C"],
                ["2. Auth JWT, Lockout, Reset MK SMTP & Import SV/GV", "C", "R", "I", "C", "I"],
                ["3. Đợt thực tập (PeriodConfig) & xét điều kiện tín chỉ", "A", "R", "C", "I", "C"],
                ["4. Doanh nghiệp, GPKD, Tin tuyển dụng & Offer 72h", "A", "I", "R", "C (hỗ trợ TV3)", "I"],
                ["5. Portal DThU, FileService 8 loại, FormTemplates, AuditLogs", "A", "I", "C", "R", "I"],
                ["6. Mobile Expo SDK 58 & kiểm tra CI mobile-check", "A", "I", "I", "R", "I"],
                ["7. Đăng ký thực tập, Nhật ký, Báo cáo, Đổi/Hủy BR-13", "A / R", "C", "C", "C", "C"],
                ["8. Chấm điểm Rubric, Khóa/Công bố/Mở khóa BR-14/15/19", "A", "C", "I", "I", "R"],
                ["9. Thông báo in-app, Gmail SMTP Outbox & Dashboard", "A", "I", "I", "I", "R"],
                ["10. Blockchain (InternshipRegistry & Hardhat EVM 31337)", "A / R", "I", "I", "I", "C (BR-19)"],
                ["11. RAG Chatbot (Qdrant HNSW + Gemini 3.5 Flash-Lite)", "A / R", "I", "C (JobPosts)", "C (File)", "I"],
                ["12. OCR P1 Zero-Mock (Modal GPU Qwen3.5-4B)", "A / R", "I", "C (GPKD)", "C (File)", "I"],
                ["13. Kiểm thử Security 14/14, Load 5.000 req & Audit BE↔FE", "A / R", "I", "I", "I", "R (500 CCU)"],
                ["14. CI/CD 22 job, Docker GHCR, Deploy VPS & Netlify", "A / R", "I", "I", "I", "I"],
            ],
            col_widths=["39%", "12%", "12%", "12%", "13%", "12%"],
            caption="Bảng 1.4. Ma trận trách nhiệm RACI của nhóm 5 thành viên"
        )}
        """
    )

    # ---------------- Chapter 2: Business Scope, WBS, Effort & Cost ----------------
    ch2 = ch_block(
        "Chương 2 · Nghiệp vụ, WBS & dự toán",
        "2. PHÂN TÍCH NGHIỆP VỤ, WBS VÀ ƯỚC LƯỢNG CHI PHÍ – NGUỒN LỰC",
        f"""
        {h2("2.1", "So sánh hai loại hình thực tập (TTCS và TTTN)")}
        <p>Thay vì viết cứng hằng số trong mã nguồn, hệ thống lưu cấu hình từng đợt qua đối tượng <code>PeriodConfig</code> (JSON trong bảng <code>InternshipPeriods</code>), giúp Giáo vụ linh hoạt điều chỉnh mà vẫn bảo toàn dữ liệu các đợt cũ đã khóa điểm.</p>
        {table_html(
            ["Thuộc tính cấu hình", "Thực tập công sở (TTCS)", "Thực tập tốt nghiệp (TTTN)", "Quy tắc / Ảnh hưởng"],
            [
                ["Tín chỉ tích lũy tối thiểu", "≥ 70 tín chỉ", "≥ 110 tín chỉ", "BR-01 (PeriodService)"],
                ["Điều kiện tiên quyết", "Không yêu cầu", "Bắt buộc đã đạt TTCS", "BR-01"],
                ["Thời lượng mặc định", "4–8 tuần (tối thiểu 80% nhật ký)", "8–12 tuần (tối thiểu 80% nhật ký)", "BR-23 (làm tròn lên)"],
                ["Nộp & duyệt đề cương", "Không bắt buộc", "Bắt buộc (Proposal trước báo cáo cuối)", "BR-11, BR-12"],
                ["Công thức điểm tổng kết", "40% DN + 20% Quá trình GVHD + 40% Báo cáo GVHD", "30% DN + 30% Báo cáo GVHD + 40% Phản biện GVPB", "BR-27 (làm tròn half-up)"],
                ["Điểm đạt / Điểm liệt", "≥ 5,0 · Không thành phần nào = 0", "≥ 5,0 · Không thành phần nào = 0", "BR-14 (tự chốt Passed/Failed)"],
                ["Định mức GVHD / GVPB", "Tối đa 15 SV / GVHD", "Tối đa 15 SV / GVHD · 15 SV / GVPB (khác GVHD)", "BR-09, BR-10, BR-26"],
                ["Số đơn ứng tuyển & hạn Offer", "Tối đa 5 đơn · Offer 3 ngày (72 giờ)", "Tối đa 5 đơn · Offer 3 ngày (72 giờ)", "BR-05, BR-08"],
            ],
            col_widths=["23%", "25%", "29%", "23%"],
            caption="Bảng 2.1. So sánh cấu hình nghiệp vụ mặc định giữa TTCS và TTTN"
        )}

        {h2("2.2", "Ba nguồn tiếp nhận hồ sơ và vòng đời 8 giai đoạn")}
        <p>Hệ thống thống nhất mọi sinh viên vào cùng một bảng trung tâm <code>Internships</code> nhưng phân biệt rõ nguồn khởi tạo qua enum <code>InternshipSource</code>: <b><code>SystemOffer</code></b> (sinh viên xác nhận Offer từ tin tuyển dụng TV3, tự gắn <code>ApplicationId</code> và khóa chỉ tiêu), <b><code>SelfFound</code></b> (sinh viên tự liên hệ doanh nghiệp, tải giấy tiếp nhận PDF/JPG/PNG ≤ 5 MB, hỗ trợ OCR Modal GPU trích xuất nháp có consent), và <b><code>FacultyAssigned</code></b> (sinh viên gửi yêu cầu để Khoa bố trí nơi thực tập).</p>
        {figure(svg_internship_lifecycle(), "Hình 2.1. Máy trạng thái vòng đời hồ sơ thực tập (kèm nhánh ngoại lệ và thu hồi BR-19)")}

        {table_html(
            ["Giai đoạn", "Chủ thể chính", "Đầu vào bắt buộc", "Đầu ra & điều kiện chuyển tiếp"],
            [
                ["1. Khởi tạo & mở đợt", "Giáo vụ (TV2)", "PeriodConfig hợp lệ, danh sách SV/GV", "Đợt Draft → Open, gửi thông báo PeriodOpened"],
                ["2. Xác thực DN & đăng tin", "DN, Giáo vụ (TV3/TV1)", "GPKD hợp lệ (OCR hỗ trợ), MST 10/13 số", "DN Verified, tin tuyển dụng Open công khai"],
                ["3. Ứng tuyển / Khai báo", "Sinh viên (TV3/TV1)", "Đủ tín chỉ, CV có consent (hoặc giấy tiếp nhận)", "Đơn ứng tuyển / Hồ sơ Pending"],
                ["4. Duyệt & phân công", "Giáo vụ (TV1)", "Hồ sơ Pending, quota GVHD/GVPB còn", "Hồ sơ Approved → Active, gán GVHD/GVPB"],
                ["5. Theo dõi thực tập", "SV, GV, Mentor (TV1)", "Đề cương (TTTN), nhật ký hàng tuần", "Tối thiểu 80% nhật ký, báo cáo cuối vN"],
                ["6. Đánh giá & chốt điểm", "DN, GVHD, GVPB (TV5)", "Phiếu Rubric tổng 100%, minh chứng ký tên", "FinalScore, Passed/Failed (BR-14/27)"],
                ["7. Công bố & khóa điểm", "Giáo vụ (TV5)", "Tất cả điểm đã finalize", "IsScorePublished=true, IsScoreLocked=true"],
                ["8. Cấp & xác minh chứng nhận", "Giáo vụ, Worker (TV1)", "Thỏa BR-17 (Passed + Published + Locked)", "recordId + SHA-256 ghi Hardhat EVM 31337"],
            ],
            col_widths=["20%", "18%", "31%", "31%"],
            caption="Bảng 2.2. Chuỗi 8 giai đoạn nghiệp vụ từ mở đợt đến chứng nhận số"
        )}

        {h2("2.3", "Cấu trúc phân rã công việc (WBS) theo 5 thành viên")}
        {figure(svg_wbs_tree(), "Hình 2.2. Sơ đồ WBS 5 thành viên theo đúng phạm vi mã nguồn đã tích hợp")}
        <p>Lưu ý quản trị quan trọng về mặt tổ chức: trong quá trình triển khai thực tế, nhóm đã ghi nhận <b>sự điều phối linh hoạt giữa TV3 và TV4</b> — thành viên <b>Phạm Minh Chiến</b> (tên nhánh <code>tv4-Chiến</code>) đảm nhận và bàn giao trọn vẹn phạm vi <b>BA-TV3</b> (Doanh nghiệp, tuyển dụng, Offer 72h, PR #2), trong khi <b>Nguyễn Phi Long</b> (tên nhánh <code>Long-Thv3</code>) đảm nhận trọn vẹn phạm vi <b>BA-TV4</b> (Portal DThU, FileService, FormTemplates, AuditLogs, Mobile Expo) đồng thời đóng góp thêm bản vá Offer terms &amp; CV guard cho TV3. Nhờ chuẩn hóa hợp đồng dữ liệu qua <code>BA_He_thong_Quan_ly_Thuc_tap.md</code>, sự phân bổ này không làm gián đoạn đường găng.</p>

        {h2("2.4", "Ước lượng giờ công & dự toán chi phí vận hành thực tế")}
        <p>Tài liệu báo cáo phân tách rạch ròi giữa <b>kịch bản giờ công giả định học phần [Giả định]</b> và <b>chi phí hạ tầng vận hành thực tế [Thực đo]</b> cho đồ án môn học (tối ưu tối đa theo hướng sinh viên chi phí thấp):</p>
        {table_html(
            ["Hạng mục nguồn lực / hạ tầng", "Phân loại", "Thông số tính toán / Gói dịch vụ", "Ước tính chi phí"],
            [
                ["Nhân công 5 thành viên (16 tuần) [Giả định]", "Giả định học phần", "5 người × 8 giờ/tuần × 16 tuần = 640 giờ × 50.000 đ/giờ", "32.000.000 đ (giả định)"],
                ["VPS ZCloudViet (Cloud Basic)", "Thực tế triển khai", "2 vCPU · 4 GB RAM · 30 GB SSD · IP 180.93.154.231 (chu kỳ 1 tháng)", "100.000 đ / tháng"],
                ["Frontend Netlify", "Thực tế triển khai", "Gói Free (HTTPS CDN, proxy /api timeout 26s, auto build)", "0 đ / tháng"],
                ["GitHub Actions + GHCR", "Thực tế triển khai", "Kho mã nguồn PUBLIC → miễn phí runner & Container Registry", "0 đ / tháng"],
                ["Modal.com GPU (OCR Qwen3.5-4B)", "Thực tế triển khai", "Gói Starter ($30 credit/tháng miễn phí), min_containers=0, scaledown 60s", "0 đ (trừ credit sẵn có ~$28,10)"],
                ["Google AI Studio (Gemini 3.5 FL)", "Thực tế triển khai", "CHỈ dùng cho RAG Chatbot, miễn phí trong hạn mức dự án học tập", "0 đ / tháng"],
                ["Blockchain Hardhat EVM (31337)", "Thực tế triển khai", "Chạy cục bộ trong Docker nội bộ VPS (105,8 MiB RAM, 10.000 ETH test)", "0 đ trọn đời"],
                ["Gmail SMTP (thông báo / reset MK)", "Thực tế triển khai", "App Password trên tài khoản thử nghiệm dự án", "0 đ / tháng"],
            ],
            col_widths=["27%", "17%", "36%", "20%"],
            caption="Bảng 2.3. Dự toán nhân công giả định và chi phí hạ tầng thực tế vận hành"
        )}
        {callout(
            "Bài học tối ưu chi phí cho đồ án sinh viên",
            "Bằng việc đặt <code>min_containers=0</code> trên Modal GPU (tự tắt sau 60 giây nhàn rỗi), chạy node <b>Hardhat EVM 31337</b> nội bộ thay vì phụ thuộc faucet Polygon Amoy khó claim, và dùng Netlify Free + GitHub Actions cho repo public, <b>tổng chi phí tiền mặt thực tế để chạy toàn bộ hệ thống production đầy đủ AI + OCR + Blockchain chỉ là 100.000 đ/tháng (tiền VPS)</b>.",
            tone="info",
        )}
        """
    )

    # ---------------- Chapter 3: 16-week Schedule & Critical Path ----------------
    ch3 = ch_block(
        "Chương 3 · Quản trị tiến độ",
        "3. KẾ HOẠCH TIẾN ĐỘ 16 TUẦN, MỐC THỰC TẾ VÀ ĐƯỜNG GĂNG",
        f"""
        {h2("3.1", "Biểu đồ Gantt 16 tuần đối chiếu mốc Git thực tế")}
        {figure(svg_gantt_16w(), "Hình 3.1. Lịch kế hoạch 16 tuần đối chiếu các mốc hoàn thành thực tế trong Git (12/11/2026 → 02/01/2027)")}
        <p>Tiến độ thực tế bám sát 4 giai đoạn lớn nhưng nén gọn hơn đáng kể ở khâu tích hợp cuối nhờ áp dụng phát triển song song trên các nhánh độc lập và tự động hóa kiểm thử CI/CD. Dữ liệu thời gian được truy xuất trực tiếp từ <code>git log</code>:</p>
        {table_html(
            ["Mốc thời gian (Git)", "Giai đoạn / Sự kiện chính", "Commit / PR tiêu biểu", "Người thực hiện", "Kết quả bàn giao"],
            [
                ["12/11/2026", "Khởi tạo dự án, AI-DLC tooling, UI kit dthu-ui, README/SETUP", "26eeb8a, 796d0fa, 6ce72fa, 5710c7e", "Bùi Dĩ (TV1)", "Bộ khung .NET 10 + React 19 + Expo"],
                ["10–14/12/2026", "Hoàn thiện lõi Thực tập, Blockchain Registry, RAG UI & Logo DThU", "92fbbb2, 76a3b27", "Bùi Dĩ (TV1)", "Giao diện 5 vai trò + Smart Contract"],
                ["15–16/12/2026", "Chốt TV1 (Amoy + Qdrant + E2E), CI ban đầu & chia lại BA v1.5", "b456e3d, 37d477c, 647e144, b2a3620", "Bùi Dĩ (TV1)", "106/106 xUnit, 34/34 Hardhat, 5 BA"],
                ["15–17/12/2026", "Hoàn thiện BA-TV3 (Doanh nghiệp, tuyển dụng, Offer 72h)", "ae3b599..4c037e9, PR #2 (bb843a0)", "Phạm Minh Chiến", "133/133 xUnit, Playwright TV3"],
                ["15–18/12/2026", "Hoàn thiện TV2 (Auth/Hồ sơ/Đợt/SMTP) & TV5 (Rubric/500 CCU)", "e3ab5f7, 3c3fb00, 919f54c, 2090393", "P.V. Tú & Nam", "144/144 xUnit, Mailpit, QA 500 CCU"],
                ["17–25/12/2026", "Hoàn thiện & tích hợp BA-TV4 (Portal, FileService, Mobile) + TV5", "27d5ba2, 38bcca6, 585142a, d2cf885", "N.P. Long & Bùi Dĩ", "Tích hợp đủ 5 thành viên vào develop"],
                ["26/12/2026", "Đợt harden TV2/TV4/TV5, Load test 5.000 req & Cross-module E2E", "32c74e2, e42b6aa, b6a6f36, 4fa38f0", "Bùi Dĩ (TV1)", "P95 710→357 ms, E2E TV2/4/5 xanh"],
                ["31/12/2026", "Security 14/14, TV3 hardening, Deploy VPS/Netlify & OCR P1", "dc4f368, 116ee26, PR #3–#7", "N.P. Long & Bùi Dĩ", "Live VPS + Netlify HTTPS + OCR P1"],
                ["01–02/01/2027", "Modal GPU, Hardhat EVM 31337, CI 22 job, Audit BE↔FE & Docs", "647d1f4, a07b127, 0780b28, f051d0e", "Bùi Dĩ (TV1)", "PR #9–#11 merged, docs/ chuẩn hóa"],
            ],
            col_widths=["13%", "28%", "23%", "15%", "21%"],
            caption="Bảng 3.1. Nhật ký mốc tiến độ thực tế trích xuất từ lịch sử Git"
        )}

        {h2("3.2", "Phân tích đường găng (Critical Path) và nút thắt phụ thuộc")}
        <p>Đường găng kỹ thuật của hệ thống đi qua chuỗi <b>5 mắt xích liên hoàn</b> mà nếu một mắt xích chậm sẽ chặn toàn bộ bước nghiệm thu phía sau:</p>
        <ol>
          <li><b>Mắt xích 1 (TV2 — Nền tảng):</b> <code>Users</code>, JWT <code>SessionRevision</code> và <code>PeriodConfig</code> là tiền đề bắt buộc để mọi endpoint xác thực và xét điều kiện.</li>
          <li><b>Mắt xích 2 (TV3 — Tuyển dụng):</b> <code>AcceptOfferAsync</code> phải chạy trong cùng giao dịch để tạo <code>Internships (SystemOffer)</code> và giữ hạn mức <code>JobPost.RowVersion</code>.</li>
          <li><b>Mắt xích 3 (TV1 — Theo dõi):</b> Tiến trình <code>WeeklyLogs ≥ 80%</code>, <code>Proposal</code> (TTTN) và <code>FinalReport</code> là điều kiện đầu vào của phiếu chấm <code>EvaluationService</code>.</li>
          <li><b>Mắt xích 4 (TV5 — Đánh giá):</b> Công bố &amp; khóa điểm (<code>IsScorePublished && IsScoreLocked</code>) mở khóa điều kiện <code>BR-17</code> cho Blockchain, đồng thời mở khóa điểm bắt buộc gọi thu hồi <code>BR-19</code>.</li>
          <li><b>Mắt xích 5 (TV1 — Chứng nhận &amp; CI/CD):</b> Ghi <code>recordId + SHA-256</code> lên <b>Hardhat EVM 31337</b>, kiểm thử <code>12/12</code> file gốc/sửa đổi và chạy cổng 22 job CI/CD trước khi triển khai VPS.</li>
        </ol>

        {h2("3.3", "Cơ chế kiểm soát tiến độ bằng chỉ số giá trị đạt được (EVM*)")}
        <p>Để phân biệt rõ phương pháp quản trị với số liệu dự án thực, nhóm trình bày khung theo dõi <b>EVM (Earned Value Management)</b> dùng cho các đợt báo cáo định kỳ:</p>
        {table_html(
            ["Chỉ số", "Công thức", "Ý nghĩa quản trị", "Kịch bản minh họa [Giả định]"],
            [
                ["PV (Planned Value)", "Ngân sách kế hoạch tích lũy đến tuần t", "Giá trị công việc đáng lẽ hoàn thành", "100 đơn vị (mốc rà soát tuần 10)"],
                ["EV (Earned Value)", "% hoàn thành thực tế × BAC", "Giá trị công việc thực sự xong", "80 đơn vị (chậm tích hợp Offer)"],
                ["AC (Actual Cost)", "Chi phí / giờ công thực chi", "Nguồn lực thực tế đã tiêu tốn", "90 đơn vị (nhóm tăng giờ sửa bug)"],
                ["SPI = EV / PV", "80 / 100 = 0,80", "SPI < 1 → Chậm tiến độ so với kế hoạch", "Cần rút phạm vi phụ / tăng review chéo"],
                ["CPI = EV / AC", "80 / 90 ≈ 0,89", "CPI < 1 → Chi phí giờ công vượt dự toán", "Ưu tiên tự động hóa CI để giảm làm lại"],
            ],
            col_widths=["18%", "24%", "29%", "29%"],
            caption="Bảng 3.2. Khung chỉ số đo lường giá trị đạt được (minh họa phương pháp)"
        )}
        <p style="font-size:8.5pt;color:#475569"><i>Lưu ý trung thực dữ liệu:</i> Nhóm không lưu nhật ký giờ công từng cá nhân theo từng ngày trên Jira/Time-tracker nên không quy đổi SPI/CPI thành số liệu tài chính thực; thay vào đó nhóm đo tiến độ bằng <b>số commit, trạng thái merge PR, tỷ lệ API/màn hình khớp hợp đồng và cổng chất lượng CI/CD</b>.</p>
        """
    )

    # ---------------- Chapter 4: Deep-dive 5 Members ----------------
    member_cards = []
    m_details = [
        (
            "4.1 Thành viên 1 (Nhóm trưởng): Bùi Dĩ — Core, AI/RAG, OCR, Blockchain & DevOps",
            "buidi / buidi2004", "develop, main (50 commit non-merge)",
            "Phụ trách điều phối chung toàn nhóm, kiến trúc .NET 10 + React 19, phân hệ Đăng ký & Theo dõi thực tập, Chứng nhận số Blockchain (InternshipRegistry.sol → Hardhat EVM 31337), Hybrid RAG Chatbot (Qdrant v1.13.4 + Gemini 3.5 Flash-Lite), OCR P1 Zero-Mock (Modal GPU Qwen3.5-4B), kiểm thử bảo mật/hiệu năng, audit BE↔FE, CI/CD 22 job và vận hành VPS + Netlify.",
            [
                ["CSDL & Contract", "12 bảng lõi (Internship, WeeklyLog, ReportSubmission, ChangeRequest, Meeting, CompanyFeedback, BlockchainRecord, BlockchainIssuer, KbDocument, KbChunk, ChatSession, ChatMessage) + bảng DocumentExtractionJob + InternshipRegistry.sol"],
                ["API Endpoints", "68 API chính (30 Thực tập/Theo dõi + 14 Blockchain + 16 Chat/KB + 8 OCR P1) và điều phối tích hợp toàn bộ 149 endpoint"],
                ["Thành quả kiểm chứng", "234/234 xUnit · 34/34 Hardhat · 6/6 Python worker · 11/11 OCR P1 E2E · 14/14 Security · 5.000 req P95 356,92 ms · 20/20 RAG Benchmark · 30/30 Live Gemini · 15 bản ghi Hardhat 31337 thật · 5 job Modal OCR thật"],
                ["Tài liệu bàn giao", "docs/ba/BA_ThanhVien1_NhomTruong.md · docs/bao-cao/BaoCao_ThanhVien1_NhomTruong.md · docs/chuyen-de/BaoCao_P1_OCR_Vision_TV1.md · BaoCao_KiemThu_E2E_BaoMat_Va_Bien.md · BaoCao_HieuNang_Va_ChiuTai_5000Req.md · loi-md-59.md"],
            ]
        ),
        (
            "4.2 Thành viên 2: Phạm Văn Tú — Nền tảng Auth JWT, Tài khoản & Đợt thực tập",
            "Phạm Văn Tú (0023410186@studen.dthu.edu.vn)", "TV2 (3 commit chưa merge), BA_TV2_Tu_md (đã merge vào develop)",
            "Xây dựng nền tảng định danh và cấu hình đợt thực tập làm điểm tựa cho toàn bộ 4 thành viên còn lại: đăng nhập email/mã tài khoản, JWT có SessionRevision, khóa tạm 15 phút sau 5 lần sai, khôi phục mật khẩu qua SMTP (link 20 phút), import SV/GV, hồ sơ cá nhân & CV có consent, cùng vòng đời đợt Draft → Open → Closed.",
            [
                ["CSDL & Dịch vụ", "4 bảng (Users, StudentProfiles, LecturerProfiles, InternshipPeriods) · AuthService, AccountService, PeriodService, JwtService"],
                ["Điểm tích hợp", "Cung cấp CurrentUser & CheckEligibilityAsync cho TV1/TV3; dùng FileService/AuditLogs của TV4; bảo toàn trọng số & chặn đóng đợt còn hồ sơ cho TV5"],
                ["Bản vá hậu kiểm (26/12)", "Siết CloseAsync chặn cả NeedsRevision/Approved/chưa công bố, chuẩn hóa ngày UTC, mở khóa tạm lockout, kiểm độ dài hồ sơ và bỏ BOM CSV khi import"],
                ["Thành quả kiểm chứng", "144/144 xUnit (mốc tích hợp, +11 test TV2) · Edge Playwright 1440×900 & 390×844 · Mailpit SMTP · E2E SQL Server 8/8 PASS (acceptance_tv2.py)"],
            ]
        ),
        (
            "4.3 Thành viên 3 (Phạm vi BA-TV3): Phạm Minh Chiến — Doanh nghiệp, Tuyển dụng & Offer 72h",
            "MingJien (nhánh tv4-Chiến)", "PR #2 merged vào develop (bb843a0, 9 commit non-merge)",
            "Đảm nhận và bàn giao trọn vẹn phạm vi đặc tả BA-TV3: hồ sơ doanh nghiệp & giấy phép ĐKKD (xem lý do từ chối và nộp lại), sàn tin tuyển dụng tìm kiếm/phân trang phía server, đơn ứng tuyển, lịch phỏng vấn, Offer 72 giờ và giao dịch đồng thời kiểm soát chỉ tiêu bằng RowVersion.",
            [
                ["CSDL & Dịch vụ", "4 bảng (Companies, CompanyMembers, JobPosts, Applications) · CompanyService, JobPostService, ApplicationService, RecruitmentAccess"],
                ["Cơ chế đồng thời", "Khóa duy nhất (JobPostId, StudentId), JobPost.RowVersion chống vượt chỉ tiêu khi 2 SV bấm nhận suất cuối cùng lúc, tự rút đơn khác và tạo Internship SystemOffer nguyên tử"],
                ["Hậu kiểm & hỗ trợ", "Ghi chú trong docs/chuyen-de/TienDo_TV4_MinhChien.md; đối chiếu bản demo MySQL cũ (38b9a9f) sang hệ thống chung SQL Server 2022"],
                ["Thành quả kiểm chứng", "133/133 xUnit (+27 test RecruitmentTests) · SQL Server đồng thời 3 kịch bản & 2 đường hoàn chỉ tiêu BR-22 · Playwright Chromium 1440×900 & 390×844"],
            ]
        ),
        (
            "4.4 Thành viên 4 (Phạm vi BA-TV4 & hardening TV3): Nguyễn Phi Long — Portal, FileService, AuditLogs & Mobile",
            "Nguyễn Phi Long / Long (TV3)", "Long-Thv3 (3 commit gốc tích hợp qua 38bcca6 & 116ee26)",
            "Hoàn thiện phân hệ Cổng thông tin DThU (64 tin tức, 60 ảnh thật), kho tệp dùng chung FileService (8 category, BoundedReadStream, SHA-256 chống IDOR), biểu mẫu FormTemplates, nhật ký kiểm toán AuditLogs bất biến, ứng dụng di động Mobile Expo SDK 58; đồng thời đóng góp các bản vá Offer terms, kiểm tra loại đợt cho tin tuyển dụng, khóa nháp và test CV guard cho TV3.",
            [
                ["CSDL & Dịch vụ", "5 bảng (Attachments, PortalNews, GalleryPhotos, FormTemplates, AuditLogs) · FileService, LocalFileStorage, PortalService, PublicPortalCache + Mobile Expo (31 file TS/TSX)"],
                ["Bản vá hậu kiểm (26/12)", "Sửa lỗi tải tệp qua JWT kèm Content-Disposition CORS, chặn XSS ImageUrl, chặn rò nháp khi đổi đợt trên InternshipRegisterPage, tối ưu PublicPortalCache (cold 312 ms → warm 26 ms)"],
                ["Đóng góp chéo TV3", "Tích hợp commit 116ee26 (Offer terms UTC, job-period type check, draft lock) và 2b1bd61 (CV access guard unit test)"],
                ["Thành quả kiểm chứng", "213/213 xUnit (+36 test BA-TV4) · 41/41 E2E HTTP SQL Server thật (acceptance) · 0 ảnh thiếu / 0 trùng lặp PortalSeed · job CI mobile-check xanh"],
            ]
        ),
        (
            "4.5 Thành viên 5: Nam — Rubric 4 vai trò, Thông báo, SMTP Outbox, Dashboard & QA 500 CCU",
            "Nam (TV5) / nam thv5", "Nam-Thv5 (merge vào develop tại 585142a, 2 commit)",
            "Xây dựng lõi đánh giá và chất lượng: công thức điểm TTCS (40/20/40) & TTTN (30/30/40) làm tròn half-up, điểm liệt BR-14, khóa/công bố/mở khóa điểm (BR-15, kích hoạt thu hồi BR-19 với TV1), trung tâm thông báo & NotificationEmailWorker gửi Gmail SMTP, dashboard thống kê 3 vai trò và bộ kịch bản tải cao điểm 500 CCU (k6 + Python).",
            [
                ["CSDL & Dịch vụ", "2 bảng (Evaluations, Notifications) + NotificationEmailOutbox · ScoringCalculator, EvaluationService, NotificationService, DashboardService, NotificationEmailWorker"],
                ["Bản vá hậu kiểm (26/12)", "Tối ưu truy vấn DashboardService SQL, chặn sửa điểm khi đợt Closed (409), nối API email-outbox failed/retry lên AdminStatsPage (d666d8c), đồng bộ seed SV001 (8,9 điểm)"],
                ["Tích hợp chéo", "Gọi BlockchainService.RevokeAsync khi mở khóa điểm; cung cấp Notifier chuẩn cho toàn bộ sự kiện TV1–TV4"],
                ["Thành quả kiểm chứng", "11 test Domain + 19 test Application TV5 · E2E SQL Server 15/15 PASS (acceptance_tv5.py) · 5/5 liên thông TV2-TV4-TV5 · 5/5 full TV1-TV2-TV4-TV5"],
            ]
        ),
    ]
    for title, alias, br, desc, rows in m_details:
        member_cards.append(
            f'{h2("", title)}'
            f'<p><b>Định danh Git:</b> <code>{ESC(alias)}</code> &nbsp;|&nbsp; <b>Nhánh / Merge:</b> <code>{ESC(br)}</code></p>'
            f'<p>{ESC(desc)}</p>'
            + table_html(["Khía cạnh", "Chi tiết thực hiện & bằng chứng"], rows, col_widths=["24%", "76%"])
        )

    ch4 = ch_block(
        "Chương 4 · Quản lý nguồn nhân lực & bàn giao",
        "4. HỒ SƠ ĐÓNG GÓP & BÀN GIAO CHI TIẾT 5 THÀNH VIÊN",
        f"""
        <p>Mỗi thành viên đều có tài liệu đặc tả BA riêng trong <code>docs/ba/</code>, báo cáo nghiệm thu riêng trong <code>docs/bao-cao/</code> và dấu vết commit xác thực trên GitHub. Chương này tổng hợp đối chiếu thống nhất để hội đồng kiểm chứng nhanh phạm vi thực tế từng người (không trùng lặp công trạng và ghi nhận rõ đóng góp chéo).</p>
        {table_html(
            ["TV", "Họ tên", "Tài liệu BA", "Báo cáo nghiệm thu", "Trạng thái tích hợp"],
            [
                ["TV1", "Bùi Dĩ (Nhóm trưởng)", "docs/ba/BA_ThanhVien1_NhomTruong.md", "docs/bao-cao/BaoCao_ThanhVien1_NhomTruong.md", "Live VPS + Netlify"],
                ["TV2", "Phạm Văn Tú", "docs/ba/BA_ThanhVien2.md", "docs/bao-cao/BaoCao_ThanhVien2.md", "Đã merge develop (d2cf885)"],
                ["TV3", "Phạm Minh Chiến", "docs/ba/BA_ThanhVien3.md", "docs/bao-cao/BaoCao_ThanhVien3.md", "Đã merge PR #2 (bb843a0)"],
                ["TV4", "Nguyễn Phi Long", "docs/ba/BA_ThanhVien4.md", "docs/bao-cao/BaoCao_ThanhVien4.md", "Đã merge develop (38bcca6, 116ee26)"],
                ["TV5", "Nam", "docs/ba/BA_ThanhVien5.md", "docs/bao-cao/BaoCao_ThanhVien5.md", "Đã merge develop (585142a)"],
            ],
            col_widths=["7%", "22%", "27%", "26%", "18%"],
            caption="Bảng 4.1. Tổng mục tài liệu đặc tả và báo cáo của cả 5 thành viên (cấu trúc docs/ mới)"
        )}
        {''.join(member_cards)}
        """
    )

    # ---------------- Chapter 5: Git, Branches, Commits & PRs ----------------
    author_rows = [
        [s["name"], str(s["commits"]), f"+{s['ins']:,}", f"-{s['del']:,}", str(s["files"])]
        for s in author_stats
    ]
    pr_rows = [[p[0], p[1], p[2], p[3], p[4], p[5]] for p in PRS_DATA]
    ch5 = ch_block(
        "Chương 5 · Quản trị cấu hình Git & Pull Request",
        "5. QUY TRÌNH GIT, CHIẾN LƯỢC NHÁNH, COMMIT VÀ PULL REQUEST",
        f"""
        {h2("5.1", "Chiến lược phân nhánh & quy tắc bảo vệ nhánh main")}
        <p>Dự án áp dụng mô hình <b>Git Flow rút gọn tích hợp tự động hóa</b> gồm 3 tầng nhánh: các nhánh tính năng của thành viên (<code>TV2</code>, <code>BA_TV2_Tu_md</code>, <code>tv4-Chiến</code>, <code>Long-Thv3</code>, <code>Nam-Thv5</code>) → nhánh tích hợp <b><code>develop</code></b> → nhánh phát hành <b><code>main</code></b> (được bật Branch Protection).</p>
        {figure(svg_git_branch_flow(), "Hình 5.1. Sơ đồ phân nhánh Git, luồng Pull Request và tự đồng bộ main → develop")}
        <ul>
          <li><b>Quy tắc bảo vệ <code>main</code>:</b> Bắt buộc qua Pull Request, bật <code>strict: true</code> (nhánh nguồn phải đồng bộ với <code>main</code> mới nhất) và bắt buộc xanh đúng <b>4 check chuẩn</b>: <code>Backend (.NET 10 Build &amp; Test)</code>, <code>Frontend (Lint &amp; Vite Build)</code>, <code>Smart Contract (Hardhat Test)</code> và <code>Docs Integrity</code>.</li>
          <li><b>Quy ước Conventional Commits:</b> Tiền tố <code>feat</code>, <code>fix</code>, <code>perf</code>, <code>test</code>, <code>ci</code>, <code>chore</code>, <code>docs</code> kèm phạm vi module (<code>fe</code>, <code>be</code>, <code>tv1..tv5</code>, <code>modal</code>, <code>ocr</code>, <code>deploy</code>), giúp truy vết nhanh thay đổi và tạo release note.</li>
          <li><b>Đồng bộ hai chiều tự động:</b> Khi PR từ <code>develop</code> merge vào <code>main</code> và smoke verify VPS thành công, job <code>sync-main-to-develop</code> tự động đẩy merge commit ngược về <code>develop</code> để hai nhánh không bị lệch lịch sử.</li>
        </ul>

        {h2("5.2", "Thống kê đóng góp Git toàn bộ 5 thành viên (all refs)")}
        {figure(svg_author_bar_chart(author_stats), "Hình 5.2. Số lượng commit non-merge và khối lượng dòng thay đổi theo 5 thành viên (tính cả nhánh remote)")}
        {table_html(
            ["Thành viên (đã gộp alias email/tên)", "Commit non-merge", "Dòng thêm (+)", "Dòng xóa (−)", "Lượt chạm file"],
            author_rows,
            col_widths=["34%", "16%", "17%", "16%", "17%"],
            caption="Bảng 5.1. Thống kê commit trích xuất trực tiếp từ git log --all --no-merges --numstat"
        )}
        <p style="font-size:8.4pt;color:#475569"><i>Ghi chú giải thích số liệu:</i> Số dòng thêm của TV1 bao gồm cả khởi tạo solution, tài liệu BA, seed JSON tin tức/tuyển dụng DThU và đồ thị kiến thức <code>graphify-out/</code> (nên chênh lệch lớn so với code nghiệp vụ thuần). Mọi thành viên TV2–TV5 đều có commit gốc, PR/merge và kiểm thử độc lập; ngoài ra còn có <b>{len(commits_branch)} commit trên nhánh remote chưa merge trực tiếp</b> (nhánh cũ <code>TV2</code> đã thay bằng <code>BA_TV2_Tu_md</code>; commit <code>27d5ba2</code>, <code>2b1bd61</code> từ <code>Long-Thv3</code> được cherry-pick/tích hợp vào <code>develop</code> qua <code>38bcca6</code>).</p>

        {h2("5.3", "Lịch sử 11 Pull Request (PR #1 → PR #11)")}
        {table_html(
            ["PR", "Trạng thái", "Tác giả", "Luồng nhánh", "Ngày merge", "Nội dung tóm tắt"],
            pr_rows,
            col_widths=["6%", "14%", "15%", "19%", "11%", "35%"],
            small=True,
            caption="Bảng 5.2. Danh sách đầy đủ 11 Pull Request trên GitHub (cập nhật 02/01/2027)"
        )}
        {callout(
            "Bài học quản trị từ PR #8 (bị đóng & revert)",
            "Ngày 01/01/2027, nhóm từng mở <b>PR #8</b> thử nghiệm chế độ Hybrid OCR (Gemini Vision + Modal fallback). Qua rà soát ranh giới kiến trúc và chi phí/quyền riêng tư, nhóm quyết định <b>đóng PR #8</b> và thực thi <code>git revert d2bcda1</code> (commit <code>7150498</code>) để giữ nguyên tắc <b>Gemini chỉ dùng cho RAG Chatbot, Modal GPU chỉ dùng cho OCR</b>. Đây là minh chứng rõ nét cho kiểm soát cấu hình nghiêm ngặt.",
            tone="warn",
        )}
        """
    )

    # ---------------- Chapter 6: CI/CD 11 stages / 22 jobs ----------------
    ci_rows = [[j["stage"], f"<code>{ESC(j['id'])}</code>", ESC(j["name"]), ESC(j["needs"] or "—"), f"L{j['line']}"] for j in ci_jobs]
    ch6 = ch_block(
        "Chương 6 · Quản trị CI/CD tự động hóa",
        "6. ĐƯỜNG ỐNG CI/CD 11 TẦNG / 22 JOB (GITHUB ACTIONS DAG)",
        f"""
        <p>Hệ thống đã được nâng cấp từ workflow cơ bản 2 nhánh (commit <code>647e144</code>, 16/12/2026) lên <b>cây CI/CD song song 11 tầng (STAGE 0 → STAGE 10) gồm {len(ci_jobs)} job</b> trong <code>.github/workflows/ci.yml</code>. Mọi thay đổi đẩy lên nhánh con, <code>develop</code> hoặc mở PR vào <code>main</code> đều được kiểm tra tự động theo phạm vi tệp để tiết kiệm thời gian mà không bỏ sót rủi ro.</p>
        {figure(svg_cicd_dag(), "Hình 6.1. Sơ đồ DAG đầy đủ 11 tầng / 22 job của đường ống CI/CD GitHub Actions")}

        {h2("6.1", "Bảng đặc tả chi tiết toàn bộ 22 job trong .github/workflows/ci.yml")}
        {table_html(
            ["Tầng", "Job ID", "Tên hiển thị trên GitHub", "Phụ thuộc (needs)", "Dòng"],
            ci_rows,
            col_widths=["11%", "21%", "30%", "31%", "7%"],
            small=True,
            raw_cells=True,
            caption=f"Bảng 6.1. Toàn bộ {len(ci_jobs)} job được trích xuất trực tiếp từ .github/workflows/ci.yml"
        )}

        {h2("6.2", "Các cổng kiểm soát an toàn & tự động hóa phát hành")}
        <ul>
          <li><b>Tối ưu phạm vi (<code>changes</code>):</b> Phát hiện thư mục bị sửa (<code>backend/</code>, <code>frontend/</code>, <code>mobile/</code>, <code>contracts/</code>, <code>ai-worker/</code>, <code>docs/</code>) để bỏ qua job nặng không liên quan nhưng vẫn giữ nguyên 4 check bắt buộc.</li>
          <li><b>Quét bảo mật &amp; Zero-Mock (<code>security-scan</code>):</b> Chặn commit chứa private key, API key hardcode, xác nhận <code>appsettings*.json</code> không có <code>PrivateKey</code>, và đảm bảo <b>0 class mock</b> tồn tại trong <code>backend/src/</code>.</li>
          <li><b>Ma trận E2E 3 nhánh song song (STAGE 3):</b> Tách thành <code>3A</code> (tuyển dụng TV3), <code>3B</code> (lõi TV2/TV4/TV5 kèm kịch bản liên thông <code>acceptance_full_tv1_tv2_tv4_tv5.py</code> đặt ngay sau <code>acceptance_tv5.py</code> để dùng cùng trạng thái chứng nhận trong SQL Server), và <code>3C</code> (bảo mật <code>SEC-01..14</code>).</li>
          <li><b>Kiểm tra tài liệu (<code>docs-check</code>):</b> Sau lần tái cấu trúc thư mục <code>docs/</code> ngày 02/01/2027 (commit <code>f051d0e</code>), job đã nâng cấp từ <code>glob("*.md")</code> lên <code>rglob("*.md")</code> để quét đủ UTF-8, code fences, Mermaid và liên kết tương đối trong cả <code>ba/</code>, <code>bao-cao/</code> và <code>chuyen-de/</code>.</li>
          <li><b>Tự động merge, mở PR &amp; deploy (STAGE 6–9):</b> Nhánh feature xanh tự merge về <code>develop</code>; <code>develop</code> xanh tự mở PR đồng bộ lên <code>main</code> (đã chạy thành công ở <b>PR #10</b> và <b>PR #11</b>); merge vào <code>main</code> tự kéo image <code>ghcr.io/buidi2004/internship-api:sha-*</code> lên VPS <code>180.93.154.231</code>, chạy <code>smoke-verify</code> kiểm tra <code>/health</code> + Netlify proxy rồi back-sync <code>main → develop</code>.</li>
        </ul>

        {h2("6.3", "Sự cố CI/CD thực tế đã gặp và cách xử lý dứt điểm")}
        {table_html(
            ["Sự cố / Run ID", "Nguyên nhân gốc", "Biện pháp khắc phục (Commit)", "Bài học vận hành"],
            [
                ["Thứ tự E2E nhánh 3C (run 53183588073)", "acceptance_full_tv1_tv2_tv4_tv5.py cần chứng nhận đã cấp bởi acceptance_tv5.py trong cùng DB", "Chuyển kịch bản này sang nhánh 3B ngay sau tv5 (5e8306c) → 22/22 job PASS", "Khai báo rõ phụ thuộc fixture DB giữa các script E2E"],
                ["Lỗi biên dịch TS2739 trên FE", "Fallback mock/empty object ở store.tsx thiếu total, page, pageSize cho PagedApiResult", "Sửa khớp kiểu dữ liệu đầy đủ (df034a1) → PR #10 30/30 check PASS", "Chạy tsc -b nghiêm ngặt trước khi mở PR"],
                ["Thiếu import formatDateTime", "Chỉnh sửa AdminPages.tsx bổ sung Email Outbox nhưng quên import helper", "Bổ sung import ngay ở 4d8636a", "Dựa vào cổng Frontend Lint & Vite Build chặn sớm"],
                ["Secrets trong environment.url & mobile peer deps", "GitHub Actions không cho đặt secret trong trường URL; xung đột peer deps Expo", "Gỡ secret khỏi URL, chỉnh cờ cài đặt mobile (46758e2)", "Giữ tách biệt biến công khai và secret môi trường"],
                ["Cảnh báo Node 20 deprecation", "actions/checkout@v4 còn dùng runtime Node 20 (không chặn build)", "Ghi nhận kế hoạch nâng cấp lên v5 khi ổn định", "Theo dõi cảnh báo runner định kỳ mỗi quý"],
            ],
            col_widths=["23%", "28%", "27%", "22%"],
            caption="Bảng 6.2. Các sự cố CI/CD thực tế và cách giải quyết"
        )}
        """
    )

    # ---------------- Chapter 7: Risk, Change Control & Exceptions ----------------
    ch7 = ch_block(
        "Chương 7 · Quản trị rủi ro & thay đổi",
        "7. SỔ ĐĂNG KÝ RỦI RO, KIỂM SOÁT THAY ĐỔI VÀ XỬ LÝ NGOẠI LỆ",
        f"""
        {h2("7.1", "Sổ đăng ký rủi ro dự án (Risk Register R01–R16)")}
        <p>Thang đánh giá đề xuất theo chuẩn quản trị dự án ISO 21502: <b>Xác suất (P: 1–5)</b> × <b>Tác động (I: 1–5)</b> = <b>Điểm ưu tiên (1–25)</b>. Điểm ≥ 12 là rủi ro cao cần xử lý ngay bằng kiểm soát kỹ thuật.</p>
        {table_html(
            ["Mã", "Rủi ro nhận diện", "P×I", "Chủ trì", "Biện pháp giảm thiểu & trạng thái thực tế"],
            [
                ["R01", "Truy cập dữ liệu chéo (IDOR) SV/DN/GV", "3×5=15", "TV1–TV5", "Kiểm tra quyền theo bản ghi ở backend + 14/14 ca SEC & RBAC PASS"],
                ["R02", "Vượt chỉ tiêu tuyển dụng khi nhận Offer đồng thời", "3×5=15", "TV3", "JobPost.RowVersion + transaction nguyên tử; test 3 kịch bản đồng thời PASS"],
                ["R03", "Rò rỉ mật khẩu/API key/private key trên chat/repo", "3×5=15", "TV1", "Quét secret CI 2C, .gitignore, không lưu PII lên chuỗi; khuyến nghị rotate key sau demo"],
                ["R04", "Lệch hợp đồng API giữa BE và FE (cắt field, bịa fallback)", "4×4=16", "TV1", "Thực hiện audit toàn diện loi-md-59 (59 mục A/B/C) & sửa dứt điểm trên FE (5e8306c–0780b28)"],
                ["R05", "Tốn credit GPU Modal khi để container chạy nền", "3×4=12", "TV1", "Đặt min_containers=0, max_containers=1, scaledown_window=60, Proxy Auth bắt buộc"],
                ["R06", "Thiếu POL test / faucet Polygon Amoy gây tắc demo", "4×3=12", "TV1", "Chuyển sang Hardhat EVM nội bộ VPS (chainId: 31337, 10.000 ETH test miễn phí)"],
                ["R07", "Chậm hoặc lỗi mạng từ dịch vụ AI (Gemini / Modal)", "3×4=12", "TV1", "RAG fallback Extractive/SQL; OCR chạy nền maxRetries=2 + tự khôi phục job kẹt"],
                ["R08", "Tệp upload độc hại / giả mạo đuôi / path traversal", "3×4=12", "TV4/TV1", "BoundedReadStream, magic-bytes check, 8 category, chặn .exe/.html/.svg (SEC-03 PASS)"],
                ["R09", "Sửa điểm sau khi đã cấp chứng nhận Blockchain", "2×5=10", "TV5/TV1", "Khóa điểm BR-15, mở khóa tự động thu hồi bản ghi cũ BR-19 (đã test SV015)"],
                ["R10", "Trình duyệt Netlify HTTPS gọi API HTTP VPS bị chặn mixed-content", "4×4=16", "TV1", "Cấu hình netlify.toml proxy /api/* (status 200, force=true), timeout 26s"],
                ["R11", "VPS 4 GB RAM bị OOM khi chạy SQL + Qdrant + API + Hardhat", "3×4=12", "TV1", "Giới hạn mem_limit (2g/512m/1g/512m), OCR maxItems=1 + Array.Clear → tổng chỉ ~1,22 GiB"],
                ["R12", "Thất bại gửi email thông báo (SMTP) làm mất nghiệp vụ", "3×3=9", "TV5", "Tách NotificationEmailOutbox chạy nền + nút Retry trên AdminStatsPage"],
                ["R13", "Tải trang /api/public/portal chậm do serialize 460 KB/req", "3×3=9", "TV4/TV1", "PublicPortalCache lưu sẵn byte[] UTF-8 → P95 giảm 710→357 ms"],
                ["R14", "Mất state Hardhat in-memory khi restart container VPS", "2×3=6", "TV1", "Đặt restart: unless-stopped; script start.sh re-deploy contract xác định 0x5FbDB231..."],
                ["R15", "Thiếu TLS trực tiếp trên chặng proxy Netlify → VPS HTTP", "3×3=9", "TV1", "Rủi ro tồn dư cần nâng cấp Reverse Proxy HTTPS (Caddy/Nginx + Let's Encrypt) khi dùng thật"],
                ["R16", "Tài liệu báo cáo lỗi thời so với mã nguồn & link gãy", "4×2=8", "TV1", "Tổ chức lại docs/ (ba/, bao-cao/, chuyen-de/) + CI docs-check rglob('*.md')"],
            ],
            col_widths=["6%", "28%", "9%", "10%", "47%"],
            small=True,
            caption="Bảng 7.1. Sổ đăng ký 16 rủi ro trọng yếu và biện pháp xử lý đã áp dụng"
        )}

        {h2("7.2", "Quy trình kiểm soát thay đổi (Change Control)")}
        {figure(svg_change_control(), "Hình 7.1. Quy trình 5 bước kiểm soát thay đổi qua Git PR và cổng CI/CD 22 job")}
        <p>Mọi thay đổi nghiệp vụ hoặc kiến trúc lớn trong giai đoạn cuối đều để lại dấu vết kiểm soát đầy đủ trong Git:</p>
        <ul>
          <li><b>CR-01 (Quyền riêng tư OCR):</b> Từ chối đưa dữ liệu nhạy cảm qua Hybrid Gemini; revert <code>d2bcda1</code> tại <code>7150498</code>, chỉ cho phép <code>disabled</code> / <code>modal</code> / <code>gemini</code> cấu hình tường minh và mặc định Production chạy <code>modal</code>.</li>
          <li><b>CR-02 (Hạ tầng Blockchain học phần):</b> Chuyển mục tiêu vận hành live từ Polygon Amoy (vướng faucet) sang <b>Hardhat EVM thật (<code>chainId: 31337</code>)</b> trên VPS, kèm sửa nhãn UI động (<code>fbfb8f0</code>) để không hiển thị sai <code>amoy.polygonscan.com</code>.</li>
          <li><b>CR-03 (Audit BE↔FE `loi-md-59`):</b> Khắc phục dứt điểm các nhóm lỗi A (thiếu UI cho email outbox/OCR stats/company dashboard), B (cắt field <code>PeriodConfig</code>, <code>revokedAt</code>, bịa fallback) và C (nuốt lỗi gọi API).</li>
          <li><b>CR-04 (Chuẩn hóa thư mục <code>docs/</code>):</b> Di chuyển 15 file Markdown phẳng vào <code>ba/</code>, <code>bao-cao/</code>, <code>chuyen-de/</code>, thêm <code>docs/README.md</code> và mở rộng CI <code>rglob</code> (<code>f051d0e</code>).</li>
        </ul>
        """
    )

    # ---------------- Chapter 8: Quality Assurance & Verification ----------------
    ch8 = ch_block(
        "Chương 8 · Quản trị chất lượng & nghiệm thu",
        "8. MA TRẬN KIỂM THỬ ĐA TẦNG, HIỆU NĂNG VÀ BẢO MẬT",
        f"""
        <p>Hệ thống áp dụng chiến lược kiểm thử hình tháp nhiều lớp (Unit → Smart Contract → Python Worker → SQL Server E2E → Security/Edge → Load 5.000 req → Live Browser E2E), đảm bảo không dựa vào dữ liệu giả (zero-mock) ở môi trường nghiệm thu.</p>
        {table_html(
            ["Tầng kiểm thử", "Phạm vi & công cụ", "Kết quả [Thực đo]", "Ghi chú / Phiên bản"],
            [
                ["1. Backend Unit (Release)", "Internship.Domain.UnitTests (20) + Application.UnitTests (214)", "234/234 PASS", "0 Warning, 0 Error (tăng từ 106 → 234)"],
                ["2. Smart Contract", "Hardhat test cho InternshipRegistry.sol (AccessControl, issue/revoke/verify)", "34/34 PASS", "Tương thích ABI cũ + OpenZeppelin 5.x"],
                ["3. AI Worker Logic", "ai-worker/test_worker_logic.py (JSON schema, MST 10/13, batch, CER)", "6/6 PASS", "Chạy tự động trong CI job 1E"],
                ["4. Frontend Lint & Build", "oxlint src + tsc -b && vite build (Vite 8.3.6)", "0 Error", "Bundle chính 77,17 kB gzip (giảm từ 316 kB)"],
                ["5. Mobile TypeCheck", "Expo SDK 58 TypeScript check (job 1C)", "PASS", "Đảm bảo không vỡ hợp đồng API Mobile"],
                ["6. E2E TV2 (Auth/Đợt)", "backend/tests/e2e/acceptance_tv2.py (SQL Server 2022)", "8/8 PASS", "Import, JWT lockout, Draft/Open/Close"],
                ["7. E2E TV3 (Tuyển dụng)", "recruitment-tv3.mjs + SQL concurrency + Playwright Chromium", "PASS", "133/133 xUnit mốc PR #2 + đồng thời BR-22"],
                ["8. E2E TV4 (Portal/File)", "Báo cáo TV4 + acceptance_tv4.py (Internship_E2E_TV4)", "41/41 & 20/20 PASS", "Anti-IDOR, CORS Content-Disposition, SHA-256"],
                ["9. E2E TV5 (Điểm/Notify)", "acceptance_tv5.py + liên thông TV2-TV4-TV5 + full TV1..TV5", "15/15 + 5/5 + 5/5", "Bao gồm BR-14/15/19/27/28 & Closed period"],
                ["10. E2E OCR P1 Zero-Mock", "acceptance_p1_ocr.py (Release Production + Modal contract)", "11/11 PASS", "Consent 400, cache SHA-256, 5/5 RBAC, GPU down"],
                ["11. E2E Security & Biên", "acceptance_security_edge_cases.py (SEC-01..SEC-14)", "14/14 PASS", "0 lỗi 500, 0 SQLi/XSS/IDOR/Upload traversal"],
                ["12. Load Test 5.000 req", "load_test_5000req.py (100 CCU, 9 endpoint trọng yếu)", "5.000/5.000 (200 OK)", "P95 710,17 → 356,92 ms (−49,7%), RPS 717,4"],
                ["13. Live RAG Chatbot", "Benchmark Admin KB (20) + Stress Live 5 vai trò (30)", "20/20 & 30/30 PASS", "Live VPS: grounded=true, ~1,4 s, 105 vector"],
                ["14. Live Blockchain E2E", "Hardhat EVM 31337 trên VPS + verify qua Netlify HTTPS", "12/12 Valid · 12/12 Mismatch", "11/11 EVM receipt 0x1, 5/5 RBAC/IDOR PASS"],
                ["15. Live Browser E2E", "Kiểm tra trực tiếp 4 dashboard + /xac-minh + /app/chung-nhan*", "PASS (0 lỗi console)", "Default light mode, 0 HTTP 4xx/5xx"],
            ],
            col_widths=["20%", "34%", "18%", "28%"],
            small=True,
            caption="Bảng 8.1. Tổng hợp 15 lớp kiểm chứng chất lượng toàn hệ thống (không cộng gộp trùng lặp)"
        )}
        {figure(svg_load_chart(), "Hình 8.1. So sánh kết quả kiểm thử chịu tải 5.000 request (100 CCU) trước và sau tối ưu PublicPortalCache")}
        <p>Lưu ý phương pháp luận kiểm thử: tổng <b>78/78 kịch bản E2E SQL Server</b> trong báo cáo TV1 gồm <code>TV2 (8) + TV4 (20) + TV5 (15) + TV2-4-5 (5) + Full TV1-5 (5) + Security (14) + OCR P1 (11)</code>; báo cáo không cộng dồn trùng với <code>acceptance_tv1.py (11/11)</code> hay bộ test cũ trước khi mở rộng.</p>
        """
    )

    # ---------------- Chapter 9: Live Production, AI/OCR, Blockchain & MCP ----------------
    ch9 = ch_block(
        "Chương 9 · Quản trị công nghệ & vận hành Live",
        "9. QUẢN TRỊ AI/OCR, RAG, BLOCKCHAIN, MCP VÀ TRIỂN KHAI PRODUCTION",
        f"""
        {h2("9.1", "Kiến trúc triển khai Live Production (VPS + Netlify + Cloud AI)")}
        {figure(svg_deploy_topology(), "Hình 9.1. Sơ đồ triển khai thực tế trên Netlify HTTPS và VPS ZCloudViet 180.93.154.231")}
        {table_html(
            ["Thành phần / Container", "Image / Dịch vụ", "RAM thực đo / Giới hạn", "Cấu hình bảo mật & mạng"],
            [
                ["Frontend Web", "Netlify CDN (dthu-internship.netlify.app)", "Managed CDN", "HTTPS, light mode mặc định, proxy /api/* (26s timeout)"],
                ["internship-api", "ghcr.io/buidi2004/internship-api:sha-*", "141,9 MiB / 1 GiB", "ASP.NET Core Production, chỉ bind 127.0.0.1:5000, env_file .env"],
                ["internship-sqlserver", "mcr.microsoft.com/mssql/server:2022-latest", "947,4 MiB / 2 GiB", "Mạng Docker nội bộ, MSSQL_MEMORY_LIMIT_MB=1536, volume lưu bền"],
                ["internship-qdrant", "qdrant/qdrant:v1.13.4", "23,6 MiB / 512 MiB", "Mạng Docker nội bộ, 36 tài liệu / 105 vector HNSW"],
                ["internship-hardhat", "internship-hardhat:local (EVM 31337)", "105,8 MiB / 512 MiB", "Mạng nội bộ internship_default, KHÔNG mở cổng 8545 ra internet"],
                ["Modal GPU OCR", "dthu-internship-ocr-p1 (L4→T4)", "Serverless (min=0)", "requires_proxy_auth=True, zeroRetention=true, scaledown 60s"],
                ["Gemini API", "gemini-3.5-flash-lite", "Cloud API", "CHỈ dùng cho RAG Chatbot qua GEMINI_API_KEY"],
                ["Tổng RAM 4 container VPS", "ZCloudViet (2 vCPU · 3,8 GiB RAM)", "~1,22 GiB / 3,8 GiB", "Còn dư ~2,58 GiB RAM an toàn cho tải cao điểm"],
            ],
            col_widths=["21%", "29%", "19%", "31%"],
            caption="Bảng 9.1. Hồ sơ tài nguyên & bảo mật thực tế trên môi trường Live Production (02/01/2027)"
        )}

        {h2("9.2", "Quản trị AI có trách nhiệm: OCR Modal GPU & RAG Chatbot")}
        {figure(svg_ocr_pipeline(), "Hình 9.2. Luồng kiểm soát OCR P1 Zero-Mock với sự đồng ý (consent) và cache SHA-256")}
        <p>Về mặt quản trị dữ liệu cá nhân (tuân thủ nguyên tắc tối thiểu hóa dữ liệu), quy trình OCR buộc phải đi qua 4 chốt chặn: <b>(1) Consent bắt buộc</b> (từ chối trả 400 / bỏ qua job nền), <b>(2) Giới hạn 3 job đồng thời / user</b> và magic-bytes, <b>(3) Zero-retention trên Modal GPU</b> (không ghi ảnh lên volume/log), <b>(4) Rà soát bởi con người</b> (<code>ExtractionComparisonPanel</code>). Trên môi trường live đã kiểm chứng <b>5 job <code>BusinessLicense</code> thật</b> (<code>avgLatencyMs: 11.703,2 ms</code>, <code>pendingJobs: 0</code>, <code>failedJobs: 0</code>, từ chối bịa tên/địa chỉ/đại diện khi thiếu chữ và hit cache SHA-256 tức thời khi bấm <i>Quét lại</i>).</p>
        {figure(svg_rag_pipeline(), "Hình 9.3. Pipeline Hybrid RAG Chatbot bảo vệ chống Prompt Injection và phân quyền trước truy xuất")}

        {h2("9.3", "Quản trị công cụ phát triển MCP (dthu-ui)")}
        {figure(svg_mcp_arch(), "Hình 9.4. Kiến trúc MCP dthu-ui phục vụ phát triển giao diện (không chạy ở runtime production)")}
        <p>Tệp <code>.mcp.json</code> ở thư mục gốc khai báo duy nhất máy chủ <code>dthu-ui</code> để AI IDE tra cứu component giao diện chuẩn Trường ĐH Đồng Tháp. Việc phân biệt rõ giữa <b>công cụ hỗ trợ phát triển (dev-time MCP)</b> và <b>chức năng AI nghiệp vụ (runtime RAG/OCR)</b> giúp tránh hiểu lầm về phạm vi tấn công hay nghĩa vụ bảo mật production.</p>

        {h2("9.4", "Quản trị vận hành, sao lưu, phục hồi & rotation bí mật")}
        <ul>
          <li><b>Sao lưu phối hợp:</b> Cần sao lưu đồng thời 3 volume (<code>internship-sqlserver-data</code>, <code>internship-uploads</code>, <code>internship-dataprotection</code>) cùng snapshot <code>internship-qdrant-data</code> để không lệch khóa ngoại file hoặc khóa phiên cookie.</li>
          <li><b>Kế hoạch rotation credentials:</b> Sau khi hoàn tất trình diễn học phần, quản trị viên cần đổi mật khẩu <code>root</code> VPS, tạo lại <code>GEMINI_API_KEY</code> và Gmail App Password mới, đồng thời chuyển <code>SEED_ENABLED=false</code> khi vận hành dữ liệu thật.</li>
          <li><b>Khắc phục sự cố nhanh:</b> Lỗi API sau deploy → kiểm tra log container &amp; rollback tag <code>ghcr.io/...:sha-*</code> trước đó; lỗi OCR chậm → kiểm tra trạng thái hàng đợi <code>/api/extractions/stats</code>; lỗi gửi thư → kiểm tra thẻ <i>Email Outbox thất bại</i> trên <code>/app/thong-ke</code> và bấm <i>Thử lại</i>.</li>
        </ul>
        """
    )

    # ---------------- Chapter 10: Communication, Handover & Lessons ----------------
    ch10 = ch_block(
        "Chương 10 · Chuyển giao & bài học kinh nghiệm",
        "10. TRUYỀN THÔNG, BÀN GIAO, BÀI HỌC VÀ ĐỊNH HƯỚNG MỞ RỘNG",
        f"""
        {h2("10.1", "Cơ chế truyền thông nhóm và chuẩn hóa tài liệu")}
        <p>Trong dự án 5 thành viên có nhiều điểm giao cắt API, nhóm duy trì giao tiếp bất đồng bộ dựa trên <b>văn bản chuẩn hóa trong repo</b> (<i>docs-as-code</i>). Khi hoàn tất tái cấu trúc ngày 02/01/2027 (<code>f051d0e</code>), toàn bộ 16 file Markdown trong <code>docs/</code> được phân thành 3 thư mục rõ ràng kèm mục lục <code>docs/README.md</code> và kiểm tra tự động qua CI:</p>
        {table_html(
            ["Thư mục", "Số lượng", "Đối tượng đọc & mục đích sử dụng", "Cơ chế kiểm soát chất lượng"],
            [
                ["docs/ba/", "5 file", "Đặc tả nghiệp vụ TV1–TV5, API contract, ERD, checklist quy tắc BR", "CI docs-check rglob (UTF-8, Mermaid, link)"],
                ["docs/bao-cao/", "5 file", "Báo cáo nghiệm thu chi tiết từng thành viên & minh chứng kiểm thử", "Đối chiếu với commit & script E2E thật"],
                ["docs/chuyen-de/", "5 file", "OCR P1, Security 14/14, Load 5.000 req, audit loi-md-59.md, tiến độ TV4", "Gắn chặt số đo máy móc & mốc ngày"],
                ["docs/exports/", "Cục bộ", "Các bản xuất Word/PPTX/PDF trình bày học phần (không làm nặng Git)", "Tự động tạo lại bằng scripts/"],
            ],
            col_widths=["18%", "11%", "43%", "28%"],
            caption="Bảng 10.1. Cấu trúc quản trị tri thức tài liệu sau tối ưu (commit f051d0e)"
        )}

        {h2("10.2", "Checklist bàn giao vận hành & chuyển giao học phần")}
        {table_html(
            ["Hạng mục bàn giao", "Vị trí / Bằng chứng", "Trạng thái"],
            [
                ["Mã nguồn Backend .NET 10, Frontend React 19, Mobile Expo, Contract Solidity, AI Worker", "GitHub public buidi2004/web-technology-and-project-management (develop/main)", "Hoàn tất"],
                ["Cấu hình triển khai mẫu không chứa bí mật", "docker-compose.yml, docker-compose.prod.yml, netlify.toml, .env.example", "Hoàn tất"],
                ["Cây CI/CD 11 tầng / 22 job tự động hóa đầy đủ", ".github/workflows/ci.yml (4 check bắt buộc trên main)", "Hoàn tất"],
                ["Hệ thống chạy thật trên Internet để hội đồng kiểm chứng", "https://dthu-internship.netlify.app (298 user, 15 bản ghi BC, 5 job OCR)", "Live 24/7"],
                ["Dữ liệu xác minh công khai Blockchain mẫu", "SV012 Valid · SV015 Revoked · SV015 Reissued (kiểm trực tiếp tại /xac-minh)", "Verified"],
                ["Bổ sung E2E tự động UI cho OCR & Email Outbox", "Hiện đã kiểm qua API + Playwright thủ công", "Đề xuất GĐ2"],
                ["Nâng cấp TLS trực tiếp cho VPS (Nginx/Caddy + Let's Encrypt)", "Hiện HTTPS chấm dứt ở Netlify CDN, chặng proxy Netlify → VPS dùng HTTP", "Đề xuất GĐ2"],
                ["Ghi công khai trên Polygon Amoy / Mainnet (nếu trường đầu tư phí gas)", "Contract tham chiếu 0xE045...0ef1 (80002), giữ Private Key trong KMS/HSM", "Tùy chọn"],
            ],
            col_widths=["39%", "45%", "16%"],
            caption="Bảng 10.2. Danh mục bàn giao cuối kỳ và hạng mục đề xuất giai đoạn tiếp theo"
        )}

        {h2("10.3", "Bài học kinh nghiệm cốt lõi")}
        <ol>
          <li><b>Khóa hợp đồng dữ liệu trước khi tách nhánh:</b> Việc thống nhất <code>BA v1.5/v1.6</code> giúp hoán đổi linh hoạt giữa TV3/TV4 (Minh Chiến làm BA-TV3, Phi Long làm BA-TV4) mà không gây xung đột schema lớn.</li>
          <li><b>Audit BE ↔ FE sớm tránh "tính năng mù":</b> Đợt rà soát <code>loi-md-59.md</code> phát hiện nhiều API đã viết xong (Email Outbox, OCR stats, company dashboard) nhưng chưa nối lên UI — từ đó sinh ra quy tắc đối chiếu DTO hai chiều.</li>
          <li><b>Tối ưu chi phí &amp; độ tin cậy trước khi trình diễn:</b> Tự động tắt GPU Modal (<code>min_containers=0</code>), dùng Hardhat EVM nội bộ thay faucet testnet chập chờn và cache byte JSON cho <code>/public/portal</code> đã loại bỏ hoàn toàn điểm nghẽn khi demo.</li>
          <li><b>Bảo vệ nhánh <code>main</code> bằng tự động hóa thật:</b> CI/CD 22 job không chỉ để đẹp sơ đồ — nó đã bắt đúng lỗi kiểu TypeScript <code>TS2739</code> và lỗi thứ tự E2E nhánh 3C trước khi code lên production.</li>
        </ol>
        """
    )

    # ---------------- Appendix A: Complete Git Commit Log ----------------
    dev_rows = [[c["sha"], c["date"], c["author"], c["subject"]] for c in commits_dev]
    br_rows = [[c["sha"], c["date"], c["author"], c["refs"], c["subject"]] for c in commits_branch]
    mg_rows = [[c["sha"], c["date"], c["author"], c["subject"]] for c in commits_merge]
    app_a = ch_block(
        "Phụ lục A · Nhật ký cấu hình Git đầy đủ",
        "PHỤ LỤC A. TOÀN BỘ LỊCH SỬ COMMIT & MERGE CỦA DỰ ÁN",
        f"""
        <p>Toàn bộ danh sách dưới đây được <b>trích xuất tự động từ Git</b> tại thời điểm biên soạn (HEAD: <code>f051d0e</code>, ngày 02/01/2027), bao gồm <b>{len(commits_dev)} commit non-merge trên <code>develop</code></b>, <b>{len(commits_branch)} commit trên nhánh remote riêng</b> và <b>{len(commits_merge)} merge commit</b>.</p>
        {h2("A.1", f"Danh sách {len(commits_dev)} commit non-merge trên nhánh develop (mới → cũ)")}
        {table_html(["SHA", "Ngày", "Tác giả Git", "Thông điệp commit"], dev_rows, col_widths=["9%", "12%", "18%", "61%"], small=True)}
        {h2("A.2", f"Danh sách {len(commits_branch)} commit trên nhánh remote không merge trực tiếp")}
        {table_html(["SHA", "Ngày", "Tác giả", "Ref", "Thông điệp commit"], br_rows, col_widths=["9%", "12%", "17%", "16%", "46%"], small=True)}
        {h2("A.3", f"Danh sách {len(commits_merge)} merge commit / Pull Request tích hợp")}
        {table_html(["SHA", "Ngày", "Tác giả", "Thông điệp merge"], mg_rows, col_widths=["9%", "12%", "20%", "59%"], small=True)}
        """
    )

    # ---------------- Appendix B: BR & Security Traceability Matrix ----------------
    br_rows_data = [
        ["BR-01", "Ngưỡng tín chỉ (TTCS ≥ 70, TTTN ≥ 110 + đạt TTCS)", "TV2", "PeriodService.CheckEligibilityAsync", "MemberTwoTests, acceptance_tv2.py"],
        ["BR-05", "Giới hạn tối đa 5 đơn ứng tuyển đang xử lý / đợt", "TV3", "ApplicationService.ApplyAsync", "RecruitmentTests, SQL concurrent"],
        ["BR-08", "Kiểm soát chỉ tiêu tin tuyển dụng đồng thời (RowVersion)", "TV3", "ApplicationService.AcceptOfferAsync", "RecruitmentTests, SQL concurrent"],
        ["BR-09", "Mỗi GVHD tối đa 15 SV / đợt", "TV1", "InternshipService.AssignAsync", "InternshipServiceTests"],
        ["BR-10", "GVPB bắt buộc khác GVHD (TTTN)", "TV1", "InternshipService.AssignAsync", "InternshipServiceTests"],
        ["BR-11", "TTTN bắt buộc nộp & duyệt đề cương trước báo cáo cuối", "TV1", "TrackingService.SubmitReportAsync", "TrackingServiceTests"],
        ["BR-12", "Quản lý phiên bản báo cáo, khóa bản v cũ khi nộp lại", "TV1", "TrackingService.ReviewReportAsync", "TrackingServiceTests, acceptance_tv4.py"],
        ["BR-13", "Đổi / hủy nơi thực tập 2 cấp (GVHD → Giáo vụ), giữ nhật ký cũ", "TV1", "InternshipService.ResolveChangeRequest", "InternshipServiceTests, acceptance_tv4.py"],
        ["BR-14", "Điểm liệt thành phần = 0, điểm đạt mặc định ≥ 5,0", "TV5", "ScoringCalculator.CalculateFinalScore", "ScoringCalculatorEvaluationTests"],
        ["BR-15", "Khóa điểm & mở khóa bắt buộc ghi lý do + AuditLog", "TV5", "EvaluationService.UnlockAsync", "EvaluationServiceTests, acceptance_tv5.py"],
        ["BR-16", "Ẩn điểm chưa công bố với SV; AuditLogs bất biến", "TV4/TV5", "DashboardService, FileService, AuditLog", "DashboardServiceTests, TV4 41/41"],
        ["BR-17", "Chỉ cấp Blockchain khi Passed + Published + Locked", "TV1", "BlockchainService.IssueAsync", "BlockchainServiceTests, Hardhat 31337"],
        ["BR-18", "Không lưu PII lên Smart Contract (chỉ recordId + SHA-256)", "TV1", "InternshipRegistry.sol", "Hardhat 34/34, audit code"],
        ["BR-19", "Mở khóa điểm tự động thu hồi chứng nhận cũ (replacedBy)", "TV5→TV1", "EvaluationService → BlockchainService", "SV015 live Revoke + Reissue"],
        ["BR-20", "Ghi Blockchain bất đồng bộ qua hàng đợi Worker (15s)", "TV1", "BlockchainWorker", "11/11 EVM receipt 0x1"],
        ["BR-21", "Quản lý khóa ký tách biệt admin (ISSUER_ROLE)", "TV1", "BlockchainIssuers, AccessControl", "AD-12 verified on live VPS"],
        ["BR-22", "Hủy/từ chối hồ sơ SystemOffer tự hoàn chỉ tiêu tin còn hạn", "TV1/TV3", "InternshipService.ReleaseJobQuota", "InternshipServiceTests, recruitment-tv3.mjs"],
        ["BR-23", "Đạt tối thiểu 80% số tuần nhật ký (làm tròn lên)", "TV1/TV5", "ScoringCalculator.MeetsMinimumLogPct", "ScoringCalculatorTrackingTests"],
        ["BR-24", "Cảnh báo SV chậm ≥ 2 tuần quá hạn chưa nộp nhật ký", "TV1", "TrackingService.GetLaggingStudents", "acceptance_tv4.py, UI GV/Admin"],
        ["BR-26", "Giới hạn số SV phản biện tối đa (MaxReviewStudents = 15)", "TV1/TV2", "PeriodConfig, InternshipService", "InternshipServiceTests"],
        ["BR-27", "Làm tròn Rubric 2 số thập phân & điểm tổng half-up", "TV5", "ScoringCalculator", "ScoringCalculatorEvaluationTests (11)"],
        ["BR-28", "Ngoại lệ Giáo vụ ghi đè điểm (AdminOverride) kèm lý do", "TV5", "EvaluationService.AdminOverrideAsync", "EvaluationServiceTests (12)"],
    ]
    sec_rows = [
        ["SEC-01", "SQLi & XSS trên 6 API tìm kiếm", "6/6 trả 200, không lỗi 500"],
        ["SEC-02", "Biên GUID, enum, JSON lỗi, pagination cực đại", "404/400/200 (Clamp ≤ 500)"],
        ["SEC-03", "Upload cấm (.exe/.html/.svg), traversal, magic bytes", "400/401 chặn sạch"],
        ["SEC-04", "JWT sai chữ ký, ngẫu nhiên, thiếu Bearer", "6/6 trả 401"],
        ["SEC-05", "IDOR chéo doanh nghiệp (VNG đọc/ghi FPT)", "403 / 404 anti-enumeration"],
        ["SEC-06", "Biên JobPost & SV gọi API HR", "400/403/404 chuẩn"],
        ["SEC-07", "Biên Blockchain (verify hex sai, revoke rỗng, SV gọi admin)", "403/400/200 NotFound"],
        ["SEC-08", "Publish 5 luồng song song & điểm biên (-0.01 / 10.01)", "5×204 · 409/400"],
        ["SEC-09", "Import trùng, đổi MK sai, reset token giả", "skipped=1, 400 sạch"],
        ["SEC-10", "Portal CMS ImageUrl ftp://, traversal, SV/GV ghi tin", "400/404/403"],
        ["SEC-11", "CORS Preflight origin hợp lệ vs độc hại", "Chỉ echo origin cho phép"],
        ["SEC-12", "Health check /health", "200 ok"],
        ["SEC-13", "Biên ChangeRequest / Report / Meeting", "400/403/404"],
        ["SEC-14", "Cách ly /applications/company & /companies/me", "200 scoped / 403"],
    ]
    app_b = ch_block(
        "Phụ lục B · Ma trận truy vết yêu cầu & bảo mật",
        "PHỤ LỤC B. MA TRẬN TRUY VẾT BR-01..BR-28 VÀ KIỂM THỬ SEC-01..SEC-14",
        f"""
        {h2("B.1", "Truy vết quy tắc nghiệp vụ cốt lõi (BA → Code → Kiểm thử)")}
        {table_html(["Mã BR", "Nội dung quy tắc", "TV", "Thành phần thực thi", "Bằng chứng kiểm thử"], br_rows_data, col_widths=["8%", "34%", "8%", "25%", "25%"], small=True)}
        {h2("B.2", "Kết quả 14 kịch bản bảo mật, IDOR & biên dữ liệu (acceptance_security_edge_cases.py)")}
        {table_html(["Mã ca", "Phạm vi kiểm tra", "Kết quả thực tế [14/14 PASS]"], sec_rows, col_widths=["12%", "52%", "36%"], small=True)}
        {h2("B.3", "Thống kê quy mô hệ thống hiện tại (đo tự động từ kho mã nguồn)")}
        {table_html(
            ["Chỉ số cấu trúc mã nguồn", "Số lượng", "Chỉ số kiểm thử & vận hành", "Số lượng"],
            [
                ["Tệp mã nguồn Backend C# (backend/src)", "84 file (14.877 dòng)", "Tệp test Backend C# (backend/tests)", "19 file (182 [Fact]/[Theory] → 234 ca)"],
                ["Tệp giao diện Web TS/TSX (frontend/src)", "110 file (27.623 dòng)", "Kịch bản E2E (py/mjs) & Load test", "9 E2E + 3 Load"],
                ["Tệp ứng dụng Mobile Expo (mobile/src)", "31 file (2.478 dòng)", "Tài liệu tri thức RAG nhúng (KbMarkdown)", "10 file (+26 core)"],
                ["API Endpoints (Endpoints.cs)", f"{len(endpoints)} endpoint", "Thực thể Domain (Entities/*.cs)", f"{len(entities)} entity"],
                ["Smart Contract Solidity", "1 file (112 dòng)", "AI Worker Python (ai-worker/*.py)", "3 file (482 dòng, 6 test)"],
                ["Tài liệu Markdown trong docs/", "16 file", "Job tự động trong CI/CD ci.yml", f"{len(ci_jobs)} job (11 tầng)"],
            ],
            col_widths=["31%", "19%", "31%", "19%"],
            caption="Bảng B.3. Thống kê quy mô kỹ thuật thực tế tại commit f051d0e"
        )}
        """
    )

    # ---------------- References & Conclusion ----------------
    refs = ch_block(
        "Tài liệu tham khảo & kết luận",
        "TÀI LIỆU THAM KHẢO VÀ KẾT LUẬN CHUNG",
        f"""
        {h2("", "Tài liệu tham khảo (đánh số liên tục [1]–[16])")}
        <div class="refs">
          <p>[1] Nhóm dự án DThU. <i>BA_He_thong_Quan_ly_Thuc_tap.md</i> (Phiên bản 1.6, cập nhật 02/01/2027). Tài liệu phân tích nghiệp vụ chuẩn tại thư mục gốc repository.</p>
          <p>[2] Nhóm dự án DThU. <i>docs/ba/BA_ThanhVien1..5.md</i> và <i>docs/bao-cao/BaoCao_ThanhVien1..5.md</i>. Bộ đặc tả và báo cáo nghiệm thu chi tiết của 5 thành viên.</p>
          <p>[3] Nhóm dự án DThU. <i>docs/chuyen-de/BaoCao_P1_OCR_Vision_TV1.md</i>, <i>BaoCao_KiemThu_E2E_BaoMat_Va_Bien.md</i>, <i>BaoCao_HieuNang_Va_ChiuTai_5000Req.md</i> và <i>loi-md-59.md</i>.</p>
          <p>[4] Kho mã nguồn GitHub công khai: <code>https://github.com/buidi2004/web-technology-and-project-management</code> (branch <code>develop</code> / <code>main</code>, PR #1–#11).</p>
          <p>[5] ISO. <i>ISO 21502:2020 — Project, programme and portfolio management — Guidance on project management</i>. https://www.iso.org/standard/74947.html</p>
          <p>[6] Project Management Institute (PMI). <i>A Guide to the Project Management Body of Knowledge (PMBOK Guide)</i>, 7th Edition. https://www.pmi.org/standards/pmbok</p>
          <p>[7] ISO/IEC/IEEE. <i>42010:2022 — Software, systems and enterprise — Architecture description</i>. https://www.iso.org/standard/74393.html</p>
          <p>[8] GitHub. <i>GitHub Actions Workflow Syntax &amp; Branch Protection Rules</i>. https://docs.github.com/en/actions/reference/workflows-and-actions/workflow-syntax</p>
          <p>[9] Docker. <i>Use Docker Compose in production</i>. https://docs.docker.com/compose/how-tos/production/</p>
          <p>[10] Netlify. <i>Redirects, Rewrites and Proxies</i>. https://docs.netlify.com/manage/routing/redirects/rewrites-proxies/</p>
          <p>[11] Modal Labs. <i>Serverless GPU Containers &amp; Proxy Authentication</i>. https://modal.com/docs/guide/webhook-proxy-auth</p>
          <p>[12] Qdrant. <i>Vector Search Engine &amp; HNSW Indexing Documentation</i>. https://qdrant.tech/documentation/</p>
          <p>[13] OpenZeppelin. <i>Contracts 5.x — AccessControl</i>. https://docs.openzeppelin.com/contracts/5.x/access-control</p>
          <p>[14] OWASP Foundation. <i>API Security Top 10 (2023)</i> &amp; <i>ASVS</i>. https://owasp.org/API-Security/</p>
          <p>[15] Model Context Protocol. <i>Architecture Specification (2024-11-05)</i>. https://modelcontextprotocol.io/specification/2024-11-05/architecture/index</p>
          <p>[16] Quốc hội Việt Nam. <i>Luật Bảo vệ dữ liệu cá nhân</i> (định hướng đồng ý/tối thiểu hóa dữ liệu cá nhân cho CV và OCR).</p>
        </div>

        {h2("", "Kết luận và xác nhận mục tiêu")}
        <p>Đến thời điểm <b>02/01/2027</b>, dự án <b>Hệ thống Web và Mobile Quản lý &amp; Đăng ký Thực tập Sinh viên DThU</b> đã hoàn thành đầy đủ chuỗi tích hợp của <b>cả 5 thành viên</b>, đi vào vận hành thực tế trên <b>Netlify HTTPS + VPS ZCloudViet `180.93.154.231`</b>, đạt toàn bộ chỉ tiêu kiểm thử trọng yếu (<code>234/234</code> xUnit, <code>34/34</code> Hardhat, <code>6/6</code> Python worker, <code>78/78</code> E2E SQL Server, <code>14/14</code> Security, tải <code>5.000</code> request với <code>P95 = 356,92 ms</code>), và có lịch sử cấu hình minh bạch trên Git cùng đường ống <b>CI/CD 11 tầng / 22 job</b>.</p>
        {table_html(
            ["Mục tiêu quản trị", "Bằng chứng xác nhận cuối cùng", "Kết luận"],
            [
                ["Phạm vi & phân công 5 thành viên", "5 BA + 5 Báo cáo + 70 commit non-merge (all refs) + 11 PR", "Đạt 100%"],
                ["Quản trị rủi ro & chất lượng", "Sổ rủi ro R01–R16, SEC-01..14, P95 356,92 ms, 0 mock src/", "Đạt 100%"],
                ["Tự động hóa Git & CI/CD", "Branch protection main (4 check) + DAG 11 tầng / 22 job", "Đạt 100%"],
                ["Tích hợp AI/OCR/Blockchain thật", "Modal GPU (5 job) · Gemini+Qdrant (105 vec) · Hardhat 31337 (15 rec)", "Live & Verified"],
                ["Hạn chế tồn dư (minh bạch)", "Chưa chấm giờ công cá nhân; proxy chặng Netlify→VPS nên lên HTTPS", "Ghi nhận GĐ2"],
            ],
            col_widths=["30%", "52%", "18%"],
            caption="Bảng kết luận đối chiếu mục tiêu học phần Quản lý Dự án"
        )}
        """
    )

    body = (
        build_cover(
            "QUẢN LÝ DỰ ÁN",
            "Bản hoàn thiện tích hợp đủ 5 thành viên · Lịch sử Git & PR · CI/CD 11 tầng / 22 job · Vận hành thực tế Live VPS & Netlify",
            "<b>Mã nguồn:</b> github.com/buidi2004/web-technology-and-project-management &nbsp;|&nbsp; <b>Demo:</b> dthu-internship.netlify.app",
        )
        + exec_summary
        + toc_markers_html
        + ch1 + ch2 + ch3 + ch4 + ch5 + ch6 + ch7 + ch8 + ch9 + ch10
        + app_a + app_b + qlda_extra_chapters() + refs
    )
    return f"""<!DOCTYPE html><html lang="vi"><head><meta charset="utf-8"><title>Báo cáo Quản lý Dự án — DThU</title><style>{base_css("Hệ thống quản lý & đăng ký thực tập DThU · Quản lý dự án")}</style></head><body>{body}</body></html>"""


TOC_MARKERS = [
    ("CHƯƠNG", "1. BỐI CẢNH, MỤC TIÊU, PHẠM VI VÀ CÁC BÊN LIÊN QUAN", True),
    ("1.1", "Bối cảnh thực tiễn và bài toán quản lý tại Khoa", False),
    ("1.2", "Mục tiêu dự án và thước đo giá trị", False),
    ("1.3", "Phạm vi trong và ngoài dự án", False),
    ("1.4", "Phân tích các bên liên quan", False),
    ("1.5", "Ma trận phân trách nhiệm RACI", False),
    ("CHƯƠNG", "2. PHÂN TÍCH NGHIỆP VỤ, WBS VÀ ƯỚC LƯỢNG CHI PHÍ – NGUỒN LỰC", True),
    ("2.1", "So sánh hai loại hình thực tập", False),
    ("2.2", "Ba nguồn tiếp nhận hồ sơ và vòng đời 8 giai đoạn", False),
    ("2.3", "Cấu trúc phân rã công việc (WBS)", False),
    ("2.4", "Ước lượng giờ công & dự toán chi phí", False),
    ("CHƯƠNG", "3. KẾ HOẠCH TIẾN ĐỘ 16 TUẦN, MỐC THỰC TẾ VÀ ĐƯỜNG GĂNG", True),
    ("3.1", "Biểu đồ Gantt 16 tuần", False),
    ("3.2", "Phân tích đường găng", False),
    ("3.3", "Cơ chế kiểm soát tiến độ bằng chỉ số giá trị đạt được", False),
    ("CHƯƠNG", "4. HỒ SƠ ĐÓNG GÓP & BÀN GIAO CHI TIẾT 5 THÀNH VIÊN", True),
    ("4.1", "Thành viên 1 (Nhóm trưởng): Bùi Dĩ", False),
    ("4.2", "Thành viên 2: Phạm Văn Tú", False),
    ("4.3", "Thành viên 3 (Phạm vi BA-TV3): Phạm Minh Chiến", False),
    ("4.4", "Thành viên 4 (Phạm vi BA-TV4 & hardening TV3): Nguyễn Phi Long", False),
    ("4.5", "Thành viên 5: Nam", False),
    ("CHƯƠNG", "5. QUY TRÌNH GIT, CHIẾN LƯỢC NHÁNH, COMMIT VÀ PULL REQUEST", True),
    ("5.1", "Chiến lược phân nhánh", False),
    ("5.2", "Thống kê đóng góp Git toàn bộ 5 thành viên", False),
    ("5.3", "Lịch sử 11 Pull Request", False),
    ("CHƯƠNG", "6. ĐƯỜNG ỐNG CI/CD 11 TẦNG / 22 JOB (GITHUB ACTIONS DAG)", True),
    ("6.1", "Bảng đặc tả chi tiết toàn bộ 22 job", False),
    ("6.2", "Các cổng kiểm soát an toàn", False),
    ("6.3", "Sự cố CI/CD thực tế", False),
    ("CHƯƠNG", "7. SỔ ĐĂNG KÝ RỦI RO, KIỂM SOÁT THAY ĐỔI VÀ XỬ LÝ NGOẠI LỆ", True),
    ("CHƯƠNG", "8. MA TRẬN KIỂM THỬ ĐA TẦNG, HIỆU NĂNG VÀ BẢO MẬT", True),
    ("CHƯƠNG", "9. QUẢN TRỊ AI/OCR, RAG, BLOCKCHAIN, MCP VÀ TRIỂN KHAI PRODUCTION", True),
    ("CHƯƠNG", "10. TRUYỀN THÔNG, BÀN GIAO, BÀI HỌC VÀ ĐỊNH HƯỚNG MỞ RỘNG", True),
    ("", "PHỤ LỤC A. TOÀN BỘ LỊCH SỬ COMMIT & MERGE CỦA DỰ ÁN", True),
    ("", "PHỤ LỤC B. MA TRẬN TRUY VẾT BR-01..BR-28 VÀ KIỂM THỬ SEC-01..SEC-14", True),
    ("", "PHỤ LỤC C. VẬN HÀNH CI/CD (22 JOB), RUNBOOK & AUDIT BE ↔ FE", True),
    ("", "PHỤ LỤC D. TRÍCH LỤC BÁO CÁO AUDIT BE ↔ FE (02/01/2027)", True),
    ("", "PHỤ LỤC E. TRÍCH LỤC NGHIỆM THU THÀNH VIÊN 2–5 & TẢI 5.000 REQUEST", True),
    ("", "TÀI LIỆU THAM KHẢO VÀ KẾT LUẬN CHUNG", True),
]


if __name__ == "__main__":
    pages = compile_two_pass_pdf(build_html, OUT_PDF, TOC_MARKERS, "dthu_qlda_v2")
    print(f"GENERATED: {OUT_PDF} -> {pages} pages ({OUT_PDF.stat().st_size // 1024} KB)")
