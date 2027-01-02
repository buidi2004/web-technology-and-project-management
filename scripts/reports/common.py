# -*- coding: utf-8 -*-
"""Shared DThU academic report styling, live repo/Git/CI data extractors,
inline vector SVG diagrams, and 2-pass Chrome headless PDF compiler."""
from __future__ import annotations

import base64
import html
import os
import re
import shutil
import subprocess
from dataclasses import dataclass
from pathlib import Path
from typing import Iterable

ROOT = Path(__file__).resolve().parent.parent.parent
LOGO_PATH = ROOT / "logo-dai-hoc-dong-thap-inkythuatso-01-21-10-06-06.jpg"
CHROME_EXE = "/mnt/c/Program Files/Google/Chrome/Application/chrome.exe"
WIN_PY = "/mnt/c/Users/buidi/AppData/Local/Programs/Python/Python312/python.exe"
WIN_TMP = Path("/mnt/c/Users/buidi/AppData/Local/Temp")

ESC = html.escape

# =====================================================================
# Team metadata (verified from Git + BA + Acceptance Reports)
# =====================================================================
TEAM_MEMBERS = [
    {
        "code": "TV1",
        "role": "Nhóm trưởng · Full-stack / AI / Blockchain / DevOps",
        "name": "Bùi Dĩ",
        "git_aliases": "buidi, buidi2004",
        "email": "buidi2004@users.noreply.github.com",
        "branch": "develop, main",
        "scope": "Blockchain (InternshipRegistry, Hardhat EVM 31337), Hybrid RAG Chatbot (Qdrant + Gemini), Đăng ký & Theo dõi thực tập, OCR P1 Zero-Mock (Modal GPU), Audit BE↔FE, Security/Load QA, CI/CD 22 job, Deploy VPS & Netlify",
        "status": "Hoàn thành 100% (Live Production)",
    },
    {
        "code": "TV2",
        "role": "Thành viên · Nền tảng & Đợt thực tập",
        "name": "Phạm Văn Tú",
        "git_aliases": "Phạm Văn Tú",
        "email": "0023410186@studen.dthu.edu.vn",
        "branch": "TV2, BA_TV2_Tu_md",
        "scope": "Xác thực JWT, Khóa tạm 5 lần sai, Quên/Đặt lại mật khẩu SMTP, Quản lý tài khoản & Import SV/GV, Hồ sơ SV & CV cá nhân, Vòng đời đợt thực tập (PeriodConfig) & xét điều kiện tín chỉ",
        "status": "Đã tích hợp & E2E 8/8 PASS",
    },
    {
        "code": "TV3",
        "role": "Thành viên · Doanh nghiệp & Tuyển dụng (BA-TV3)",
        "name": "Phạm Minh Chiến",
        "git_aliases": "MingJien",
        "email": "253675637+MingJien@users.noreply.github.com",
        "branch": "tv4-Chiến (PR #2)",
        "scope": "Thực hiện phạm vi BA-TV3: Hồ sơ & Xác minh doanh nghiệp, Giấy phép ĐKKD, Sàn tin tuyển dụng & phân trang server, Ứng tuyển, Phỏng vấn, Offer 72 giờ, Giao dịch đồng thời RowVersion & hoàn chỉ tiêu BR-22",
        "status": "Đã merge PR #2 (bb843a0), 133/133 xUnit",
    },
    {
        "code": "TV4",
        "role": "Thành viên · Portal, Kho tệp, Mobile (BA-TV4) & TV3 Hardening",
        "name": "Nguyễn Phi Long",
        "git_aliases": "Nguyễn Phi Long, Long (TV3)",
        "email": "0023411981@student.dthu.edu.vn",
        "branch": "Long-Thv3",
        "scope": "Cổng thông tin DThU (PortalNews, GalleryPhotos), Kho tệp FileService 8 category chống IDOR, FormTemplates, AuditLogs, Mobile Expo SDK 58, đồng thời bổ sung Offer terms, khóa nháp & CV guard cho TV3",
        "status": "Đã tích hợp develop (38bcca6, 116ee26), E2E 41/41 PASS",
    },
    {
        "code": "TV5",
        "role": "Thành viên · Đánh giá, Thông báo, Thống kê & QA",
        "name": "Nam",
        "git_aliases": "Nam (TV5), nam thv5",
        "email": "StarEngine99@users.noreply.github.com",
        "branch": "Nam-Thv5",
        "scope": "Chấm điểm Rubric 4 vai trò (BR-14/15/27/28), Khóa/Công bố/Mở khóa điểm, Trung tâm thông báo & Gmail SMTP outbox worker, Dashboard thống kê 3 vai trò & Kịch bản QA tải 500 CCU",
        "status": "Đã tích hợp develop (585142a), E2E 15/15 PASS",
    },
]

PRS_DATA = [
    ("#1", "closed (không merge)", "MingJien", "feat/tv3-chien → develop", "—", "[TV4] Minh Chiến — Doanh nghiệp, tuyển dụng, ứng tuyển và Offer 72 giờ (BA-TV3)"),
    ("#2", "merged", "MingJien", "tv4-Chiến → develop", "17/12/2026", "[TV4] Minh Chiến — Doanh nghiệp, tuyển dụng, ứng tuyển và Offer 72 giờ (BA-TV3)"),
    ("#3", "merged", "buidi2004", "develop → main", "31/12/2026", "Merge develop vào main: TV3/TV4/TV5 hoàn thiện, Tree CI/CD 7 tầng & Deploy VPS"),
    ("#4", "merged", "buidi2004", "develop → main", "31/12/2026", "chore(deploy): cấu hình Netlify proxy /api và CORS cho frontend"),
    ("#5", "merged", "buidi2004", "develop → main", "31/12/2026", "chore(deploy): gắn env_file .env và volume DataProtection-Keys cho API VPS"),
    ("#6", "merged", "buidi2004", "develop → main", "31/12/2026", "fix(fe): đặt giao diện mặc định là sáng (light mode)"),
    ("#7", "merged", "buidi2004", "develop → main", "31/12/2026", "feat(p1,ocr): OCR/Vision Zero-Mock (disabled/modal/gemini), tối ưu VPS 4GB & UI"),
    ("#8", "closed (đã hủy)", "buidi2004", "develop → main", "—", "feat(ocr): chế độ Hybrid OCR (đã hoàn tác ở 7150498 để giữ ranh giới Modal/Gemini)"),
    ("#9", "merged", "buidi2004", "develop → main", "01/01/2027", "fix(modal,fe,be): sync GPU worker fixes, revert hybrid OCR, fix admin dashboard & lecturer metadata"),
    ("#10", "merged (auto)", "github-actions[bot]", "develop → main", "01/01/2027", "chore(sync): auto-sync develop → main (5e8306c)"),
    ("#11", "merged (auto)", "github-actions[bot]", "develop → main", "01/01/2027", "chore(sync): auto-sync develop → main (0780b28)"),
]


def logo_data_uri() -> str:
    if not LOGO_PATH.exists():
        return ""
    b64 = base64.b64encode(LOGO_PATH.read_bytes()).decode("ascii")
    return f"data:image/jpeg;base64,{b64}"


def _run(cmd: list[str]) -> str:
    return subprocess.check_output(cmd, cwd=str(ROOT), text=True, stderr=subprocess.DEVNULL)


def load_git_commits(non_merge: bool = True, all_refs: bool = False) -> list[dict]:
    args = ["git", "log"]
    if all_refs:
        args.append("--all")
    args.append("--no-merges" if non_merge else "--merges")
    args.extend(["--date=short", "--pretty=format:%h|%ad|%an|%ae|%s"])
    out = _run(args)
    rows = []
    for line in out.splitlines():
        parts = line.split("|", 4)
        if len(parts) == 5:
            rows.append({
                "sha": parts[0],
                "date": parts[1],
                "author": parts[2],
                "email": parts[3],
                "subject": parts[4],
            })
    return rows


def load_branch_only_commits() -> list[dict]:
    out = _run(["git", "log", "--all", "--not", "develop", "--no-merges", "--date=short", "--pretty=format:%h|%ad|%an|%D|%s"])
    rows = []
    for line in out.splitlines():
        parts = line.split("|", 4)
        if len(parts) == 5:
            rows.append({
                "sha": parts[0],
                "date": parts[1],
                "author": parts[2],
                "refs": parts[3],
                "subject": parts[4],
            })
    return rows


def load_author_stats(all_refs: bool = True) -> list[dict]:
    args = ["git", "log"]
    if all_refs:
        args.append("--all")
    args.extend(["--no-merges", "--numstat", "--pretty=format:AUTHOR:%an"])
    out = _run(args)
    cur = None
    stats: dict[str, dict] = {}
    def norm(name: str) -> str:
        n = name.strip()
        if n in ("buidi", "buidi2004"):
            return "Bùi Dĩ (TV1)"
        if n == "MingJien":
            return "Phạm Minh Chiến (TV3/BA-TV3)"
        if n == "Phạm Văn Tú":
            return "Phạm Văn Tú (TV2)"
        if n in ("Long (TV3)", "Nguyễn Phi Long"):
            return "Nguyễn Phi Long (TV4/BA-TV4)"
        if n in ("Nam (TV5)", "nam thv5"):
            return "Nam (TV5)"
        return n
    for line in out.splitlines():
        if line.startswith("AUTHOR:"):
            cur = norm(line[7:])
            stats.setdefault(cur, {"name": cur, "commits": 0, "files": 0, "ins": 0, "del": 0})
            stats[cur]["commits"] += 1
        elif "\t" in line and cur:
            a, d, _ = line.split("\t", 2)
            stats[cur]["files"] += 1
            if a.isdigit():
                stats[cur]["ins"] += int(a)
            if d.isdigit():
                stats[cur]["del"] += int(d)
    return sorted(stats.values(), key=lambda x: -x["commits"])


