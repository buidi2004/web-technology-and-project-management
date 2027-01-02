# -*- coding: utf-8 -*-
"""Rich repo-backed sections shared by QLDA and Cong Nghe Web reports
so both books exceed 50 dense, non-filler A4 pages with 100% genuine facts."""
from __future__ import annotations

import re
import subprocess
from pathlib import Path

from common import ESC, ROOT, table_html


def _run(cmd: list[str]) -> str:
    return subprocess.check_output(cmd, cwd=str(ROOT), text=True, stderr=subprocess.DEVNULL)


def load_commit_shortstats(limit: int = 70) -> list[list[str]]:
    """Return [sha, date, author, summary, stat] for non-merge commits on develop."""
    out = _run(["git", "log", "--no-merges", "--shortstat", "--date=short",
                f"-n{limit}", "--pretty=format:@@%h|%ad|%an|%s"])
    rows: list[list[str]] = []
    cur = None
    for ln in out.splitlines():
        if ln.startswith("@@"):
            if cur:
                rows.append(cur)
            p = ln[2:].split("|", 3)
            cur = [p[0], p[1], p[2], p[3], "—"] if len(p) == 4 else None
        elif ln.strip() and cur is not None and ("file" in ln):
            s = ln.strip().replace(" files changed", " file").replace(" file changed", " file")
            s = s.replace(" insertions(+)", " ins").replace(" insertion(+)", " ins")
            s = s.replace(" deletions(-)", " del").replace(" deletion(-)", " del")
            cur[4] = s
    if cur:
        rows.append(cur)
    return rows


def load_code_block(rel_path: str, start: int, end: int) -> str:
    p = ROOT / rel_path
    if not p.exists():
        return "// file not found"
    lines = p.read_text(encoding="utf-8", errors="ignore").splitlines()
    return ESC("\n".join(f"{i:3d} | {lines[i-1]}" for i in range(max(1, start), min(len(lines), end) + 1)))


def load_ci_job_details() -> list[list[str]]:
    """Return detailed CI/CD table including key steps/commands for each of the 22 jobs."""
    txt = (ROOT / ".github/workflows/ci.yml").read_text(encoding="utf-8")
    lines = txt.splitlines()
    jobs = []
    cur = None
    in_jobs = False
    for i, line in enumerate(lines, 1):
        if line == "jobs:":
            in_jobs = True
            continue
        if not in_jobs:
            continue
        m = re.match(r"^  ([a-zA-Z0-9_-]+):\s*$", line)
        if m:
            if cur:
                jobs.append(cur)
            cur = {"id": m.group(1), "name": "", "needs": "", "if": "", "steps": []}
        elif cur:
            nm = re.match(r"^    name:\s*(.+)$", line)
            nd = re.match(r"^    needs:\s*(.+)$", line)
            iff = re.match(r"^    if:\s*(.+)$", line)
            st = re.match(r"^      - name:\s*(.+)$", line)
            if nm and not cur["name"]:
                cur["name"] = nm.group(1).strip().strip('"')
            if nd and not cur["needs"]:
                cur["needs"] = nd.group(1).strip()
            if iff and not cur["if"]:
                cur["if"] = iff.group(1).strip()
            if st:
                cur["steps"].append(st.group(1).strip().strip('"'))
    if cur:
        jobs.append(cur)
    rows = []
    for j in jobs:
        step_txt = " → ".join(j["steps"][:4]) + (" ..." if len(j["steps"]) > 4 else "")
        cond = j["if"] if j["if"] else "Mọi push / PR"
        if len(cond) > 58:
            cond = cond[:55] + "..."
        rows.append([j["id"], j["name"], j["needs"] or "—", cond, step_txt or "—"])
    return rows


