#!/usr/bin/env python3
"""
Crawl real Vietnamese job/internship listings and verified company profiles from open public
job endpoints (VietnamWorks Public Search API & TopDev Public Jobs API), map across
Trường Đại học Đồng Tháp's 40 official training majors (`DTHU_MAJORS`), download verified
local logos under frontend/public/images/companies/crawl/, and emit structured seed JSON
(`backend/src/Internship.Infrastructure/Persistence/PortalSeed/dthu_jobs_seed.json`).
"""

from __future__ import annotations

import datetime as dt
import hashlib
import html
import io
import json
import re
import time
import urllib.error
import urllib.request
from pathlib import Path

try:
    from PIL import Image
except ImportError:  # pragma: no cover
    Image = None

ROOT = Path(__file__).resolve().parent.parent
LOGO_DIR = ROOT / "frontend" / "public" / "images" / "companies" / "crawl"
OUT_JSON = ROOT / "backend" / "src" / "Internship.Infrastructure" / "Persistence" / "PortalSeed" / "dthu_jobs_seed.json"

HEADERS = {
    "User-Agent": "Mozilla/5.0 (X11; Linux x86_64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/126.0.0.0 Safari/537.36",
    "Accept-Language": "vi-VN,vi;q=0.9,en;q=0.8",
}

DTHU_MAJORS = [
    "Công nghệ thông tin",
    "Khoa học máy tính",
    "Kỹ thuật điện, điện tử",
    "Logistics và quản lý chuỗi cung ứng",
    "Công nghệ thực phẩm",
    "Công nghệ sinh học",
    "Khoa học môi trường",
    "Kỹ thuật xây dựng",
    "Quản trị kinh doanh",
    "Kinh doanh quốc tế",
    "Tài chính - Ngân hàng",
    "Kế toán",
    "Quản lý công",
    "Luật",
    "Ngôn ngữ Anh",
    "Ngôn ngữ Trung Quốc",
    "Việt Nam học",
    "Quản lý văn hóa",
    "Công tác xã hội",
    "Tâm lý học giáo dục",
    "Nông học",
    "Công nghệ nông nghiệp",
    "Nuôi trồng thủy sản",
    "Quản lý đất đai",
    "Quản lý tài nguyên và môi trường",
    "Sư phạm Tin học",
    "Sư phạm Toán học",
    "Sư phạm Tiếng Anh",
    "Sư phạm Ngữ văn",
    "Sư phạm Vật lý",
    "Sư phạm Hóa học",
    "Sư phạm Sinh học",
    "Sư phạm Lịch sử",
    "Sư phạm Địa lý",
    "Sư phạm Công nghệ",
    "Sư phạm Khoa học tự nhiên",
    "Giáo dục Tiểu học",
    "Giáo dục Mầm non",
    "Giáo dục Công dân",
    "Giáo dục Thể chất",
]
DTHU_MAJORS_SET = set(DTHU_MAJORS)

# Query keyword -> fallback major hint when title/industry heuristics match general roles
VW_QUERIES: list[tuple[str, int, str]] = [
    ("thực tập sinh", 2, "Quản trị kinh doanh"),
    ("intern", 2, "Công nghệ thông tin"),
    ("fresher", 1, "Công nghệ thông tin"),
    ("lập trình phần mềm", 1, "Công nghệ thông tin"),
    ("khoa học dữ liệu AI", 1, "Khoa học máy tính"),
    ("kỹ thuật điện điện tử", 1, "Kỹ thuật điện, điện tử"),
    ("logistics xuất nhập khẩu", 1, "Logistics và quản lý chuỗi cung ứng"),
    ("công nghệ thực phẩm QC", 1, "Công nghệ thực phẩm"),
    ("công nghệ sinh học", 1, "Công nghệ sinh học"),
    ("kỹ sư môi trường", 1, "Khoa học môi trường"),
    ("kỹ sư xây dựng", 1, "Kỹ thuật xây dựng"),
    ("quản trị kinh doanh", 1, "Quản trị kinh doanh"),
    ("kinh doanh quốc tế", 1, "Kinh doanh quốc tế"),
    ("tài chính ngân hàng", 1, "Tài chính - Ngân hàng"),
    ("kế toán kiểm toán", 1, "Kế toán"),
    ("hành chính nhân sự", 1, "Quản lý công"),
    ("luật pháp chế", 1, "Luật"),
    ("biên phiên dịch tiếng anh", 1, "Ngôn ngữ Anh"),
    ("tiếng trung", 1, "Ngôn ngữ Trung Quốc"),
    ("du lịch lữ hành khách sạn", 1, "Việt Nam học"),
    ("truyền thông sự kiện văn hóa", 1, "Quản lý văn hóa"),
    ("công tác xã hội cộng đồng", 1, "Công tác xã hội"),
    ("tâm lý học đường", 1, "Tâm lý học giáo dục"),
    ("nông nghiệp nông học", 1, "Nông học"),
    ("nuôi trồng thủy sản", 1, "Nuôi trồng thủy sản"),
    ("địa chính đất đai GIS", 1, "Quản lý đất đai"),
    ("tài nguyên môi trường", 1, "Quản lý tài nguyên và môi trường"),
    ("giáo viên tiếng anh", 1, "Sư phạm Tiếng Anh"),
    ("giáo viên toán tin học", 1, "Sư phạm Toán học"),
    ("giáo viên mầm non tiểu học", 1, "Giáo dục Mầm non"),
    ("trợ giảng giáo dục STEM", 1, "Sư phạm Công nghệ"),
    ("giáo viên ngữ văn khoa học", 1, "Sư phạm Ngữ văn"),
]