def load_ci_jobs() -> list[dict]:
    txt = (ROOT / ".github/workflows/ci.yml").read_text(encoding="utf-8")
    lines = txt.splitlines()
    in_jobs = False
    jobs = []
    cur = None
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
            cur = {"id": m.group(1), "line": i, "name": "", "needs": "", "if": "", "stage": ""}
        elif cur:
            nm = re.match(r"^    name:\s*(.+)$", line)
            nd = re.match(r"^    needs:\s*(.+)$", line)
            iff = re.match(r"^    if:\s*(.+)$", line)
            if nm and not cur["name"]:
                cur["name"] = nm.group(1).strip().strip('"')
            if nd and not cur["needs"]:
                cur["needs"] = nd.group(1).strip()
            if iff and not cur["if"]:
                cur["if"] = iff.group(1).strip()
    if cur:
        jobs.append(cur)
    stage_map = {
        "changes": "STAGE 0",
        "backend-build": "STAGE 1",
        "frontend-check": "STAGE 1",
        "mobile-check": "STAGE 1",
        "contracts-test": "STAGE 1",
        "ai-worker-check": "STAGE 1",
        "docs-check": "STAGE 1",
        "unit-domain": "STAGE 2",
        "unit-application": "STAGE 2",
        "security-scan": "STAGE 2",
        "docker-backend": "STAGE 2",
        "e2e-tv3": "STAGE 3",
        "e2e-tv2-tv4-tv5": "STAGE 3",
        "e2e-security": "STAGE 3",
        "backend-gate": "STAGE 4",
        "ci-summary": "STAGE 5",
        "auto-merge-develop": "STAGE 6",
        "auto-pr-main": "STAGE 6",
        "deploy-vps": "STAGE 7",
        "smoke-verify": "STAGE 8",
        "sync-main-to-develop": "STAGE 9",
        "pipeline-report": "STAGE 10",
    }
    for j in jobs:
        j["stage"] = stage_map.get(j["id"], "—")
    return jobs


def load_endpoints() -> list[dict]:
    ep_file = ROOT / "backend/src/Internship.Api/Endpoints/Endpoints.cs"
    txt = ep_file.read_text(encoding="utf-8")
    lines = txt.splitlines()
    # Find MapGroup prefixes
    group_prefixes: dict[str, str] = {}
    for line in lines:
        mg = re.search(r"var\s+(\w+)\s*=\s*(\w+)\.MapGroup\(\"([^\"]*)\"\)", line)
        if mg:
            var, parent, prefix = mg.group(1), mg.group(2), mg.group(3)
            base = group_prefixes.get(parent, "")
            group_prefixes[var] = (base + prefix) if not base.endswith("/") else (base[:-1] + prefix)
    endpoints = []
    for i, line in enumerate(lines, 1):
        m = re.search(r"\b(\w+)\.Map(Get|Post|Put|Patch|Delete)\(\s*\"([^\"]*)\"", line)
        if m:
            var, method, path = m.group(1), m.group(2).upper(), m.group(3)
            prefix = group_prefixes.get(var, "/api" if var == "api" else "")
            if path.startswith("/"):
                full = (prefix.rstrip("/") + path) if prefix else path
            elif path == "":
                full = prefix or "/"
            else:
                full = f"{prefix.rstrip('/')}/{path}"
            auth = "Công khai" if "AllowAnonymous" in line else ("Admin" if "RequireAdmin" in line else "JWT")
            # Check next 2 lines for RequireAuthorization / AllowAnonymous if multiline
            ctx = " ".join(lines[i-1:min(len(lines), i+2)])
            if "AllowAnonymous" in ctx:
                auth = "Công khai"
            elif "Admin" in ctx and ("RequireAuthorization" in ctx or "Roles" in ctx or "Admin" in var):
                auth = "Admin"
            elif "Lecturer" in ctx and "RequireAuthorization" in ctx:
                auth = "GV / Admin"
            elif "CompanyMember" in ctx and "RequireAuthorization" in ctx:
                auth = "DN / Admin"
            elif full.startswith("/api/admin"):
                auth = "Admin"
            elif full.startswith("/api/public") or full.startswith("/api/auth/login") or full.startswith("/api/auth/register") or full.startswith("/api/auth/forgot") or full.startswith("/api/auth/reset") or full == "/health":
                auth = "Công khai"
            endpoints.append({"line": i, "method": method, "path": full, "group": var, "auth": auth})
    return endpoints


def load_entities() -> list[dict]:
    ent_dir = ROOT / "backend/src/Internship.Domain/Entities"
    rows = []
    for p in sorted(ent_dir.glob("*.cs")):
        txt = p.read_text(encoding="utf-8")
        lines = txt.splitlines()
        for i, line in enumerate(lines, 1):
            m = re.match(r"^\s*public\s+class\s+(\w+)(?:\s*:\s*(\w+))?", line)
            if m:
                cls = m.group(1)
                base = m.group(2) or "—"
                # Count public properties until next class
                props = []
                for ln in lines[i:]:
                    if re.match(r"^\s*public\s+class\s+", ln):
                        break
                    pm = re.match(r"^\s*public\s+([\w<>\?\[\], ]+?)\s+(\w+)\s*\{\s*get;", ln)
                    if pm:
                        props.append(pm.group(2))
                rows.append({
                    "file": p.name,
                    "line": i,
                    "name": cls,
                    "base": base,
                    "prop_count": len(props),
                    "sample_props": ", ".join(props[:9]) + ("..." if len(props) > 9 else ""),
                })
    return rows


# =====================================================================
# HTML helpers
# =====================================================================
def badge(text: str, tone: str = "blue") -> str:
    colors = {
        "blue": ("#dbeafe", "#1e3a8a", "#93c5fd"),
        "green": ("#dcfce7", "#166534", "#86efac"),
        "amber": ("#fef3c7", "#92400e", "#fcd34d"),
        "red": ("#fee2e2", "#991b1b", "#fca5a5"),
        "slate": ("#f1f5f9", "#334155", "#cbd5e1"),
        "purple": ("#f3e8ff", "#6b21a8", "#d8b4fe"),
    }
    bg, fg, bd = colors.get(tone, colors["blue"])
    return f'<span class="badge" style="background:{bg};color:{fg};border-color:{bd}">{ESC(text)}</span>'


def table_html(headers: list[str], rows: list[list[str]], col_widths: list[str] | None = None, small: bool = False, caption: str = "", raw_cells: bool = False) -> str:
    cls = "data-table small" if small else "data-table"
    colgroup = ""
    if col_widths:
        colgroup = "<colgroup>" + "".join(f'<col style="width:{w}">' for w in col_widths) + "</colgroup>"
    thead = "<thead><tr>" + "".join(f"<th>{ESC(h)}</th>" for h in headers) + "</tr></thead>"
    tbody_rows = []
    for r in rows:
        cells = "".join(f"<td>{c if raw_cells else ESC(str(c))}</td>" for c in r)
        tbody_rows.append(f"<tr>{cells}</tr>")
    cap = f'<div class="tbl-caption">{ESC(caption)}</div>' if caption else ""
    return f'{cap}<table class="{cls}">{colgroup}{thead}<tbody>{"".join(tbody_rows)}</tbody></table>'


def callout(title: str, body_html: str, tone: str = "info") -> str:
    return f'<div class="callout callout-{tone}"><div class="callout-title">{ESC(title)}</div><div class="callout-body">{body_html}</div></div>'


def figure(svg_markup: str, caption: str, note: str = "") -> str:
    n = f'<div class="fig-note">{ESC(note)}</div>' if note else ""
    return f'<div class="figure-box">{svg_markup}{n}<div class="fig-caption">{ESC(caption)}</div></div>'


def kpi_grid(items: list[tuple[str, str, str]]) -> str:
    cards = "".join(
        f'<div class="kpi-card"><div class="kpi-val">{ESC(v)}</div><div class="kpi-lbl">{ESC(l)}</div><div class="kpi-sub">{ESC(s)}</div></div>'
        for v, l, s in items
    )
    return f'<div class="kpi-grid">{cards}</div>'


# =====================================================================
# Crisp Vector SVG Diagram Builders
# =====================================================================
def _box(x, y, w, h, title, sub="", fill="#eff6ff", stroke="#1e40af", tcolor="#0f172a", scolor="#475569", fs=11, sfs=8.5, rx=7):
    lines = title.split("\n")
    if len(lines) == 1 and not sub:
        t_el = f'<text x="{x+w/2}" y="{y+h/2+4}" text-anchor="middle" font-family="Arial,sans-serif" font-size="{fs}" font-weight="700" fill="{tcolor}">{ESC(title)}</text>'
    elif len(lines) == 1:
        t_el = (
            f'<text x="{x+w/2}" y="{y+h/2-2}" text-anchor="middle" font-family="Arial,sans-serif" font-size="{fs}" font-weight="700" fill="{tcolor}">{ESC(title)}</text>'
            f'<text x="{x+w/2}" y="{y+h/2+11}" text-anchor="middle" font-family="Arial,sans-serif" font-size="{sfs}" fill="{scolor}">{ESC(sub)}</text>'
        )
    else:
        ty = y + h/2 - (len(lines)-1)*6 + (0 if not sub else -4)
        t_el = "".join(
            f'<text x="{x+w/2}" y="{ty+i*12}" text-anchor="middle" font-family="Arial,sans-serif" font-size="{fs}" font-weight="700" fill="{tcolor}">{ESC(ln)}</text>'
            for i, ln in enumerate(lines)
        )
        if sub:
            t_el += f'<text x="{x+w/2}" y="{ty+len(lines)*12+2}" text-anchor="middle" font-family="Arial,sans-serif" font-size="{sfs}" fill="{scolor}">{ESC(sub)}</text>'
    return f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{rx}" fill="{fill}" stroke="{stroke}" stroke-width="1.3"/>{t_el}'


