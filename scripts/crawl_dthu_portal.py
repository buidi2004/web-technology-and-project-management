#!/usr/bin/env python3
"""
Crawl official articles, international cooperation news, official PDF notices, and verified photos
from Trường Đại học Đồng Tháp (https://www.dthu.edu.vn/), download images locally under
frontend/public/images/dthu/crawl/, and emit structured seed JSON for DbSeeder
(`backend/src/Internship.Infrastructure/Persistence/PortalSeed/dthu_portal_seed.json`).
"""

from __future__ import annotations

import datetime as dt
import html
import io
import json
import re
import shutil
import subprocess
import time
import urllib.error
import urllib.request
from pathlib import Path
from urllib.parse import urljoin

try:
    from PIL import Image
except ImportError:  # pragma: no cover - optional fallback if Pillow absent
    Image = None

ROOT = Path(__file__).resolve().parent.parent
IMG_DIR = ROOT / "frontend" / "public" / "images" / "dthu" / "crawl"
OUT_JSON = ROOT / "backend" / "src" / "Internship.Infrastructure" / "Persistence" / "PortalSeed" / "dthu_portal_seed.json"

BASE_URL = "https://www.dthu.edu.vn/"
HEADERS = {"User-Agent": "Mozilla/5.0 (compatible; DThU-Internship-Seeder/1.1)"}

ICON_BLOCKLIST = (
    "icon-share",
    "img/new.png",
    "img/more.png",
    "img/close.png",
    "img/dthu4s",
    "no-image",
    "logo",
)

CAMPUS_NOTICE_COVERS = [
    "/images/dthu/dthu-11.png",
    "/images/dthu/dthu-12.png",
    "/images/dthu/dthu-13.png",
    "/images/dthu/dthu-10.png",
]

GALLERY_CATEGORIES = [
    "Sinh viên thực tập",
    "Hoạt động khoa",
    "Khuôn viên DThU",
    "Hội thảo & Doanh nghiệp",
]

PDFTOTEXT_BIN = shutil.which("pdftotext")


def fetch_bytes(url: str, timeout: int = 18) -> tuple[bytes, str]:
    req = urllib.request.Request(url, headers=HEADERS)
    with urllib.request.urlopen(req, timeout=timeout) as resp:
        ctype = (resp.headers.get("Content-Type") or "").lower()
        return resp.read(), ctype


def fetch_html(url: str) -> str:
    raw, _ = fetch_bytes(url)
    return raw.decode("utf-8", errors="replace")


def detect_img_ext_and_validate(data: bytes) -> str | None:
    if len(data) < 12_000 or len(data) > 3_500_000:
        return None
    if data.startswith(b"\xff\xd8\xff"):
        ext = ".jpg"
    elif data.startswith(b"\x89PNG\r\n\x1a\n"):
        ext = ".png"
    elif data[:4] == b"RIFF" and data[8:12] == b"WEBP":
        ext = ".webp"
    else:
        return None

    if Image is not None:
        try:
            with Image.open(io.BytesIO(data)) as im:
                im.verify()
            with Image.open(io.BytesIO(data)) as im:
                w, h = im.size
            if w < 320 or h < 180:
                return None
            ratio = w / max(1, h)
            if ratio > 4.0 or ratio < 0.35:
                return None
        except Exception:
            return None

    return ext


def download_image(url: str, target_stem: str) -> str | None:
    if not url or url.lower().endswith((".avif", ".svg", ".gif")):
        return None
    if any(bad in url.lower() for bad in ICON_BLOCKLIST):
        return None
    try:
        data, _ = fetch_bytes(url, timeout=18)
    except Exception:
        return None
    ext = detect_img_ext_and_validate(data)
    if not ext:
        return None
    IMG_DIR.mkdir(parents=True, exist_ok=True)
    fname = f"{target_stem}{ext}"
    (IMG_DIR / fname).write_bytes(data)
    return f"/images/dthu/crawl/{fname}"