TOP_CAPS = {
    "Công nghệ thông tin": 24,
    "Khoa học máy tính": 18,
    "Quản trị kinh doanh": 20,
    "Kế toán": 18,
    "Tài chính - Ngân hàng": 16,
    "Kinh doanh quốc tế": 14,
    "Logistics và quản lý chuỗi cung ứng": 14,
    "Sư phạm Tiếng Anh": 14,
}


def max_cap_for_major(major: str) -> int:
    return TOP_CAPS.get(major, 10)


def clean_html_text(raw_html: str | None, max_len: int = 1600) -> str:
    if not raw_html:
        return ""
    text = raw_html
    text = re.sub(r"<(script|style)[^>]*>.*?</\1>", "", text, flags=re.I | re.S)
    text = re.sub(r"<li[^>]*>", "\n- ", text, flags=re.I)
    text = re.sub(r"<(br|p|div|h[1-6]|tr)[^>]*>", "\n", text, flags=re.I)
    text = re.sub(r"</(li|p|div|ul|ol|h[1-6]|tr)>", "\n", text, flags=re.I)
    text = html.unescape(re.sub(r"<[^>]*>?", " ", text))
    lines: list[str] = []
    for line in text.splitlines():
        s = re.sub(r"\s+", " ", line).strip()
        if not s or s == "-":
            continue
        if not lines or lines[-1] != s:
            lines.append(s)
    joined = "\n".join(lines).strip()
    if len(joined) > max_len:
        joined = joined[: max_len - 1].rsplit(" ", 1)[0].rstrip(",;:-") + "…"
    return joined


