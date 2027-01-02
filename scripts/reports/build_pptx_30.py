# -*- coding: utf-8 -*-
"""Build 30-slide editable PowerPoint (.pptx) matching the exact DThU blue/red/navy
sample deck theme, grounded 100% in the two audited >50-page reports (QLDA + CNW).
Executed with Windows Python 3.12 (python-pptx + Pillow)."""
from __future__ import annotations

import os
from pathlib import Path

from PIL import Image, ImageDraw
from pptx import Presentation
from pptx.dml.color import RGBColor
from pptx.enum.shapes import MSO_SHAPE
from pptx.enum.text import MSO_ANCHOR, PP_ALIGN
from pptx.util import Inches, Pt

# Paths passed via env or defaults (set by WSL wrapper)
ASSETS = Path(os.environ.get("DTHU_ASSETS", r"C:\Users\buidi\AppData\Local\Temp\dthu_pptx_assets"))
LOGO_SRC = Path(os.environ.get("DTHU_LOGO", str(ASSETS / "logo.jpg")))
OUT_PPTX = Path(os.environ.get("DTHU_OUT_PPTX", r"C:\Users\buidi\AppData\Local\Temp\Slide_BaoCao_QLDA_CNW_DThU_30Trang.pptx"))
LOGO_CIRCLE = ASSETS / "_logo_circle.png"

# Exact DThU Sample Deck Palette
BLUE = RGBColor(0x00, 0x66, 0xB3)       # Primary header & cover left
NAVY = RGBColor(0x00, 0x3B, 0x73)       # Deep navy card / table header
NAVY_DARK = RGBColor(0x00, 0x2B, 0x56)  # Right cover panel
RED = RGBColor(0xE1, 0x1D, 0x2A)        # Accent divider line
GREEN = RGBColor(0x0E, 0x9F, 0x55)      # Success / green cards
AMBER = RGBColor(0xC9, 0x8A, 0x05)      # Warning / accent gold
PURPLE = RGBColor(0x7E, 0x22, 0xCE)     # Highlight purple
CYAN = RGBColor(0x02, 0x84, 0xC7)       # Info cyan
INK = RGBColor(0x0F, 0x17, 0x2A)        # Body text
MUTED = RGBColor(0x47, 0x55, 0x69)      # Footer / captions
WHITE = RGBColor(0xFF, 0xFF, 0xFF)
SOFT_BLUE = RGBColor(0xEE, 0xF6, 0xFF)
SOFT_RED = RGBColor(0xFF, 0xF1, 0xF2)
SOFT_GREEN = RGBColor(0xF0, 0xFD, 0xF4)
SOFT_AMBER = RGBColor(0xFF, 0xFB, 0xEB)
SOFT_PURPLE = RGBColor(0xFA, 0xF5, 0xFF)
SOFT_GRAY = RGBColor(0xF8, 0xFA, 0xFC)
BORDER_GRAY = RGBColor(0xCB, 0xD5, 0xE1)
BORDER_BLUE = RGBColor(0x60, 0xA5, 0xFA)
BORDER_RED = RGBColor(0xF8, 0x71, 0x71)
BORDER_GREEN = RGBColor(0x4A, 0xDE, 0x80)
BORDER_AMBER = RGBColor(0xF5, 0x9E, 0x0B)
BORDER_PURPLE = RGBColor(0xC0, 0x84, 0xFC)

FONT = "Segoe UI"
TOTAL = 30
SW, SH = Inches(13.333), Inches(7.5)