def clean_text_from_slice(chunk: str) -> str:
    chunk = re.sub(r'id=["\']ContentPlaceHolder1_lblContent["\']\s*>', "", chunk, flags=re.I)
    chunk = re.sub(r"<(script|style)[^>]*>.*?</\1>", "", chunk, flags=re.I | re.S)
    # Trim trailing ASP.NET social share wrapper (e.g. "Chia sẻ: <span ...")
    chunk = re.split(r"Chia sẻ:\s*<", chunk, maxsplit=1, flags=re.I)[0]
    chunk = re.sub(r"<(br|p|div|li|h[1-6]|tr)[^>]*>", "\n", chunk, flags=re.I)
    chunk = re.sub(r"</(p|div|li|h[1-6]|tr)>", "\n", chunk, flags=re.I)
    text = html.unescape(re.sub(r"<[^>]*>?", " ", chunk))
    lines = []
    for line in text.splitlines():
        normalized = re.sub(r"\s+", " ", line).strip()
        if not normalized or normalized in ("Share", "Chia sẻ", "Chia sẻ:", "<span"):
            continue
        if normalized.startswith("<"):
            continue
        lines.append(normalized)
    out_lines: list[str] = []
    for line in lines:
        if not out_lines or out_lines[-1] != line:
            out_lines.append(line)
    return "\n\n".join(out_lines).strip()


def extract_pdf_text(pdf_url: str, max_chars: int = 1400) -> str:
    if not PDFTOTEXT_BIN or not pdf_url:
        return ""
    try:
        pdf_bytes, ctype = fetch_bytes(pdf_url, timeout=18)
    except Exception:
        return ""
    if len(pdf_bytes) < 500 or len(pdf_bytes) > 6_000_000:
        return ""
    if "pdf" not in ctype and not pdf_bytes.startswith(b"%PDF"):
        return ""
    try:
        proc = subprocess.run(
            [PDFTOTEXT_BIN, "-", "-"],
            input=pdf_bytes,
            capture_output=True,
            timeout=15,
            check=False,
        )
    except Exception:
        return ""
    if proc.returncode != 0 or not proc.stdout:
        return ""
    raw_text = proc.stdout.decode("utf-8", errors="replace").replace("\x0c", "\n")
    paragraphs: list[str] = []
    current: list[str] = []
    for raw_line in raw_text.splitlines():
        line = re.sub(r"\s+", " ", raw_line).strip()
        if not line or re.fullmatch(r"[-–—\s\d/]+", line):
            if current:
                paragraphs.append(" ".join(current))
                current = []
            continue
        current.append(line)
    if current:
        paragraphs.append(" ".join(current))
    cleaned: list[str] = []
    total = 0
    for p in paragraphs:
        if len(p) < 12:
            continue
        if total + len(p) > max_chars and cleaned:
            break
        cleaned.append(p[:max_chars] if not cleaned else p)
        total += len(p)
    return "\n\n".join(cleaned).strip()


def classify_news(title: str, is_notice_page: bool) -> str:
    if is_notice_page:
        return "Thông báo"
    tl = title.lower()
    if any(k in tl for k in ("tọa đàm", "hội thảo", "chuyên đề", "tập huấn")):
        return "Hội thảo"
    if tl.startswith(("thông báo", "kế hoạch", "quyết định", "thư mời")):
        return "Thông báo"
    if any(k in tl for k in ("khai mạc", "khai giảng", "hội thao", "tuyên dương", "trao giải", "kỷ niệm", "cuộc thi", "thử thách", "lễ ")):
        return "Sự kiện"
    return "Tin tức"


def classify_gallery(title: str, idmn: int) -> str:
    tl = title.lower()
    if idmn == 1 or any(k in tl for k in ("doanh nghiệp", "công ty", "tuyển dụng", "hợp tác", "viện ", "quốc tế", "tọa đàm", "hội thảo")):
        return "Hội thảo & Doanh nghiệp"
    if any(k in tl for k in ("sinh viên", "học viên", "hội thao", "thử thách", "tuyên dương")):
        return "Sinh viên thực tập"
    if any(k in tl for k in ("khuôn viên", "thư viện", "khai mạc", "kỷ niệm")):
        return "Khuôn viên DThU"
    return "Hoạt động khoa"