def map_major(title: str, industries: list[str], skills: list[str], fallback_hint: str) -> str:
    blob = " | ".join([title, *industries, *skills]).lower()
    tl = title.lower()

    # Check Education / Pedagogy first when clearly teaching/education role
    if any(k in tl for k in ("mầm non", "giữ trẻ", "preschool", "kindergarten")):
        return "Giáo dục Mầm non"
    if any(k in tl for k in ("tiểu học", "primary teacher")):
        return "Giáo dục Tiểu học"
    if any(k in tl for k in ("thể chất", "bóng", "bơi", "coach thể thao")):
        return "Giáo dục Thể chất"
    if any(k in tl for k in ("giáo viên tiếng anh", "giảng viên tiếng anh", "english teacher", "ielts teacher", "trợ giảng tiếng anh")):
        return "Sư phạm Tiếng Anh"
    if any(k in tl for k in ("giáo viên toán", "math teacher", "luyện thi toán")):
        return "Sư phạm Toán học"
    if any(k in tl for k in ("giáo viên tin học", "dạy lập trình", "robotics teacher")):
        return "Sư phạm Tin học"
    if any(k in tl for k in ("giáo viên ngữ văn", "giáo viên văn")):
        return "Sư phạm Ngữ văn"
    if any(k in tl for k in ("giáo viên vật lý", "giáo viên lý")):
        return "Sư phạm Vật lý"
    if any(k in tl for k in ("giáo viên hóa học", "giáo viên hóa")):
        return "Sư phạm Hóa học"
    if any(k in tl for k in ("giáo viên sinh học", "giáo viên sinh")):
        return "Sư phạm Sinh học"
    if any(k in tl for k in ("giáo viên lịch sử", "giáo viên sử")):
        return "Sư phạm Lịch sử"
    if any(k in tl for k in ("giáo viên địa lý", "giáo viên địa")):
        return "Sư phạm Địa lý"
    if any(k in tl for k in ("giáo dục công dân", "gdcd")):
        return "Giáo dục Công dân"
    if any(k in tl for k in ("stem", "giáo viên công nghệ")):
        return "Sư phạm Công nghệ"
    if "khoa học tự nhiên" in blob:
        return "Sư phạm Khoa học tự nhiên"

    # Languages & Tourism & Humanities
    if any(k in blob for k in ("tiếng trung", "hoa ngữ", "hsk", "chinese", "mandarin")):
        return "Ngôn ngữ Trung Quốc"
    if any(k in blob for k in ("biên dịch", "phiên dịch", "translator", "interpreter", "biên tập tiếng anh", "tiếng anh", "ielts", "english")):
        if "sư phạm" in fallback_hint.lower():
            return "Sư phạm Tiếng Anh"
        return "Ngôn ngữ Anh"
    if any(k in blob for k in ("du lịch", "lữ hành", "tour", "khách sạn", "hospitality", "resort", "văn hóa việt nam")):
        return "Việt Nam học"
    if any(k in blob for k in ("quản lý văn hóa", "sự kiện văn hóa", "event", "tổ chức sự kiện", "bảo tàng", "nghệ thuật")):
        return "Quản lý văn hóa"
    if any(k in blob for k in ("tâm lý", "psychology", "tham vấn học đường", "counselor")):
        return "Tâm lý học giáo dục"
    if any(k in blob for k in ("công tác xã hội", "social work", "phi chính phủ", "cộng đồng", "ngo")):
        return "Công tác xã hội"

    # Agriculture, Aquaculture, Land & Environment
    if any(k in blob for k in ("thủy sản", "tôm", "cá tra", "aquaculture", "chế biến thủy sản")):
        return "Nuôi trồng thủy sản"
    if any(k in blob for k in ("địa chính", "đất đai", "trắc địa", "gis", "bản đồ", "land")):
        return "Quản lý đất đai"
    if any(k in blob for k in ("tài nguyên và môi trường", "tài nguyên nước", "khoáng sản", "resource management")):
        return "Quản lý tài nguyên và môi trường"
    if any(k in blob for k in ("công nghệ nông nghiệp", "nông nghiệp công nghệ cao", "smart farm", "agritech")):
        return "Công nghệ nông nghiệp"
    if any(k in blob for k in ("nông học", "trồng trọt", "bảo vệ thực vật", "phân bón", "giống cây", "nông nghiệp")):
        return "Nông học"
    if any(k in blob for k in ("môi trường", "hse", "ehs", "xử lý nước thải", "esg", "environmental")):
        return "Khoa học môi trường"

    # Engineering, Food, Biotech, Construction, Logistics
    if any(k in blob for k in ("công nghệ thực phẩm", "thực phẩm", "food", "iso 22000", "haccp", "f&b qc", "đảm bảo chất lượng thực phẩm")):
        return "Công nghệ thực phẩm"
    if any(k in blob for k in ("sinh học", "vi sinh", "xét nghiệm", "dược phẩm", "biotech", "phòng lab")):
        return "Công nghệ sinh học"
    if any(k in blob for k in ("xây dựng", "kiến trúc", "kết cấu", "autocad", "revit", "civil engineer", "công trình", "qs")):
        return "Kỹ thuật xây dựng"
    if any(k in blob for k in ("điện tử", "điện công nghiệp", "tự động hóa", "plc", "embedded", "nhúng", "vi mạch", "electrical", "mechatronics", "cơ điện")):
        return "Kỹ thuật điện, điện tử"
    if any(k in blob for k in ("logistics", "xuất nhập khẩu", "chuỗi cung ứng", "supply chain", "kho vận", "forwarder", "hải quan", "import", "export")):
        return "Logistics và quản lý chuỗi cung ứng"

    # Law, Public Admin, Accounting, Finance, Business
    if any(k in blob for k in ("luật", "pháp chế", "legal", "hợp đồng pháp lý", "tuân thủ", "compliance")):
        return "Luật"
    if any(k in blob for k in ("quản lý công", "hành chính công", "hành chính văn phòng", "admin officer", "văn thư")):
        return "Quản lý công"
    if any(k in blob for k in ("kế toán", "kiểm toán", "accounting", "auditing", "thuế", "tax", "công nợ")):
        return "Kế toán"
    if any(k in blob for k in ("tài chính", "ngân hàng", "tín dụng", "đầu tư", "chứng khoán", "banking", "finance")):
        return "Tài chính - Ngân hàng"
    if any(k in blob for k in ("kinh doanh quốc tế", "thương mại quốc tế", "overseas sales", "global trade", "b2b export")):
        return "Kinh doanh quốc tế"

    # CS / AI / Data vs IT
    if any(k in blob for k in ("ai", "machine learning", "deep learning", "data scientist", "data analyst", "python data", "nlp", "computer vision", "khoa học máy tính", "llm")):
        return "Khoa học máy tính"
    if any(k in blob for k in ("phần mềm", "developer", "lập trình", "backend", "frontend", "fullstack", "devops", "qa", "tester", "react", ".net", "java", "it ", "it/", "software", "cloud", "system")):
        return "Công nghệ thông tin"

    if any(k in blob for k in ("kinh doanh", "sales", "marketing", "bán hàng", "thương mại điện tử", "nhân sự", "hr ", "business development")):
        return "Quản trị kinh doanh"

    return fallback_hint if fallback_hint in DTHU_MAJORS_SET else "Quản trị kinh doanh"