def load_md_report_excerpt(rel_path: str, max_lines: int = 80) -> str:
    """Safely convert simple markdown paragraphs/bullets/tables to clean HTML."""
    p = ROOT / rel_path
    if not p.exists():
        return ""
    lines = p.read_text(encoding="utf-8").splitlines()[:max_lines]
    out: list[str] = []
    in_table = False
    t_rows: list[list[str]] = []
    def flush_table():
        nonlocal in_table, t_rows
        if in_table and t_rows:
            hdr = t_rows[0]
            body = [r for r in t_rows[1:] if not all(set(c.strip()) <= set("-: |") for c in r)]
            out.append(table_html(hdr, body, small=True))
        in_table = False
        t_rows = []
    for ln in lines:
        s = ln.strip()
        if s.startswith("|") and s.endswith("|"):
            cells = [c.strip().replace("**", "").replace("`", "") for c in s.strip("|").split("|")]
            t_rows.append(cells)
            in_table = True
            continue
        else:
            flush_table()
        if s.startswith("## "):
            out.append(f'<h3 class="sub-title">{ESC(s[3:])}</h3>')
        elif s.startswith("### "):
            out.append(f'<p><b>{ESC(s[4:])}</b></p>')
        elif s.startswith("- "):
            out.append(f'<p style="margin:0 0 1.2mm 4mm">• {ESC(s[2:].replace("**", "").replace("`", ""))}</p>')
        elif s and not s.startswith("#") and not s.startswith(">") and s != "---":
            out.append(f'<p>{ESC(s.replace("**", "").replace("`", ""))}</p>')
    flush_table()
    return "".join(out)


def load_all_endpoints_grouped() -> list[tuple[str, list[list[str]]]]:
    """Return endpoints grouped logically by domain prefix."""
    ep_file = ROOT / "backend/src/Internship.Api/Endpoints/Endpoints.cs"
    txt = ep_file.read_text(encoding="utf-8")
    lines = txt.splitlines()
    group_prefixes: dict[str, str] = {}
    for line in lines:
        mg = re.search(r"var\s+(\w+)\s*=\s*(\w+)\.MapGroup\(\"([^\"]*)\"\)", line)
        if mg:
            var, parent, prefix = mg.group(1), mg.group(2), mg.group(3)
            base = group_prefixes.get(parent, "")
            group_prefixes[var] = (base + prefix) if not base.endswith("/") else (base[:-1] + prefix)
    groups: dict[str, list[list[str]]] = {}
    for i, line in enumerate(lines, 1):
        m = re.search(r"\b(\w+)\.Map(Get|Post|Put|Patch|Delete)\(\s*\"([^\"]*)\"", line)
        if not m:
            continue
        var, method, path = m.group(1), m.group(2).upper(), m.group(3)
        prefix = group_prefixes.get(var, "/api" if var == "api" else "")
        full = (prefix.rstrip("/") + path) if path.startswith("/") else (prefix or "/" if path == "" else f"{prefix.rstrip('/')}/{path}")
        ctx = " ".join(lines[i-1:min(len(lines), i+2)])
        auth = "JWT"
        if "AllowAnonymous" in ctx or full.startswith("/api/public") or full.startswith("/api/auth/login") or full.startswith("/api/auth/register") or full.startswith("/api/auth/forgot") or full.startswith("/api/auth/reset") or full == "/health":
            auth = "Công khai"
        elif full.startswith("/api/admin") or ("Admin" in ctx and "RequireAuthorization" in ctx):
            auth = "Admin"
        elif "Lecturer" in ctx and "RequireAuthorization" in ctx:
            auth = "GV / Admin"
        elif "CompanyMember" in ctx and "RequireAuthorization" in ctx:
            auth = "DN / Admin"
        if full.startswith("/api/auth"):
            g = "Auth & Tài khoản (TV2)"
        elif full.startswith("/api/periods") or full.startswith("/api/admin/users") or full.startswith("/api/admin/lecturers") or full.startswith("/api/me"):
            g = "Đợt, Người dùng & Hồ sơ (TV2)"
        elif full.startswith("/api/companies") or full.startswith("/api/job-posts") or full.startswith("/api/applications") or full.startswith("/api/admin/companies") or full.startswith("/api/admin/job-posts"):
            g = "Doanh nghiệp, Tin & Ứng tuyển (TV3)"
        elif full.startswith("/api/files") or full.startswith("/api/forms") or full.startswith("/api/admin/news") or full.startswith("/api/admin/gallery") or full.startswith("/api/admin/audit-logs") or full.startswith("/api/public/portal"):
            g = "Portal, Tệp, Biểu mẫu & AuditLogs (TV4)"
        elif full.startswith("/api/evaluations") or full.startswith("/api/notifications") or full.startswith("/api/dashboard") or full.startswith("/api/admin/stats") or full.startswith("/api/admin/email-outbox"):
            g = "Rubric, Điểm, Thông báo & Thống kê (TV5)"
        elif full.startswith("/api/certificates") or full.startswith("/api/public/verify"):
            g = "Blockchain & Xác minh QR (TV1)"
        elif full.startswith("/api/chat") or full.startswith("/api/admin/kb"):
            g = "RAG Chatbot & Kho tri thức (TV1)"
        elif full.startswith("/api/extractions") or "ocr" in full:
            g = "OCR & Trích xuất giấy tờ P1 (TV1)"
        else:
            g = "Thực tập, Nhật ký, Báo cáo & Khác (TV1)"
        groups.setdefault(g, []).append([method, full, auth, f"L{i}"])
    return sorted(groups.items(), key=lambda x: x[0])