def parse_date_iso(sub_text: str) -> tuple[str, str]:
    m = re.search(r"(\d{2})/(\d{2})/(\d{4})", sub_text)
    if not m:
        return "2026-12-01T08:00:00Z", "12/2026"
    day, month, year = int(m.group(1)), int(m.group(2)), int(m.group(3))
    try:
        parsed = dt.datetime(year, month, day, 8, 0, 0, tzinfo=dt.timezone.utc)
        if parsed > dt.datetime(2026, 12, 16, 23, 59, tzinfo=dt.timezone.utc):
            parsed = dt.datetime(2026, 12, 15, 8, 0, 0, tzinfo=dt.timezone.utc)
        return parsed.strftime("%Y-%m-%dT%H:%M:%SZ"), f"{parsed.month:02d}/{parsed.year}"
    except ValueError:
        return "2026-12-01T08:00:00Z", "12/2026"


def normalize_title(title: str) -> str:
    t = re.sub(r"\s+", " ", html.unescape(title)).strip()
    letters = [c for c in t if c.isalpha()]
    if letters and sum(1 for c in letters if c.isupper()) / len(letters) > 0.78 and len(t) > 25:
        t = t.capitalize()
        for acr in ("ĐH ", "ĐHĐT", "DThU", "TP.", "HCM", "STEM", "HSK", "ERASMUS+", "NAFOSTED", "INTENSE", "AI", "CNTT", "TTCS", "TTTN"):
            t = re.sub(re.escape(acr), acr, t, flags=re.I)
    return t


def embed_inline_images(body: str, title: str, extra_local_images: list[str]) -> str:
    if not extra_local_images:
        return body
    paras = [p.strip() for p in body.split("\n\n") if p.strip()]
    if not paras:
        return body

    result: list[str] = []
    # Distribute up to 2 extra images naturally across the body
    if len(paras) >= 4 and len(extra_local_images) >= 2:
        p1_idx = 1
        p2_idx = max(2, len(paras) - 2)
        for i, p in enumerate(paras):
            result.append(p)
            if i == p1_idx:
                result.append(f"![Hình ảnh hoạt động — {title}]({extra_local_images[0]})")
            elif i == p2_idx:
                result.append(f"![Khoảnh khắc sự kiện — {title}]({extra_local_images[1]})")
    elif len(paras) >= 2:
        insert_after = min(1, len(paras) - 1)
        for i, p in enumerate(paras):
            result.append(p)
            if i == insert_after:
                result.append(f"![Hình ảnh hoạt động — {title}]({extra_local_images[0]})")
        for idx_extra, img_path in enumerate(extra_local_images[1:], start=2):
            result.append(f"![Hình ảnh {idx_extra} — {title}]({img_path})")
    else:
        result.extend(paras)
        for idx_extra, img_path in enumerate(extra_local_images, start=1):
            result.append(f"![Hình ảnh {idx_extra} — {title}]({img_path})")

    return "\n\n".join(result)