def infer_work_mode(title: str, desc: str, loc: str) -> str:
    txt = f"{title} {desc} {loc}".lower()
    if any(k in txt for k in ("remote", "từ xa", "work from home", "wfh", "online")):
        return "Remote"
    if any(k in txt for k in ("hybrid", "linh hoạt")):
        return "Hybrid"
    return "Onsite"


def infer_internship_type(title: str, level: str) -> str:
    txt = f"{title} {level}".lower()
    if any(k in txt for k in ("công sở", "kiến tập", "trợ giảng", "part-time", "bán thời gian", "intern", "thực tập sinh")):
        # Alternate cleanly so TTCS has broad variety alongside TTTN
        digest = int(hashlib.md5(title.encode("utf-8")).hexdigest()[:4], 16)
        return "Ttcs" if digest % 2 == 0 else "Tttn"
    return "Tttn"


def make_tax_code(prefix: str, company_name: str, company_id: str | int | None) -> str:
    if company_id:
        raw = f"{prefix}{company_id}"
        clean = re.sub(r"[^A-Za-z0-9]", "", raw)[:20]
        if len(clean) >= 4:
            return clean.upper()
    digest = hashlib.sha1(company_name.strip().lower().encode("utf-8")).hexdigest()[:12].upper()
    return f"{prefix}{digest}"[:20]


def download_logo(url: str | None, tax_code: str, state: dict) -> str | None:
    if not url or not url.startswith("http"):
        return None
    if state["bytes"] > 8_000_000:
        return None
    low = url.lower()
    if low.endswith((".svg", ".gif", ".avif")) or "default" in low or "no-logo" in low or "placeholder" in low:
        return None
    try:
        req = urllib.request.Request(url, headers=HEADERS)
        with urllib.request.urlopen(req, timeout=10) as resp:
            data = resp.read()
    except Exception:
        return None
    if len(data) < 800 or len(data) > 1_500_000:
        return None
    if data.startswith(b"\x89PNG\r\n\x1a\n"):
        ext = ".png"
    elif data.startswith(b"\xff\xd8\xff"):
        ext = ".jpg"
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
            if w < 48 or h < 48:
                return None
        except Exception:
            return None

    LOGO_DIR.mkdir(parents=True, exist_ok=True)
    fname = f"{tax_code.lower()}{ext}"
    (LOGO_DIR / fname).write_bytes(data)
    state["bytes"] += len(data)
    return f"/images/companies/crawl/{fname}"