def make_circle_logo() -> Path:
    if LOGO_CIRCLE.exists():
        return LOGO_CIRCLE
    im = Image.open(LOGO_SRC).convert("RGBA")
    w, h = im.size
    m = min(w, h)
    im = im.crop(((w - m) // 2, (h - m) // 2, (w + m) // 2, (h + m) // 2)).resize((420, 420), Image.LANCZOS)
    canvas = Image.new("RGBA", (460, 460), (0, 0, 0, 0))
    draw = ImageDraw.Draw(canvas)
    draw.ellipse((0, 0, 459, 459), fill=(255, 255, 255, 255))
    mask = Image.new("L", (420, 420), 0)
    ImageDraw.Draw(mask).ellipse((0, 0, 419, 419), fill=255)
    canvas.paste(im, (20, 20), mask)
    canvas.save(LOGO_CIRCLE)
    return LOGO_CIRCLE


def rect(slide, x, y, w, h, fill=WHITE, line=None, lw=1.2, rounded=True, radius=0.05):
    sh_type = MSO_SHAPE.ROUNDED_RECTANGLE if rounded else MSO_SHAPE.RECTANGLE
    sp = slide.shapes.add_shape(sh_type, Inches(x), Inches(y), Inches(w), Inches(h))
    if rounded:
        try:
            sp.adjustments[0] = radius
        except Exception:
            pass
    if fill is None:
        sp.fill.background()
    else:
        sp.fill.solid()
        sp.fill.fore_color.rgb = fill
    if line is None:
        sp.line.fill.background()
    else:
        sp.line.color.rgb = line
        sp.line.width = Pt(lw)
    sp.shadow.inherit = False
    return sp


def txt(slide, x, y, w, h, text, size=14, bold=False, italic=False, color=INK,
        align=PP_ALIGN.LEFT, valign=MSO_ANCHOR.TOP, line_spacing=1.18):
    tb = slide.shapes.add_textbox(Inches(x), Inches(y), Inches(w), Inches(h))
    tf = tb.text_frame
    tf.word_wrap = True
    tf.vertical_anchor = valign
    tf.margin_left = Pt(2)
    tf.margin_right = Pt(2)
    tf.margin_top = Pt(1)
    tf.margin_bottom = Pt(1)
    p = tf.paragraphs[0]
    p.alignment = align
    p.line_spacing = line_spacing
    r = p.add_run()
    r.text = text
    r.font.name = FONT
    r.font.size = Pt(size)
    r.font.bold = bold
    r.font.italic = italic
    r.font.color.rgb = color
    return tb


def bullets(slide, x, y, w, h, items: list[tuple[str, str]], size=13, color=INK, bullet_color=BLUE, space=8):
    tb = slide.shapes.add_textbox(Inches(x), Inches(y), Inches(w), Inches(h))
    tf = tb.text_frame
    tf.word_wrap = True
    tf.margin_left = Pt(2)
    tf.margin_right = Pt(2)
    for i, (lead, body) in enumerate(items):
        p = tf.paragraphs[0] if i == 0 else tf.add_paragraph()
        p.space_after = Pt(space)
        p.line_spacing = 1.18
        r0 = p.add_run()
        r0.text = "• "
        r0.font.name = FONT
        r0.font.size = Pt(size)
        r0.font.bold = True
        r0.font.color.rgb = bullet_color
        if lead:
            r1 = p.add_run()
            r1.text = lead + " "
            r1.font.name = FONT
            r1.font.size = Pt(size)
            r1.font.bold = True
            r1.font.color.rgb = NAVY if bullet_color == BLUE else color
        r2 = p.add_run()
        r2.text = body
        r2.font.name = FONT
        r2.font.size = Pt(size)
        r2.font.color.rgb = color
    return tb


def add_table(slide, x, y, w, h, headers, rows, col_fracs=None, hdr_color=NAVY, fs=10.5, hdr_fs=11):
    nr, nc = len(rows) + 1, len(headers)
    shape = slide.shapes.add_table(nr, nc, Inches(x), Inches(y), Inches(w), Inches(h))
    tbl = shape.table
    if col_fracs:
        for i, f in enumerate(col_fracs):
            tbl.columns[i].width = Inches(w * f)
    for c, htxt in enumerate(headers):
        cell = tbl.cell(0, c)
        cell.fill.solid()
        cell.fill.fore_color.rgb = hdr_color
        cell.vertical_anchor = MSO_ANCHOR.MIDDLE
        cell.margin_left = Pt(6)
        cell.margin_right = Pt(5)
        cell.margin_top = Pt(3)
        cell.margin_bottom = Pt(3)
        p = cell.text_frame.paragraphs[0]
        p.alignment = PP_ALIGN.LEFT
        r = p.add_run()
        r.text = htxt
        r.font.name = FONT
        r.font.size = Pt(hdr_fs)
        r.font.bold = True
        r.font.color.rgb = WHITE
    for ri, row in enumerate(rows, 1):
        bg = WHITE if ri % 2 == 1 else SOFT_GRAY
        for ci, val in enumerate(row):
            cell = tbl.cell(ri, ci)
            cell.fill.solid()
            cell.fill.fore_color.rgb = bg
            cell.vertical_anchor = MSO_ANCHOR.MIDDLE
            cell.margin_left = Pt(6)
            cell.margin_right = Pt(5)
            cell.margin_top = Pt(2.5)
            cell.margin_bottom = Pt(2.5)
            p = cell.text_frame.paragraphs[0]
            p.alignment = PP_ALIGN.LEFT
            r = p.add_run()
            r.text = str(val)
            r.font.name = FONT
            r.font.size = Pt(fs)
            r.font.bold = (ci == 0)
            r.font.color.rgb = NAVY if ci == 0 else INK
    return shape


def fit_img(slide, name: str, x, y, max_w, max_h, border=True):
    p = ASSETS / f"{name}.png"
    with Image.open(p) as im:
        iw, ih = im.size
    ratio = min(max_w / iw, max_h / ih)
    fw, fh = iw * ratio, ih * ratio
    fx = x + (max_w - fw) / 2
    fy = y + (max_h - fh) / 2
    if border:
        rect(slide, fx - 0.05, fy - 0.05, fw + 0.1, fh + 0.1, fill=WHITE, line=BORDER_GRAY, lw=0.9, radius=0.02)
    slide.shapes.add_picture(str(p), Inches(fx), Inches(fy), width=Inches(fw), height=Inches(fh))
    return fx, fy, fw, fh


def header_footer(prs, num: int, title: str, subtitle: str):
    slide = prs.slides.add_slide(prs.slide_layouts[6])
    # White background
    bg = slide.background
    bg.fill.solid()
    bg.fill.fore_color.rgb = WHITE
    # Blue top banner
    rect(slide, 0, 0, 13.333, 1.05, fill=BLUE, rounded=False)
    # Red accent stripe
    rect(slide, 0, 1.05, 13.333, 0.065, fill=RED, rounded=False)
    # Title & subtitle
    txt(slide, 0.55, 0.14, 11.4, 0.52, title, size=24, bold=True, color=WHITE)
    txt(slide, 0.55, 0.64, 11.4, 0.34, subtitle, size=13, italic=True, color=RGBColor(0xE0, 0xF2, 0xFE))
    # DThU circular logo top-right
    slide.shapes.add_picture(str(make_circle_logo()), Inches(12.05), Inches(0.09), width=Inches(0.88), height=Inches(0.88))
    # Footer line & labels
    rect(slide, 0.55, 7.00, 12.23, 0.02, fill=BORDER_GRAY, rounded=False)
    txt(slide, 0.55, 7.06, 10.6, 0.32,
        "Trường Đại học Đồng Tháp  |  Khoa Công nghệ & Kỹ thuật  |  Hệ thống Quản lý Thực tập DThU  |  Nhóm 5 thành viên",
        size=10, color=MUTED)
    txt(slide, 11.75, 7.05, 1.05, 0.32, f"{num} / {TOTAL}", size=11, bold=True, color=NAVY, align=PP_ALIGN.RIGHT)
    return slide


def kpi_box(slide, x, y, w, h, val: str, label: str, sub: str, fill=NAVY):
    rect(slide, x, y, w, h, fill=fill, rounded=True, radius=0.08)
    txt(slide, x + 0.12, y + 0.16, w - 0.24, 0.52, val, size=26, bold=True, color=WHITE, align=PP_ALIGN.CENTER)
    txt(slide, x + 0.12, y + 0.68, w - 0.24, 0.30, label, size=12.5, bold=True, color=RGBColor(0xE0, 0xF2, 0xFE), align=PP_ALIGN.CENTER)
    if sub:
        txt(slide, x + 0.12, y + 0.96, w - 0.24, 0.28, sub, size=10, color=RGBColor(0xCB, 0xD5, 0xE1), align=PP_ALIGN.CENTER)


def build_deck():
    prs = Presentation()
    prs.slide_width = SW
    prs.slide_height = SH
    logo_c = make_circle_logo()

    # ================================================================
    # SLIDE 1 — COVER (exact DThU split blue / red / navy style)
    # ================================================================
    s = prs.slides.add_slide(prs.slide_layouts[6])
    rect(s, 0, 0, 8.55, 7.5, fill=BLUE, rounded=False)
    rect(s, 8.55, 0, 0.10, 7.5, fill=RED, rounded=False)
    rect(s, 8.65, 0, 4.683, 7.5, fill=NAVY_DARK, rounded=False)
    s.shapes.add_picture(str(logo_c), Inches(0.62), Inches(0.58), width=Inches(1.22), height=Inches(1.22))
    txt(s, 2.04, 0.78, 6.1, 0.45, "TRƯỜNG ĐẠI HỌC ĐỒNG THÁP", size=19, bold=True, color=WHITE)
    txt(s, 2.04, 1.24, 6.1, 0.38, "KHOA CÔNG NGHỆ VÀ KỸ THUẬT", size=15, bold=True, color=RGBColor(0xDB, 0xEA, 0xFE))
    # Pill tag
    rect(s, 0.62, 2.15, 5.25, 0.48, fill=WHITE, rounded=True, radius=0.18)
    txt(s, 0.76, 2.20, 5.0, 0.38, "QUẢN LÝ DỰ ÁN  •  CÔNG NGHỆ WEB  •  2026–2027", size=11.5, bold=True, color=NAVY, align=PP_ALIGN.CENTER, valign=MSO_ANCHOR.MIDDLE)
    # Main title
    txt(s, 0.62, 2.92, 7.45, 2.1,
        "Hệ thống Web & Mobile\nQuản lý và Đăng ký\nThực tập Sinh viên (DThU)",
        size=34, bold=True, color=WHITE, line_spacing=1.18)
    rect(s, 0.62, 5.18, 7.3, 0.03, fill=RGBColor(0x93, 0xC5, 0xFD), rounded=False)
    txt(s, 0.62, 5.38, 7.5, 0.4, "Nhóm thực hiện (5 TV): Bùi Dĩ (NT) • P.V. Tú • P.M. Chiến • N.P. Long • Nam", size=13, bold=True, color=WHITE)
    txt(s, 0.62, 5.82, 7.5, 0.35, "Live Demo: dthu-internship.netlify.app   |   GitHub: buidi2004/web-technology-and-project-management", size=10.5, color=RGBColor(0xDB, 0xEA, 0xFE))
    txt(s, 0.62, 6.32, 7.5, 0.35, "Đồng Tháp, tháng 01/2027  •  Học phần Quản lý Dự án & Công nghệ Web", size=12, italic=True, color=RGBColor(0xE0, 0xF2, 0xFE))
    # Right preview card
    rect(s, 9.05, 0.95, 3.88, 5.6, fill=WHITE, rounded=True, radius=0.06)
    txt(s, 9.25, 1.18, 3.48, 0.42, "Kiến trúc Live Production", size=13.5, bold=True, color=NAVY, align=PP_ALIGN.CENTER)
    fit_img(s, "deploy", 9.20, 1.72, 3.58, 2.8, border=False)
    kpi_strip = [("298", "Users Live"), ("149", "API Routes"), ("22", "CI/CD Jobs"), ("15", "BC On-chain")]
    for i, (kv, kl) in enumerate(kpi_strip):
        kx = 9.22 + (i % 2) * 1.82
        ky = 4.66 + (i // 2) * 0.85
        rect(s, kx, ky, 1.70, 0.72, fill=SOFT_BLUE, line=BORDER_BLUE, lw=0.8, radius=0.12)
        txt(s, kx, ky + 0.06, 1.70, 0.36, kv, size=17, bold=True, color=NAVY, align=PP_ALIGN.CENTER)
        txt(s, kx, ky + 0.41, 1.70, 0.25, kl, size=9.5, color=MUTED, align=PP_ALIGN.CENTER)

    # ================================================================
    # SLIDE 2 — Problem vs Solution (sample Slide 2 style)
    # ================================================================
    s = header_footer(prs, 2, "Vì sao cần số hóa toàn trình thực tập tại DThU?", "Bài toán quản lý phân mảnh và giải pháp tích hợp Web + Mobile + AI + Blockchain")
    rect(s, 0.55, 1.48, 5.75, 5.15, fill=SOFT_RED, line=BORDER_RED, lw=1.6, radius=0.05)
    rect(s, 0.88, 1.82, 0.62, 0.62, fill=RED, radius=0.15)
    txt(s, 0.88, 1.86, 0.62, 0.54, "!", size=26, bold=True, color=WHITE, align=PP_ALIGN.CENTER, valign=MSO_ANCHOR.MIDDLE)
    txt(s, 1.65, 1.92, 4.3, 0.45, "Thách thức của quy trình cũ", size=19, bold=True, color=RGBColor(0x99, 0x1B, 0x1B))
    bullets(s, 0.88, 2.70, 5.1, 3.6, [
        ("Dữ liệu phân mảnh:", "Đăng ký qua giấy, Google Form, Excel rời rạc gây trùng lặp & mất nhiều giờ đối chiếu."),
        ("Sai sót điều kiện:", "Khó kiểm soát tự động ngưỡng 70 TC (TTCS), 110 TC + đạt TTCS (TTTN) và định mức GV."),
        ("Thiếu chống giả mạo:", "Chứng nhận giấy/PDF thường không có cơ chế xác minh tức thời cho bên tuyển dụng."),
        ("Quá tải hỏi đáp:", "Giáo vụ lặp lại câu trả lời về hạn nộp, đổi nơi thực tập và công thức điểm Rubric."),
    ], size=14, bullet_color=RED, space=13)
    # Arrow center
    arr = s.shapes.add_shape(MSO_SHAPE.RIGHT_ARROW, Inches(6.43), Inches(3.75), Inches(0.47), Inches(0.55))
    arr.fill.solid(); arr.fill.fore_color.rgb = BLUE; arr.line.fill.background()
    rect(s, 7.03, 1.48, 5.75, 5.15, fill=SOFT_BLUE, line=BORDER_BLUE, lw=1.6, radius=0.05)
    rect(s, 7.36, 1.82, 0.62, 0.62, fill=BLUE, radius=0.15)
    txt(s, 7.36, 1.86, 0.62, 0.54, "✓", size=24, bold=True, color=WHITE, align=PP_ALIGN.CENTER, valign=MSO_ANCHOR.MIDDLE)
    txt(s, 8.13, 1.92, 4.4, 0.45, "Giải pháp số hóa đề xuất", size=19, bold=True, color=NAVY)
    bullets(s, 7.36, 2.70, 5.1, 3.6, [
        ("Web + Mobile tập trung:", "React 19, Expo SDK 58 & .NET 10 (149 API, 29 bảng SQL Server 2022)."),
        ("AI RAG & OCR đúng vai trò:", "Gemini 3.5 Flash-Lite chỉ cho Chatbot (Qdrant 105 vector); Modal GPU chỉ cho OCR."),
        ("Blockchain không lưu PII:", "Hardhat EVM 31337 thật (15 bản ghi on-chain), xác minh QR / file SHA-256."),
        ("CI/CD tự động 22 job:", "Bảo vệ nhánh main bằng 4 check bắt buộc, tự deploy VPS & Netlify HTTPS."),
    ], size=14, bullet_color=BLUE, space=13)

    # ================================================================
    # SLIDE 3 — Scope & 4 Pillars (sample Slide 3 style)
    # ================================================================
    s = header_footer(prs, 3, "Mục tiêu, phạm vi và bối cảnh triển khai", "Chuẩn hóa theo đặc tả BA v1.6 (02/01/2027) cho quy mô một Khoa tại ĐH Đồng Tháp")
    rect(s, 0.55, 1.48, 4.25, 5.15, fill=NAVY, radius=0.05)
    txt(s, 0.88, 1.82, 3.6, 0.32, "PHẠM VI DỰ ÁN", size=11, bold=True, color=RGBColor(0x93, 0xC5, 0xFD))
    txt(s, 0.88, 2.22, 3.6, 1.35, "Hệ thống Quản lý\nThực tập DThU\n(TTCS & TTTN)", size=24, bold=True, color=WHITE, line_spacing=1.18)
    rect(s, 0.88, 3.72, 3.5, 0.025, fill=BORDER_BLUE, rounded=False)
    bullets(s, 0.88, 3.95, 3.6, 2.45, [
        ("", "5 nhóm tác nhân: SV, GV, NTD, Giáo vụ & Khách."),
        ("", "8 giai đoạn khép kín từ Mở đợt → Cấp chứng nhận."),
        ("", "28 quy tắc nghiệp vụ (BR-01..BR-28)."),
        ("", "Ngoài phạm vi GĐ1: trả lương, đồng bộ ĐT, ký HĐ điện tử."),
    ], size=12.5, color=WHITE, bullet_color=RGBColor(0x93, 0xC5, 0xFD), space=10)
    pillars = [
        (5.15, 1.48, "1", GREEN, "Quy trình lõi & Tuyển dụng", "Auth JWT, PeriodConfig, sàn tin, Offer 72h, nhật ký 80%, đổi/hủy 2 cấp BR-13 & Rubric 4 vai trò."),
        (9.10, 1.48, "2", BLUE, "Hybrid RAG Chatbot (AI)", "Qdrant v1.13.4 HNSW (105 vector) + BM25 + RRF + Gemini 3.5 Flash-Lite, lọc RBAC 5 vai trò."),
        (5.15, 4.18, "3", AMBER, "OCR GPU & Blockchain thật", "Modal GPU Qwen3.5-4B (zero-retention) & Hardhat EVM 31337 (BLOCKCHAIN_SIM=false, 15 rec)."),
        (9.10, 4.18, "4", PURPLE, "Chất lượng & CI/CD 22 job", "234/234 xUnit, 78/78 E2E, 14/14 SEC, tải 5.000 req (P95 356,92 ms), live VPS + Netlify."),
    ]
    for px, py, num, col, ptitle, pdesc in pillars:
        rect(s, px, py, 3.68, 2.45, fill=WHITE, line=BORDER_GRAY, lw=1.2, radius=0.06)
        c = s.shapes.add_shape(MSO_SHAPE.OVAL, Inches(px + 0.25), Inches(py + 0.28), Inches(0.62), Inches(0.62))
        c.fill.solid(); c.fill.fore_color.rgb = col; c.line.fill.background()
        txt(s, px + 0.25, py + 0.30, 0.62, 0.58, num, size=20, bold=True, color=WHITE, align=PP_ALIGN.CENTER, valign=MSO_ANCHOR.MIDDLE)
        txt(s, px + 1.02, py + 0.28, 2.45, 0.62, ptitle, size=14.5, bold=True, color=NAVY, valign=MSO_ANCHOR.MIDDLE)
        txt(s, px + 0.26, py + 1.12, 3.16, 1.10, pdesc, size=12, color=INK, line_spacing=1.28)

    # ================================================================
    # SLIDE 4 — KPI Framework & Quantitative Targets (KPI-01..KPI-06)
    # ================================================================
    s = header_footer(prs, 4, "Hệ thống chỉ tiêu KPI & kết quả thực đo", "Đo lường xuyên suốt từ nghiệp vụ, kiểm thử, hiệu năng đến vận hành live production")
    kpi_box(s, 0.55, 1.44, 2.9, 1.32, "8 / 8 GĐ", "Bao phủ quy trình", "149 API · 29 bảng SQL Server", NAVY)
    kpi_box(s, 3.66, 1.44, 2.9, 1.32, "234 / 234", "Unit Test Release", "34 Hardhat · 6 Py · 78 E2E", BLUE)
    kpi_box(s, 6.77, 1.44, 2.9, 1.32, "356,9 ms", "Độ trễ P95 (100 CCU)", "Đạt SLA < 500 ms · 0 lỗi 5xx", GREEN)
    kpi_box(s, 9.88, 1.44, 2.9, 1.32, "12 / 12", "Xác minh Blockchain", "Valid gốc · Mismatch khi sửa", PURPLE)
    add_table(s, 0.55, 3.04, 12.23, 3.65,
        ["Mã KPI", "Mục tiêu quản trị", "Thước đo định lượng", "Kết quả thực tế"],
        [
            ["KPI-01", "Bao phủ quy trình đầu–cuối", "Số giai đoạn số hóa / 8 giai đoạn chuẩn BA v1.6", "8/8 hoàn tất (149 API, 29 bảng)"],
            ["KPI-02", "Chất lượng mã nguồn & kiểm thử", "Tỷ lệ PASS xUnit, Hardhat, Python Worker & E2E", "234/234 · 34/34 · 6/6 · 78/78"],
            ["KPI-03", "Hiệu năng & chịu tải cao điểm", "P95 < 500 ms, 0 lỗi 5xx ở 5.000 request / 100 CCU", "P95 356,92 ms · RPS 717,4 (+14,4%)"],
            ["KPI-04", "Chứng nhận số chống sửa đổi", "Không PII on-chain, 100% file gốc Valid / sửa Mismatch", "15 bản ghi EVM 31337 · 12/12 đạt"],
            ["KPI-05", "Trợ lý ảo RAG trích dẫn chuẩn", "Benchmark 20 kịch bản đạt 100%, không rò rỉ RBAC", "20/20 Bench · 30/30 Live · 105 vec"],
            ["KPI-06", "OCR giấy tờ zero-mock", "0 class mock trong src/, 0 PII trong log, cache SHA-256", "5 job Modal GPU thật · 11,7 s avg"],
        ],
        col_fracs=[0.10, 0.27, 0.36, 0.27], fs=11, hdr_fs=11.5)

    # ================================================================
    # SLIDE 5 — Use Cases & Actors
    # ================================================================
    s = header_footer(prs, 5, "5 nhóm tác nhân và bối cảnh hệ thống", "Tương tác giữa Web/Mobile, .NET 10 API và 5 dịch vụ tích hợp bên ngoài")
    fit_img(s, "usecase", 0.55, 1.45, 7.65, 5.25)
    rect(s, 8.48, 1.45, 4.30, 5.25, fill=SOFT_BLUE, line=BORDER_BLUE, lw=1.2, radius=0.05)
    txt(s, 8.75, 1.72, 3.76, 0.42, "Phân quyền truy cập (RBAC)", size=16, bold=True, color=NAVY)
    bullets(s, 8.75, 2.26, 3.76, 4.2, [
        ("Sinh viên:", "Đủ tín chỉ mới đăng ký; chỉ đọc/sửa hồ sơ của mình; ẩn điểm trước công bố (BR-16)."),
        ("Giảng viên:", "Chỉ thấy SV được phân công hướng dẫn / phản biện; khóa phiếu sau nộp."),
        ("Nhà tuyển dụng:", "Cách ly tuyệt đối theo CompanyId; chống đọc/sửa chéo DN (IDOR)."),
        ("Giáo vụ (Admin):", "Quản trị đợt, duyệt DN/tin, công bố điểm, cấp BC, quản trị RAG & OCR."),
        ("Khách:", "Xem cổng thông tin, tin mở, hỏi Chatbot công khai & xác minh QR."),
        ("Context ngoài:", "SQL Server · Qdrant · Gemini (Chat) · Modal GPU (OCR) · Hardhat 31337."),
    ], size=12, space=9)

    # ================================================================
    # SLIDE 6 — TTCS vs TTTN & 8 stages
    # ================================================================
    s = header_footer(prs, 6, "So sánh nghiệp vụ TTCS – TTTN và 8 giai đoạn", "Cấu hình động qua PeriodConfig JSON — bảo toàn dữ liệu các đợt cũ đã khóa điểm")
    add_table(s, 0.55, 1.42, 12.23, 3.60,
        ["Tiêu chí cấu hình", "Thực tập công sở (TTCS)", "Thực tập tốt nghiệp (TTTN)", "Quy tắc BR"],
        [
            ["Tín chỉ tối thiểu", "≥ 70 tín chỉ", "≥ 110 tín chỉ (+ bắt buộc đạt TTCS)", "BR-01"],
            ["Đề cương (Proposal)", "Không bắt buộc", "Bắt buộc nộp & duyệt trước báo cáo", "BR-11, BR-12"],
            ["Công thức điểm tổng kết", "40% DN + 20% QT GVHD + 40% BC GVHD", "30% DN + 30% BC GVHD + 40% GVPB", "BR-27 (half-up)"],
            ["Điểm đạt / Điểm liệt", "≥ 5,0 · Không thành phần nào = 0", "≥ 5,0 · Không thành phần nào = 0", "BR-14"],
            ["Định mức GVHD / GVPB", "Tối đa 15 SV / GVHD", "15 SV / GVHD · 15 SV / GVPB (khác)", "BR-09, BR-10"],
            ["Nhật ký & Offer", "≥ 80% tuần · 5 đơn · Offer 72h", "≥ 80% tuần · 5 đơn · Offer 72h", "BR-05, 08, 23"],
        ],
        col_fracs=[0.23, 0.29, 0.32, 0.16], fs=11.5, hdr_fs=12)
    stages = ["1. Mở đợt", "2. Duyệt DN/Tin", "3. Ứng tuyển", "4. Phân công", "5. Theo dõi", "6. Chấm Rubric", "7. Công bố", "8. Blockchain"]
    for i, st in enumerate(stages):
        sx = 0.55 + i * 1.545
        col = NAVY if i % 2 == 0 else BLUE
        rect(s, sx, 5.45, 1.44, 0.85, fill=col, radius=0.14)
        txt(s, sx + 0.04, 5.55, 1.36, 0.65, st, size=11, bold=True, color=WHITE, align=PP_ALIGN.CENTER, valign=MSO_ANCHOR.MIDDLE)
    txt(s, 0.55, 6.45, 12.23, 0.35, "Chuỗi 8 giai đoạn nghiệp vụ liên thông khép kín qua 5 phân hệ (TV2 → TV3 → TV4 → TV1 → TV5 → TV1 Blockchain)", size=11, italic=True, color=MUTED, align=PP_ALIGN.CENTER)

    # ================================================================
    # SLIDE 7 — Internship Lifecycle & Core BRs
    # ================================================================
    s = header_footer(prs, 7, "Vòng đời hồ sơ thực tập và quy tắc BR trọng yếu", "3 nguồn tiếp nhận (SystemOffer, SelfFound, FacultyAssigned) hội tụ trên bảng Internships")
    fit_img(s, "lifecycle", 0.55, 1.38, 12.23, 2.75)
    rules = [
        (0.55, "BR-13 · Đổi / hủy 2 cấp", "SV gửi PayloadJson → GVHD duyệt cấp 1 → Giáo vụ duyệt cấp 2, bảo toàn nhật ký cũ.", SOFT_BLUE, BORDER_BLUE),
        (3.66, "BR-22 · Hoàn chỉ tiêu", "Hủy / từ chối hồ sơ SystemOffer tự giảm AcceptedCount và mở lại tin còn hạn.", SOFT_AMBER, BORDER_AMBER),
        (6.77, "BR-15, 17 & 19 · Điểm/BC", "BR-15 khóa/mở khóa có lý do; BR-17 đủ điều kiện mới cấp; BR-19 tự thu hồi bản cũ.", SOFT_RED, BORDER_RED),
        (9.88, "BR-23 & BR-24 · Nhật ký", "BR-23 ≥ 80% tuần (làm tròn lên); BR-24 cảnh báo chậm ≥ 2 tuần; BR-14/27/28 Rubric.", SOFT_GREEN, BORDER_GREEN),
    ]
    for rx, rt, rd, rf, rb in rules:
        rect(s, rx, 4.42, 2.90, 2.15, fill=rf, line=rb, lw=1.3, radius=0.06)
        txt(s, rx + 0.18, 4.62, 2.54, 0.52, rt, size=13, bold=True, color=NAVY)
        txt(s, rx + 0.18, 5.22, 2.54, 1.15, rd, size=11.5, color=INK, line_spacing=1.28)

    # ================================================================
    # SLIDE 8 — WBS 5 Members
    # ================================================================
    s = header_footer(prs, 8, "Cấu trúc phân rã công việc (WBS) — 5 thành viên", "Phạm vi công việc khớp 100% mã nguồn đã tích hợp trên nhánh develop & main")
    fit_img(s, "wbs", 0.55, 1.42, 12.23, 4.25)
    rect(s, 0.55, 5.88, 12.23, 0.85, fill=SOFT_AMBER, line=BORDER_AMBER, lw=1.2, radius=0.08)
    txt(s, 0.80, 5.99, 11.73, 0.65,
        "Ghi chú điều phối thực tế TV3 ↔ TV4: Phạm Minh Chiến (nhánh tv4-Chiến) bàn giao trọn vẹn phạm vi BA-TV3 (Doanh nghiệp, tuyển dụng, Offer 72h, PR #2); "
        "Nguyễn Phi Long (nhánh Long-Thv3) bàn giao trọn vẹn BA-TV4 (Portal, FileService, AuditLogs, Mobile Expo) và bổ sung bản vá Offer terms / CV guard cho TV3.",
        size=11.5, color=INK, valign=MSO_ANCHOR.MIDDLE)

    # ================================================================
    # SLIDE 9 — 5 Member Profiles
    # ================================================================
    s = header_footer(prs, 9, "Hồ sơ bàn giao chi tiết của cả 5 thành viên", "Mỗi thành viên đều có tài liệu BA, báo cáo nghiệm thu, nhánh Git và kiểm thử độc lập")
    mcards = [
        ("TV1", "Bùi Dĩ (NT)", "develop, main · 50 commit", "InternshipService, TrackingService, BlockchainService, RagChatService, OCR Modal GPU, CI 22 job", "234/234 xUnit · Live VPS", BLUE),
        ("TV2", "Phạm Văn Tú", "TV2, BA_TV2_Tu_md · 5 commit", "AuthService, AccountService, PeriodService (JWT, SessionRevision, SMTP 20p, BR-01)", "E2E 8/8 · Mailpit PASS", GREEN),
        ("TV3", "Phạm Minh Chiến", "tv4-Chiến (PR #2) · 9 commit", "CompanyService, JobPostService, ApplicationService (BA-TV3, Offer 72h, RowVersion)", "133/133 xUnit · PW PASS", AMBER),
        ("TV4", "Nguyễn Phi Long", "Long-Thv3 · 4 commit (+ cherry)", "FileService (8 loại), PortalService, AuditLogs, Mobile Expo (BA-TV4) + vá TV3", "41/41 E2E · 0 ảnh thiếu", PURPLE),
        ("TV5", "Nam", "Nam-Thv5 · 2 commit (merged)", "EvaluationService, NotificationService, DashboardService (BR-14/15/19/27, 500 CCU)", "E2E 15/15 · 5/5 chéo", RED),
    ]
    for i, (code, name, git, scope, res, col) in enumerate(mcards):
        cy = 1.38 + i * 1.07
        rect(s, 0.55, cy, 12.23, 0.93, fill=WHITE, line=BORDER_GRAY, lw=1.0, radius=0.06)
        rect(s, 0.55, cy, 0.14, 0.93, fill=col, rounded=False)
        rect(s, 0.86, cy + 0.22, 0.78, 0.49, fill=col, radius=0.16)
        txt(s, 0.86, cy + 0.24, 0.78, 0.45, code, size=14, bold=True, color=WHITE, align=PP_ALIGN.CENTER, valign=MSO_ANCHOR.MIDDLE)
        txt(s, 1.82, cy + 0.12, 2.35, 0.36, name, size=14, bold=True, color=NAVY)
        txt(s, 1.82, cy + 0.48, 2.65, 0.32, git, size=9.5, italic=True, color=MUTED)
        txt(s, 4.55, cy + 0.16, 5.55, 0.62, scope, size=11.2, color=INK, valign=MSO_ANCHOR.MIDDLE)
        rect(s, 10.25, cy + 0.20, 2.32, 0.52, fill=SOFT_GRAY, line=col, lw=1.0, radius=0.12)
        txt(s, 10.30, cy + 0.22, 2.22, 0.48, res, size=10, bold=True, color=NAVY, align=PP_ALIGN.CENTER, valign=MSO_ANCHOR.MIDDLE)

    # ================================================================
    # SLIDE 10 — RACI Matrix
    # ================================================================
    s = header_footer(prs, 10, "Ma trận phân trách nhiệm RACI giữa 5 thành viên", "R: Thực hiện · A: Phê duyệt cuối · C: Tham vấn · I: Thông báo")
    add_table(s, 0.55, 1.45, 12.23, 5.10,
        ["Gói công việc / Phân hệ", "TV1\nBùi Dĩ", "TV2\nP.V. Tú", "TV3\nP.M. Chiến", "TV4\nN.P. Long", "TV5\nNam"],
        [
            ["1. Kiến trúc tổng thể, BA v1.6 & điều phối Git/CI", "A / R", "C", "C", "C", "C"],
            ["2. Auth JWT, Reset SMTP, Tài khoản & PeriodConfig", "A", "R", "C", "I", "C"],
            ["3. Doanh nghiệp, GPKD, Tin tuyển dụng & Offer 72h", "A", "I", "R", "C (TV3)", "I"],
            ["4. Portal DThU, FileService 8 loại, Form, AuditLogs", "A", "I", "C", "R", "I"],
            ["5. Mobile Expo SDK 58 & CI mobile-check", "A", "I", "I", "R", "I"],
            ["6. Đăng ký, Nhật ký, Báo cáo, Đổi/Hủy BR-13", "A / R", "C", "C", "C", "C"],
            ["7. Rubric 4 vai trò, Chốt/Mở khóa BR-14/15/19", "A", "C", "I", "I", "R"],
            ["8. Thông báo, Gmail SMTP Outbox & Dashboard", "A", "I", "I", "I", "R"],
            ["9. Blockchain 31337, RAG Qdrant+Gemini & OCR GPU", "A / R", "I", "C (GPKD)", "C (File)", "C (BR-19)"],
            ["10. CI/CD 22 job, Security 14/14, Load 5k & VPS", "A / R", "I", "I", "I", "R (500 CCU)"],
        ],
        col_fracs=[0.45, 0.11, 0.11, 0.11, 0.11, 0.11], fs=11, hdr_fs=11.5)

    # ================================================================
    # SLIDE 11 — 16-week Gantt & Critical Path
    # ================================================================
    s = header_footer(prs, 11, "Kế hoạch tiến độ 16 tuần & mốc Git thực tế", "Nén gọn khâu tích hợp nhờ làm song song theo nhánh và tự động kiểm thử CI/CD")
    fit_img(s, "gantt", 0.55, 1.32, 12.23, 3.60)
    ms = [
        ("12/11/2026", "Khởi tạo & dthu-ui", "26eeb8a · 6ce72fa", NAVY),
        ("15–18/12/2026", "Hoàn thiện TV1–TV5", "PR #2 · TV2/TV5 merge", GREEN),
        ("25–26/12/2026", "Tích hợp & Load 5k", "38bcca6 · P95 357 ms", AMBER),
        ("31/12–02/01", "Live VPS + OCR + BC", "PR #3–#11 · f051d0e", RED),
    ]
    for i, (dt, tt, sub, col) in enumerate(ms):
        mx = 0.55 + i * 3.10
        rect(s, mx, 5.10, 2.93, 1.05, fill=SOFT_GRAY, line=col, lw=1.3, radius=0.08)
        txt(s, mx + 0.15, 5.18, 2.63, 0.28, dt, size=10.5, bold=True, color=col)
        txt(s, mx + 0.15, 5.46, 2.63, 0.30, tt, size=12.5, bold=True, color=NAVY)
        txt(s, mx + 0.15, 5.76, 2.63, 0.26, sub, size=9.2, color=MUTED)
    rect(s, 0.55, 6.28, 12.23, 0.56, fill=SOFT_BLUE, line=BORDER_BLUE, lw=0.9, radius=0.12)
    txt(s, 0.72, 6.33, 11.89, 0.46, "Đường găng (Critical Path): TV2 (Auth/Period) → TV3 (Offer BR-08) → TV1 (Log 80%/Report) → TV5 (Điểm BR-15/19) → TV1 (Hardhat 31337)  •  Khung EVM* [Giả định]: SPI=EV/PV, CPI=EV/AC", size=9.7, bold=True, color=NAVY, align=PP_ALIGN.CENTER, valign=MSO_ANCHOR.MIDDLE)

    # ================================================================
    # SLIDE 12 — Cost & Resource Estimate
    # ================================================================
    s = header_footer(prs, 12, "Dự toán nhân công & chi phí vận hành thực tế", "Tách bạch rõ giờ công minh họa [Giả định] với chi phí tiền mặt thực tế [Thực đo]")
    kpi_box(s, 0.55, 1.48, 3.85, 1.40, "100.000 đ/tháng", "Chi phí tiền mặt thực tế", "VPS ZCloudViet 2 vCPU · 4 GB RAM · 30 GB SSD", NAVY)
    kpi_box(s, 4.74, 1.48, 3.85, 1.40, "0 đ / tháng", "CI/CD + Netlify + EVM", "GitHub public · Netlify Free · Hardhat 31337", GREEN)
    kpi_box(s, 8.93, 1.48, 3.85, 1.40, "32.000.000 đ*", "Nhân công [Giả định]", "5 TV × 8h/tuần × 16 tuần × 50k/h (chưa chi)", AMBER)
    add_table(s, 0.55, 3.18, 12.23, 3.30,
        ["Hạng mục hạ tầng", "Loại", "Cấu hình / Gói sử dụng", "Chi phí thực"],
        [
            ["VPS ZCloudViet (Cloud Basic)", "Thực tế", "IP 180.93.154.231 · 2 vCPU · 3,8 GiB RAM khả dụng", "100.000 đ/tháng"],
            ["Frontend Netlify CDN", "Thực tế", "Gói Free · HTTPS · proxy /api/* (timeout 26 s)", "0 đ"],
            ["GitHub Actions + GHCR", "Thực tế", "Repo public → 22 job DAG & lưu image miễn phí", "0 đ"],
            ["Modal.com GPU OCR", "Thực tế", "Starter $30 credit/tháng · min_containers=0 · 60 s", "0 đ (trừ credit)"],
            ["Gemini 3.5 Flash-Lite", "Thực tế", "Chỉ dùng cho RAG Chatbot trong hạn mức học tập", "0 đ"],
            ["Hardhat EVM (31337)", "Thực tế", "Container nội bộ VPS · 10.000 ETH test trọn đời", "0 đ"],
        ],
        col_fracs=[0.28, 0.12, 0.43, 0.17], fs=11, hdr_fs=11.5)
    rect(s, 0.55, 6.53, 12.23, 0.38, fill=SOFT_GREEN, line=BORDER_GREEN, lw=0.9, radius=0.14)
    txt(s, 0.72, 6.57, 11.89, 0.30, "Kế hoạch truyền thông nhóm: Stand-up hàng tuần (15–20p)  •  Sync API/Schema trước mỗi PR lớn  •  CI Pipeline Report tự động  •  Họp GVHD (T2, T7, T12, T16)", size=9.6, bold=True, color=RGBColor(0x16, 0x65, 0x34), align=PP_ALIGN.CENTER, valign=MSO_ANCHOR.MIDDLE)

    # ================================================================
    # SLIDE 13 — Git Strategy & Branch Protection
    # ================================================================
    s = header_footer(prs, 13, "Chiến lược Git, phân nhánh và bảo vệ nhánh main", "Git Flow rút gọn tích hợp tự động hóa merge, mở PR và đồng bộ hai chiều")
    fit_img(s, "gitflow", 0.55, 1.40, 12.23, 3.65)
    cards = [
        ("Bảo vệ nhánh main", "Bắt buộc PR + strict: true + 4 check xanh: Backend, Frontend, Hardhat, Docs Integrity.", BLUE),
        ("Conventional Commits", "Tiền tố feat / fix / perf / test / ci / chore / docs giúp truy vết & tạo ghi chú nhanh.", GREEN),
        ("Đồng bộ tự động 2 chiều", "STAGE 6A/6B mở PR develop→main; STAGE 9 tự back-sync main→develop sau smoke verify.", PURPLE),
    ]
    for i, (ct, cd, col) in enumerate(cards):
        cx = 0.55 + i * 4.18
        rect(s, cx, 5.30, 3.88, 1.38, fill=SOFT_GRAY, line=col, lw=1.4, radius=0.08)
        txt(s, cx + 0.18, 5.46, 3.52, 0.35, ct, size=13.5, bold=True, color=col)
        txt(s, cx + 0.18, 5.84, 3.52, 0.72, cd, size=11, color=INK, line_spacing=1.22)

    # ================================================================
    # SLIDE 14 — Git Commit Stats & 11 PRs
    # ================================================================
    s = header_footer(prs, 14, "Thống kê Commit 5 thành viên & 11 Pull Request", "70 commit non-merge (64 trên develop + 6 nhánh remote), 16 merge, 11 PR (#1–#11)")
    fit_img(s, "authors", 0.55, 1.42, 7.05, 3.25)
    rect(s, 0.55, 4.92, 7.05, 1.65, fill=SOFT_AMBER, line=BORDER_AMBER, lw=1.3, radius=0.06)
    txt(s, 0.80, 5.10, 6.55, 0.35, "Bài học quản trị từ PR #8 (đã đóng & revert)", size=13, bold=True, color=RGBColor(0x92, 0x40, 0x0E))
    txt(s, 0.80, 5.50, 6.55, 0.90,
        "Nhóm từng thử nghiệm Hybrid OCR (Gemini Vision + Modal fallback) ở PR #8. Qua rà soát quyền riêng tư & chi phí, "
        "đã đóng PR #8 và revert commit d2bcda1 (7150498) để giữ nguyên tắc bất biến: Gemini chỉ cho RAG Chatbot, Modal GPU chỉ cho OCR.",
        size=11.2, color=INK, line_spacing=1.25)
    add_table(s, 7.82, 1.42, 4.96, 5.15,
        ["PR", "Luồng", "Trạng thái"],
        [
            ["#1", "feat/tv3-chien → dev", "closed"],
            ["#2", "tv4-Chiến → develop", "merged (17/12)"],
            ["#3", "develop → main", "merged (31/12)"],
            ["#4", "develop → main (Netlify)", "merged (31/12)"],
            ["#5", "develop → main (.env)", "merged (31/12)"],
            ["#6", "develop → main (Light)", "merged (31/12)"],
            ["#7", "develop → main (OCR P1)", "merged (31/12)"],
            ["#8", "develop → main (Hybrid)", "closed (revert)"],
            ["#9", "develop → main (Modal)", "merged (01/01)"],
            ["#10", "auto-sync (5e8306c)", "merged (bot)"],
            ["#11", "auto-sync (0780b28)", "merged (bot)"],
        ],
        col_fracs=[0.14, 0.56, 0.30], fs=10.2, hdr_fs=11)

    # ================================================================
    # SLIDE 15 — CI/CD 11-Stage / 22-Job DAG Overview
    # ================================================================
    s = header_footer(prs, 15, "Đường ống CI/CD 11 tầng / 22 job (GitHub Actions)", "Phát triển từ workflow 2 nhánh (16/12) thành DAG tự động hóa toàn diện (.github/workflows/ci.yml)")
    fit_img(s, "cicd", 0.55, 1.38, 12.23, 4.45)
    strip = [("STAGE 0–1", "Scope + 6 nhánh build", BLUE), ("STAGE 2–3", "Unit/Sec/Docker + 3 E2E", GREEN), ("STAGE 4–5", "Backend & CI Gate", NAVY), ("STAGE 6–10", "Auto PR · Deploy · Smoke", RED)]
    for i, (st, ds, col) in enumerate(strip):
        sx = 0.55 + i * 3.10
        rect(s, sx, 6.02, 2.93, 0.78, fill=col, radius=0.14)
        txt(s, sx + 0.12, 6.10, 2.69, 0.30, st, size=12, bold=True, color=WHITE, align=PP_ALIGN.CENTER)
        txt(s, sx + 0.12, 6.42, 2.69, 0.28, ds, size=10, color=RGBColor(0xE0, 0xF2, 0xFE), align=PP_ALIGN.CENTER)

    # ================================================================
    # SLIDE 16 — CI/CD Controls & Real Fixes
    # ================================================================
    s = header_footer(prs, 16, "Cổng kiểm soát chất lượng CI/CD & sự cố đã xử lý", "Tự động chặn lỗi bảo mật, mock trong src/, lỗi TypeScript và sai thứ tự E2E")
    cols3 = [
        ("Quét Bảo mật & Zero-Mock (2C)", SOFT_RED, BORDER_RED, ["Chặn secret / private key hardcode.", "Xác nhận appsettings không chứa PrivateKey.", "Đảm bảo 0 class Mock trong backend/src/."]),
        ("Ma trận E2E 3 nhánh (3A–3C)", SOFT_BLUE, BORDER_BLUE, ["3A: Tuyển dụng TV3 (SQL Server).", "3B: Lõi TV2/TV4/TV5 + full TV1..5.", "3C: Bảo mật SEC-01..14 độc lập."]),
        ("Phát hành & Back-sync (6–10)", SOFT_GREEN, BORDER_GREEN, ["6A/6B: Auto-merge & mở PR develop→main.", "7–8: Pull GHCR lên VPS & smoke /health.", "9–10: Back-sync main→dev & xuất report."]),
    ]
    for i, (ct, cf, cb, items) in enumerate(cols3):
        cx = 0.55 + i * 4.18
        rect(s, cx, 1.44, 3.88, 2.40, fill=cf, line=cb, lw=1.4, radius=0.06)
        txt(s, cx + 0.20, 1.62, 3.48, 0.40, ct, size=13, bold=True, color=NAVY)
        bullets(s, cx + 0.20, 2.12, 3.48, 1.55, [("", it) for it in items], size=11.3, bullet_color=NAVY, space=8)
    add_table(s, 0.55, 4.15, 12.23, 2.55,
        ["Sự cố CI thực tế", "Nguyên nhân gốc", "Biện pháp khắc phục"],
        [
            ["Nhánh 3C fail (run 53183588073)", "Full E2E cần chứng nhận do tv5 tạo trong cùng DB", "Chuyển sang 3B sau tv5 (5e8306c) → 22/22 PASS"],
            ["Lỗi TS2739 trên Frontend", "Fallback rỗng ở store.tsx thiếu total/page/pageSize", "Sửa khớp PagedApiResult (df034a1) → PR #10 xanh"],
            ["docs-check sau dọn docs/", "glob('*.md') bỏ sót file trong thư mục con mới", "Nâng cấp lên rglob('*.md') (f051d0e) → 18/18 PASS"],
        ],
        col_fracs=[0.27, 0.37, 0.36], fs=11, hdr_fs=11.5)

    # ================================================================
    # SLIDE 17 — Risk Register & Change Control
    # ================================================================
    s = header_footer(prs, 17, "Quản trị rủi ro trọng yếu (R01–R16) & thay đổi", "Ưu tiên theo điểm P × I (ISO 21502) và lưu vết mọi thay đổi lớn trong Git PR")
    add_table(s, 0.55, 1.42, 12.23, 3.65,
        ["Mã", "Rủi ro điểm cao", "P×I", "Kiểm soát đã triển khai"],
        [
            ["R04", "Lệch hợp đồng API giữa BE và FE", "16", "Audit toàn diện loi-md-59.md & vá dứt điểm nhóm A/B/C"],
            ["R10", "Netlify HTTPS gọi VPS HTTP bị chặn mixed-content", "16", "Cấu hình proxy /api/* trong netlify.toml (timeout 26 s)"],
            ["R01", "Truy cập dữ liệu chéo (IDOR) SV / DN / GV", "15", "Kiểm quyền theo bản ghi ở BE + 14/14 ca SEC PASS"],
            ["R02", "Vượt chỉ tiêu khi nhận Offer đồng thời", "15", "JobPost.RowVersion + transaction nguyên tử BR-08"],
            ["R03", "Rò rỉ mật khẩu / key / token trên repo", "15", "CI 2C secret scan, .gitignore, không PII lên chuỗi"],
            ["R05/R11", "Tốn credit GPU Modal / OOM VPS 4 GB", "12", "min=0 scaledown 60s · mem_limit · tổng ~1,22 GiB"],
        ],
        col_fracs=[0.09, 0.34, 0.08, 0.49], fs=11, hdr_fs=11.5)
    cc_steps = ["1. Đề xuất\n(PR / Audit)", "2. Đánh giá\n(API / Rủi ro)", "3. Cổng CI\n(22 job)", "4. Phê duyệt\n(Review TV1)", "5. Smoke & Lưu\n(VPS + Docs)"]
    for i, st in enumerate(cc_steps):
        sx = 0.55 + i * 2.50
        rect(s, sx, 5.42, 2.22, 0.96, fill=SOFT_BLUE if i != 2 else BLUE, line=BLUE, lw=1.2, radius=0.14)
        txt(s, sx + 0.08, 5.52, 2.06, 0.76, st, size=11.2, bold=True, color=WHITE if i == 2 else NAVY, align=PP_ALIGN.CENTER, valign=MSO_ANCHOR.MIDDLE)
    txt(s, 0.55, 6.50, 12.23, 0.34, "CR-01 Revert Hybrid OCR (7150498) • CR-02 Hardhat 31337 • CR-03 Audit loi-md-59 • CR-04 Dọn docs/  |  Tồn dư: TLS proxy Netlify→VPS & SEED_ENABLED=false khi dùng thật", size=9.5, italic=True, color=MUTED, align=PP_ALIGN.CENTER)

    # ================================================================
    # SLIDE 18 — System Architecture (sample Slide 6 style)
    # ================================================================
    s = header_footer(prs, 18, "Kiến trúc tổng thể & 5 tầng dịch vụ chính", "Clean Architecture 4 tầng (.NET 10) tách biệt hoàn toàn AI GPU, Vector DB và Blockchain")
    fit_img(s, "clean_arch", 0.55, 1.48, 8.20, 4.95)
    svcs = [
        ("Frontend Web & Mobile", "React 19 · Vite 8 · Expo SDK 58", BLUE),
        ("Backend Minimal API", ".NET 10 · 149 routes · JWT", NAVY),
        ("SQL Server 2022", "29 entities · 298 live users", CYAN),
        ("Qdrant + Gemini Chat", "105 vector · Chat RAG only", GREEN),
        ("Modal GPU + Hardhat", "Qwen3.5-4B OCR · EVM 31337", PURPLE),
    ]
    for i, (st, sd, col) in enumerate(svcs):
        sy = 1.48 + i * 1.03
        rect(s, 8.95, sy, 3.83, 0.88, fill=WHITE, line=BORDER_GRAY, lw=1.0, radius=0.08)
        rect(s, 8.95, sy, 0.14, 0.88, fill=col, rounded=False)
        txt(s, 9.22, sy + 0.12, 3.40, 0.34, st, size=13, bold=True, color=NAVY)
        txt(s, 9.22, sy + 0.46, 3.40, 0.30, sd, size=10.5, color=MUTED)

    # ================================================================
    # SLIDE 19 — Verified Codebase Metrics (0% fabricated)
    # ================================================================
    s = header_footer(prs, 19, "Quy mô mã nguồn & kiến trúc phân tầng", "Loại trừ bin/, obj/, node_modules/, dist/ — thống kê trực tiếp tại commit f051d0e")
    kpi_box(s, 0.55, 1.45, 2.90, 1.38, "84 file", "Backend src (.cs)", "14.877 dòng mã · 18 Services", NAVY)
    kpi_box(s, 3.66, 1.45, 2.90, 1.38, "110 file", "Frontend src (.ts/.tsx)", "27.623 dòng · 77,17 kB gzip", BLUE)
    kpi_box(s, 6.77, 1.45, 2.90, 1.38, "149 API", "Endpoints.cs", "Phân tách 4 lớp quyền RBAC", GREEN)
    kpi_box(s, 9.88, 1.45, 2.90, 1.38, "29 Entity", "Domain/Entities/*.cs", "SQL Server 2022 + EF Core 10", PURPLE)
    add_table(s, 0.55, 3.12, 12.23, 3.45,
        ["Thành phần", "Số lượng file", "Số dòng mã", "Phiên bản / Công nghệ chính"],
        [
            ["backend/tests (*.cs)", "19 file", "6.088 dòng", "xUnit 2.9.3 (182 [Fact]/[Theory] → 234 ca chạy)"],
            ["mobile/src (*.ts, *.tsx)", "31 file", "2.478 dòng", "Expo ~58.0.25 · React Native 0.88.1"],
            ["ai-worker/*.py", "3 file", "482 dòng", "modal_worker (349) · test (68) · benchmark (65)"],
            ["InternshipRegistry.sol", "1 file", "112 dòng", "Solidity ^0.8.24 · OpenZeppelin 5.x AccessControl"],
            ["backend/tests/e2e & load", "9 E2E + 3 Load", "Tự động hóa", "Python 3 & Node 22 / k6 (SEC + TV2..5 + 5k req)"],
            ["docs/**/*.md", "16 file", "2.315 dòng", "ba/ (5) · bao-cao/ (5) · chuyen-de/ (5) · README"],
        ],
        col_fracs=[0.28, 0.16, 0.16, 0.40], fs=11, hdr_fs=11.5)

    # ================================================================
    # SLIDE 20 — Backend .NET 10 Pipeline & 4 Workers
    # ================================================================
    s = header_footer(prs, 20, "Backend .NET 10: Pipeline thực tế & 4 Workers", "Đối chiếu trực tiếp dòng lệnh trong Program.cs, Workers.cs và DependencyInjection.cs")
    txt(s, 0.55, 1.38, 12.23, 0.34, "Thứ tự middleware thực tế trong backend/src/Internship.Api/Program.cs:", size=13, bold=True, color=NAVY)
    mw = ["1. Response\nCompression", "2. Exception\nMiddleware", "3. CORS\n(Netlify)", "4. Use\nAuthentication", "5. Use\nAuthorization", "6. Use\nRateLimiter", "7. /health &\nMapApi (149)"]
    for i, m in enumerate(mw):
        mx = 0.55 + i * 1.77
        rect(s, mx, 1.82, 1.62, 0.90, fill=BLUE if i in (1, 3, 5) else NAVY, radius=0.14)
        txt(s, mx + 0.04, 1.92, 1.54, 0.70, m, size=10, bold=True, color=WHITE, align=PP_ALIGN.CENTER, valign=MSO_ANCHOR.MIDDLE)
    add_table(s, 0.55, 3.05, 12.23, 2.75,
        ["BackgroundService (Worker)", "Chu kỳ chạy", "Trách nhiệm xử lý bất đồng bộ"],
        [
            ["BlockchainWorker (Workers.cs:55)", "Mỗi 15 s (delay 10 s)", "Xử lý hàng đợi Queued → issue()/revoke() trên EVM 31337, tránh ghi trùng"],
            ["MaintenanceWorker (Workers.cs:71)", "Mỗi 5 phút (delay 20 s)", "ExpireOffersAsync, Job.ExpireAsync, RefreshStatuses, RemindLogs, LockReports"],
            ["DocumentExtractionWorker", "Delay 12 s · maxItems=1", "OCR tuần tự qua Modal GPU, Array.Clear() sau gửi, RecoverStaleProcessingJobs"],
            ["NotificationEmailWorker", "Nền Outbox SMTP", "Gửi email thông báo & reset MK qua Gmail SMTP; Failed → Admin Retry"],
        ],
        col_fracs=[0.30, 0.21, 0.49], fs=11, hdr_fs=11.5)
    rect(s, 0.55, 6.02, 12.23, 0.68, fill=SOFT_BLUE, line=BORDER_BLUE, lw=1.0, radius=0.10)
    txt(s, 0.78, 6.10, 11.77, 0.52, "HTTP Errors: 400 (Validation/Consent) · 401 (JWT/SessionRevision) · 403 (IDOR/RBAC) · 404 (NotFound) · 409 (Quota/Closed) · 503 (SMTP/GPU)  |  Lockout 15p/5 sai.", size=10.5, bold=True, color=NAVY, valign=MSO_ANCHOR.MIDDLE, align=PP_ALIGN.CENTER)

    # ================================================================
    # SLIDE 21 — Database ERD & 29 Entities
    # ================================================================
    s = header_footer(prs, 21, "Cơ sở dữ liệu SQL Server 2022 & 29 thực thể", "Thiết kế khóa ngoại, RowVersion chống race condition và dữ liệu seed thực tế DThU")
    fit_img(s, "erd", 0.55, 1.40, 8.15, 4.95)
    rect(s, 8.92, 1.40, 3.86, 4.95, fill=SOFT_BLUE, line=BORDER_BLUE, lw=1.2, radius=0.05)
    txt(s, 9.16, 1.65, 3.38, 0.38, "Dữ liệu thực tế trên VPS", size=15.5, bold=True, color=NAVY)
    bullets(s, 9.16, 2.15, 3.38, 4.0, [
        ("298 tài khoản:", "30 SV, 20 GV, 239 DN (236 Verified), 8 Mentor, 1 Admin."),
        ("Sàn tuyển dụng:", "304+ tin mở, 40 ngành đào tạo DThU."),
        ("Hồ sơ & Điểm:", "26 hồ sơ đủ mọi trạng thái, 15 điểm đã chốt (93,3% đạt)."),
        ("Portal DThU:", "64 tin tức, 60 ảnh thật (0 ảnh thiếu)."),
        ("Toàn vẹn & Tối ưu:", "Unique (tax_code, branch_code), RowVersion, composite index (avg 3,28 ms)."),
    ], size=11.8, space=12)

    # ================================================================
    # SLIDE 22 — Frontend React 19, Mobile & BE-FE Audit
    # ================================================================
    s = header_footer(prs, 22, "Frontend React 19, Mobile Expo & Audit BE ↔ FE", "Xử lý triệt để 59 mục trong docs/chuyen-de/loi-md-59.md, đặt mặc định giao diện sáng")
    kpi_box(s, 0.55, 1.45, 3.0, 1.35, "77,17 kB", "Bundle chính (gzip)", "Giảm từ 316 kB (−75,6%) nhờ lazy", NAVY)
    kpi_box(s, 0.55, 3.02, 3.0, 1.35, "1,31 s", "Vite 8 Build Time", "tsc -b && vite build · 0 error oxlint", BLUE)
    kpi_box(s, 0.55, 4.59, 3.0, 1.35, "Light", "Theme mặc định (PR #6)", "data-theme='light' chuẩn DThU", GREEN)
    add_table(s, 3.82, 1.45, 8.96, 4.55,
        ["Nhóm Audit", "Vấn đề cũ đã phát hiện", "Cách khắc phục (Commit)"],
        [
            ["A — Thiếu UI", "Chưa có UI cho Email Outbox, OCR stats, Company Dashboard", "Thêm thẻ Email Outbox + Retry, OCR Việt hóa + byTask (0780b28)"],
            ["B — Cắt field", "Mất 5 field PeriodConfig, revokedAt, hiện GUID ECFAE258", "Đủ DTO, hiện TTTN/TTCS (1e32dc8), đếm đúng locked (69613cb)"],
            ["B — Giá trị giả định", "Fallback mặc định recruitment.ts, tự cộng +72h Offer", "Xóa toàn bộ fallback giả định, hiện empty state thật (5e8306c)"],
            ["C — Nuốt lỗi", "companyMembers, kbStats, extractCompanyProof im lặng", "Bọc try/catch + toast lỗi qua track() (d666d8c)"],
            ["UI Blockchain", "Chữ cứng Polygon Amoy trên bản ghi Hardhat 31337", "Nhãn động theo chainId + contractAddress + skeleton (fbfb8f0)"],
            ["Mobile Expo", "31 file TS/TSX, quét QR camera, SecureStore JWT", "Bảo vệ tự động bằng CI job 1C (533b958)"],
        ],
        col_fracs=[0.20, 0.40, 0.40], fs=10.8, hdr_fs=11.5)
    txt(s, 0.55, 6.16, 12.23, 0.55, "WCAG 2.2 & Responsive (1440×900 / 390×844)  •  4 vai trò live 0 console error / 0 HTTP 4xx-5xx  •  MCP dthu-ui (.mcp.json) chỉ dùng hỗ trợ dev, không chạy production.", size=10.6, bold=True, color=NAVY, align=PP_ALIGN.CENTER, valign=MSO_ANCHOR.MIDDLE)

    # ================================================================
    # SLIDE 23 — Blockchain Hardhat EVM 31337
    # ================================================================
    s = header_footer(prs, 23, "Blockchain: InternshipRegistry.sol & Hardhat EVM 31337", "Ghi bất đồng bộ không lưu PII (BR-18) — 15 bản ghi on-chain thật, 12/12 Valid/Mismatch")
    fit_img(s, "blockchain", 0.55, 1.38, 12.23, 2.90)
    add_table(s, 0.55, 4.50, 7.65, 2.18,
        ["Thông số", "Polygon Amoy (tham chiếu)", "Hardhat EVM 31337 (Live VPS)"],
        [
            ["Trạng thái", "Public testnet (vướng faucet)", "BLOCKCHAIN_SIM=false (EVM thật)"],
            ["Contract", "0xE045...0ef1 (80002)", "0x5FbDB231...0aa3 (2.855 B)"],
            ["Issuer DB", "0x6715...3CB1", "0xf39Fd6...2266 (đã cấp)"],
            ["Bảo mật", "RPC công khai", "Nội bộ Docker (cổng 8545 đóng)"],
        ],
        col_fracs=[0.20, 0.37, 0.43], fs=10.5, hdr_fs=11)
    rect(s, 8.42, 4.50, 4.36, 2.18, fill=SOFT_GREEN, line=BORDER_GREEN, lw=1.3, radius=0.06)
    txt(s, 8.65, 4.68, 3.9, 0.34, "Kết quả kiểm chứng Live", size=13.5, bold=True, color=RGBColor(0x16, 0x65, 0x34))
    bullets(s, 8.65, 5.02, 3.9, 1.56, [
        ("15 rec:", "12 Confirmed, 1 Revoked, 1 Report, 1 Eval."),
        ("12/12:", "Valid (gốc) / Mismatch (+1 space)."),
        ("Mẫu SV012:", "42f19f78... (Valid) · SV015: 4607b2d0... (Revoked) → a34cf67d... (Mới)."),
    ], size=10.0, bullet_color=GREEN, space=5)

    # ================================================================
    # SLIDE 24 — Hybrid RAG Chatbot
    # ================================================================
    s = header_footer(prs, 24, "Trợ lý ảo Hybrid RAG (Qdrant + Gemini 3.5 Flash-Lite)", "Ranh giới rõ: Gemini CHỈ dùng cho RAG Chatbot · lọc RBAC & chống Prompt Injection")
    fit_img(s, "rag", 0.55, 1.48, 12.23, 2.65)
    kpi_box(s, 0.55, 4.45, 2.90, 1.38, "36 / 105", "Tài liệu / Vector HNSW", "26 core + 10 KbMarkdown (768d)", NAVY)
    kpi_box(s, 3.66, 4.45, 2.90, 1.38, "20 / 20", "Admin KB Benchmark", "Avg 334,47 ms · đủ 5 vai trò", GREEN)
    kpi_box(s, 6.77, 4.45, 2.90, 1.38, "30 / 30", "Stress Live Gemini", "0 HTTP 5xx · Cache ~1 ms", BLUE)
    kpi_box(s, 9.88, 4.45, 2.90, 1.38, "~1,4 s", "Live qua Netlify HTTPS", "grounded=true · citations bấm được", PURPLE)
    txt(s, 0.55, 6.08, 12.23, 0.55,
        "An toàn đa tầng: Guard chặn Prompt Injection (0 ms) → QueryExpander viết tắt Việt → Hybrid Dense + Okapi BM25 + RRF (k=60) + Cap 2/doc → SQL theo quyền → Gemini / fallback AnswerComposer.",
        size=11.5, italic=True, color=MUTED, align=PP_ALIGN.CENTER, valign=MSO_ANCHOR.MIDDLE)

    # ================================================================
    # SLIDE 25 — OCR Modal GPU Zero-Mock
    # ================================================================
    s = header_footer(prs, 25, "OCR & Vision Zero-Mock (Modal GPU L4 → T4)", "Chạy 100% trên GPU serverless không lưu dữ liệu — tách biệt hoàn toàn với Gemini")
    fit_img(s, "ocr", 0.55, 1.45, 12.23, 2.25)
    add_table(s, 0.55, 4.00, 7.65, 2.55,
        ["Thông số Live Modal GPU", "Giá trị kiểm chứng thực tế"],
        [
            ["App & Model", "dthu-internship-ocr-p1 · qwen3.5-4b-bf16"],
            ["Tự tắt tiết kiệm credit", "min_containers=0 · max=1 · scaledown_window=60 s"],
            ["Bảo mật & Consent", "requires_proxy_auth=True · zeroRetention · consent=true"],
            ["5 job BusinessLicense thật", "pending=0 · failed=0 · avgLatency=11.703,2 ms"],
            ["Chống suy đoán & Cache", "MISSING_NAME → NeedsReview · Quét lại hit SHA-256"],
        ],
        col_fracs=[0.38, 0.62], fs=11, hdr_fs=11.5)
    rect(s, 8.42, 4.00, 4.36, 2.55, fill=SOFT_PURPLE, line=BORDER_PURPLE, lw=1.3, radius=0.06)
    txt(s, 8.65, 4.22, 3.9, 0.36, "Tối ưu cho VPS 4 GB", size=14, bold=True, color=PURPLE)
    bullets(s, 8.65, 4.70, 3.9, 1.7, [
        ("maxItems = 1:", "Array.Clear ngay → RAM API đỉnh 189,9 MiB."),
        ("Chống kẹt/spam:", "Stale recovery + cap 3 job/user."),
        ("Test P1:", "11/11 E2E, 6/6 Py, 0 mock src/."),
    ], size=11.2, bullet_color=PURPLE, space=10)

    # ================================================================
    # SLIDE 26 — Load Test 5.000 Requests (sample Slide 7 style)
    # ================================================================
    s = header_footer(prs, 26, "Tối ưu hiệu năng & tải 5.000 request (nhanh gấp ~2× P95)", "Cache byte[] UTF-8 JSON cho /api/public/portal (460.574 B) & gỡ gọi trùng UseRateLimiter")
    kpi_box(s, 0.55, 1.42, 3.85, 1.32, "710 → 357 ms", "P95 giảm −49,7%", "Đạt SLA < 500 ms ở 100 CCU", NAVY)
    kpi_box(s, 4.74, 1.42, 3.85, 1.32, "+14,4% RPS", "626,9 → 717,4 req/s", "Tổng thời gian 7,98 s → 6,97 s", GREEN)
    kpi_box(s, 8.93, 1.42, 3.85, 1.32, "5.000 / 5.000", "HTTP 200 OK · 0 lỗi 5xx", "Riêng /portal nhanh 6,9× Avg", BLUE)
    fit_img(s, "load", 0.55, 3.00, 6.75, 3.65)
    add_table(s, 7.55, 3.05, 5.23, 3.55,
        ["Chỉ số đo", "Trước", "Sau"],
        [
            ["Tổng thời lượng", "7,98 s", "6,97 s (−12,7%)"],
            ["Throughput (RPS)", "626,9", "717,4 (+14,4%)"],
            ["Avg (ms)", "139,91", "137,61 (−1,6%)"],
            ["P95 (ms)", "710,17", "356,92 (−49,7%)"],
            ["P99 (ms)", "839,11", "625,14 (−25,5%)"],
            ["/public/portal", "P95 863 ms", "−78% P95"],
        ],
        col_fracs=[0.42, 0.25, 0.33], fs=11, hdr_fs=11.5)

    # ================================================================
    # SLIDE 27 — Security SEC-01..14 & 15-Layer QA Matrix
    # ================================================================
    s = header_footer(prs, 27, "Bảo mật SEC-01..14 & tổng hợp 15 lớp kiểm thử", "Kiểm thử hình tháp không dùng mock trên SQL Server 2022, Hardhat và trình duyệt thật")
    add_table(s, 0.55, 1.40, 12.23, 4.45,
        ["Lớp kiểm thử", "Phạm vi & công cụ", "Kết quả", "Ghi chú nổi bật"],
        [
            ["Backend Unit (Release)", "Domain (20) + Application (214)", "234/234 PASS", "182 [Fact]/[Theory], 0 warning"],
            ["Smart Contract", "Hardhat test InternshipRegistry.sol", "34/34 PASS", "AccessControl, legacy ABI"],
            ["AI Worker OCR", "ai-worker/test_worker_logic.py", "6/6 PASS", "JSON schema, MST 10/13, CER"],
            ["Frontend & Mobile", "oxlint + Vite 8 + Expo TS (CI 1C)", "0 Error", "Bundle chính 77,17 kB gzip"],
            ["E2E TV2 / TV4 / TV5", "SQL Server 2022 thật (3B)", "8 · 20 · 15 PASS", "Kèm TV4 HTTP 41/41 + liên thông 5/5"],
            ["E2E Full TV1..TV5", "Mở đợt → Offer → Điểm → BC", "5/5 PASS", "Khép kín 5 phân hệ"],
            ["E2E OCR P1 Zero-Mock", "acceptance_p1_ocr.py (Release)", "11/11 PASS", "Consent 400, cache, 5/5 RBAC"],
            ["Security SEC-01..14", "SQLi, XSS, JWT, IDOR, Upload, CORS", "14/14 PASS", "0 lỗi 500, VNG↔FPT 403/404"],
            ["Live RAG + Blockchain", "Qdrant+Gemini · Hardhat 31337", "20/20 · 12/12", "12/12 Valid · 12/12 Mismatch"],
        ],
        col_fracs=[0.24, 0.34, 0.16, 0.26], fs=10.5, hdr_fs=11.5)
    rect(s, 0.55, 6.08, 12.23, 0.65, fill=NAVY, radius=0.12)
    txt(s, 0.78, 6.14, 11.77, 0.52, "Tổng E2E SQL Server (bộ TV1 hiện hành): 78/78 PASS   •   0 class Mock trong backend/src/   •   0 rò rỉ PII trong log OCR", size=12.5, bold=True, color=WHITE, align=PP_ALIGN.CENTER, valign=MSO_ANCHOR.MIDDLE)

    # ================================================================
    # SLIDE 28 — Live Deployment Topology & VPS RAM
    # ================================================================
    s = header_footer(prs, 28, "Hạ tầng triển khai Live: Netlify + VPS 180.93.154.231", "4 container Docker cô lập mạng nội bộ — tổng RAM chỉ ~1,22 / 3,8 GiB (dư ~2,58 GiB)")
    fit_img(s, "deploy", 0.55, 1.36, 12.23, 3.30)
    add_table(s, 0.55, 4.82, 12.23, 1.48,
        ["Container VPS", "RAM / Giới hạn", "Trạng thái", "Volumes bền & Bảo mật"],
        [
            ["internship-api", "141,9 MiB / 1 GiB", "Up (0780b28)", "internship-uploads · internship-dataprotection · 127.0.0.1:5000"],
            ["internship-sqlserver", "947,4 MiB / 2 GiB", "healthy", "internship-sqlserver-data · MSSQL_MEMORY_LIMIT_MB=1536"],
            ["internship-qdrant · hardhat", "23,6 + 105,8 MiB / 1 GiB", "healthy", "internship-qdrant-data · đóng cổng 8545 nội bộ"],
        ],
        col_fracs=[0.26, 0.21, 0.14, 0.39], fs=10, hdr_fs=10.8)
    rect(s, 0.55, 6.42, 12.23, 0.44, fill=SOFT_AMBER, line=BORDER_AMBER, lw=0.9, radius=0.14)
    txt(s, 0.72, 6.47, 11.89, 0.34, "Runbook vận hành: Rollback tag ghcr.io:sha-*  •  Sao lưu đồng bộ 4 volume  •  Rotate root/Gemini/Gmail sau demo  •  Đặt SEED_ENABLED=false khi dùng thật", size=9.6, bold=True, color=RGBColor(0x92, 0x40, 0x0E), align=PP_ALIGN.CENTER, valign=MSO_ANCHOR.MIDDLE)

    # ================================================================
    # SLIDE 29 — Conclusion, Limitations, Future (sample Slide 14 style)
    # ================================================================
    s = header_footer(prs, 29, "Kết luận, hạn chế còn lại và hướng phát triển", "Tổng kết thực chất kết quả đạt được của 5 thành viên và lộ trình nâng cấp GĐ2")
    tcols = [
        ("KẾT QUẢ ĐẠT ĐƯỢC", NAVY, SOFT_BLUE, BORDER_BLUE, [
            "Hoàn thiện đủ 5 thành viên (BA, Báo cáo, Git/PR & E2E).",
            "Vận hành live VPS + Netlify HTTPS: 298 user, 149 API, 29 bảng.",
            "Tích hợp thật: OCR Modal GPU (5 job), RAG Gemini+Qdrant (105 vec), Hardhat 31337 (15 rec).",
            "CI/CD 11 tầng / 22 job; tải 5.000 req P95 356,92 ms; SEC 14/14.",
        ]),
        ("HẠN CHẾ CÒN LẠI", RED, SOFT_RED, BORDER_RED, [
            "Chặng proxy Netlify → VPS đang đi HTTP (cần TLS trực tiếp).",
            "Chưa có chấm giờ công cá nhân từng tuần để tính SPI/CPI thực.",
            "Chưa có E2E tự động UI riêng cho OCR & Email Outbox.",
            "Cần rotate lại mật khẩu/API key từng dùng khi thiết lập demo.",
        ]),
        ("HƯỚNG PHÁT TRIỂN", GREEN, SOFT_GREEN, BORDER_GREEN, [
            "Gắn Nginx/Caddy + Let's Encrypt HTTPS trực tiếp trên VPS.",
            "Mở rộng E2E Playwright tự động cho toàn bộ luồng OCR & SMTP.",
            "Chuyển Polygon Amoy / Mainnet (KMS/HSM) khi có ngân sách.",
            "Tích hợp đồng bộ điểm với hệ thống quản lý đào tạo trường.",
        ]),
    ]
    for i, (hdr, hcol, cf, cb, items) in enumerate(tcols):
        cx = 0.55 + i * 4.18
        rect(s, cx, 1.48, 3.88, 5.10, fill=cf, line=cb, lw=1.6, radius=0.06)
        rect(s, cx + 0.30, 1.78, 3.28, 0.56, fill=hcol, radius=0.14)
        txt(s, cx + 0.30, 1.82, 3.28, 0.48, hdr, size=14, bold=True, color=WHITE, align=PP_ALIGN.CENTER, valign=MSO_ANCHOR.MIDDLE)
        bullets(s, cx + 0.30, 2.58, 3.28, 3.65, [("", it) for it in items], size=12.8, bullet_color=hcol, space=14)

    # ================================================================
    # SLIDE 30 — References & Thank You (sample Slide 15 style)
    # ================================================================
    s = header_footer(prs, 30, "Tài liệu tham khảo chính & lời cảm ơn", "Các tiêu chuẩn, công nghệ và tài liệu chuyên môn sử dụng trong đề tài")
    rect(s, 0.55, 1.48, 7.25, 5.10, fill=SOFT_GRAY, line=BORDER_GRAY, lw=1.2, radius=0.06)
    refs = [
        "[1] Nhóm dự án DThU. BA_He_thong_Quan_ly_Thuc_tap.md (v1.6, 02/01/2027).",
        "[2] Bộ tài liệu kỹ thuật nhóm: docs/ba/, docs/bao-cao/, docs/chuyen-de/.",
        "[3] Đặc tả hợp đồng REST API (Endpoints.cs — 149 routes) & SQL Schema (29 entities).",
        "[4] ISO 21502:2020 & PMI PMBOK Guide (7th Edition).",
        "[5] ISO/IEC/IEEE 42010:2022 — Architecture Description.",
        "[6] Microsoft .NET 10, ASP.NET Core Minimal API & EF Core 10.",
        "[7] React 19, Vite 8, Tailwind CSS v4 & Expo SDK 58.",
        "[8] OpenZeppelin 5.x AccessControl, Hardhat & Nethereum 7.1.",
        "[9] Qdrant HNSW, Google Gemini API & Modal Serverless GPU.",
        "[10] GitHub Actions, Docker Compose, Netlify Proxies & OWASP API Top 10.",
    ]
    tb = s.shapes.add_textbox(Inches(0.85), Inches(1.78), Inches(6.65), Inches(4.55))
    tf = tb.text_frame; tf.word_wrap = True
    for i, rf in enumerate(refs):
        p = tf.paragraphs[0] if i == 0 else tf.add_paragraph()
        p.space_after = Pt(11)
        r = p.add_run()
        r.text = rf
        r.font.name = FONT; r.font.size = Pt(12.2); r.font.color.rgb = INK

    rect(s, 8.15, 1.48, 4.63, 5.10, fill=NAVY, radius=0.06)
    s.shapes.add_picture(str(logo_c), Inches(9.84), Inches(1.88), width=Inches(1.25), height=Inches(1.25))
    txt(s, 8.40, 3.35, 4.13, 1.05, "Nhóm xin cảm ơn\nquý Thầy, Cô!", size=25, bold=True, color=WHITE, align=PP_ALIGN.CENTER, line_spacing=1.2)
    txt(s, 8.40, 4.46, 4.13, 0.58, "Kính mong nhận được câu hỏi\nvà góp ý của Hội đồng.", size=12.5, italic=True, color=RGBColor(0xDB, 0xEA, 0xFE), align=PP_ALIGN.CENTER)
    rect(s, 8.65, 5.20, 3.63, 0.02, fill=BORDER_BLUE, rounded=False)
    txt(s, 8.40, 5.38, 4.13, 0.95,
        "TV1: Bùi Dĩ (NT) • TV2: Phạm Văn Tú\nTV3: Phạm Minh Chiến • TV4: Nguyễn Phi Long • TV5: Nam\nDemo: dthu-internship.netlify.app",
        size=10.5, color=RGBColor(0xE0, 0xF2, 0xFE), align=PP_ALIGN.CENTER, line_spacing=1.35)

    OUT_PPTX.parent.mkdir(parents=True, exist_ok=True)
    prs.save(str(OUT_PPTX))
    print(f"SAVED_PPTX:{OUT_PPTX}|SLIDES:{len(prs.slides)}|SIZE:{OUT_PPTX.stat().st_size}")


if __name__ == "__main__":
    build_deck()