def parse_eview(idp: int, idmn: int, thumb_url: str | None) -> dict | None:
    url = f"{BASE_URL}eView.aspx?idp={idp}&idmn={idmn}"
    try:
        raw = fetch_html(url)
    except Exception:
        return None

    t_m = re.search(r'id="ContentPlaceHolder1_lblTitle"[^>]*>(.*?)</span>', raw, re.S | re.I)
    d_m = re.search(r'id="ContentPlaceHolder1_lblSubTitle"[^>]*>(.*?)</span>', raw, re.S | re.I)
    if not t_m:
        return None
    title = normalize_title(re.sub(r"<[^>]+>", "", t_m.group(1)))
    if len(title) < 12 or title.lower().startswith("tin tức"):
        return None

    sub = re.sub(r"<[^>]+>", " ", d_m.group(1)) if d_m else ""
    published_iso, taken_at = parse_date_iso(sub)

    i1 = raw.find('id="ContentPlaceHolder1_lblContent"')
    i2 = raw.find('id="ContentPlaceHolder1_Label2"', i1) if i1 >= 0 else -1
    if i1 < 0 or i2 <= i1:
        return None
    slice_html = raw[i1:i2]

    body = clean_text_from_slice(slice_html)
    if len(body) < 120:
        return None

    raw_imgs = [urljoin(BASE_URL, html.unescape(u)) for u in re.findall(r'<img[^>]+src=["\']([^"\']+)["\']', slice_html, re.I)]
    content_imgs: list[str] = []
    for u in raw_imgs:
        if any(bad in u.lower() for bad in ICON_BLOCKLIST):
            continue
        if u not in content_imgs:
            content_imgs.append(u)
    if thumb_url and thumb_url not in content_imgs:
        content_imgs.append(thumb_url)

    first_para = body.split("\n\n")[0]
    if len(first_para) > 260:
        cut = first_para[:257].rsplit(" ", 1)[0]
        summary = cut + "…"
    else:
        summary = first_para

    author = "Phòng Hợp tác Quốc tế · DThU" if idmn == 1 else "Trường Đại học Đồng Tháp"

    return {
        "idp": idp,
        "idmn": idmn,
        "url": url,
        "title": title,
        "category": classify_news(title, is_notice_page=False),
        "summary": summary,
        "body": body,
        "publishedAt": published_iso,
        "takenAt": taken_at,
        "authorName": author,
        "candidateImages": content_imgs,
    }


def parse_nview(nid: int, cover_idx: int) -> dict | None:
    url = f"{BASE_URL}nView.aspx?id={nid}"
    try:
        raw = fetch_html(url)
    except Exception:
        return None

    t_m = re.search(r'id="ContentPlaceHolder1_lblTitle"[^>]*>(.*?)</span>', raw, re.S | re.I)
    d_m = re.search(r'id="ContentPlaceHolder1_lblSubTitle"[^>]*>(.*?)</span>', raw, re.S | re.I)
    if not t_m:
        return None
    title = normalize_title(re.sub(r"<[^>]+>", "", t_m.group(1)))
    if len(title) < 12 or title.lower().startswith("thông báo chung"):
        return None

    sub = re.sub(r"<[^>]+>", " ", d_m.group(1)) if d_m else ""
    published_iso, _ = parse_date_iso(sub)
    date_display = sub.strip() or published_iso[:10]

    pdf_m = re.search(r'href=["\']([^"\']*?notice/\d+\.pdf[^"\']*)["\']', raw, re.I)
    if pdf_m:
        pdf_url = urljoin(BASE_URL, html.unescape(pdf_m.group(1)))
    else:
        pdf_url = f"https://dthu.edu.vn/mainpage/notice/{nid}.pdf"

    extracted = extract_pdf_text(pdf_url)
    if len(extracted) >= 120:
        body_text = (
            f"{extracted}\n\n"
            f"Xem văn bản chính thức (PDF): [Tải thông báo PDF (ĐH Đồng Tháp)]({pdf_url})"
        )
        summary = f"Thông báo chính thức từ Trường Đại học Đồng Tháp ({date_display}): {title}."
    else:
        body_text = (
            f"Trường Đại học Đồng Tháp ban hành văn bản thông báo chính thức: {title} (ngày ban hành: {date_display}).\n\n"
            f"Sinh viên, giảng viên và các đơn vị liên quan vui lòng xem chi tiết nội dung văn bản gốc dạng PDF do Nhà trường phát hành bên dưới.\n\n"
            f"Xem văn bản chính thức (PDF): [Tải thông báo PDF (ĐH Đồng Tháp)]({pdf_url})"
        )
        summary = f"Văn bản thông báo chính thức của Trường Đại học Đồng Tháp ({date_display}). Xem và tải tệp PDF gốc bên trong bài viết."

    if len(summary) > 260:
        summary = summary[:257].rsplit(" ", 1)[0] + "…"

    return {
        "title": title,
        "category": "Thông báo",
        "summary": summary,
        "content": body_text,
        "imageUrl": CAMPUS_NOTICE_COVERS[cover_idx % len(CAMPUS_NOTICE_COVERS)],
        "publishedAt": published_iso,
        "isFeatured": cover_idx == 0,
        "authorName": "Phòng Hành chính - Tổng hợp · DThU",
    }