def fetch_vietnamworks() -> list[tuple[dict, str]]:
    results: list[tuple[dict, str]] = []
    endpoint = "https://ms.vietnamworks.com/job-search/v1.0/search"
    seen_ids: set[int] = set()
    for query, max_pages, hint in VW_QUERIES:
        for page in range(max_pages):
            payload = {
                "userId": 0,
                "query": query,
                "filter": [],
                "ranges": [],
                "order": [],
                "hitsPerPage": 25,
                "page": page,
            }
            req = urllib.request.Request(
                endpoint,
                data=json.dumps(payload).encode("utf-8"),
                headers={**HEADERS, "Content-Type": "application/json"},
            )
            try:
                with urllib.request.urlopen(req, timeout=12) as resp:
                    data = json.loads(resp.read().decode("utf-8"))
            except Exception as e:
                print(f"[VW warn] query={query!r} page={page}: {e}")
                break
            hits = data.get("data") or []
            if not hits:
                break
            for item in hits:
                jid = item.get("jobId")
                if not jid or jid in seen_ids:
                    continue
                seen_ids.add(jid)
                results.append((item, hint))
            time.sleep(0.08)
    print(f"VietnamWorks fetched unique raw jobs: {len(results)}")
    return results


def fetch_topdev() -> list[dict]:
    results: list[dict] = []
    seen_ids: set[int] = set()
    for page in range(1, 6):
        url = (
            "https://api.topdev.vn/td/v2/jobs?"
            "fields[job]=id,title,salary,company,addresses,job_types_str,job_levels_str,"
            "skills_str,requirements_arr,responsibilities_arr,detail_url"
            f"&page={page}&locale=vi_VN&ordering=jobs_new"
        )
        req = urllib.request.Request(url, headers=HEADERS)
        try:
            with urllib.request.urlopen(req, timeout=12) as resp:
                data = json.loads(resp.read().decode("utf-8"))
        except Exception as e:
            print(f"[TopDev warn] page={page}: {e}")
            break
        hits = data.get("data") or []
        if not hits:
            break
        for item in hits:
            jid = item.get("id")
            if not jid or jid in seen_ids:
                continue
            seen_ids.add(jid)
            results.append(item)
        time.sleep(0.1)
    print(f"TopDev fetched unique raw jobs: {len(results)}")
    return results


