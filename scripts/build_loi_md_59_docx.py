#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Build docs/exports/loi-md-59.docx from docs/chuyen-de/loi-md-59.md following the DThU thesis sample style
(Times New Roman 13pt, A4, margins 3-2-2-2 cm, line spacing 1.3, blue tables, page numbers)."""
from __future__ import annotations

import re
from pathlib import Path

from docx import Document
from docx.enum.table import WD_TABLE_ALIGNMENT, WD_ALIGN_VERTICAL
from docx.enum.text import WD_ALIGN_PARAGRAPH, WD_BREAK
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Cm, Pt, RGBColor

ROOT = Path(__file__).resolve().parent.parent
MD = ROOT / "docs" / "chuyen-de" / "loi-md-59.md"
OUT = ROOT / "docs" / "exports" / "loi-md-59.docx"

FONT = "Times New Roman"
NAVY = RGBColor(0x00, 0x3B, 0x73)
BLUE = RGBColor(0x00, 0x68, 0xB7)
CODE = RGBColor(0x1F, 0x4E, 0x79)
GREY = RGBColor(0x47, 0x55, 0x69)


def set_font(run, size=13.0, bold=False, italic=False, color=None, name=FONT):
    run.font.name = name
    run.font.size = Pt(size)
    run.font.bold = bold
    run.font.italic = italic
    if color is not None:
        run.font.color.rgb = color
    rpr = run._element.get_or_add_rPr()
    rfonts = rpr.find(qn("w:rFonts"))
    if rfonts is None:
        rfonts = OxmlElement("w:rFonts")
        rpr.insert(0, rfonts)
    for attr in ("w:ascii", "w:hAnsi", "w:cs", "w:eastAsia"):
        rfonts.set(qn(attr), name)


def para(doc_or_cell, text="", size=13.0, bold=False, italic=False, color=None,
         align=WD_ALIGN_PARAGRAPH.JUSTIFY, before=0.0, after=6.0, spacing=1.3,
         left=0.0, first=0.0, keep_next=False):
    p = doc_or_cell.add_paragraph()
    p.alignment = align
    pf = p.paragraph_format
    pf.space_before = Pt(before)
    pf.space_after = Pt(after)
    pf.line_spacing = spacing
    pf.left_indent = Cm(left)
    pf.first_line_indent = Cm(first)
    if keep_next:
        pf.keep_with_next = True
    if text:
        set_font(p.add_run(text), size=size, bold=bold, italic=italic, color=color)
    return p


INLINE_RE = re.compile(r"(\*\*[^*]+\*\*|`[^`]+`)")


def add_inline(p, text, size=13.0, base_bold=False, color=None):
    """Render **bold** and `code` spans inside a paragraph."""
    for part in INLINE_RE.split(text):
        if not part:
            continue
        if part.startswith("**") and part.endswith("**") and len(part) > 4:
            set_font(p.add_run(part[2:-2]), size=size, bold=True, color=color)
        elif part.startswith("`") and part.endswith("`") and len(part) > 2:
            set_font(p.add_run(part[1:-1]), size=size - 1.5, bold=base_bold,
                     color=CODE, name="Consolas")
        else:
            set_font(p.add_run(part), size=size, bold=base_bold, color=color)


def shade(cell, hex_fill):
    tcpr = cell._tc.get_or_add_tcPr()
    shd = OxmlElement("w:shd")
    shd.set(qn("w:val"), "clear")
    shd.set(qn("w:color"), "auto")
    shd.set(qn("w:fill"), hex_fill)
    tcpr.append(shd)


def set_cell_margins(cell, top=60, bottom=60, left=90, right=90):
    tcpr = cell._tc.get_or_add_tcPr()
    mar = OxmlElement("w:tcMar")
    for k, v in (("top", top), ("bottom", bottom), ("left", left), ("right", right)):
        el = OxmlElement(f"w:{k}")
        el.set(qn("w:w"), str(v))
        el.set(qn("w:type"), "dxa")
        mar.append(el)
    tcpr.append(mar)


def table_borders(table, color="9FB6CD", sz=4):
    tblpr = table._tbl.tblPr
    borders = OxmlElement("w:tblBorders")
    for edge in ("top", "left", "bottom", "right", "insideH", "insideV"):
        el = OxmlElement(f"w:{edge}")
        el.set(qn("w:val"), "single")
        el.set(qn("w:sz"), str(sz))
        el.set(qn("w:space"), "0")
        el.set(qn("w:color"), color)
        borders.append(el)
    tblpr.append(borders)


def add_page_number_footer(section, start_at=1):
    footer = section.footer
    footer.is_linked_to_previous = False
    p = footer.paragraphs[0] if footer.paragraphs else footer.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    run = p.add_run()
    set_font(run, size=11, color=GREY)
    fld_begin = OxmlElement("w:fldChar")
    fld_begin.set(qn("w:fldCharType"), "begin")
    instr = OxmlElement("w:instrText")
    instr.set(qn("xml:space"), "preserve")
    instr.text = " PAGE "
    fld_end = OxmlElement("w:fldChar")
    fld_end.set(qn("w:fldCharType"), "end")
    run._r.append(fld_begin)
    run._r.append(instr)
    run._r.append(fld_end)
    sectpr = section._sectPr
    pg = sectpr.find(qn("w:pgNumType"))
    if pg is None:
        pg = OxmlElement("w:pgNumType")
        sectpr.append(pg)
    pg.set(qn("w:start"), str(start_at))


def setup_section(section, numbered=False):
    section.page_width = Cm(21.0)
    section.page_height = Cm(29.7)
    section.left_margin = Cm(3.0)
    section.right_margin = Cm(2.0)
    section.top_margin = Cm(2.0)
    section.bottom_margin = Cm(2.0)
    section.header_distance = Cm(1.27)
    section.footer_distance = Cm(1.27)
    if numbered:
        add_page_number_footer(section)


def build_cover(doc):
    para(doc, "TRƯỜNG ĐẠI HỌC ĐỒNG THÁP", size=15, bold=True, color=NAVY,
         align=WD_ALIGN_PARAGRAPH.CENTER, before=18, after=2)
    para(doc, "KHOA CÔNG NGHỆ VÀ KỸ THUẬT", size=14, bold=True, color=BLUE,
         align=WD_ALIGN_PARAGRAPH.CENTER, after=6)
    para(doc, "______________________________", size=12, color=GREY,
         align=WD_ALIGN_PARAGRAPH.CENTER, after=48)

    p = para(doc, align=WD_ALIGN_PARAGRAPH.CENTER, after=6)
    set_font(p.add_run("BÁO CÁO RÀ SOÁT LỖI"), size=15, bold=True, color=BLUE)
    p = para(doc, align=WD_ALIGN_PARAGRAPH.CENTER, after=18)
    set_font(p.add_run("BACKEND ↔ FRONTEND"), size=22, bold=True, color=NAVY)
    para(doc, "Hệ thống Web Quản lý & Đăng ký Thực tập Sinh viên",
         size=15, bold=True, align=WD_ALIGN_PARAGRAPH.CENTER, after=6)
    para(doc, "(Chỉ đọc — không sửa mã nguồn)",
         size=12.5, italic=True, color=GREY, align=WD_ALIGN_PARAGRAPH.CENTER, after=36)

    info = [
        ("Ngày rà soát", "02/01/2026"),
        ("Phạm vi", "Backend API ↔ Giao diện Frontend"),
        ("Người thực hiện", "Bùi Văn Dĩ — 0023414259"),
        ("Ngành / Lớp", "Khoa học máy tính — ĐHCNTT23A-CS"),
        ("Loại tài liệu", "Báo cáo kiểm tra đối chiếu (audit)"),
    ]
    t = doc.add_table(rows=0, cols=2)
    t.alignment = WD_TABLE_ALIGNMENT.CENTER
    t.autofit = False
    for k, v in info:
        row = t.add_row()
        row.cells[0].width = Cm(4.4)
        row.cells[1].width = Cm(9.0)
        for cell, txt, bold in ((row.cells[0], k, False), (row.cells[1], v, True)):
            cell.vertical_alignment = WD_ALIGN_VERTICAL.CENTER
            set_cell_margins(cell, 70, 70, 100, 100)
            p = cell.paragraphs[0]
            p.alignment = WD_ALIGN_PARAGRAPH.LEFT
            p.paragraph_format.space_after = Pt(0)
            p.paragraph_format.line_spacing = 1.2
            set_font(p.add_run(txt), size=12.5, bold=bold, color=NAVY if bold else GREY)
        shade(row.cells[0], "EAF4FB")
        shade(row.cells[1], "FFFFFF")
    table_borders(t, "B8CCE4")

    para(doc, "", after=0)
    para(doc, "Đồng Tháp, tháng 01 năm 2026", size=12.5, italic=True, color=GREY,
         align=WD_ALIGN_PARAGRAPH.CENTER, before=48)


def parse_md_blocks(md_text):
    """Yield blocks: ('h2', text), ('quote', [lines]), ('table', [rows]), ('ol', [(num, text, subs)]), ('ul', [text])."""
    lines = md_text.splitlines()
    i = 0
    blocks = []
    while i < len(lines):
        line = lines[i].rstrip()
        s = line.strip()
        if not s or s == "---":
            i += 1
            continue
        if s.startswith("# ") and not s.startswith("## "):
            i += 1
            continue
        if s.startswith("## "):
            blocks.append(("h2", s[3:].strip()))
            i += 1
            continue
        if s.startswith("> "):
            quote = []
            while i < len(lines) and lines[i].strip().startswith(">"):
                quote.append(lines[i].strip().lstrip(">").strip())
                i += 1
            blocks.append(("quote", quote))
            continue
        if s.startswith("|"):
            rows = []
            while i < len(lines) and lines[i].strip().startswith("|"):
                cells = [c.strip() for c in lines[i].strip().strip("|").split("|")]
                if not all(re.fullmatch(r":?-{2,}:?", c) for c in cells):
                    rows.append(cells)
                i += 1
            blocks.append(("table", rows))
            continue
        m = re.match(r"^(\d+)\.\s+(.*)$", s)
        if m:
            items = []
            while i < len(lines):
                mm = re.match(r"^(\d+)\.\s+(.*)$", lines[i].strip())
                if not mm:
                    break
                subs = []
                i += 1
                while i < len(lines):
                    sub = lines[i]
                    if re.match(r"^\s{2,}-\s+", sub):
                        subs.append(re.sub(r"^\s*-\s+", "", sub.strip()))
                        i += 1
                    else:
                        break
                items.append((mm.group(1), mm.group(2), subs))
            blocks.append(("ol", items))
            continue
        if s.startswith("- "):
            items = []
            while i < len(lines) and lines[i].strip().startswith("- "):
                items.append(lines[i].strip()[2:])
                i += 1
            blocks.append(("ul", items))
            continue
        # plain paragraph
        ptext = s
        i += 1
        blocks.append(("p", ptext))
    return blocks


def add_heading(doc, text):
    p = doc.add_paragraph()
    p.paragraph_format.space_before = Pt(14)
    p.paragraph_format.space_after = Pt(6)
    p.paragraph_format.keep_with_next = True
    p.paragraph_format.line_spacing = 1.2
    set_font(p.add_run(text), size=14.5, bold=True, color=NAVY)
    pbdr = OxmlElement("w:pBdr")
    bottom = OxmlElement("w:bottom")
    bottom.set(qn("w:val"), "single")
    bottom.set(qn("w:sz"), "12")
    bottom.set(qn("w:space"), "3")
    bottom.set(qn("w:color"), "0068B7")
    pbdr.append(bottom)
    p._p.get_or_add_pPr().append(pbdr)
    return p


def add_blockquote(doc, lines):
    tbl = doc.add_table(rows=1, cols=1)
    tbl.alignment = WD_TABLE_ALIGNMENT.CENTER
    tbl.autofit = False
    cell = tbl.rows[0].cells[0]
    cell.width = Cm(16.0)
    shade(cell, "EAF4FB")
    set_cell_margins(cell, 90, 90, 140, 140)
    tcpr = cell._tc.get_or_add_tcPr()
    borders = OxmlElement("w:tcBorders")
    for edge, sz, color in (("left", 24, "0068B7"), ("top", 4, "D0E3F5"),
                            ("bottom", 4, "D0E3F5"), ("right", 4, "D0E3F5")):
        el = OxmlElement(f"w:{edge}")
        el.set(qn("w:val"), "single")
        el.set(qn("w:sz"), str(sz))
        el.set(qn("w:space"), "0")
        el.set(qn("w:color"), color)
        borders.append(el)
    tcpr.append(borders)
    first = True
    for ln in lines:
        p = cell.paragraphs[0] if first else cell.add_paragraph()
        first = False
        p.alignment = WD_ALIGN_PARAGRAPH.LEFT
        p.paragraph_format.space_after = Pt(2)
        p.paragraph_format.line_spacing = 1.25
        add_inline(p, ln, size=11.5, color=GREY)
    para(doc, "", after=2)


def add_table(doc, rows):
    if not rows:
        return
    ncols = len(rows[0])
    tbl = doc.add_table(rows=0, cols=ncols)
    tbl.alignment = WD_TABLE_ALIGNMENT.CENTER
    tbl.autofit = False
    table_borders(tbl)
    tblpr = tbl._tbl.tblPr
    layout = OxmlElement("w:tblLayout")
    layout.set(qn("w:type"), "fixed")
    tblpr.append(layout)
    tblw = OxmlElement("w:tblW")
    tblw.set(qn("w:w"), str(int(16.0 * 567)))
    tblw.set(qn("w:type"), "dxa")
    tblpr.append(tblw)
    widths = [Cm(1.2), Cm(5.3), Cm(4.7), Cm(4.8)]
    if ncols != 4:
        widths = [Cm(16.0 / ncols)] * ncols
    for ri, row in enumerate(rows):
        r = tbl.add_row()
        for ci, txt in enumerate(row):
            cell = r.cells[ci]
            cell.width = widths[ci]
            cell.vertical_alignment = WD_ALIGN_VERTICAL.CENTER
            set_cell_margins(cell, 70, 70, 90, 90)
            if ri == 0:
                shade(cell, "0068B7")
            elif ri % 2 == 0:
                shade(cell, "F2F8FD")
            p = cell.paragraphs[0]
            p.alignment = WD_ALIGN_PARAGRAPH.CENTER if ci == 0 or ri == 0 else WD_ALIGN_PARAGRAPH.LEFT
            p.paragraph_format.space_after = Pt(0)
            p.paragraph_format.line_spacing = 1.2
            if ri == 0:
                set_font(p.add_run(txt), size=11, bold=True, color=RGBColor(0xFF, 0xFF, 0xFF))
            else:
                add_inline(p, txt, size=10.5)
    # repeat header row
    trpr = tbl.rows[0]._tr.get_or_add_trPr()
    hdr = OxmlElement("w:tblHeader")
    hdr.set(qn("w:val"), "true")
    trpr.append(hdr)
    para(doc, "", after=4)


def build_body(doc, md_text):
    blocks = parse_md_blocks(md_text)
    for kind, payload in blocks:
        if kind == "h2":
            add_heading(doc, payload)
        elif kind == "quote":
            add_blockquote(doc, payload)
        elif kind == "table":
            add_table(doc, payload)
        elif kind == "ol":
            for num, text, subs in payload:
                p = doc.add_paragraph()
                p.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
                pf = p.paragraph_format
                pf.left_indent = Cm(0.8)
                pf.first_line_indent = Cm(-0.8)
                pf.space_before = Pt(3)
                pf.space_after = Pt(4)
                pf.line_spacing = 1.3
                set_font(p.add_run(f"{num}. "), size=13, bold=True, color=BLUE)
                add_inline(p, text, size=13)
                for sub in subs:
                    sp = doc.add_paragraph()
                    sp.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
                    spf = sp.paragraph_format
                    spf.left_indent = Cm(1.3)
                    spf.first_line_indent = Cm(-0.45)
                    spf.space_before = Pt(1)
                    spf.space_after = Pt(2)
                    spf.line_spacing = 1.25
                    set_font(sp.add_run("•  "), size=12, bold=True, color=BLUE)
                    add_inline(sp, sub, size=12)
        elif kind == "ul":
            for item in payload:
                p = doc.add_paragraph()
                p.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
                pf = p.paragraph_format
                pf.left_indent = Cm(0.8)
                pf.first_line_indent = Cm(-0.45)
                pf.space_before = Pt(1)
                pf.space_after = Pt(3)
                pf.line_spacing = 1.3
                set_font(p.add_run("•  "), size=12.5, bold=True, color=BLUE)
                add_inline(p, item, size=13)
        elif kind == "p":
            p = doc.add_paragraph()
            p.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
            p.paragraph_format.space_after = Pt(6)
            p.paragraph_format.line_spacing = 1.3
            add_inline(p, payload, size=13)


def main():
    md_text = MD.read_text(encoding="utf-8")
    doc = Document()
    style = doc.styles["Normal"]
    style.font.name = FONT
    style.font.size = Pt(13)
    style.element.rPr.rFonts.set(qn("w:eastAsia"), FONT)

    cover_sec = doc.sections[0]
    setup_section(cover_sec, numbered=False)
    build_cover(doc)

    body_sec = doc.add_section()
    setup_section(body_sec, numbered=True)
    build_body(doc, md_text)

    doc.save(OUT)
    print("Saved", OUT)


if __name__ == "__main__":
    main()