def _arrow(x1, y1, x2, y2, color="#475569", dashed=False, label="", lx=None, ly=None):
    dash = ' stroke-dasharray="4,3"' if dashed else ""
    el = f'<line x1="{x1}" y1="{y1}" x2="{x2}" y2="{y2}" stroke="{color}" stroke-width="1.3"{dash} marker-end="url(#arr)"/>'
    if label:
        tx = lx if lx is not None else (x1 + x2) / 2
        ty = ly if ly is not None else (y1 + y2) / 2 - 4
        el += f'<text x="{tx}" y="{ty}" text-anchor="middle" font-family="Arial,sans-serif" font-size="8" fill="#334155">{ESC(label)}</text>'
    return el


def _svg_wrap(w, h, body: str) -> str:
    defs = (
        '<defs><marker id="arr" viewBox="0 0 10 10" refX="8.5" refY="5" markerWidth="6" markerHeight="6" orient="auto-start-reverse">'
        '<path d="M 0 1 L 10 5 L 0 9 z" fill="#475569"/></marker></defs>'
    )
    return f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {w} {h}" width="100%" style="max-width:{w}px;height:auto;display:block;margin:0 auto">{defs}{body}</svg>'


def svg_context_diagram() -> str:
    b = []
    actors = [
        (16, 16, "Sinh viên", "Ứng tuyển · Nhật ký · OCR · QR"),
        (16, 68, "Giảng viên", "Duyệt đề cương · Chấm Rubric"),
        (16, 120, "Nhà tuyển dụng", "GPKD OCR · Đăng tin · Offer 72h"),
        (16, 172, "Giáo vụ (Admin)", "Đợt · Duyệt · Điểm · Blockchain"),
        (16, 224, "Khách / Xác minh", "Portal · Chatbot · /xac-minh"),
    ]
    for x, y, t, s in actors:
        b.append(_box(x, y, 164, 42, t, s, fill="#f8fafc", stroke="#334155", fs=10, sfs=7.8))
        b.append(_arrow(180, y + 21, 250, 141))
    b.append(_box(250, 96, 190, 90, "Hệ thống Quản lý\nThực tập DThU", "React 19 · Expo · .NET 10 API\n149 endpoints · 29 entities", fill="#dbeafe", stroke="#1e3a8a", fs=11.5, sfs=8))
    ext = [
        (510, 16, "SQL Server 2022", "29 bảng · 298 users (live)", "#eff6ff", "#1d4ed8"),
        (510, 68, "Qdrant v1.13.4 HNSW", "36 tài liệu · 105 vector", "#f0fdf4", "#15803d"),
        (510, 120, "Gemini 3.5 Flash-Lite", "CHỈ dùng cho RAG Chatbot", "#fefce8", "#a16207"),
        (510, 172, "Modal GPU (L4 → T4)", "OCR Qwen3.5-4B · zero-retention", "#faf5ff", "#7e22ce"),
        (510, 224, "Hardhat EVM (31337)", "15 bản ghi on-chain thật · Amoy", "#fff1f2", "#be123c"),
    ]
    for x, y, t, s, f, st in ext:
        b.append(_box(x, y, 194, 42, t, s, fill=f, stroke=st, fs=10, sfs=7.8))
        b.append(_arrow(440, 141, 510, y + 21))
    return _svg_wrap(720, 282, "".join(b))


def svg_use_case() -> str:
    b = ['<rect x="175" y="10" width="490" height="270" rx="10" fill="#f8fafc" stroke="#1e3a8a" stroke-width="1.4" stroke-dasharray="5,3"/>']
    b.append('<text x="420" y="28" text-anchor="middle" font-family="Arial" font-size="11" font-weight="700" fill="#1e3a8a">Phạm vi Hệ thống Web &amp; Mobile Quản lý Thực tập DThU</text>')
    items = [
        (16, 48, "Sinh viên", "Ứng tuyển · Đăng ký · Nhật ký · OCR · QR", "#dbeafe", 52),
        (16, 98, "Giảng viên", "Duyệt đề cương · Lịch hẹn · Chấm GVHD/GVPB", "#dcfce7", 102),
        (16, 148, "Nhà tuyển dụng", "Đăng ký DN (OCR) · Tin · Phỏng vấn · Offer", "#fef3c7", 152),
        (16, 198, "Giáo vụ", "Mở đợt · Duyệt · Công bố · Cấp BC · KB RAG", "#f3e8ff", 202),
        (16, 248, "Khách", "Xem Portal/Tin · Xác minh QR · Chatbot", "#f1f5f9", 246),
    ]
    for ax, ay, name, uc, fill, uy in items:
        # Stick figure mini icon
        b.append(f'<circle cx="{ax+12}" cy="{ay-4}" r="6" fill="#fff" stroke="#0f172a" stroke-width="1.4"/>')
        b.append(f'<line x1="{ax+12}" y1="{ay+2}" x2="{ax+12}" y2="{ay+15}" stroke="#0f172a" stroke-width="1.4"/>')
        b.append(f'<line x1="{ax+4}" y1="{ay+7}" x2="{ax+20}" y2="{ay+7}" stroke="#0f172a" stroke-width="1.4"/>')
        b.append(f'<text x="{ax+26}" y="{ay+6}" font-family="Arial" font-size="9.5" font-weight="700" fill="#0f172a">{ESC(name)}</text>')
        b.append(f'<ellipse cx="420" cy="{uy}" rx="205" ry="18" fill="{fill}" stroke="#1e40af" stroke-width="1.1"/>')
        b.append(f'<text x="420" y="{uy+4}" text-anchor="middle" font-family="Arial" font-size="9.5" fill="#0f172a">{ESC(uc)}</text>')
        b.append(f'<line x1="158" y1="{ay+3}" x2="215" y2="{uy}" stroke="#64748b" stroke-width="1.1"/>')
    return _svg_wrap(680, 290, "".join(b))


def svg_wbs_tree() -> str:
    b = []
    b.append(_box(245, 10, 230, 42, "Dự án Hệ thống Thực tập DThU", "5 thành viên · 29 bảng · 149 API", fill="#1e3a8a", stroke="#0f172a", tcolor="#fff", scolor="#dbeafe", fs=11, sfs=8))
    cols = [
        (8, "TV1 · Bùi Dĩ", "Nhóm trưởng", "Thực tập & Theo dõi\nBlockchain EVM 31337\nRAG Gemini + Qdrant\nOCR Modal GPU P1\nCI/CD 22 job & VPS", "#dbeafe", "#1d4ed8"),
        (151, "TV2 · P.V. Tú", "Nền tảng & Đợt", "Auth JWT · Lockout\nQuên MK SMTP 20p\nImport SV / GV\nHồ sơ SV & CV\nPeriodConfig BR-01", "#dcfce7", "#15803d"),
        (294, "TV3 · P.M. Chiến", "BA-TV3 (tv4-Chiến)", "Hồ sơ & Duyệt DN\nGiấy phép ĐKKD\nSàn tin tuyển dụng\nỨng tuyển & PV\nOffer 72h · BR-22", "#fef3c7", "#a16207"),
        (437, "TV4 · N.P. Long", "BA-TV4 (Long-Thv3)", "Portal DThU (64 tin)\nFileService 8 loại\nFormTemplates\nAuditLogs bất biến\nMobile Expo & TV3", "#f3e8ff", "#7e22ce"),
        (580, "TV5 · Nam", "Đánh giá & QA", "Rubric 4 vai trò\nChốt & Khóa BR-14\nMở khóa BR-15/19\nEmail Outbox SMTP\nDashboard & 500 CCU", "#fee2e2", "#b91c1c"),
    ]
    b.append('<line x1="360" y1="52" x2="360" y2="70" stroke="#475569" stroke-width="1.4"/>')
    b.append('<line x1="74" y1="70" x2="646" y2="70" stroke="#475569" stroke-width="1.4"/>')
    for x, t, sub, desc, fill, st in cols:
        cx = x + 66
        b.append(f'<line x1="{cx}" y1="70" x2="{cx}" y2="86" stroke="#475569" stroke-width="1.3"/>')
        b.append(_box(x, 86, 132, 42, t, sub, fill=fill, stroke=st, fs=9.3, sfs=7.5))
        b.append(f'<line x1="{cx}" y1="128" x2="{cx}" y2="142" stroke="#64748b" stroke-width="1.1"/>')
        b.append(f'<rect x="{x}" y="142" width="132" height="90" rx="6" fill="#ffffff" stroke="{st}" stroke-width="1"/>')
        for i, ln in enumerate(desc.split("\n")):
            b.append(f'<text x="{x+8}" y="{160+i*15}" font-family="Arial" font-size="8" fill="#1e293b">• {ESC(ln)}</text>')
    return _svg_wrap(720, 244, "".join(b))


