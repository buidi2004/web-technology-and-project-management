#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Build docs/exports/loi-md-59.pptx — slide deck matching the DThU sample deck style
(16:9, navy 003B73 / blue 0068B7 / red E31E24, DejaVu Sans, top bar + footer)."""
from __future__ import annotations

from pathlib import Path

from pptx import Presentation
from pptx.dml.color import RGBColor
from pptx.enum.shapes import MSO_SHAPE
from pptx.enum.text import MSO_ANCHOR, PP_ALIGN
from pptx.oxml.ns import qn
from pptx.util import Inches, Pt

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / "docs" / "exports" / "loi-md-59.pptx"
LOGO = ROOT / "logo-dai-hoc-dong-thap-inkythuatso-01-21-10-06-06.jpg"

FONT = "DejaVu Sans"
NAVY = RGBColor(0x00, 0x3B, 0x73)
BLUE = RGBColor(0x00, 0x68, 0xB7)
RED = RGBColor(0xE3, 0x1E, 0x24)
WHITE = RGBColor(0xFF, 0xFF, 0xFF)
LIGHT = RGBColor(0xEA, 0xF4, 0xFB)
PALE = RGBColor(0xDB, 0xEA, 0xFE)
SKY = RGBColor(0x93, 0xC5, 0xFD)
GREY = RGBColor(0x47, 0x55, 0x69)
DARK = RGBColor(0x0F, 0x17, 0x2A)
BORDER = RGBColor(0xD0, 0xE3, 0xF5)
GREEN = RGBColor(0x16, 0xA3, 0x4A)
GREEN_BG = RGBColor(0xF0, 0xFD, 0xF4)
AMBER = RGBColor(0xCA, 0x8A, 0x04)
AMBER_BG = RGBColor(0xFE, 0xFB, 0xEB)
RED_BG = RGBColor(0xFE, 0xF2, 0xF2)
RED_TXT = RGBColor(0x99, 0x1B, 0x1B)
PURPLE = RGBColor(0x93, 0x33, 0xEA)
SLATE = RGBColor(0xCB, 0xD5, 0xE1)

TOTAL_SLIDES = 12


def rect(slide, x, y, w, h, fill, line=None, shape=MSO_SHAPE.RECTANGLE, line_w=0.75):
    shp = slide.shapes.add_shape(shape, Inches(x), Inches(y), Inches(w), Inches(h))
    shp.fill.solid()
    shp.fill.fore_color.rgb = fill
    if line is None:
        shp.line.fill.background()
    else:
        shp.line.color.rgb = line
        shp.line.width = Pt(line_w)
    shp.shadow.inherit = False
    if shape == MSO_SHAPE.ROUNDED_RECTANGLE:
        try:
            shp.adjustments[0] = 0.08
        except Exception:
            pass
    return shp


def textbox(slide, x, y, w, h, paras, anchor=MSO_ANCHOR.TOP, margin=0.05, wrap=True):
    """paras: list of dicts {t, size, bold, color, align, after, font, italic}"""
    tb = slide.shapes.add_textbox(Inches(x), Inches(y), Inches(w), Inches(h))
    tf = tb.text_frame
    tf.word_wrap = wrap
    tf.vertical_anchor = anchor
    tf.margin_left = Inches(margin)
    tf.margin_right = Inches(margin)
    tf.margin_top = Inches(margin * 0.6)
    tf.margin_bottom = Inches(margin * 0.6)
    for i, spec in enumerate(paras):
        if isinstance(spec, str):
            spec = {"t": spec}
        p = tf.paragraphs[0] if i == 0 else tf.add_paragraph()
        p.alignment = spec.get("align", PP_ALIGN.LEFT)
        p.space_after = Pt(spec.get("after", 4))
        if "before" in spec:
            p.space_before = Pt(spec["before"])
        if "line" in spec:
            p.line_spacing = spec["line"]
        parts = spec.get("parts")
        if parts is None:
            parts = [(spec.get("t", ""), spec.get("bold", False), spec.get("color", DARK))]
        for txt, bold, color in parts:
            r = p.add_run()
            r.text = txt
            r.font.name = spec.get("font", FONT)
            r.font.size = Pt(spec.get("size", 14))
            r.font.bold = bold
            r.font.italic = spec.get("italic", False)
            r.font.color.rgb = color
    return tb


def new_slide(prs):
    return prs.slides.add_slide(prs.slide_layouts[6])


def content_slide(prs, idx, title, kicker=""):
    slide = new_slide(prs)
    rect(slide, 0, 0, 13.333, 0.95, BLUE)
    rect(slide, 0, 0.95, 13.333, 0.06, RED)
    textbox(slide, 0.5, 0.14, 9.6, 0.68,
            [{"t": title, "size": 23, "bold": True, "color": WHITE}],
            anchor=MSO_ANCHOR.MIDDLE)
    if kicker:
        textbox(slide, 9.9, 0.2, 2.95, 0.55,
                [{"t": kicker, "size": 11.5, "bold": True, "color": PALE, "align": PP_ALIGN.RIGHT}],
                anchor=MSO_ANCHOR.MIDDLE)
    # footer
    rect(slide, 0.5, 6.9, 12.33, 0.015, SLATE)
    textbox(slide, 0.5, 6.96, 9.5, 0.35,
            [{"t": "Trường Đại học Đồng Tháp  |  Khoa Công nghệ & Kỹ thuật  |  Báo cáo rà soát BE ↔ FE (chỉ đọc)",
              "size": 9, "color": GREY}])
    textbox(slide, 10.4, 6.96, 2.43, 0.35,
            [{"t": f"{idx} / {TOTAL_SLIDES}", "size": 10.5, "bold": True, "color": NAVY, "align": PP_ALIGN.RIGHT}])
    return slide


def card(slide, x, y, w, h, title, lines, accent=BLUE, bg=LIGHT, title_size=14, body_size=11.5):
    rect(slide, x, y, w, h, bg, BORDER, MSO_SHAPE.ROUNDED_RECTANGLE)
    rect(slide, x, y + 0.18, 0.08, h - 0.36, accent)
    textbox(slide, x + 0.2, y + 0.12, w - 0.35, 0.4,
            [{"t": title, "size": title_size, "bold": True, "color": accent}])
    paras = []
    for ln in lines:
        if isinstance(ln, tuple):
            paras.append({"t": ln[0], "size": ln[1], "bold": ln[2] if len(ln) > 2 else False,
                          "color": DARK, "after": 4})
        else:
            paras.append({"t": "•  " + ln, "size": body_size, "color": DARK, "after": 4})
    textbox(slide, x + 0.22, y + 0.55, w - 0.4, h - 0.68, paras)


def styled_table(slide, x, y, w, col_widths, rows, row_h=0.55, font_size=10.5, header_size=11):
    ncols = len(rows[0])
    shape = slide.shapes.add_table(len(rows), ncols, Inches(x), Inches(y), Inches(w), Inches(row_h * len(rows)))
    tbl = shape.table
    # remove default banding style look
    tblPr = tbl._tbl.tblPr
    tblPr.set("firstRow", "1")
    tblPr.set("bandRow", "1")
    for ci, cw in enumerate(col_widths):
        tbl.columns[ci].width = Inches(cw)
    for ri, row in enumerate(rows):
        tbl.rows[ri].height = Inches(row_h * (1.25 if ri == 0 else 1.0))
        for ci, val in enumerate(row):
            cell = tbl.cell(ri, ci)
            cell.margin_left = Inches(0.07)
            cell.margin_right = Inches(0.07)
            cell.margin_top = Inches(0.03)
            cell.margin_bottom = Inches(0.03)
            cell.vertical_anchor = MSO_ANCHOR.MIDDLE
            tf = cell.text_frame
            tf.word_wrap = True
            p = tf.paragraphs[0]
            p.alignment = PP_ALIGN.CENTER if (ci == 0 or ri == 0) else PP_ALIGN.LEFT
            p.space_after = Pt(0)
            r = p.add_run()
            r.text = val
            r.font.name = FONT
            r.font.size = Pt(header_size if ri == 0 else font_size)
            r.font.bold = ri == 0 or ci == 0
            r.font.color.rgb = WHITE if ri == 0 else (NAVY if ci == 0 else DARK)
            cell.fill.solid()
            cell.fill.fore_color.rgb = BLUE if ri == 0 else (LIGHT if ri % 2 == 0 else WHITE)
    return tbl


def slide_title(prs):
    s = new_slide(prs)
    rect(s, 0, 0, 13.333, 7.5, NAVY)
    rect(s, 0, 0, 8.65, 7.5, BLUE)
    rect(s, 8.65, 0, 0.09, 7.5, RED)
    if LOGO.exists():
        pic = s.shapes.add_picture(str(LOGO), Inches(0.62), Inches(0.55), Inches(1.15), Inches(1.15))
    else:
        rect(s, 0.62, 0.55, 1.15, 1.15, WHITE, shape=MSO_SHAPE.OVAL)
    textbox(s, 2.0, 0.66, 6.3, 0.45,
            [{"t": "TRƯỜNG ĐẠI HỌC ĐỒNG THÁP", "size": 16, "bold": True, "color": WHITE}])
    textbox(s, 2.0, 1.1, 6.3, 0.4,
            [{"t": "KHOA CÔNG NGHỆ & KỸ THUẬT", "size": 13, "bold": True, "color": PALE}])
    rect(s, 0.65, 1.95, 4.35, 0.44, WHITE, shape=MSO_SHAPE.ROUNDED_RECTANGLE)
    textbox(s, 0.65, 1.97, 4.35, 0.4,
            [{"t": "BÁO CÁO RÀ SOÁT BE ↔ FE", "size": 11.5, "bold": True, "color": NAVY, "align": PP_ALIGN.CENTER}],
            anchor=MSO_ANCHOR.MIDDLE)
    textbox(s, 0.65, 2.55, 7.55, 2.0, [
        {"t": "Rà soát lỗi Backend ↔ Frontend", "size": 31, "bold": True, "color": WHITE, "after": 4},
        {"t": "Hệ thống Web Quản lý & Đăng ký Thực tập Sinh viên",
         "size": 17, "bold": True, "color": PALE, "after": 2},
        {"t": "(Chỉ đọc — không sửa mã nguồn)", "size": 13, "italic": True, "color": SKY},
    ])
    rect(s, 0.65, 4.78, 7.45, 0.03, SKY)
    textbox(s, 0.65, 5.0, 7.55, 1.5, [
        {"t": "Người thực hiện: Bùi Văn Dĩ — 0023414259", "size": 14, "bold": True, "color": WHITE, "after": 5},
        {"t": "Ngành: Khoa học máy tính   |   Lớp: ĐHCNTT23A-CS", "size": 12.5, "color": PALE, "after": 5},
        {"t": "Ngày rà soát: 02/01/2026   |   Đồng Tháp, 01/2026", "size": 12.5, "color": PALE},
    ])
    rect(s, 9.05, 0.85, 3.85, 5.8, WHITE, shape=MSO_SHAPE.ROUNDED_RECTANGLE)
    textbox(s, 9.2, 1.0, 3.55, 0.45,
            [{"t": "Kết quả chính", "size": 15, "bold": True, "color": NAVY, "align": PP_ALIGN.CENTER}])
    stats = [("6", "Endpoint / tính năng BE chưa có UI", RED),
             ("13", "Nhóm field BE bị FE cắt hoặc sai", AMBER),
             ("8", "Lỗi thất bại không báo cho người dùng", PURPLE),
             ("1", "Công thức điểm lệch so với BE", BLUE)]
    yy = 1.55
    for num, label, color in stats:
        textbox(s, 9.25, yy, 1.0, 0.6,
                [{"t": num, "size": 26, "bold": True, "color": color, "align": PP_ALIGN.CENTER}],
                anchor=MSO_ANCHOR.MIDDLE)
        textbox(s, 10.25, yy, 2.45, 0.6,
                [{"t": label, "size": 10, "color": DARK}], anchor=MSO_ANCHOR.MIDDLE)
        yy += 0.72
    textbox(s, 9.2, 4.55, 3.55, 1.9,
            [{"t": "Chỉ đọc:\nkhông có file mã nguồn nào bị sửa trong quá trình rà soát.",
              "size": 10.5, "italic": True, "color": GREY, "align": PP_ALIGN.CENTER, "after": 6},
             {"t": "Tài liệu: docs/chuyen-de/loi-md-59.md  •  .docx  •  .pptx",
              "size": 10, "bold": True, "color": NAVY, "align": PP_ALIGN.CENTER}])
    return s


def slide_scope(prs, idx):
    s = content_slide(prs, idx, "Mục tiêu & phạm vi rà soát", "TỔNG QUAN")
    card(s, 0.5, 1.25, 4.02, 3.4, "Mục tiêu", [
        "Tìm chỗ BE có dữ liệu/chức năng nhưng FE không hiển thị",
        "Tìm chỗ FE hiển thị thiếu hoặc hiển thị sai dữ liệu BE trả về",
        "Tìm chỗ lỗi/thất bại không được báo cho người dùng",
    ])
    card(s, 4.66, 1.25, 4.02, 3.4, "Phạm vi đối chiếu", [
        "BE: Internship.Api/Endpoints/Endpoints.cs (all routes)",
        "FE: lib/api.ts, data/store.tsx, data/recruitment.ts, data/types.ts",
        "Các trang features/**: admin, student, lecturer, employer, public",
    ], accent=PURPLE)
    card(s, 8.82, 1.25, 4.02, 3.4, "Nguyên tắc", [
        "Chỉ đọc — không chỉnh sửa mã nguồn",
        "Mọi kết luận đều có dẫn chiếu file:dòng",
        "Phân loại A / B / C rõ ràng để dễ xử lý",
    ], accent=GREEN)
    rect(s, 0.5, 4.9, 12.34, 1.65, LIGHT, BORDER, MSO_SHAPE.ROUNDED_RECTANGLE)
    textbox(s, 0.75, 5.02, 11.9, 1.4, [
        {"t": "Cách đọc báo cáo", "size": 14, "bold": True, "color": NAVY, "after": 4},
        {"t": "A — BE có endpoint/tính năng nhưng FE không có UI   •   B — BE trả field nhưng FE cắt mất / hiển thị sai   •   C — Lỗi/thất bại không được báo cho người dùng",
         "size": 12, "color": DARK, "after": 4},
        {"t": "Mỗi mục kèm hậu quả thực tế và vị trí trong mã nguồn để nhóm ưu tiên xử lý.",
         "size": 11.5, "color": GREY},
    ])
    return s


def slide_overview(prs, idx):
    s = content_slide(prs, idx, "Kết quả tổng quan", "ĐIỂM CHÍNH")
    tiles = [
        ("6", "Endpoint / tính năng BE chưa có UI", "A1 – A6", RED, RED_BG),
        ("13", "Nhóm field BE bị FE cắt hoặc hiển thị sai", "B1 – B13", AMBER, AMBER_BG),
        ("8", "Lỗi thất bại không được báo cho người dùng", "C1 – C8", PURPLE, RGBColor(0xF5, 0xF3, 0xFF)),
        ("1", "Công thức tính điểm lệch so với BE", "B7", BLUE, LIGHT),
    ]
    x = 0.5
    for num, label, code, color, bg in tiles:
        rect(s, x, 1.3, 2.92, 2.0, bg, BORDER, MSO_SHAPE.ROUNDED_RECTANGLE)
        textbox(s, x + 0.15, 1.4, 2.62, 0.85,
                [{"t": num, "size": 38, "bold": True, "color": color, "align": PP_ALIGN.CENTER}],
                anchor=MSO_ANCHOR.MIDDLE)
        textbox(s, x + 0.15, 2.3, 2.62, 0.6,
                [{"t": label, "size": 10.5, "bold": True, "color": DARK, "align": PP_ALIGN.CENTER}])
        textbox(s, x + 0.15, 2.88, 2.62, 0.3,
                [{"t": code, "size": 10, "bold": True, "color": color, "align": PP_ALIGN.CENTER}])
        x += 3.08

    rect(s, 0.5, 3.55, 6.05, 3.05, WHITE, BORDER, MSO_SHAPE.ROUNDED_RECTANGLE)
    textbox(s, 0.7, 3.68, 5.65, 0.4,
            [{"t": "Số liệu nền", "size": 14, "bold": True, "color": NAVY}])
    textbox(s, 0.7, 4.1, 5.65, 2.4, [
        {"t": "•  139 method trong frontend/src/lib/api.ts", "size": 12, "color": DARK, "after": 4},
        {"t": "•  Chỉ 4 method không được gọi: failedEmailDeliveries, retryFailedEmailDelivery, internship, dashboard('company')", "size": 12, "color": DARK, "after": 4},
        {"t": "•  Phần lớn lỗi mutation đã có toast qua runMutation (không phải lỗi im lặng)", "size": 12, "color": DARK, "after": 4},
        {"t": "•  8 lỗi nuốt lỗi thật sự nằm ở: loadSessionData, hydratePublic, companyMembers, KB stats, rubric, notifications, extractCompanyProof, giới hạn 40/200",
         "size": 12, "color": DARK},
    ])
    rect(s, 6.75, 3.55, 6.09, 3.05, RED_BG, RGBColor(0xFE, 0xCA, 0xCA), MSO_SHAPE.ROUNDED_RECTANGLE)
    textbox(s, 6.95, 3.68, 5.7, 0.4,
            [{"t": "Rủi ro người dùng thấy ngay", "size": 14, "bold": True, "color": RED_TXT}])
    textbox(s, 6.95, 4.1, 5.7, 2.4, [
        {"t": "•  API lỗi → màn hình trống nhưng báo “chưa có dữ liệu”", "size": 12, "color": DARK, "after": 4},
        {"t": "•  Hồ sơ thứ 41+ mất nhật ký / báo cáo / điểm / lịch hẹn", "size": 12, "color": DARK, "after": 4},
        {"t": "•  Hồ sơ thứ 201+ biến mất khỏi danh sách", "size": 12, "color": DARK, "after": 4},
        {"t": "•  Email gửi thất bại không ai biết để retry", "size": 12, "color": DARK, "after": 4},
        {"t": "•  Phiếu nháp bị hiển thị như phiếu đã nộp", "size": 12, "color": DARK},
    ])
    return s


def slide_endpoints(prs, idx):
    s = content_slide(prs, idx, "A. BE có endpoint nhưng FE không có UI", "A1 – A6")
    rows = [
        ["#", "Backend (Endpoints.cs)", "Frontend", "Hậu quả"],
        ["A1", "GET /admin/email-outbox/failed\nPOST /admin/email-outbox/{id}/retry",
         "api.failedEmailDeliveries / retryFailedEmailDelivery có trong api.ts nhưng không UI gọi",
         "Admin không biết email thất bại, không retry được"],
        ["A2", "GET /dashboard/company (posts, openPosts, byStatus, pendingOffers, acceptRate…)",
         "api.dashboard('company') không dùng; EmployerDashboard tự tính từ store",
         "Chỉ số chuẩn BE không hiển thị"],
        ["A3", "GET /companies/{id}", "Không có method trong api.ts",
         "Không xem được chi tiết DN theo id"],
        ["A4", "GET /admin/kb/documents/{id}", "Chỉ lấy list kbDocuments()",
         "Không có màn hình chi tiết tài liệu KB"],
        ["A5", "GET /extractions/stats\nPOST /extractions/{id}/final", "Không có trong client",
         "Thống kê OCR/trích xuất không bao giờ hiển thị"],
        ["A6", "GET /internships/{id}", "api.internship(id) định nghĩa nhưng không trang nào gọi; lấy từ list pageSize=200",
         "Hồ sơ thứ 201+ không hiện trên màn hình nào"],
    ]
    styled_table(s, 0.5, 1.22, 12.34, [0.62, 3.6, 4.22, 3.9], rows, row_h=0.74, font_size=9.5, header_size=10.5)
    return s


def slide_fields1(prs, idx):
    s = content_slide(prs, idx, "B. Field BE bị FE cắt mất / map sai", "B1 – B5")
    rows = [
        ["Hàm map", "Field BE bị bỏ / gộp", "Hệ quả trên UI"],
        ["mapApplication\n(store.tsx:333)", "studentName, studentCode, major, credits, skills, interviewNote, rejectionReason",
         "interviewNote + rejectionReason gộp vào note → không phân biệt ghi chú PV và lý do từ chối"],
        ["mapInternship\n(store.tsx:376)", "periodName, type, lecturerName, reviewerName, totalWeeks, createdAt, studentClassName",
         "reviewNote bị map thành rejectReason → mọi ghi chú duyệt hiện như lý do từ chối"],
        ["mapReport\n(store.tsx:464)", "fileSizeBytes, fileSha256, isLocked",
         "Không đối chiếu được kích thước/hash; không biết phiếu bị khóa độc lập status"],
        ["mapCertificate\n(store.tsx:523)", "fileUrl, revokedAt; revokeReason → reason",
         "Ngày thu hồi chứng nhận không hiển thị"],
        ["mapEvaluation\n(store.tsx:487)", "isDraft (BE EvaluationDto có IsDraft)",
         "Phiếu lưu nháp (Submit=false) không phân biệt với phiếu đã nộp"],
    ]
    styled_table(s, 0.5, 1.22, 12.34, [1.95, 4.2, 6.19], rows, row_h=0.86, font_size=10, header_size=11)
    return s


def slide_fields2(prs, idx):
    s = content_slide(prs, idx, "B. Cấu hình đợt & công thức tính điểm lệch BE", "B6 – B7")
    card(s, 0.5, 1.25, 6.05, 4.05, "PeriodConfig BE có nhưng FE không có", [
        "maxApplicationsPerStudent",
        "offerExpiryDays",
        "changeCompanyWindowWeeks",
        "evaluationOpenBeforeEndDays",
        "passScore",
    ], accent=RED, bg=RED_BG, title_size=14.5, body_size=12.5)
    textbox(s, 0.7, 3.7, 5.65, 1.45, [
        {"t": "BE đang dùng 5 field này để chặn nghiệp vụ (ApplicationService, EvaluationService, InternshipService, PeriodService) nhưng FE không có field nào trong mapPeriod / form đợt (types.ts:78-95, AdminPages.tsx:69+).",
         "size": 10.5, "color": DARK, "after": 3},
        {"t": "→ Admin không xem/cấu hình được; người dùng chỉ thấy lỗi khi BE từ chối.",
         "size": 10.5, "bold": True, "color": RED_TXT},
    ])
    card(s, 6.75, 1.25, 6.09, 4.05, "Công thức tính điểm lệch BE", [
        "finalScoreOf (store.tsx:549) hardcode trọng số TTCS 0.4/0.2/0.4 và TTTN 0.3/0.3/0.4, bỏ qua period.weights",
        "gradeLabel (StudentPages.tsx:51) hardcode ngưỡng 9 / 8 / 6.5 / 5 thay vì PassScore cấu hình được",
        "Ngưỡng hiển thị lệch scoreDistribution của BE: <5, 5–6.9, 7–8.4, 8.5–10",
        "finalScoreOf hiện chỉ export, chưa dùng UI → rủi ro tiềm ẩn",
    ], accent=AMBER, bg=AMBER_BG, title_size=14.5, body_size=11)
    rect(s, 0.5, 5.5, 12.34, 1.05, LIGHT, BORDER, MSO_SHAPE.ROUNDED_RECTANGLE)
    textbox(s, 0.75, 5.58, 11.9, 0.9, [
        {"t": "Hậu quả: điểm/xếp loại hiển thị trên FE có thể khác kết quả BE tính — sinh viên thấy “Giỏi” nhưng BE xếp “Khá” nếu PassScore/weights khác mặc định.",
         "size": 12.5, "bold": True, "color": NAVY},
    ], anchor=MSO_ANCHOR.MIDDLE)
    return s


def slide_fields3(prs, idx):
    s = content_slide(prs, idx, "B. Dữ liệu bịa / fallback & field bị bỏ sót", "B8 – B13")
    card(s, 0.5, 1.22, 6.05, 2.55, "Dữ liệu bịa khi BE thiếu field", [
        "recruitment.ts:38-62 — size: companySize || 'Doanh nghiệp đối tác ĐH Đồng Tháp' (BE CompanyDto không có companySize)",
        "taxCode 'Đang cập nhật', address 'Việt Nam', field 'Đa ngành nghề', description tự sinh, contactName = representativeName",
        "mapApplication tự bịa offerExpiresAt = updatedAt + 72h (store.tsx:363-366)",
    ], accent=RED, bg=RED_BG, body_size=10.8)
    card(s, 6.75, 1.22, 6.09, 2.55, "Fallback khác & field bị bỏ", [
        "AdminStatsDto.topCompanies: có trong type (types.ts:321) nhưng không render",
        "Public portal stats mặc định onTrackRatePercent ?? 100, verifiedCompanies ?? length (store.tsx:685-695)",
        "RegisterCompanyRequest.Position: FE form không có, store không gửi; FE gửi thêm size/email BE bỏ qua",
    ], accent=AMBER, bg=AMBER_BG, body_size=10.8)
    card(s, 0.5, 3.95, 6.05, 2.75, "Notification & VerifyResult", [
        "Notification.referenceId chỉ hiện dạng #xxxx (NotificationsPage.tsx:166) — không deep-link tới đối tượng liên quan",
        "VerifyResult BE có RevokedAt, RevokeReason; FE map nhưng trang public verify không hiển thị thời điểm/lý do thu hồi",
        "mapPeriod tạo code từ 8 ký tự GUID — BE PeriodDto không có code riêng",
    ], accent=PURPLE, bg=RGBColor(0xF5, 0xF3, 0xFF), body_size=10.8)
    card(s, 6.75, 3.95, 6.09, 2.75, "Fallback mốc thời gian", [
        "mapLog / mapReport dùng new Date().toISOString() khi BE thiếu submittedAt/createdAt",
        "→ Hiển thị giờ hiện tại thay vì báo thiếu dữ liệu",
        "AdminAuditPage map actorEmail → tên giảng viên từ state.lecturers; nếu chưa tải sẽ fallback",
    ], accent=BLUE, bg=LIGHT, body_size=10.8)
    return s


def slide_silent1(prs, idx):
    s = content_slide(prs, idx, "C. Lỗi tải dữ liệu bị nuốt hoàn toàn", "C1 – C3")
    card(s, 0.5, 1.22, 6.05, 2.6, "loadSessionData nuốt mọi lỗi (store.tsx:715-1057)", [
        "Mọi request nền đều .catch(() => []) / .catch(() => ({items:[]}))",
        "15+ nguồn: internships, notifications, certificates, periods, jobs, issuers, applications, company, admin users, news, gallery, KB…",
        "API 500/403/timeout → danh sách trống như “chưa có dữ liệu”, không toast/banner",
        "catch của login (store.tsx:1163-1165) gần như không bao giờ tới được; refreshData() cũng không báo lỗi",
    ], accent=RED, bg=RED_BG, body_size=10.8)
    card(s, 6.75, 1.22, 6.09, 2.6, "Giới hạn ẩn khi hydrate chi tiết (C3)", [
        "Chỉ tải logs/reports/evaluations/meetings cho mappedInternships.slice(0, 40) — store.tsx:772",
        "Danh sách internships lấy pageSize=200",
        ">40 hồ sơ: các hồ sơ sau mất nhật ký, báo cáo, điểm, lịch hẹn — không thông báo",
        ">200 hồ sơ: mất hẳn khỏi danh sách",
    ], accent=AMBER, bg=AMBER_BG, body_size=10.8)
    rect(s, 0.5, 3.98, 12.34, 2.65, WHITE, BORDER, MSO_SHAPE.ROUNDED_RECTANGLE)
    textbox(s, 0.75, 4.08, 11.9, 0.4,
            [{"t": "C2 — hydratePublic catch rỗng (store.tsx:701-703)", "size": 14, "bold": True, "color": NAVY}])
    textbox(s, 0.75, 4.5, 11.9, 2.0, [
        {"parts": [("Lỗi tải tin tức / đợt thực tập / portal ở trang public bị ignore hoàn toàn ", True, DARK),
                   ("// ignore initial public network error", False, GREY)],
         "size": 12, "after": 6},
        {"t": "Kịch bản người dùng gặp phải", "size": 12.5, "bold": True, "color": RED_TXT, "after": 4},
        {"t": "1.  BE lỗi 500 hoặc token hết hạn  →  2.  FE nhận lỗi nhưng biến thành mảng rỗng  →  3.  Màn hình hiển thị “chưa có dữ liệu”  →  4.  Người dùng tưởng hệ thống không có gì, không biết cần thử lại.",
         "size": 11.5, "color": DARK},
    ])
    return s


def slide_silent2(prs, idx):
    s = content_slide(prs, idx, "C. Các chỗ nuốt lỗi khác & ghi chú", "C4 – C9")
    rows = [
        ["#", "Vị trí", "Hiện tượng", "Hậu quả"],
        ["C4", "EmployerPages.tsx (~366, 580, 974)", "api.companyMembers() .catch(() => undefined)", "Thành viên/mentor trống, không gán được mentor"],
        ["C5", "AdminKnowledgePage.tsx:86-108", "Lỗi tải thống kê KB/analytics bị nuốt", "Panel thống kê đứng ở 0/trống, không báo lỗi"],
        ["C6", "lib/use-rubric-template.ts", "Template API lỗi → dùng rubric tĩnh local", "Trọng số/tiêu chí có thể khác BE, điểm lệch chuẩn"],
        ["C7", "store.tsx:591-613", "Polling notifications catch rỗng", "Chuông thông báo im lặng giữ cache cũ"],
        ["C8", "AdminPages.tsx:864-868", "api.extractCompanyProof không có try/catch", "Lỗi reject thành unhandled, không toast"],
    ]
    styled_table(s, 0.5, 1.22, 12.34, [0.62, 2.75, 3.85, 5.12], rows, row_h=0.66, font_size=9.8, header_size=10.5)
    rect(s, 0.5, 5.55, 12.34, 1.05, GREEN_BG, RGBColor(0xBB, 0xF7, 0xD0), MSO_SHAPE.ROUNDED_RECTANGLE)
    textbox(s, 0.75, 5.62, 11.9, 0.9, [
        {"t": "C9 — Không phải lỗi im lặng: mọi mutation đi qua runMutation (store.tsx:1198-1210) đã notify(..., 'destructive') trước khi rethrow. Các .catch(() => undefined) ở nút bấm vẫn có toast.",
         "size": 11.5, "bold": True, "color": RGBColor(0x16, 0x65, 0x34)},
    ], anchor=MSO_ANCHOR.MIDDLE)
    return s


def slide_priority(prs, idx):
    s = content_slide(prs, idx, "Đề xuất ưu tiên xử lý", "KHUYẾN NGHỊ")
    card(s, 0.5, 1.25, 4.02, 4.55, "P0 — Ngay lập tức", [
        "Báo lỗi khi loadSessionData / hydratePublic thất bại (toast + nút thử lại)",
        "Bỏ giới hạn 40 hồ sơ & phân trang >200 cho internships",
        "Bọc try/catch cho extractCompanyProof (AdminPages.tsx:864)",
    ], accent=RED, bg=RED_BG, title_size=14, body_size=11.3)
    card(s, 4.66, 1.25, 4.02, 4.55, "P1 — Quan trọng", [
        "Thêm UI email-outbox thất bại + retry",
        "Gọi /dashboard/company và render topCompanies",
        "Map isDraft cho Evaluation; hiển thị trạng thái nháp",
        "Bổ sung PeriodConfig vào form đợt & mapPeriod",
        "Báo lỗi companyMembers / KB stats / rubric fallback",
    ], accent=AMBER, bg=AMBER_BG, title_size=14, body_size=11.3)
    card(s, 8.82, 1.25, 4.02, 4.55, "P2 — Hoàn thiện", [
        "Map đủ field Application / Internship / Report / Certificate",
        "Bỏ dữ liệu bịa trong recruitment.ts & offerExpiresAt +72h",
        "Hiển thị revokedAt/revokeReason ở trang verify",
        "Dùng period.weights & PassScore thay hardcode",
        "Deep-link theo notification.referenceId",
    ], accent=GREEN, bg=GREEN_BG, title_size=14, body_size=11.3)
    textbox(s, 0.5, 6.0, 12.34, 0.65, [
        {"t": "Ghi chú: các đề xuất trên chỉ là khuyến nghị — chưa có thay đổi mã nguồn nào được thực hiện trong báo cáo này.",
         "size": 11.5, "italic": True, "color": GREY, "align": PP_ALIGN.CENTER},
    ], anchor=MSO_ANCHOR.MIDDLE)
    return s


def slide_conclusion(prs, idx):
    s = content_slide(prs, idx, "Kết luận", "TỔNG KẾT")
    rect(s, 0.5, 1.25, 12.34, 3.3, LIGHT, BORDER, MSO_SHAPE.ROUNDED_RECTANGLE)
    textbox(s, 0.8, 1.38, 11.8, 3.05, [
        {"t": "•  FE nhìn chung đã bám sát BE ở phần lớn luồng chính, nhưng còn 3 nhóm lỗi rõ rệt: 6 endpoint chưa có UI, 13 nhóm field bị cắt/map sai, 8 chỗ nuốt lỗi.",
         "size": 13, "color": DARK, "after": 8},
        {"t": "•  Lỗi nghiêm trọng nhất là loadSessionData nuốt toàn bộ lỗi tải → API lỗi bị hiển thị như “chưa có dữ liệu”. Kèm theo giới hạn ẩn 40/200 hồ sơ làm mất dữ liệu của hồ sơ sau.",
         "size": 13, "color": DARK, "after": 8},
        {"t": "•  Các lệch nghiệp vụ (PeriodConfig, weights, PassScore) có thể khiến kết quả hiển thị khác kết quả BE tính.",
         "size": 13, "color": DARK, "after": 8},
        {"t": "•  Nguyên tắc đã giữ: chỉ đọc, không sửa mã nguồn — toàn bộ kết luận kèm dẫn chiếu file:dòng trong docs/chuyen-de/loi-md-59.md.",
         "size": 13, "bold": True, "color": NAVY},
    ])
    chips = [("docs/chuyen-de/loi-md-59.md", "Báo cáo gốc (Markdown)"),
             ("docs/exports/loi-md-59.docx", "Bản Word theo mẫu DThU"),
             ("docs/exports/loi-md-59.pptx", "Bản PowerPoint theo mẫu DThU")]
    x = 0.5
    for path, label in chips:
        rect(s, x, 4.8, 4.02, 1.55, WHITE, BORDER, MSO_SHAPE.ROUNDED_RECTANGLE)
        textbox(s, x + 0.15, 4.92, 3.72, 0.45,
                [{"t": path, "size": 13, "bold": True, "color": NAVY, "align": PP_ALIGN.CENTER}])
        textbox(s, x + 0.15, 5.42, 3.72, 0.75,
                [{"t": label, "size": 11, "color": GREY, "align": PP_ALIGN.CENTER}])
        x += 4.16
    return s


def slide_thanks(prs, idx):
    s = new_slide(prs)
    rect(s, 0, 0, 13.333, 7.5, NAVY)
    rect(s, 0, 0, 13.333, 0.16, RED)
    if LOGO.exists():
        s.shapes.add_picture(str(LOGO), Inches(6.09), Inches(0.75), Inches(1.15), Inches(1.15))
    textbox(s, 1.0, 2.25, 11.33, 1.0,
            [{"t": "CẢM ƠN QUÝ THẦY CÔ ĐÃ LẮNG NGHE", "size": 30, "bold": True, "color": WHITE, "align": PP_ALIGN.CENTER}])
    textbox(s, 1.0, 3.35, 11.33, 0.7,
            [{"t": "Hỏi & Đáp", "size": 20, "bold": True, "color": SKY, "align": PP_ALIGN.CENTER}])
    rect(s, 5.66, 4.25, 2.0, 0.03, RED)
    textbox(s, 1.0, 4.55, 11.33, 1.3, [
        {"t": "Báo cáo rà soát lỗi Backend ↔ Frontend — Hệ thống Quản lý & Đăng ký Thực tập Sinh viên",
         "size": 13, "color": PALE, "align": PP_ALIGN.CENTER, "after": 6},
        {"t": "Bùi Văn Dĩ — 0023414259  |  Đại học Đồng Tháp  |  02/01/2026",
         "size": 12, "color": SKY, "align": PP_ALIGN.CENTER},
    ])
    return s


def main():
    prs = Presentation()
    prs.slide_width = Inches(13.333)
    prs.slide_height = Inches(7.5)

    slide_title(prs)
    slide_scope(prs, 2)
    slide_overview(prs, 3)
    slide_endpoints(prs, 4)
    slide_fields1(prs, 5)
    slide_fields2(prs, 6)
    slide_fields3(prs, 7)
    slide_silent1(prs, 8)
    slide_silent2(prs, 9)
    slide_priority(prs, 10)
    slide_conclusion(prs, 11)
    slide_thanks(prs, 12)

    prs.save(OUT)
    print("Saved", OUT, "with", len(prs.slides.__iter__.__self__._sldIdLst), "slides")


if __name__ == "__main__":
    main()
