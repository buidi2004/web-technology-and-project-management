# -*- coding: utf-8 -*-
"""Render all crisp vector SVG diagrams from common.py to high-DPI PNGs
using headless Google Chrome for embedding into the 30-slide PPTX deck."""
from __future__ import annotations

import subprocess
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from common import (
    CHROME_EXE, ROOT, WIN_TMP, load_author_stats, svg_author_bar_chart,
    svg_blockchain_seq, svg_cicd_dag, svg_clean_arch, svg_context_diagram,
    svg_deploy_topology, svg_erd_core, svg_gantt_16w, svg_git_branch_flow,
    svg_internship_lifecycle, svg_load_chart, svg_ocr_pipeline,
    svg_rag_pipeline, svg_use_case, svg_wbs_tree,
)

OUT_DIR = ROOT / "scripts/reports/_assets"
OUT_DIR.mkdir(parents=True, exist_ok=True)


def render_svg(name: str, svg: str, width: int, height: int) -> Path:
    html = (
        f'<!DOCTYPE html><html><head><meta charset="utf-8">'
        f'<style>html,body{{margin:0;padding:12px;background:#ffffff;overflow:hidden;}}'
        f'svg{{width:{width}px!important;max-width:none!important;height:auto!important;display:block;}}</style>'
        f'</head><body>{svg}</body></html>'
    )
    tmp_html = WIN_TMP / f"_diag_{name}.html"
    tmp_png = WIN_TMP / f"_diag_{name}.png"
    tmp_html.write_text(html, encoding="utf-8")
    win_uri = f"file:///C:/Users/buidi/AppData/Local/Temp/_diag_{name}.html"
    win_png = f"C:\\Users\\buidi\\AppData\\Local\\Temp\\_diag_{name}.png"
    subprocess.run(
        [
            CHROME_EXE, "--headless=new", "--disable-gpu", "--no-sandbox",
            "--force-device-scale-factor=2",
            f"--window-size={width + 28},{height + 28}",
            f"--screenshot={win_png}", win_uri,
        ],
        stdin=subprocess.DEVNULL, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, check=True,
    )
    out = OUT_DIR / f"{name}.png"
    out.write_bytes(tmp_png.read_bytes())
    return out


def main():
    stats = load_author_stats(all_refs=True)
    jobs = [
        ("context", svg_context_diagram(), 720, 286),
        ("usecase", svg_use_case(), 680, 294),
        ("wbs", svg_wbs_tree(), 720, 248),
        ("gantt", svg_gantt_16w(), 705, 266),
        ("gitflow", svg_git_branch_flow(), 710, 250),
        ("authors", svg_author_bar_chart(stats), 735, 190),
        ("cicd", svg_cicd_dag(), 740, 278),
        ("clean_arch", svg_clean_arch(), 720, 170),
        ("erd", svg_erd_core(), 720, 214),
        ("lifecycle", svg_internship_lifecycle(), 702, 150),
        ("blockchain", svg_blockchain_seq(), 680, 222),
        ("rag", svg_rag_pipeline(), 702, 148),
        ("ocr", svg_ocr_pipeline(), 702, 116),
        ("load", svg_load_chart(), 680, 182),
        ("deploy", svg_deploy_topology(), 716, 216),
    ]
    for name, svg, w, h in jobs:
        p = render_svg(name, svg, w, h)
        print(f"OK: {p.name} ({p.stat().st_size // 1024} KB)")


if __name__ == "__main__":
    main()