def svg_gantt_16w() -> str:
    b = []
    left = 195
    cw = 31
    rows = [
        ("GĐ1: Khởi động & BA/UI Kit", 1, 2, "#1e3a8a", "Hoàn tất 12/11/2026"),
        ("TV2: Auth JWT, Hồ sơ & Đợt", 2, 7, "#15803d", "PR/Merge 18–25/12"),
        ("TV3: Doanh nghiệp & Offer 72h", 3, 8, "#a16207", "PR #2 17/12 · 31/12"),
        ("TV4: Portal, Tệp, Audit & Mobile", 3, 8, "#7e22ce", "Merge 25–26/12"),
        ("TV1: Thực tập & Theo dõi", 3, 12, "#1d4ed8", "Xong 16/12/2026"),
        ("TV5: Rubric, Thông báo & QA", 7, 12, "#b91c1c", "Merge 25–26/12"),
        ("TV1: Blockchain & RAG Qdrant", 8, 12, "#0f766e", "Amoy → Hardhat 31337"),
        ("Tích hợp, Tải 5k & Bảo mật", 12, 14, "#4338ca", "26–31/12/2026"),
        ("OCR Modal GPU, CI 22 job & Live", 13, 16, "#be123c", "01–02/01/2027 (Live)"),
    ]
    # Header grid
    b.append(f'<text x="8" y="20" font-family="Arial" font-size="9.5" font-weight="700" fill="#0f172a">Gói công việc / Tuần</text>')
    for w in range(1, 17):
        gx = left + (w - 1) * cw
        b.append(f'<rect x="{gx}" y="28" width="{cw}" height="{len(rows)*24}" fill="{"#f8fafc" if w%2==0 else "#ffffff"}" stroke="#e2e8f0" stroke-width="0.6"/>')
        b.append(f'<text x="{gx+cw/2}" y="20" text-anchor="middle" font-family="Arial" font-size="8.5" font-weight="700" fill="#334155">T{w}</text>')
    for idx, (label, s, e, col, note) in enumerate(rows):
        ry = 34 + idx * 24
        b.append(f'<text x="6" y="{ry+11}" font-family="Arial" font-size="8.5" fill="#1e293b">{ESC(label)}</text>')
        bx = left + (s - 1) * cw + 1
        bw = (e - s + 1) * cw - 2
        b.append(f'<rect x="{bx}" y="{ry}" width="{bw}" height="15" rx="3" fill="{col}" opacity="0.9"/>')
        # Note inside or right
        if bw > 95:
            b.append(f'<text x="{bx+bw/2}" y="{ry+10.5}" text-anchor="middle" font-family="Arial" font-size="7" fill="#ffffff">{ESC(note)}</text>')
        else:
            b.append(f'<text x="{bx+bw+4}" y="{ry+10.5}" font-family="Arial" font-size="7" fill="#334155">{ESC(note)}</text>')
    # Vertical marker at T14 (02/01/2027)
    mx = left + 13.7 * cw
    b.append(f'<line x1="{mx}" y1="24" x2="{mx}" y2="{30+len(rows)*24}" stroke="#dc2626" stroke-width="1.3" stroke-dasharray="3,2"/>')
    b.append(f'<text x="{mx}" y="{42+len(rows)*24}" text-anchor="middle" font-family="Arial" font-size="7.5" font-weight="700" fill="#dc2626">Mốc báo cáo 02/01/2027</text>')
    return _svg_wrap(705, 48 + len(rows) * 24, "".join(b))


def svg_git_branch_flow() -> str:
    b = []
    # Main track
    b.append('<text x="10" y="34" font-family="Arial" font-size="9.5" font-weight="700" fill="#1e3a8a">main (protected)</text>')
    b.append('<line x1="130" y1="30" x2="690" y2="30" stroke="#1e3a8a" stroke-width="2.6"/>')
    # Develop track
    b.append('<text x="10" y="88" font-family="Arial" font-size="9.5" font-weight="700" fill="#0f766e">develop (CI/CD)</text>')
    b.append('<line x1="130" y1="84" x2="690" y2="84" stroke="#0f766e" stroke-width="2.2"/>')
    # Feature tracks
    feats = [
        (134, "TV2 / BA_TV2_Tu_md", 160, 260, "#15803d"),
        (164, "tv4-Chiến (PR #2)", 200, 320, "#a16207"),
        (194, "Long-Thv3 (BA-TV4)", 260, 390, "#7e22ce"),
        (224, "Nam-Thv5 (TV5)", 300, 420, "#b91c1c"),
    ]
    for y, lbl, x1, x2, col in feats:
        b.append(f'<text x="10" y="{y+4}" font-family="Arial" font-size="8.2" font-weight="700" fill="{col}">{ESC(lbl)}</text>')
        b.append(f'<path d="M {x1} 84 C {x1+10} 84, {x1+10} {y}, {x1+25} {y} L {x2-20} {y} C {x2-6} {y}, {x2-6} 84, {x2} 84" fill="none" stroke="{col}" stroke-width="1.8"/>')
        b.append(f'<circle cx="{(x1+x2)/2}" cy="{y}" r="4.5" fill="{col}"/>')
        b.append(f'<circle cx="{x2}" cy="84" r="4.5" fill="#0f766e" stroke="#fff" stroke-width="1"/>')
    # PR arrows develop -> main
    for x, lbl in [(460, "PR #3–#7"), (540, "PR #9"), (605, "PR #10"), (660, "PR #11")]:
        b.append(f'<line x1="{x}" y1="84" x2="{x+10}" y2="32" stroke="#1e3a8a" stroke-width="1.6" marker-end="url(#arr)"/>')
        b.append(f'<circle cx="{x+10}" cy="30" r="5" fill="#1e3a8a" stroke="#fff" stroke-width="1"/>')
        b.append(f'<text x="{x+10}" y="16" text-anchor="middle" font-family="Arial" font-size="7.5" font-weight="700" fill="#1e3a8a">{lbl}</text>')
    # Back-sync arrow
    b.append('<path d="M 672 34 C 685 52, 685 66, 672 82" fill="none" stroke="#dc2626" stroke-width="1.4" stroke-dasharray="3,2" marker-end="url(#arr)"/>')
    b.append('<text x="646" y="108" font-family="Arial" font-size="7.3" fill="#dc2626">STAGE 9 back-sync</text>')
    return _svg_wrap(710, 246, "".join(b))


def svg_cicd_dag() -> str:
    """Full 11-stage / 22-job CI/CD DAG tree."""
    b = []
    # Columns x positions
    cols = [
        (6, 78, "S0 Scope", [("changes", "0. Prepare & Scope", "#f1f5f9", "#334155")]),
        (100, 108, "S1 Build (6)", [
            ("backend-build", "1A. .NET 10 Build", "#dbeafe", "#1d4ed8"),
            ("frontend-check", "Frontend Lint/Build", "#dcfce7", "#15803d"),
            ("mobile-check", "1C. Expo TS", "#dcfce7", "#15803d"),
            ("contracts-test", "Hardhat (34)", "#fef3c7", "#a16207"),
            ("ai-worker-check", "1E. OCR Py (6)", "#faf5ff", "#7e22ce"),
            ("docs-check", "Docs Integrity", "#f1f5f9", "#334155"),
        ]),
        (224, 104, "S2 Test/Sec (4)", [
            ("unit-domain", "2A. Unit Domain", "#dbeafe", "#1d4ed8"),
            ("unit-application", "2B. Unit App", "#dbeafe", "#1d4ed8"),
            ("security-scan", "2C. Sec/0-Mock", "#fee2e2", "#b91c1c"),
            ("docker-backend", "2D. Docker GHCR", "#e0e7ff", "#3730a3"),
        ]),
        (344, 98, "S3 E2E (3)", [
            ("e2e-tv3", "3A. E2E TV3", "#fef3c7", "#a16207"),
            ("e2e-tv2-tv4-tv5", "3B. Core TV2/4/5", "#dbeafe", "#1d4ed8"),
            ("e2e-security", "3C. Cross & Sec", "#fee2e2", "#b91c1c"),
        ]),
        (458, 86, "S4–S5 Gate", [
            ("backend-gate", "4. Backend Gate", "#dbeafe", "#1e3a8a"),
            ("ci-summary", "5. CI Gate", "#1e3a8a", "#0f172a"),
        ]),
        (560, 86, "S6–S8 Ship", [
            ("auto-merge", "6A. → develop", "#dcfce7", "#15803d"),
            ("auto-pr", "6B. PR → main", "#dcfce7", "#15803d"),
            ("deploy-vps", "7. Deploy VPS", "#fce7f3", "#9d174d"),
            ("smoke-verify", "8. Smoke Live", "#fce7f3", "#9d174d"),
        ]),
        (660, 74, "S9–10", [
            ("sync-back", "9. Back-sync", "#fef3c7", "#a16207"),
            ("report", "10. Report", "#f1f5f9", "#334155"),
        ]),
    ]
    # Header labels
    for x, w, hdr, _ in cols:
        b.append(f'<text x="{x+w/2}" y="14" text-anchor="middle" font-family="Arial" font-size="8" font-weight="700" fill="#1e3a8a">{ESC(hdr)}</text>')
    # Compute node positions first, draw edges UNDER boxes so lines never overlap labels!
    pos = {}
    node_svgs = []
    for x, w, _, nodes in cols:
        total_h = len(nodes) * 32 + (len(nodes) - 1) * 7
        y0 = 26 + max(0, (226 - total_h) / 2)
        for idx, (nid, lbl, fill, st) in enumerate(nodes):
            y = y0 + idx * 39
            tc = "#ffffff" if fill == "#1e3a8a" else "#0f172a"
            node_svgs.append(_box(x, y, w, 30, lbl, "", fill=fill, stroke=st, tcolor=tc, fs=7.6, rx=5))
            pos[nid] = (x, y + 15, x + w, y + 15)
    # Edges
    edges = [
        ("changes", "backend-build"), ("changes", "frontend-check"), ("changes", "mobile-check"),
        ("changes", "contracts-test"), ("changes", "ai-worker-check"), ("changes", "docs-check"),
        ("backend-build", "unit-domain"), ("backend-build", "unit-application"),
        ("backend-build", "security-scan"), ("backend-build", "docker-backend"),
        ("docker-backend", "e2e-tv3"), ("docker-backend", "e2e-tv2-tv4-tv5"), ("docker-backend", "e2e-security"),
        ("unit-domain", "backend-gate"), ("unit-application", "backend-gate"), ("security-scan", "backend-gate"),
        ("e2e-tv3", "backend-gate"), ("e2e-tv2-tv4-tv5", "backend-gate"), ("e2e-security", "backend-gate"),
        ("backend-gate", "ci-summary"), ("frontend-check", "ci-summary"), ("docs-check", "ci-summary"),
        ("ci-summary", "auto-merge"), ("ci-summary", "auto-pr"), ("ci-summary", "deploy-vps"),
        ("deploy-vps", "smoke-verify"), ("smoke-verify", "sync-back"),
        ("sync-back", "report"), ("auto-pr", "report"), ("auto-merge", "report"),
    ]
    for a, c in edges:
        _, _, x1, y1 = pos[a]
        x2, y2, _, _ = pos[c]
        b.append(f'<line x1="{x1}" y1="{y1}" x2="{x2}" y2="{y2}" stroke="#94a3b8" stroke-width="0.95"/>')
    b.extend(node_svgs)
    b.append('<text x="370" y="266" text-anchor="middle" font-family="Arial" font-size="8" fill="#475569">Tổng cộng 11 tầng (STAGE 0 → STAGE 10) · 22 job tự động trong .github/workflows/ci.yml (4 check bắt buộc trên nhánh main)</text>')
    return _svg_wrap(740, 274, "".join(b))