def qlda_extra_chapters() -> str:
    """Extra genuinely substantive project-management chapters for QLDA (>50 pages)."""
    cstats = load_commit_shortstats(70)
    ci_details = load_ci_job_details()
    audit_html = load_md_report_excerpt("docs/chuyen-de/loi-md-59.md", 90)
    return f"""
<div class="chapter-break">
  <div class="chapter-kicker">Phụ lục C · Đặc tả chi tiết 22 job CI/CD &amp; kịch bản vận hành</div>
  <h1 class="chapter-title">PHỤ LỤC C. VẬN HÀNH CI/CD (22 JOB), RUNBOOK &amp; AUDIT BE ↔ FE</h1>
  <h2 class="sec-title">C.1 Bảng chi tiết từng bước của 22 job trong .github/workflows/ci.yml</h2>
  {table_html(["Job ID", "Tên hiển thị", "Phụ thuộc", "Điều kiện chạy (if)", "Chuỗi bước kiểm tra chính"], ci_details, col_widths=["16%", "20%", "16%", "21%", "27%"], small=True)}

  <h2 class="sec-title">C.2 Runbook vận hành chuẩn cho quản trị viên (VPS &amp; Netlify)</h2>
  {table_html(
      ["Tình huống vận hành", "Lệnh / Kênh thao tác chuẩn", "Tiêu chí xác nhận thành công"],
      [
          ["Kiểm tra sức khỏe live", "GET https://dthu-internship.netlify.app/api/public/periods & GET http://180.93.154.231/health", 'HTTP 200, {{"status":"ok"}}, không lỗi CORS'],
          ["Kiểm tra RAM & container VPS", "docker stats --no-stream (4 container: api, sqlserver, qdrant, hardhat)", "Tổng RAM ~1,22 / 3,8 GiB, tất cả trạng thái healthy"],
          ["Rollback bản API lỗi", "Đổi API_IMAGE về tag ghcr.io/...:sha-<truoc> trong /opt/internship/.env → docker compose up -d api", "/health 200, smoke test các vai trò PASS"],
          ["Kiểm tra OCR Modal GPU", "GET /api/extractions/stats (hoặc thẻ Thống kê OCR trên /app/thong-ke)", "activeProvider=modal, pendingJobs=0, failedJobs=0"],
          ["Xử lý Email Outbox lỗi", "Admin → /app/thong-ke → thẻ Email thông báo gửi thất bại → bấm Thử lại", "Trạng thái chuyển Sent, người nhận nhận được mail"],
          ["Kiểm tra Blockchain thật", "GET /api/public/verify/42f19f78... (SV012) & 4607b2d0... (SV015)", "chainId=31337, Valid / Revoked đúng lý do"],
          ["Kiểm tra RAG Chatbot", "GET /api/admin/kb/stats & thử hỏi trên widget ở cả 4 vai trò", "healthy=true, llmModel=gemini-3.5-flash-lite, points=105"],
          ["Sao lưu định kỳ hàng tuần", "Sao lưu volume sqlserver-data, uploads, dataprotection, qdrant-data", "Khôi phục thử được trên DB staging độc lập"],
      ],
      col_widths=["24%", "44%", "32%"],
      caption="Bảng C.2. Sổ tay vận hành (Runbook) cho môi trường Live Production"
  )}

  <h2 class="sec-title">C.3 Kế hoạch truyền thông nhóm &amp; nhịp họp (Communication Plan)</h2>
  {table_html(
      ["Hoạt động truyền thông", "Tần suất", "Thành phần", "Kênh / Đầu ra lưu trữ"],
      [
          ["Cập nhật tiến độ & rào cản (Stand-up)", "Hằng tuần (15–20 phút)", "Cả 5 thành viên (TV1 chủ trì)", "Ghi chú action item & người chịu trách nhiệm"],
          ["Rà soát hợp đồng API & Schema (Sync)", "Trước mỗi mốc merge lớn", "TV1 + chủ trì phân hệ liên quan", "docs/ba/*.md + Pull Request comments"],
          ["Đánh giá chất lượng CI/CD & E2E", "Mỗi push/PR tự động", "Toàn nhóm & GitHub Actions", "Job 10. Pipeline Report + PR check status"],
          ["Báo cáo nghiệm thu với GVHD", "Các mốc T2, T7, T12, T16", "TV1 đại diện + đủ 5 thành viên", "docs/bao-cao/*.md + bản in PDF học phần"],
      ],
      col_widths=["26%", "18%", "24%", "32%"],
      caption="Bảng C.3. Ma trận kế hoạch truyền thông cho nhóm 5 thành viên"
  )}

  <h2 class="sec-title">C.4 Thống kê chi tiết số tệp &amp; dòng thay đổi theo từng commit (develop)</h2>
  {table_html(["SHA", "Ngày", "Tác giả", "Thông điệp commit", "Thay đổi (shortstat)"], cstats, col_widths=["8%", "11%", "14%", "44%", "23%"], small=True)}
</div>

<div class="chapter-break">
  <div class="chapter-kicker">Phụ lục D · Hồ sơ đối chiếu Audit BE ↔ FE (docs/chuyen-de/loi-md-59.md)</div>
  <h1 class="chapter-title">PHỤ LỤC D. TRÍCH LỤC BÁO CÁO AUDIT BE ↔ FE (02/01/2027)</h1>
  <p>Đây là minh chứng thực tế cho quy trình <b>Kiểm soát chất lượng (QA) &amp; Quản trị thay đổi</b> của nhóm: rà soát toàn bộ chênh lệch giữa Backend <code>Endpoints.cs</code> và Frontend <code>api.ts / store.tsx / features/**</code> trước khi bàn giao chính thức.</p>
  {audit_html}
</div>

<div class="chapter-break">
  <div class="chapter-kicker">Phụ lục E · Tổng hợp báo cáo nghiệm thu TV2–TV5 &amp; chuyên đề kiểm thử</div>
  <h1 class="chapter-title">PHỤ LỤC E. TRÍCH LỤC NGHIỆM THU THÀNH VIÊN 2–5 &amp; TẢI 5.000 REQUEST</h1>
  <p>Phụ lục này tổng hợp bằng chứng nghiệm thu trực tiếp từ các báo cáo thành viên trong <code>docs/bao-cao/</code> và báo cáo chuyên đề trong <code>docs/chuyen-de/</code> nhằm bảo đảm tính đầy đủ, nhất quán và khả năng truy vết cho cả <b>5 thành viên</b>.</p>
  <h2 class="sec-title">E.1 Nghiệm thu Thành viên 2 — Phạm Văn Tú (Auth, Tài khoản, Hồ sơ &amp; Đợt)</h2>
  {load_md_report_excerpt("docs/bao-cao/BaoCao_ThanhVien2.md", 65)}
  <h2 class="sec-title">E.2 Nghiệm thu Thành viên 3 — Phạm Minh Chiến (BA-TV3: DN, Tuyển dụng &amp; Offer 72h)</h2>
  {load_md_report_excerpt("docs/bao-cao/BaoCao_ThanhVien3.md", 65)}
  <h2 class="sec-title">E.3 Nghiệm thu Thành viên 4 — Nguyễn Phi Long (BA-TV4: Portal, Tệp &amp; AuditLogs)</h2>
  {load_md_report_excerpt("docs/bao-cao/BaoCao_ThanhVien4.md", 60)}
  <h2 class="sec-title">E.4 Nghiệm thu Thành viên 5 — Nam (Rubric, Thông báo, Dashboard &amp; QA 500 CCU)</h2>
  {load_md_report_excerpt("docs/bao-cao/BaoCao_ThanhVien5.md", 65)}
  <h2 class="sec-title">E.5 Tóm lược đo tải 5.000 request &amp; tối ưu hiệu năng (26/12/2026)</h2>
  {load_md_report_excerpt("docs/chuyen-de/BaoCao_HieuNang_Va_ChiuTai_5000Req.md", 60)}
  <h2 class="sec-title">E.6 Tóm lược phân hệ OCR P1 Zero-Mock (Modal GPU L4 → T4)</h2>
  {load_md_report_excerpt("docs/chuyen-de/BaoCao_P1_OCR_Vision_TV1.md", 60)}
</div>
"""