def main() -> None:
    if IMG_DIR.exists():
        for f in IMG_DIR.iterdir():
            if f.is_file():
                f.unlink()

    discovered_main: dict[int, str | None] = {}
    discovered_coop: dict[int, str | None] = {}
    discovered_notices: set[int] = set()

    for page_url in [BASE_URL, f"{BASE_URL}News.aspx?idmn=0", f"{BASE_URL}News.aspx?idmn=1"]:
        raw = fetch_html(page_url)
        for m in re.finditer(r'eView\.aspx\?idp=(\d+)(?:&amp;|&)?(?:idmn=(\d+))?', raw, re.I):
            idp = int(m.group(1))
            idmn = int(m.group(2)) if m.group(2) else (1 if "idmn=1" in page_url else 0)
            ctx = raw[max(0, m.start() - 350):min(len(raw), m.end() + 250)]
            th = re.search(r'src=["\']([^"\']*EventNews/mi[^"\']+)["\']', ctx, re.I)
            thumb = urljoin(BASE_URL, html.unescape(th.group(1))) if th else None
            target_map = discovered_coop if idmn == 1 else discovered_main
            if idp not in target_map or (target_map[idp] is None and thumb is not None):
                target_map[idp] = thumb

        for nm in re.finditer(r'nView\.aspx\?id=(\d+)', raw, re.I):
            discovered_notices.add(int(nm.group(1)))

    for idp in range(2415, 2375, -1):
        discovered_main.setdefault(idp, None)
    for idp in range(2187, 2135, -1):
        discovered_coop.setdefault(idp, None)
    for nid in range(1505, 1475, -1):
        discovered_notices.add(nid)

    main_ids = sorted(discovered_main.keys(), reverse=True)
    coop_ids = sorted(discovered_coop.keys(), reverse=True)
    notice_ids = sorted(discovered_notices, reverse=True)
    print(f"Discovered candidates -> idmn=0: {len(main_ids)}, idmn=1: {len(coop_ids)}, notices: {len(notice_ids)}")

    news_items: list[dict] = []
    gallery_items: list[dict] = []
    seen_titles: set[str] = set()
    used_gallery_urls: set[str] = set()
    total_img_bytes = 0

    def process_eview_batch(ids: list[int], thumb_map: dict[int, str | None], idmn: int, max_articles: int, max_gallery: int) -> int:
        nonlocal total_img_bytes
        added = 0
        for idp in ids:
            if added >= max_articles:
                break
            art = parse_eview(idp, idmn, thumb_map.get(idp))
            time.sleep(0.1)
            if not art:
                continue
            tkey = art["title"].lower()
            if tkey in seen_titles:
                continue

            downloaded_local: list[str] = []
            for idx, img_url in enumerate(art["candidateImages"][:6]):
                if total_img_bytes > 28_000_000:
                    break
                local_path = download_image(img_url, f"dthu-{idp}-{idx + 1}")
                if local_path:
                    disk_file = ROOT / "frontend" / "public" / local_path.lstrip("/")
                    total_img_bytes += disk_file.stat().st_size
                    downloaded_local.append(local_path)
                if len(downloaded_local) >= 3:
                    break

            cover = downloaded_local[0] if downloaded_local else CAMPUS_NOTICE_COVERS[idp % len(CAMPUS_NOTICE_COVERS)]
            extra_imgs = downloaded_local[1:]
            full_content = embed_inline_images(art["body"], art["title"], extra_imgs)

            seen_titles.add(tkey)
            news_items.append({
                "title": art["title"],
                "category": art["category"],
                "summary": art["summary"],
                "content": full_content,
                "imageUrl": cover,
                "publishedAt": art["publishedAt"],
                "isFeatured": len(news_items) < 6,
                "authorName": art["authorName"],
            })
            added += 1

            added_for_art = 0
            for lp in downloaded_local:
                if lp in used_gallery_urls or len(gallery_items) >= max_gallery:
                    continue
                used_gallery_urls.add(lp)
                suffix = "" if added_for_art == 0 else f" (Ảnh {added_for_art + 1})"
                gallery_items.append({
                    "title": f"{art['title']}{suffix}",
                    "category": classify_gallery(art["title"], art["idmn"]),
                    "caption": art["summary"],
                    "imageUrl": lp,
                    "takenAt": art["takenAt"],
                })
                added_for_art += 1
                if added_for_art >= 2:
                    break
        return added

    # Section A: Tin tức & Sự kiện (idmn=0) — reserve gallery room for idmn=1
    count_main = process_eview_batch(main_ids, discovered_main, idmn=0, max_articles=34, max_gallery=36)
    # Section B: Hợp tác quốc tế & Doanh nghiệp (idmn=1)
    count_coop = process_eview_batch(coop_ids, discovered_coop, idmn=1, max_articles=14, max_gallery=52)

    # Section C: Thông báo chính thức (nView.aspx)
    count_notices = 0
    for nid in notice_ids:
        if count_notices >= 12:
            break
        notice = parse_nview(nid, count_notices)
        time.sleep(0.1)
        if not notice:
            continue
        tkey = notice["title"].lower()
        if tkey in seen_titles:
            continue
        seen_titles.add(tkey)
        news_items.append(notice)
        count_notices += 1

    # Retain EVERY crawl image referenced by cover, gallery, OR inline article content
    referenced: set[str] = {n["imageUrl"] for n in news_items} | {g["imageUrl"] for g in gallery_items}
    for n in news_items:
        for ref in re.findall(r"/images/dthu/crawl/[^\s\)\"\']+", n["content"]):
            referenced.add(ref)

    if IMG_DIR.exists():
        for f in IMG_DIR.iterdir():
            rel = f"/images/dthu/crawl/{f.name}"
            if rel not in referenced:
                f.unlink()

    OUT_JSON.parent.mkdir(parents=True, exist_ok=True)
    payload = {
        "source": BASE_URL,
        "crawledAt": dt.datetime.now(dt.timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"),
        "news": news_items,
        "gallery": gallery_items,
    }
    OUT_JSON.write_text(json.dumps(payload, ensure_ascii=False, indent=2), encoding="utf-8")

    cats: dict[str, int] = {}
    inline_count = 0
    for n in news_items:
        cats[n["category"]] = cats.get(n["category"], 0) + 1
        if "/images/dthu/crawl/" in n["content"]:
            inline_count += 1
    gcats: dict[str, int] = {}
    for g in gallery_items:
        gcats[g["category"]] = gcats.get(g["category"], 0) + 1
    actual_bytes = sum(f.stat().st_size for f in IMG_DIR.iterdir() if f.is_file()) if IMG_DIR.exists() else 0
    print(
        f"\nCRAWL COMPLETE: main={count_main}, coop(idmn=1)={count_coop}, notices(nView)={count_notices}, "
        f"total_news={len(news_items)} {cats}, inline_photo_articles={inline_count}"
    )
    print(f"GALLERY: {len(gallery_items)} {gcats}")
    print(f"LOCAL IMAGES: {len(list(IMG_DIR.iterdir()))} files, {actual_bytes / (1024*1024):.2f} MB")
    print(f"OUTPUT JSON: {OUT_JSON}")


if __name__ == "__main__":
    main()