def svg_change_control() -> str:
    b = []
    steps = [
        (10, "1. Đề xuất", "Issue / PR / Audit"),
        (152, "2. Đánh giá", "Phạm vi · Rủi ro · API"),
        (294, "3. Cổng CI/CD", "22 job · 4 check chính"),
        (436, "4. Phê duyệt", "Review TV1 & Merge"),
        (578, "5. Smoke & Lưu", "VPS + Netlify + Docs"),
    ]
    for i, (x, t, s) in enumerate(steps):
        b.append(_box(x, 22, 122, 54, t, s, fill="#eff6ff" if i != 2 else "#dbeafe", stroke="#1e3a8a", fs=10, sfs=7.8))
        if i < len(steps) - 1:
            b.append(_arrow(x + 122, 49, x + 142, 49))
    b.append('<text x="355" y="98" text-anchor="middle" font-family="Arial" font-size="8.2" fill="#475569">Ví dụ thực tế: Hoàn tác Hybrid OCR (d2bcda1 → 7150498) · Chuyển Amoy → Hardhat 31337 · Vá 59 mục BE↔FE</text>')
    return _svg_wrap(710, 108, "".join(b))


def svg_clean_arch() -> str:
    b = []
    # Layers stacked horizontally
    b.append(_box(12, 24, 152, 118, "Clients", "React 19 + Vite 8\nExpo SDK 58 Mobile\nNetlify HTTPS (/api)", fill="#f0fdf4", stroke="#15803d", fs=10.5, sfs=8))
    b.append(_arrow(164, 83, 186, 83, label="HTTPS"))
    b.append(_box(186, 12, 336, 144, "", "", fill="#f8fafc", stroke="#1e3a8a", rx=10))
    b.append('<text x="354" y="30" text-anchor="middle" font-family="Arial" font-size="9.5" font-weight="700" fill="#1e3a8a">Backend Solution (Internship.slnx — .NET 10)</text>')
    b.append(_box(202, 42, 146, 48, "Internship.Api", "149 Endpoints · Middleware\nJWT Bearer · Scalar OpenAPI", fill="#dbeafe", stroke="#1d4ed8", fs=9.5, sfs=7.5))
    b.append(_box(360, 42, 146, 48, "Internship.Infrastructure", "EF Core 10 · Qdrant · Gmail\nModal/Gemini · Nethereum", fill="#e0e7ff", stroke="#3730a3", fs=9.5, sfs=7.5))
    b.append(_box(202, 100, 146, 44, "Internship.Application", "18 Services · DTO · Workers\nFluentValidation · Cache", fill="#eff6ff", stroke="#1e40af", fs=9.5, sfs=7.5))
    b.append(_box(360, 100, 146, 44, "Internship.Domain", "29 Entities · Enums\nPeriodConfig · ScoringCalc", fill="#fef3c7", stroke="#a16207", fs=9.5, sfs=7.5))
    b.append(_arrow(348, 66, 360, 66))
    b.append(_arrow(275, 90, 275, 100))
    b.append(_arrow(348, 122, 360, 122))
    b.append(_arrow(433, 90, 433, 100))
    b.append(_arrow(522, 83, 544, 83))
    b.append(_box(544, 16, 164, 134, "Hạ tầng & AI", "SQL Server 2022 (29 bảng)\nQdrant v1.13.4 (105 vec)\nHardhat EVM 31337\nModal GPU (Qwen3.5-4B)\nGemini 3.5 Flash-Lite", fill="#faf5ff", stroke="#7e22ce", fs=10, sfs=7.6))
    return _svg_wrap(720, 166, "".join(b))


def svg_erd_core() -> str:
    b = []
    boxes = [
        (16, 16, 148, 64, "Users & Profiles", "User · StudentProfile\nLecturerProfile (TV2)", "#dcfce7", "#15803d"),
        (194, 16, 152, 64, "Companies & Jobs", "Company · CompanyMember\nJobPost · Application (TV3)", "#fef3c7", "#a16207"),
        (376, 16, 152, 64, "InternshipPeriod", "ConfigJson · Type · Dates\nTTCS / TTTN (TV2)", "#dbeafe", "#1d4ed8"),
        (558, 16, 148, 64, "Portal & Files", "PortalNews · GalleryPhoto\nAttachment · FormTemplate\nAuditLog (TV4)", "#f3e8ff", "#7e22ce"),
        (194, 108, 152, 72, "Internship (Core)", "StudentId · PeriodId · Source\nStatus · LecturerId · ReviewerId\nFinalScore · Locked (TV1)", "#bfdbfe", "#1e3a8a"),
        (16, 108, 148, 72, "Tracking", "WeeklyLog · ReportSubmission\nChangeRequest · Meeting\nCompanyFeedback (TV1)", "#eff6ff", "#1e40af"),
        (376, 108, 152, 72, "Eval & Notify", "Evaluation (Rubric JSON)\nNotification · Outbox (TV5)", "#fee2e2", "#b91c1c"),
        (558, 108, 148, 72, "AI / OCR / Chain", "BlockchainRecord · Issuer\nKbDoc · KbChunk · Chat*\nDocumentExtractionJob (TV1)", "#faf5ff", "#6b21a8"),
    ]
    for x, y, w, h, t, s, f, st in boxes:
        b.append(_box(x, y, w, h, t, s, fill=f, stroke=st, fs=9.5, sfs=7.3))
    b.append(_arrow(164, 48, 194, 48))
    b.append(_arrow(90, 80, 194, 128))
    b.append(_arrow(270, 80, 270, 108))
    b.append(_arrow(452, 80, 346, 122))
    b.append(_arrow(194, 144, 164, 144))
    b.append(_arrow(346, 144, 376, 144))
    b.append(_arrow(346, 164, 558, 164, dashed=True))
    b.append(_arrow(558, 52, 528, 52, dashed=True))
    b.append('<text x="360" y="200" text-anchor="middle" font-family="Arial" font-size="8" fill="#475569">Tổng cộng 29 thực thể trong Internship.Domain/Entities (quản lý qua EF Core 10 + SQL Server 2022)</text>')
    return _svg_wrap(720, 210, "".join(b))


def svg_internship_lifecycle() -> str:
    b = []
    main = [
        (10, 42, "Draft"),
        (106, 42, "Pending"),
        (206, 42, "Approved"),
        (306, 42, "Active"),
        (406, 42, "Grading"),
        (506, 42, "Passed"),
        (606, 42, "Cert Issued"),
    ]
    for i, (x, y, lbl) in enumerate(main):
        b.append(_box(x, y, 80, 34, lbl, "", fill="#dbeafe" if i < 6 else "#dcfce7", stroke="#1e3a8a" if i < 6 else "#15803d", fs=8.8))
        if i < len(main) - 1:
            b.append(_arrow(x + 80, y + 17, x + 96, y + 17))
    b.append(_box(106, 106, 98, 30, "NeedsRevision", "", fill="#fef3c7", stroke="#a16207", fs=8.3))
    b.append(_arrow(146, 76, 146, 106))
    b.append(_arrow(168, 106, 168, 76))
    b.append(_box(226, 106, 86, 30, "Rejected", "", fill="#fee2e2", stroke="#b91c1c", fs=8.3))
    b.append(_arrow(176, 76, 240, 106, dashed=True))
    b.append(_box(336, 106, 86, 30, "Cancelled", "", fill="#f1f5f9", stroke="#475569", fs=8.3))
    b.append(_arrow(346, 76, 366, 106, dashed=True))
    b.append(_box(496, 106, 80, 30, "Failed", "", fill="#fee2e2", stroke="#b91c1c", fs=8.3))
    b.append(_arrow(454, 76, 514, 106, dashed=True))
    b.append(_box(606, 106, 80, 30, "Revoked", "", fill="#fce7f3", stroke="#9d174d", fs=8.3))
    b.append(_arrow(646, 76, 646, 106, dashed=True, label="BR-19", lx=670, ly=94))
    return _svg_wrap(702, 146, "".join(b))