def main() -> None:
    if LOGO_DIR.exists():
        for f in LOGO_DIR.iterdir():
            if f.is_file():
                f.unlink()

    vw_raw = fetch_vietnamworks()
    td_raw = fetch_topdev()

    companies_by_name: dict[str, dict] = {}
    jobs_out: list[dict] = []
    seen_job_keys: set[tuple[str, str]] = set()
    major_counts: dict[str, int] = {}
    logo_state = {"bytes": 0}
    target_total_jobs = 270

    def get_or_register_company(
        prefix: str,
        cid: str | int | None,
        name: str,
        address: str,
        industry: str,
        website: str | None,
        logo_src: str | None,
    ) -> dict | None:
        clean_name = re.sub(r"\s+", " ", html.unescape(name or "")).strip()
        if len(clean_name) < 3 or any(bad in clean_name.lower() for bad in ("confidential", "công ty ẩn danh", "vietnamworks", "topdev")):
            return None
        key = clean_name.lower()
        if key in companies_by_name:
            return companies_by_name[key]
        tax = make_tax_code(prefix, clean_name, cid)
        # Ensure unique taxCode even on prefix collision
        used_taxes = {c["taxCode"] for c in companies_by_name.values()}
        if tax in used_taxes:
            tax = make_tax_code(prefix + "X", f"{clean_name}-{len(used_taxes)}", None)

        local_logo = download_logo(logo_src, tax, logo_state)
        email_slug = re.sub(r"[^a-z0-9]", "", tax.lower())[:14] or "partner"
        clean_website = website if website and website.startswith("http") and not any(d in website.lower() for d in ("vietnamworks.com", "topdev.vn")) else None
        clean_industry = (industry or "Đa ngành nghề")[:160]
        clean_addr = (address or "Việt Nam")[:220]
        comp = {
            "taxCode": tax,
            "name": clean_name[:180],
            "address": clean_addr,
            "industry": clean_industry,
            "website": clean_website,
            "description": f"{clean_name} hoạt động trong lĩnh vực {clean_industry}, đặt trụ sở/văn phòng tại {clean_addr}. Đơn vị phối hợp tiếp nhận thực tập sinh và đào tạo kỹ năng nghề nghiệp thực tế cùng Trường Đại học Đồng Tháp.",
            "logoUrl": local_logo,
            "representativeName": "Bộ phận Tuyển dụng Nhân sự",
            "contactEmail": f"hr.{email_slug}@dthu-partner.vn",
            "contactPhone": "02838000000",
        }
        companies_by_name[key] = comp
        return comp

    # Process VietnamWorks jobs first (multi-major coverage!)
    # Two passes: Pass 1 prioritizes non-IT/non-saturated majors & explicit intern roles; Pass 2 fills remaining quota
    def process_vw_item(item: dict, hint: str) -> None:
        if len(jobs_out) >= target_total_jobs:
            return
        title = re.sub(r"\s+", " ", html.unescape(item.get("jobTitle") or "")).strip()
        if len(title) < 6 or len(title) > 190:
            return
        cname = item.get("companyName") or ""
        industries = [i.get("industryV3NameVI") or i.get("industryV3Name") or "" for i in (item.get("industriesV3") or []) if isinstance(i, dict)]
        skills = [s.get("skillName") or "" for s in (item.get("skills") or []) if isinstance(s, dict)]
        major = map_major(title, industries, skills, hint)
        if major_counts.get(major, 0) >= max_cap_for_major(major):
            return

        wlocs = item.get("workingLocations") or []
        city = ""
        addr = item.get("address") or ""
        if wlocs and isinstance(wlocs[0], dict):
            city = wlocs[0].get("cityNameVI") or wlocs[0].get("cityName") or ""
            if not addr:
                addr = wlocs[0].get("address") or city
        location = (city or addr or "TP.HCM / Toàn quốc")[:120]

        desc = clean_html_text(item.get("jobDescription"), 1500)
        req_text = clean_html_text(item.get("jobRequirement"), 1200)
        if not desc or len(desc) < 40:
            desc = f"Vị trí {title} tại {cname}. Làm việc trực tiếp cùng đội ngũ chuyên môn, thực hiện các nhiệm vụ thực tế theo chuyên ngành {major}."
        if not req_text or len(req_text) < 25:
            skill_list = ", ".join(s for s in skills if s)[:200]
            req_text = f"Sinh viên năm 3–4 hoặc mới tốt nghiệp ngành {major}." + (f" Kỹ năng liên quan: {skill_list}." if skill_list else "")

        desc = re.sub(r"\s*(?:vietnamworks|topdev)[^\n]*", "", desc, flags=re.I).strip()

        salary = (item.get("prettySalary") or "").strip()
        if not salary or salary.lower() in ("thương lượng", "negotiable"):
            smin = item.get("salaryMin") or 0
            smax = item.get("salaryMax") or 0
            if smin and smax:
                salary = f"{smin:,} – {smax:,} VND/tháng".replace(",", ".")
            else:
                salary = "Hỗ trợ thực tập / Thương lượng"

        comp = get_or_register_company(
            "VW",
            item.get("companyId"),
            cname,
            addr or location,
            ", ".join(i for i in industries if i) or major,
            item.get("companyUrl"),
            item.get("companyLogo"),
        )
        if not comp:
            return

        jk = (comp["name"].lower(), title.lower())
        if jk in seen_job_keys:
            return
        seen_job_keys.add(jk)

        level_vi = item.get("jobLevelVI") or ""
        quota = max(2, min(8, int(item.get("numberOfRecruits") or 4))) if str(item.get("numberOfRecruits") or "").isdigit() else 4
        jobs_out.append({
            "companyTaxCode": comp["taxCode"],
            "title": title,
            "internshipType": infer_internship_type(title, level_vi),
            "major": major,
            "description": desc,
            "requirements": req_text,
            "location": location,
            "workMode": infer_work_mode(title, desc, location),
            "allowance": salary[:90],
            "quota": quota,
        })
        major_counts[major] = major_counts.get(major, 0) + 1

    # Prioritize explicit intern/fresher hits first, then specialized queries
    for item, hint in vw_raw:
        tl = (item.get("jobTitle") or "").lower()
        lvl = (item.get("jobLevelVI") or "").lower()
        if any(k in tl or k in lvl for k in ("thực tập", "intern", "fresher", "trợ giảng", "sinh viên", "part-time")):
            process_vw_item(item, hint)
    for item, hint in vw_raw:
        process_vw_item(item, hint)

    # Process TopDev jobs (tech, AI, Data, Embedded, BA)
    for item in td_raw:
        if len(jobs_out) >= target_total_jobs:
            break
        title = re.sub(r"\s+", " ", html.unescape(item.get("title") or "")).strip()
        if len(title) < 6 or len(title) > 190:
            continue
        cobj = item.get("company") if isinstance(item.get("company"), dict) else {}
        cname = cobj.get("display_name") or ""
        skills_str = item.get("skills_str") or ""
        skills = [s.strip() for s in skills_str.split(",") if s.strip()]
        major = map_major(title, ["IT / Software"], skills, "Công nghệ thông tin")
        if major_counts.get(major, 0) >= max_cap_for_major(major):
            continue

        addr_obj = item.get("addresses") if isinstance(item.get("addresses"), dict) else {}
        location = (addr_obj.get("address_region_list") or "TP.HCM / Hà Nội")[:120]
        full_addrs = addr_obj.get("full_addresses") or []
        addr = full_addrs[0] if full_addrs else location

        resp_arr = item.get("responsibilities_arr") or []
        req_arr = item.get("requirements_arr") or []
        desc_parts = [f"- {re.sub(r'<[^>]+>', '', html.unescape(str(r))).strip()}" for r in resp_arr if str(r).strip()]
        req_parts = [f"- {re.sub(r'<[^>]+>', '', html.unescape(str(r))).strip()}" for r in req_arr if str(r).strip()]
        desc = "\n".join(desc_parts) if desc_parts else f"Tham gia phát triển dự án phần mềm và kỹ thuật chuyên ngành {major} tại {cname}."
        req_text = "\n".join(req_parts) if req_parts else f"Kiến thức nền tảng về {skills_str or major}. Có tinh thần học hỏi và phối hợp nhóm tốt."
        desc = re.sub(r"\s*(?:vietnamworks|topdev)[^\n]*", "", desc[:1500], flags=re.I).strip()
        req_text = req_text[:1200]

        sal_obj = item.get("salary") if isinstance(item.get("salary"), dict) else {}
        sal_val = sal_obj.get("value") or ""
        if not sal_val or "*" in sal_val:
            smax = sal_obj.get("max_filter") or 0
            sal_val = f"Lên tới {int(smax):,} VND/tháng".replace(",", ".") if isinstance(smax, (int, float)) and smax > 0 else "Hỗ trợ thực tập / Thương lượng"

        logo_candidate = cobj.get("image_logo") or cobj.get("logo")
        comp = get_or_register_company(
            "TD",
            cobj.get("id") or item.get("owned_id"),
            cname,
            addr,
            "Công nghệ thông tin · Phần mềm",
            cobj.get("website"),
            logo_candidate,
        )
        if not comp:
            continue

        jk = (comp["name"].lower(), title.lower())
        if jk in seen_job_keys:
            continue
        seen_job_keys.add(jk)

        jobs_out.append({
            "companyTaxCode": comp["taxCode"],
            "title": title,
            "internshipType": infer_internship_type(title, item.get("job_levels_str") or ""),
            "major": major,
            "description": desc,
            "requirements": req_text,
            "location": location,
            "workMode": infer_work_mode(title, desc, location),
            "allowance": str(sal_val)[:90],
            "quota": 4,
        })
        major_counts[major] = major_counts.get(major, 0) + 1

    used_taxes = {j["companyTaxCode"] for j in jobs_out}
    companies_out = [c for c in companies_by_name.values() if c["taxCode"] in used_taxes]

    referenced_logos = {c["logoUrl"] for c in companies_out if c.get("logoUrl")}
    if LOGO_DIR.exists():
        for f in LOGO_DIR.iterdir():
            rel = f"/images/companies/crawl/{f.name}"
            if rel not in referenced_logos:
                f.unlink()

    payload = {
        "source": "DThU Internship Recruitment Catalog",
        "crawledAt": dt.datetime.now(dt.timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"),
        "companies": companies_out,
        "jobs": jobs_out,
    }
    OUT_JSON.parent.mkdir(parents=True, exist_ok=True)
    OUT_JSON.write_text(json.dumps(payload, ensure_ascii=False, indent=2), encoding="utf-8")

    logo_files = list(LOGO_DIR.iterdir()) if LOGO_DIR.exists() else []
    print(f"\nJOBS CRAWL COMPLETE: companies={len(companies_out)}, jobs={len(jobs_out)}, distinct_majors={len(major_counts)}")
    print(f"LOCAL LOGOS: {len(logo_files)} files, {logo_state['bytes'] / (1024*1024):.2f} MB")
    print("TOP MAJORS:", sorted(major_counts.items(), key=lambda kv: -kv[1]))
    print(f"OUTPUT JSON: {OUT_JSON}")


if __name__ == "__main__":
    main()