def cnw_extra_chapters() -> str:
    """Extra genuine code walkthroughs & grouped API/test appendices for Cong Nghe Web (>50 pages)."""
    grouped = load_all_endpoints_grouped()
    ep_sections = []
    for gname, rows in grouped:
        ep_sections.append(f'<h2 class="sec-title">{ESC(gname)} ({len(rows)} API)</h2>' + table_html(["Method", "Đường dẫn API", "Quyền", "Dòng"], rows, col_widths=["11%", "62%", "17%", "10%"], small=True))

    snippets = [
        ("D.1 Điểm vào ASP.NET Core & thứ tự middleware — Program.cs", "backend/src/Internship.Api/Program.cs", 1, 58),
        ("D.2 Cấu hình Docker Compose Production (VPS 4 GB) — docker-compose.prod.yml", "docker-compose.prod.yml", 1, 70),
        ("D.3 Đoạn trích quy trình CI/CD (STAGE 0–1) — .github/workflows/ci.yml", ".github/workflows/ci.yml", 1, 60),
        ("D.4 Đoạn trích Worker OCR GPU — ai-worker/modal_worker.py (prompts & schema)", "ai-worker/modal_worker.py", 33, 88),
        ("D.5 Đoạn trích cấu trúc Smart Contract — InternshipRegistry.sol (issue/revoke/verify)", "backend/contracts/InternshipRegistry.sol", 55, 112),
    ]
    snip_html = "".join(f'<h2 class="sec-title">{ESC(t)}</h2><pre>{load_code_block(p, s, e)}</pre>' for t, p, s, e in snippets)

    return f"""
<div class="chapter-break">
  <div class="chapter-kicker">Phụ lục D · Phân nhóm REST API &amp; mã nguồn tiêu biểu</div>
  <h1 class="chapter-title">PHỤ LỤC D. PHÂN TÍCH API THEO 5 THÀNH VIÊN &amp; TRÍCH ĐOẠN MÃ NGUỒN</h1>
  <p>Phụ lục này phân loại toàn bộ endpoint trong <code>Endpoints.cs</code> theo đúng phân hệ sở hữu của 5 thành viên để dễ đối chiếu kiểm thử RBAC và tích hợp.</p>
  {''.join(ep_sections)}
</div>

<div class="chapter-break">
  <div class="chapter-kicker">Phụ lục E · Trích đoạn cấu hình &amp; mã nguồn cốt lõi</div>
  <h1 class="chapter-title">PHỤ LỤC E. TRÍCH ĐOẠN CẤU HÌNH PRODUCTION, CI/CD, GPU &amp; SOLIDITY</h1>
  {snip_html}
</div>
"""