def svg_blockchain_seq() -> str:
    b = []
    actors = [(60, "Giáo vụ / SV"), (195, "API (.NET 10)"), (330, "SQL Queue"), (465, "Worker (15s)"), (605, "Hardhat EVM 31337")]
    for x, lbl in actors:
        b.append(_box(x - 52, 8, 104, 28, lbl, "", fill="#eff6ff", stroke="#1e3a8a", fs=8.5))
        b.append(f'<line x1="{x}" y1="36" x2="{x}" y2="210" stroke="#94a3b8" stroke-width="1" stroke-dasharray="3,3"/>')
    msgs = [
        (60, 195, 58, "1. POST /certificates/issue (BR-17)"),
        (195, 330, 82, "2. Lưu Queued (recordId + SHA-256)"),
        (195, 60, 106, "3. 200 OK ngay (không chặn UI)"),
        (465, 330, 130, "4. Đọc batch Queued"),
        (465, 605, 154, "5. issue(recordId, dataHash) [0xf39F…]"),
        (605, 465, 178, "6. Receipt status=0x1, gas~95.8k"),
        (465, 330, 200, "7. Confirmed + txHash + blockNumber"),
    ]
    for x1, x2, y, lbl in msgs:
        b.append(_arrow(x1, y, x2, y, label=lbl, ly=y - 4))
    return _svg_wrap(680, 218, "".join(b))


def svg_rag_pipeline() -> str:
    b = []
    steps = [
        (10, 30, 108, 48, "Câu hỏi + Role", "Guest / SV / GV\nDN / Admin", "#f1f5f9", "#334155"),
        (134, 30, 114, 48, "Guard & Cache", "Chặn Injection 0ms\nAnswer Cache ~1ms", "#fee2e2", "#b91c1c"),
        (264, 30, 132, 48, "Hybrid Retrieval", "Qdrant HNSW (105 vec)\n+ Okapi BM25 + RRF", "#dcfce7", "#15803d"),
        (412, 30, 128, 48, "Context Builder", "Rerank + Cap 2/doc\nDữ liệu SQL theo quyền", "#dbeafe", "#1d4ed8"),
        (556, 30, 136, 48, "Gemini 3.5 FL", "CHỈ dùng cho Chat\n+ Citations & Follow-up", "#fefce8", "#a16207"),
    ]
    for i, (x, y, w, h, t, s, f, st) in enumerate(steps):
        b.append(_box(x, y, w, h, t, s, fill=f, stroke=st, fs=8.8, sfs=7.2))
        if i < len(steps) - 1:
            b.append(_arrow(x + w, 54, x + w + 16, 54))
    b.append(_box(264, 102, 132, 32, "Fallback SQL Server", "Khi Qdrant offline", "#f8fafc", "#64748b", fs=8, sfs=7))
    b.append(_arrow(330, 78, 330, 102, dashed=True))
    b.append(_box(556, 102, 136, 32, "AnswerComposer", "Fallback khi HTTP 429", "#f8fafc", "#64748b", fs=8, sfs=7))
    b.append(_arrow(624, 78, 624, 102, dashed=True))
    return _svg_wrap(702, 144, "".join(b))


def svg_ocr_pipeline() -> str:
    b = []
    steps = [
        (10, 26, 110, 50, "Upload File", "PDF/JPG/PNG\nMagic-bytes check", "#f1f5f9", "#334155"),
        (136, 26, 112, 50, "Consent & Cap", "Consent bắt buộc\nMax 3 job/user", "#fee2e2", "#b91c1c"),
        (264, 26, 126, 50, "SHA-256 Cache", "CacheHit tức thời\nQueue (Pending)", "#dbeafe", "#1d4ed8"),
        (406, 26, 142, 50, "Modal GPU Worker", "L4→T4 · Qwen3.5-4B\nZero-retention · Proxy", "#faf5ff", "#7e22ce"),
        (564, 26, 128, 50, "Validate & UI", "MST 10/13 · Flags\nĐối chiếu khai báo", "#dcfce7", "#15803d"),
    ]
    for i, (x, y, w, h, t, s, f, st) in enumerate(steps):
        b.append(_box(x, y, w, h, t, s, fill=f, stroke=st, fs=8.8, sfs=7.2))
        if i < len(steps) - 1:
            b.append(_arrow(x + w, 51, x + w + 16, 51))
    b.append('<text x="351" y="102" text-anchor="middle" font-family="Arial" font-size="8" fill="#475569">Live VPS: OCR_PROVIDER=modal · min_containers=0 · scaledown_window=60 · 5 job BusinessLicense thật · avgLatency 11.703,2 ms</text>')
    return _svg_wrap(702, 112, "".join(b))


def svg_deploy_topology() -> str:
    b = []
    b.append(_box(12, 76, 134, 62, "Netlify CDN", "HTTPS Frontend\ndthu-internship.\nnetlify.app", "#dcfce7", "#15803d", fs=9.5, sfs=7.5))
    b.append(_arrow(146, 107, 182, 107, label="/api/*"))
    b.append('<rect x="182" y="12" width="336" height="190" rx="10" fill="#f8fafc" stroke="#1e3a8a" stroke-width="1.4"/>')
    b.append('<text x="350" y="30" text-anchor="middle" font-family="Arial" font-size="9.5" font-weight="700" fill="#1e3a8a">ZCloudViet VPS 180.93.154.231 (2 vCPU · 3,8 GiB RAM)</text>')
    b.append(_box(200, 44, 144, 58, "internship-api", "ghcr.io/...:sha-*\n141,9 MiB / 1 GiB", "#dbeafe", "#1d4ed8", fs=9, sfs=7.5))
    b.append(_box(360, 44, 142, 58, "internship-sqlserver", "SQL Server 2022\n947,4 MiB / 2 GiB", "#eff6ff", "#1e40af", fs=9, sfs=7.5))
    b.append(_box(200, 122, 144, 58, "internship-qdrant", "Qdrant v1.13.4\n23,6 MiB / 512 MiB", "#f0fdf4", "#15803d", fs=9, sfs=7.5))
    b.append(_box(360, 122, 142, 58, "internship-hardhat", "EVM 31337 (private)\n105,8 MiB / 512 MiB", "#fff1f2", "#be123c", fs=9, sfs=7.5))
    b.append(_arrow(344, 73, 360, 73))
    b.append(_arrow(272, 102, 272, 122))
    b.append(_arrow(344, 96, 360, 134))
    b.append(_box(548, 28, 154, 46, "Modal GPU Cloud", "OCR Qwen3.5-4B (L4→T4)", "#faf5ff", "#7e22ce", fs=9, sfs=7.3))
    b.append(_box(548, 86, 154, 46, "Google AI Studio", "Gemini Chat RAG only", "#fefce8", "#a16207", fs=9, sfs=7.3))
    b.append(_box(548, 144, 154, 46, "Gmail SMTP", "Thông báo & Reset MK", "#f1f5f9", "#334155", fs=9, sfs=7.3))
    b.append(_arrow(518, 60, 548, 51))
    b.append(_arrow(518, 96, 548, 109))
    b.append(_arrow(518, 128, 548, 167))
    return _svg_wrap(716, 212, "".join(b))


def svg_load_chart() -> str:
    """Bar chart comparing Before vs After 5.000-request load test."""
    metrics = [
        ("Avg (ms)", 139.91, 137.61),
        ("P95 (ms)", 710.17, 356.92),
        ("P99 (ms)", 839.11, 625.14),
        ("RPS (req/s)", 626.9, 717.4),
    ]
    b = []
    max_v = 900.0
    chart_h = 128
    base_y = 152
    b.append(f'<line x1="56" y1="20" x2="56" y2="{base_y}" stroke="#64748b" stroke-width="1.2"/>')
    b.append(f'<line x1="56" y1="{base_y}" x2="660" y2="{base_y}" stroke="#64748b" stroke-width="1.2"/>')
    for i, (lbl, v_before, v_after) in enumerate(metrics):
        cx = 125 + i * 140
        h1 = (v_before / max_v) * chart_h
        h2 = (v_after / max_v) * chart_h
        b.append(f'<rect x="{cx-34}" y="{base_y-h1:.1f}" width="30" height="{h1:.1f}" rx="3" fill="#94a3b8"/>')
        b.append(f'<text x="{cx-19}" y="{base_y-h1-4:.1f}" text-anchor="middle" font-family="Arial" font-size="8" fill="#475569">{v_before:.1f}</text>')
        b.append(f'<rect x="{cx+4}" y="{base_y-h2:.1f}" width="30" height="{h2:.1f}" rx="3" fill="#1e3a8a"/>')
        b.append(f'<text x="{cx+19}" y="{base_y-h2-4:.1f}" text-anchor="middle" font-family="Arial" font-size="8" font-weight="700" fill="#1e3a8a">{v_after:.1f}</text>')
        b.append(f'<text x="{cx}" y="{base_y+14}" text-anchor="middle" font-family="Arial" font-size="9" font-weight="700" fill="#0f172a">{lbl}</text>')
    # Legend
    b.append('<rect x="460" y="10" width="12" height="10" fill="#94a3b8" rx="2"/><text x="476" y="19" font-family="Arial" font-size="8.5" fill="#334155">Trước tối ưu</text>')
    b.append('<rect x="556" y="10" width="12" height="10" fill="#1e3a8a" rx="2"/><text x="572" y="19" font-family="Arial" font-size="8.5" fill="#1e3a8a">Sau tối ưu</text>')
    return _svg_wrap(680, 178, "".join(b))


def svg_author_bar_chart(stats: list[dict]) -> str:
    b = []
    max_c = max(s["commits"] for s in stats) or 1
    bar_max = 285
    for i, s in enumerate(stats):
        y = 18 + i * 32
        w = max(8, (s["commits"] / max_c) * bar_max)
        b.append(f'<text x="195" y="{y+15}" text-anchor="end" font-family="Arial" font-size="9" font-weight="700" fill="#0f172a">{ESC(s["name"])}</text>')
        colors = ["#1e3a8a", "#a16207", "#7e22ce", "#15803d", "#b91c1c"]
        b.append(f'<rect x="206" y="{y+3}" width="{w:.1f}" height="18" rx="3" fill="{colors[i % len(colors)]}"/>')
        b.append(f'<text x="{214+w:.1f}" y="{y+16}" font-family="Arial" font-size="8.2" font-weight="700" fill="#334155">{s["commits"]} commit (+{s["ins"]:,} / -{s["del"]:,} dòng)</text>')
    return _svg_wrap(735, 26 + len(stats) * 32, "".join(b))


def svg_mcp_arch() -> str:
    b = []
    b.append(_box(20, 22, 145, 48, "IDE / AI Agent", "Antigravity · Claude\nCursor · Codex", "#f1f5f9", "#334155", fs=9.5, sfs=7.4))
    b.append(_arrow(165, 46, 200, 46))
    b.append(_box(200, 22, 145, 48, "MCP Client", ".mcp.json (Dev only)\nHTTP Transport", "#dbeafe", "#1d4ed8", fs=9.5, sfs=7.4))
    b.append(_arrow(345, 46, 380, 46))
    b.append(_box(380, 22, 150, 48, "dthu-ui MCP Server", "dthu-kit.anhdev99.com\nTra cứu UI component", "#dcfce7", "#15803d", fs=9.5, sfs=7.4))
    b.append(_arrow(530, 46, 565, 46))
    b.append(_box(565, 22, 125, 48, "Codebase UI", "frontend/src/\ncomponents/ui/*", "#fef3c7", "#a16207", fs=9.5, sfs=7.4))
    b.append('<text x="355" y="92" text-anchor="middle" font-family="Arial" font-size="8" fill="#475569">Lưu ý: MCP dthu-ui CHỈ dùng trong môi trường phát triển, không chạy trong production của ứng dụng sinh viên/doanh nghiệp</text>')
    return _svg_wrap(710, 102, "".join(b))


# =====================================================================
# CSS & Page Shell + 2-Pass Chrome PDF Builder
# =====================================================================
def base_css(running_title: str) -> str:
    return f"""
@page {{
  size: A4;
  margin: 22mm 18mm 22mm 28mm;
  @top-right {{
    content: "{running_title}";
    font-family: "Times New Roman", "Liberation Serif", serif;
    font-size: 9pt;
    font-style: italic;
    color: #475569;
  }}
  @bottom-center {{
    content: "Trang " counter(page) " / " counter(pages);
    font-family: "Times New Roman", "Liberation Serif", serif;
    font-size: 9.5pt;
    color: #334155;
  }}
}}
@page :first {{
  margin: 18mm 18mm 18mm 22mm;
  @top-right {{ content: ""; }}
  @bottom-center {{ content: ""; }}
}}
* {{ box-sizing: border-box; }}
body {{
  font-family: "Times New Roman", "Liberation Serif", serif;
  font-size: 12pt;
  line-height: 1.46;
  color: #0f172a;
  margin: 0;
  padding: 0;
}}
.cover {{
  page-break-after: always;
  display: flex;
  flex-direction: column;
  justify-content: space-between;
  min-height: 256mm;
  border: 2px solid #1e3a8a;
  border-radius: 6px;
  padding: 16mm 14mm 14mm 14mm;
  text-align: center;
  background: linear-gradient(180deg, #f8fafc 0%, #ffffff 30%, #ffffff 100%);
}}
.cover-school {{ font-size: 13pt; font-weight: 700; color: #0f172a; letter-spacing: 0.4px; }}
.cover-faculty {{ font-size: 12pt; font-weight: 700; color: #1e3a8a; margin-top: 2mm; }}
.cover-logo {{ width: 30mm; height: auto; margin: 7mm auto 6mm auto; display: block; }}
.cover-type {{ font-size: 15pt; font-weight: 700; color: #334155; margin-top: 6mm; letter-spacing: 1px; }}
.cover-course {{ font-size: 23pt; font-weight: 700; color: #1e3a8a; margin: 3mm 0 4mm 0; text-transform: uppercase; }}
.cover-title {{ font-size: 16pt; font-weight: 700; color: #0f172a; line-height: 1.35; max-width: 145mm; margin: 0 auto; padding: 4mm 0; border-top: 1.5px solid #1e3a8a; border-bottom: 1.5px solid #1e3a8a; }}
.cover-sub {{ font-size: 10.5pt; color: #475569; margin-top: 4mm; font-style: italic; }}
.cover-team {{ width: 100%; border-collapse: collapse; margin: 8mm auto 4mm auto; font-size: 9.2pt; text-align: left; }}
.cover-team th {{ background: #1e3a8a; color: #fff; padding: 4px 6px; border: 1px solid #1e3a8a; }}
.cover-team td {{ padding: 3.5px 6px; border: 1px solid #cbd5e1; }}
.cover-team tr:nth-child(even) td {{ background: #f8fafc; }}
.cover-meta {{ font-size: 10.5pt; color: #334155; margin-top: 4mm; line-height: 1.5; }}
.cover-date {{ font-size: 11pt; font-weight: 700; color: #1e3a8a; margin-top: 6mm; }}

.chapter-break {{ page-break-before: always; }}
h1.chapter-title {{
  font-size: 15.5pt;
  font-weight: 700;
  color: #1e3a8a;
  text-transform: uppercase;
  border-bottom: 2px solid #1e3a8a;
  padding-bottom: 2.5mm;
  margin: 0 0 4mm 0;
  letter-spacing: 0.2px;
  page-break-after: avoid;
}}
.chapter-kicker {{
  font-size: 8.5pt;
  font-weight: 700;
  color: #64748b;
  letter-spacing: 1px;
  text-transform: uppercase;
  margin-bottom: 1mm;
}}
h2.sec-title {{
  font-size: 12.2pt;
  font-weight: 700;
  color: #0f172a;
  margin: 5mm 0 2mm 0;
  padding-left: 2.5mm;
  border-left: 3px solid #1e3a8a;
  page-break-after: avoid;
}}
h3.sub-title {{
  font-size: 10.8pt;
  font-weight: 700;
  color: #1e3a8a;
  margin: 3.5mm 0 1.5mm 0;
  page-break-after: avoid;
}}
p {{ margin: 0 0 2.3mm 0; text-align: justify; hyphens: auto; }}
ul, ol {{ margin: 1mm 0 2.8mm 0; padding-left: 6mm; }}
li {{ margin-bottom: 1mm; text-align: justify; }}
code {{
  font-family: "Consolas", "DejaVu Sans Mono", monospace;
  font-size: 8.3pt;
  background: #f1f5f9;
  padding: 0.5px 3px;
  border-radius: 3px;
  color: #0f172a;
}}
pre {{
  font-family: "Consolas", "DejaVu Sans Mono", monospace;
  font-size: 7.8pt;
  line-height: 1.36;
  background: #0f172a;
  color: #e2e8f0;
  padding: 3.2mm 4mm;
  border-radius: 5px;
  overflow-wrap: break-word;
  white-space: pre-wrap;
  margin: 2.5mm 0 3.2mm 0;
  page-break-inside: avoid;
}}
.data-table {{
  width: 100%;
  border-collapse: collapse;
  margin: 2.5mm 0 3.8mm 0;
  font-size: 9.3pt;
  line-height: 1.35;
}}
.data-table.small {{ font-size: 8.1pt; line-height: 1.28; }}
.data-table thead {{ display: table-header-group; }}
.data-table tr {{ page-break-inside: avoid; }}
.data-table th {{
  background: #1e3a8a;
  color: #ffffff;
  font-weight: 700;
  padding: 3.5px 5px;
  border: 0.7px solid #1e3a8a;
  text-align: left;
  vertical-align: top;
}}
.data-table td {{
  padding: 3px 5px;
  border: 0.6px solid #cbd5e1;
  vertical-align: top;
  word-wrap: break-word;
  overflow-wrap: anywhere;
}}
.data-table tbody tr:nth-child(even) td {{ background: #f8fafc; }}
.tbl-caption {{
  font-size: 9pt;
  font-weight: 700;
  color: #1e3a8a;
  margin: 2.8mm 0 1mm 0;
  page-break-after: avoid;
}}
.figure-box {{
  border: 0.8px solid #cbd5e1;
  border-radius: 5px;
  padding: 3mm 2.5mm 2.5mm 2.5mm;
  margin: 2.8mm 0 3.2mm 0;
  background: #ffffff;
  page-break-inside: avoid;
}}
.fig-note {{ font-size: 7.8pt; color: #64748b; text-align: center; margin-top: 1mm; font-style: italic; }}
.fig-caption {{ font-size: 8.8pt; font-weight: 700; color: #1e3a8a; text-align: center; margin-top: 1.5mm; }}
.callout {{
  border-left: 3.5px solid #1e3a8a;
  background: #eff6ff;
  padding: 2.5mm 3.5mm;
  border-radius: 0 4px 4px 0;
  margin: 2.5mm 0 3mm 0;
  font-size: 9.4pt;
  page-break-inside: avoid;
}}
.callout-warn {{ border-left-color: #b45309; background: #fffbeb; }}
.callout-ok {{ border-left-color: #15803d; background: #f0fdf4; }}
.callout-title {{ font-weight: 700; color: #0f172a; margin-bottom: 1mm; font-size: 9.6pt; }}
.kpi-grid {{
  display: grid;
  grid-template-columns: repeat(4, 1fr);
  gap: 2.5mm;
  margin: 2.5mm 0 3.5mm 0;
  page-break-inside: avoid;
}}
.kpi-card {{
  border: 1px solid #cbd5e1;
  border-top: 3px solid #1e3a8a;
  border-radius: 4px;
  padding: 2.2mm 2.5mm;
  text-align: center;
  background: #f8fafc;
}}
.kpi-val {{ font-size: 13pt; font-weight: 700; color: #1e3a8a; }}
.kpi-lbl {{ font-size: 8.2pt; font-weight: 700; color: #0f172a; margin-top: 0.5mm; }}
.kpi-sub {{ font-size: 7.2pt; color: #64748b; margin-top: 0.5mm; }}
.badge {{
  display: inline-block;
  border: 0.7px solid #93c5fd;
  border-radius: 3px;
  padding: 0.5px 4px;
  font-size: 7.2pt;
  font-weight: 700;
  white-space: nowrap;
}}
.toc-table {{ width: 100%; border-collapse: collapse; font-size: 9pt; margin: 1.5mm 0; line-height: 1.25; }}
.toc-table td {{ padding: 1.2px 4px; border-bottom: 0.5px dotted #cbd5e1; vertical-align: bottom; }}
.toc-table tr.toc-ch td {{ font-weight: 700; color: #1e3a8a; padding-top: 3px; border-bottom: 0.7px solid #94a3b8; background: #f8fafc; }}
.toc-table td.toc-pg {{ text-align: right; width: 14mm; font-weight: 700; color: #334155; }}
.refs p {{ padding-left: 8mm; text-indent: -8mm; font-size: 8.6pt; line-height: 1.28; margin-bottom: 1mm; }}
.two-col {{ display: grid; grid-template-columns: 1fr 1fr; gap: 3mm; margin: 2mm 0; }}
"""


def build_cover(course_name: str, report_subtitle: str, extra_meta: str) -> str:
    uri = logo_data_uri()
    logo_img = f'<img class="cover-logo" src="{uri}" alt="DThU Logo"/>' if uri else ""
    trows = "".join(
        f'<tr><td><b>{ESC(m["code"])}</b></td><td>{ESC(m["name"])}</td><td>{ESC(m["email"])}</td><td>{ESC(m["branch"])}</td></tr>'
        for m in TEAM_MEMBERS
    )
    return f"""
<div class="cover">
  <div>
    <div class="cover-school">TRƯỜNG ĐẠI HỌC ĐỒNG THÁP</div>
    <div class="cover-faculty">KHOA CÔNG NGHỆ VÀ KỸ THUẬT</div>
    {logo_img}
    <div class="cover-type">BÁO CÁO HỌC PHẦN</div>
    <div class="cover-course">{ESC(course_name)}</div>
    <div class="cover-title">HỆ THỐNG WEB VÀ MOBILE QUẢN LÝ &amp; ĐĂNG KÝ THỰC TẬP SINH VIÊN (DThU)</div>
    <div class="cover-sub">{ESC(report_subtitle)}</div>
  </div>
  <div>
    <table class="cover-team">
      <thead><tr><th>Mã</th><th>Thành viên</th><th>Email / GitHub</th><th>Nhánh Git</th></tr></thead>
      <tbody>{trows}</tbody>
    </table>
    <div class="cover-meta">
      <div><b>Lớp:</b> ................................. &nbsp;&nbsp;|&nbsp;&nbsp; <b>Giảng viên hướng dẫn:</b> .................................</div>
      <div>{extra_meta}</div>
    </div>
    <div class="cover-date">Đồng Tháp • Tháng 01/2027</div>
  </div>
</div>
"""


def render_toc_page(entries: list[tuple[str, str, int | str, bool]]) -> str:
    rows = []
    for code, title, pg, is_ch in entries:
        cls = ' class="toc-ch"' if is_ch else ""
        label = ESC(title) if (not code or title.upper().startswith(code.upper())) else f"{ESC(code)} {ESC(title)}"
        rows.append(f'<tr{cls}><td>{label}</td><td class="toc-pg">{pg}</td></tr>')
    return f"""
<div class="chapter-break">
  <div class="chapter-kicker">Điều hướng báo cáo</div>
  <h1 class="chapter-title">MỤC LỤC</h1>
  <table class="toc-table"><tbody>{"".join(rows)}</tbody></table>
  <p style="font-size:8.5pt;color:#64748b;font-style:italic;margin-top:3mm">Số trang được tự động trích xuất chính xác bằng trình kiểm chứng 2 lượt (Google Chrome Headless + pypdf) từ bố cục A4 thực tế.</p>
</div>
"""


def _extract_toc_pages(win_pdf: str, markers: list[tuple[str, str, bool]]) -> list[tuple[str, str, int, bool]]:
    script = f"""
import json
from pypdf import PdfReader
r = PdfReader(r'{win_pdf}')
markers = {markers!r}
# Find the last page of the TOC (contains the TOC footer note) so we never self-match TOC entries!
start_idx = 4
for idx in range(min(8, len(r.pages))):
    t = " ".join((r.pages[idx].extract_text() or "").split()).lower()
    if "số trang được tự động trích xuất" in t or "điều hướng báo cáo" in t:
        start_idx = idx + 1
out = []
for code, title, is_ch in markers:
    title_norm = " ".join(title.split()).lower()
    prefix_norm = title_norm.split(".")[0] if title_norm.startswith("phụ lục ") else title_norm[:28]
    found = None
    for idx in range(start_idx, len(r.pages)):
        txt = " ".join((r.pages[idx].extract_text() or "").split()).lower()
        if title_norm in txt:
            found = idx + 1
            break
    if found is None:
        for idx in range(start_idx, len(r.pages)):
            txt = " ".join((r.pages[idx].extract_text() or "").split()).lower()
            if prefix_norm and prefix_norm in txt:
                found = idx + 1
                break
    out.append((code, title, found or 0, is_ch))
print("TOC_JSON:" + json.dumps(out, ensure_ascii=False))
print("TOTAL_PAGES:" + str(len(r.pages)))
"""
    tmp_py = WIN_TMP / "_toc_extract.py"
    tmp_py.write_text(script, encoding="utf-8")
    res = subprocess.check_output(
        [WIN_PY, r"C:\Users\buidi\AppData\Local\Temp\_toc_extract.py"],
        stdin=subprocess.DEVNULL,
        text=True,
    )
    import json
    toc = []
    for ln in res.splitlines():
        if ln.startswith("TOC_JSON:"):
            toc = [tuple(x) for x in json.loads(ln[9:])]
    return toc


def compile_two_pass_pdf(
    html_builder,
    out_pdf_path: Path,
    toc_markers: list[tuple[str, str, bool]],
    temp_stem: str,
) -> int:
    """Compile HTML -> Chrome PDF twice so TOC page numbers match actual rendered pages."""
    out_pdf_path.parent.mkdir(parents=True, exist_ok=True)
    tmp_html = WIN_TMP / f"{temp_stem}.html"
    tmp_pdf = WIN_TMP / f"{temp_stem}.pdf"
    win_html_uri = f"file:///C:/Users/buidi/AppData/Local/Temp/{temp_stem}.html"
    win_pdf_arg = f"C:\\Users\\buidi\\AppData\\Local\\Temp\\{temp_stem}.pdf"

    # Pass 1: placeholder TOC
    p1_entries = [(c, t, "—", is_ch) for c, t, is_ch in toc_markers]
    tmp_html.write_text(html_builder(p1_entries), encoding="utf-8")
    subprocess.run(
        [CHROME_EXE, "--headless=new", "--disable-gpu", "--no-sandbox",
         "--no-pdf-header-footer", f"--print-to-pdf={win_pdf_arg}", win_html_uri],
        stdin=subprocess.DEVNULL, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, check=True,
    )
    toc_real = _extract_toc_pages(win_pdf_arg, toc_markers)

    # Pass 2: real page numbers
    tmp_html.write_text(html_builder(toc_real), encoding="utf-8")
    subprocess.run(
        [CHROME_EXE, "--headless=new", "--disable-gpu", "--no-sandbox",
         "--no-pdf-header-footer", f"--print-to-pdf={win_pdf_arg}", win_html_uri],
        stdin=subprocess.DEVNULL, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, check=True,
    )
    shutil.copyfile(tmp_pdf, out_pdf_path)

    # Return final verified page count
    cnt_out = subprocess.check_output(
        [WIN_PY, "-c", f"from pypdf import PdfReader; print(len(PdfReader(r'{win_pdf_arg}').pages))"],
        stdin=subprocess.DEVNULL, text=True,
    )
    return int(cnt_out.strip())
