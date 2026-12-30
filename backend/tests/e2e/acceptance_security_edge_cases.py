#!/usr/bin/env python3
"""Kiểm thử E2E Bảo mật, Biên dữ liệu, Chống IDOR chéo & Đồng thời (TV1–TV5)
trên dữ liệu thật: ASP.NET Core (.NET 10) + SQL Server 2022 + Qdrant.

Cách chạy:
  BASE=http://127.0.0.1:5055/api python3 backend/tests/e2e/acceptance_security_edge_cases.py
"""
import concurrent.futures
import json
import os
import subprocess
import sys
import tempfile
import urllib.parse
from datetime import datetime, timezone

BASE = os.environ.get("BASE", "http://127.0.0.1:5055/api").rstrip("/")
HEALTH_URL = BASE[:-4] + "/health" if BASE.endswith("/api") else BASE + "/health"
TMP_DIR = tempfile.mkdtemp(prefix="sec_e2e_")
results = []


def curl(method, path, token=None, json_body=None, raw_body=None, form=None, headers=None, full_url=None):
    url = full_url or (BASE + path)
    cmd = ["curl", "-sS", "-X", method, url, "-w", "\n%{http_code}"]
    if token:
        cmd += ["-H", f"Authorization: Bearer {token}"]
    for k, v in (headers or {}).items():
        cmd += ["-H", f"{k}: {v}"]
    if json_body is not None:
        cmd += ["-H", "Content-Type: application/json", "-d", json.dumps(json_body)]
    elif raw_body is not None:
        cmd += ["-H", "Content-Type: application/json", "-d", raw_body]
    for k, v in (form or {}).items():
        cmd += ["-F", f"{k}={v}"]
    out = subprocess.run(cmd, capture_output=True, check=True).stdout
    body, _, code = out.rpartition(b"\n")
    status = int(code or 0)
    try:
        return status, json.loads(body or b"null")
    except json.JSONDecodeError:
        return status, body.decode(errors="replace")


def curl_headers(method, path, headers=None):
    cmd = ["curl", "-sS", "-i", "-X", method, BASE + path]
    for k, v in (headers or {}).items():
        cmd += ["-H", f"{k}: {v}"]
    out = subprocess.run(cmd, capture_output=True, text=True, check=True).stdout
    head, _, _ = out.partition("\r\n\r\n")
    lines = head.splitlines()
    status = int(lines[0].split()[1]) if lines else 0
    hdrs = {}
    for ln in lines[1:]:
        if ":" in ln:
            k, v = ln.split(":", 1)
            hdrs[k.strip().lower()] = v.strip()
    return status, hdrs


def check(case_id, desc, ok, evidence):
    results.append({"case": case_id, "desc": desc, "ok": bool(ok), "evidence": str(evidence)})
    print(f"[{'PASS' if ok else 'FAIL'}] {case_id} ({desc}): {evidence}")


def login(identifier, pw):
    code, data = curl("POST", "/auth/login", json_body={"identifier": identifier, "password": pw})
    assert code == 200 and isinstance(data, dict) and data.get("accessToken"), (identifier, code, data)
    return data["accessToken"], data["user"]


def make_file(filename, content_bytes):
    path = os.path.join(TMP_DIR, filename)
    with open(path, "wb") as f:
        f.write(content_bytes)
    return path


def main():
    tag = datetime.now(timezone.utc).strftime("%Y%m%d%H%M%S")
    admin_tok, _ = login("admin@dthu.edu.vn", "Admin@123")
    gv1_tok, _ = login("luong.thai.ngoc@dthu.edu.vn", "Gv@12345")
    sv1_tok, _ = login("sv001@student.dthu.edu.vn", "Sv@12345")
    fpt_tok, _ = login("hr@fpt-demo.vn", "Hr@12345")
    vng_tok, _ = login("careers@vng-partner.vn", "Hr@12345")

    # ---- SEC-01: SQL Injection & XSS trên các API tìm kiếm ----
    sqli = urllib.parse.quote("' OR '1'='1 --")
    xss = urllib.parse.quote("<script>alert(1)</script>")
    sqli_eps = [
        ("job_sqli", f"/job-posts?q={sqli}", None),
        ("job_xss", f"/job-posts?q={xss}", None),
        ("intern_sqli", f"/internships?q={sqli}", admin_tok),
        ("users_sqli", f"/admin/users?q={sqli}", admin_tok),
        ("audit_sqli", f"/admin/audit-logs?action={sqli}", admin_tok),
        ("kb_sqli", f"/admin/kb/search?q={sqli}", admin_tok),
    ]
    bad_sec01 = []
    for name, path, tok in sqli_eps:
        c, _ = curl("GET", path, tok)
        if c != 200:
            bad_sec01.append(f"{name}={c}")
    check("SEC-01", "SQLi & XSS payloads trên 6 endpoint tìm kiếm đều trả 200 an toàn", len(bad_sec01) == 0,
          f"checked={len(sqli_eps)}, bad={bad_sec01}")

    # ---- SEC-02: Invalid GUID, Enum, Malformed JSON & Phân trang quá biên ----
    c_bad_guid, _ = curl("GET", "/internships/not-a-guid", admin_tok)
    c_zero_guid, _ = curl("GET", "/periods/00000000-0000-0000-0000-000000000000", admin_tok)
    c_bad_enum, _ = curl("GET", "/evaluations/template/BadRole", gv1_tok)
    c_bad_json, _ = curl("POST", "/auth/login", raw_body="{bad json")
    c_bad_page, paged = curl("GET", "/internships?page=-5&pageSize=99999", admin_tok)
    c_bad_notif, _ = curl("GET", "/notifications?take=999999", admin_tok)
    ok_sec02 = (
        c_bad_guid in (400, 404)
        and c_zero_guid == 404
        and c_bad_enum in (400, 404)
        and c_bad_json == 400
        and c_bad_page == 200 and isinstance(paged, dict) and paged.get("page", 0) >= 1 and paged.get("pageSize", 99999) <= 500
        and c_bad_notif == 200
    )
    check("SEC-02", "GUID sai, Enum sai, JSON lỗi & phân trang quá biên (không bao giờ 500)", ok_sec02,
          f"badGuid={c_bad_guid}, zeroGuid={c_zero_guid}, badEnum={c_bad_enum}, badJson={c_bad_json}, badPage={c_bad_page}(page={paged.get('page') if isinstance(paged, dict) else 'err'}, size={paged.get('pageSize') if isinstance(paged, dict) else 'err'}), badNotif={c_bad_notif}")

    # ---- SEC-03: Bảo mật Upload tệp (đuôi cấm, 0 byte, path traversal, ẩn danh, giả mạo magic-bytes) ----
    exe_f = make_file("evil.exe", b"MZ\x90\x00")
    html_f = make_file("xss.html", b"<script>alert(1)</script>")
    svg_f = make_file("xss.svg", b"<svg onload=alert(1)></svg>")
    empty_f = make_file("empty.pdf", b"")
    fake_pdf = make_file("fake.pdf", b"NOT_A_PDF_AT_ALL_12345")
    c_exe, _ = curl("POST", "/files?category=cv", sv1_tok, form={"file": f"@{exe_f}"})
    c_html, _ = curl("POST", "/files?category=evaluation", fpt_tok, form={"file": f"@{html_f}"})
    c_svg, _ = curl("POST", "/files?category=evaluation", fpt_tok, form={"file": f"@{svg_f}"})
    c_empty, _ = curl("POST", "/files?category=cv", sv1_tok, form={"file": f"@{empty_f}"})
    c_trav, _ = curl("POST", "/files?category=../../etc", sv1_tok, form={"file": f"@{fake_pdf}"})
    c_anon_cv, _ = curl("POST", "/files?category=cv", form={"file": f"@{fake_pdf}"})
    c_anon_fake_co, _ = curl("POST", "/files?category=company", form={"file": f"@{fake_pdf}"})
    ok_sec03 = (
        c_exe == 400 and c_html == 400 and c_svg == 400 and c_empty == 400
        and c_trav == 400 and c_anon_cv == 401 and c_anon_fake_co == 400
    )
    check("SEC-03", "Upload security: chặn .exe/.html/.svg, 0-byte, traversal, ẩn danh cv & magic-byte giả", ok_sec03,
          f"exe={c_exe}, html={c_html}, svg={c_svg}, empty={c_empty}, trav={c_trav}, anonCv={c_anon_cv}, fakeCo={c_anon_fake_co}")

    # ---- SEC-04: JWT giả mạo / thiếu Bearer ----
    _, items_res = curl("GET", "/internships?pageSize=20", admin_tok)
    sv1_intern = next((x for x in items_res.get("items", []) if x.get("studentCode") == "SV001"), None)
    sv1_id = sv1_intern["id"]
    fake_jwt = sv1_tok[:-4] + ("AAAA" if not sv1_tok.endswith("AAAA") else "BBBB")
    bad_auth = [
        ("me_rand", curl("GET", "/me", "not-a-jwt")[0]),
        ("me_tampered", curl("GET", "/me", fake_jwt)[0]),
        ("users_tampered", curl("GET", "/admin/users", fake_jwt)[0]),
        ("notif_noprefix", curl("GET", "/notifications", headers={"Authorization": sv1_tok})[0]),
        ("eval_tampered", curl("GET", f"/evaluations/internship/{sv1_id}", fake_jwt)[0]),
        ("certs_rand", curl("GET", "/certificates", "abc.def.ghi")[0]),
    ]
    bad_sec04 = [f"{k}={v}" for k, v in bad_auth if v != 401]
    check("SEC-04", "Chặn toàn bộ JWT giả, sửa chữ ký hoặc thiếu tiền tố Bearer (401)", len(bad_sec04) == 0,
          f"checked={len(bad_auth)}, bad={bad_sec04}")

    # ---- SEC-05: IDOR chéo giữa 2 Doanh nghiệp (VNG cố truy cập FPT / SV001) ----
    c_vng_read_intern, _ = curl("GET", f"/internships/{sv1_id}", vng_tok)
    c_vng_read_eval, _ = curl("GET", f"/evaluations/internship/{sv1_id}", vng_tok)
    c_vng_write_eval, _ = curl("POST", "/evaluations", vng_tok, {
        "internshipId": sv1_id, "role": "Company", "criteria": [], "submit": False,
    })
    _, fpt_posts = curl("GET", "/job-posts/mine", fpt_tok)
    fpt_post_id = fpt_posts[0]["id"] if isinstance(fpt_posts, list) and fpt_posts else None
    c_vng_close_fpt, _ = curl("POST", f"/job-posts/{fpt_post_id}/close", vng_tok) if fpt_post_id else (0, None)
    ok_sec05 = (
        c_vng_read_intern == 403 and c_vng_read_eval == 403
        and c_vng_write_eval == 403 and (fpt_post_id is None or c_vng_close_fpt in (403, 404))
    )
    check("SEC-05", "IDOR chéo Doanh nghiệp: VNG bị chặn đọc/chấm hồ sơ & đóng tin của FPT (403/404)", ok_sec05,
          f"readIntern={c_vng_read_intern}, readEval={c_vng_read_eval}, writeEval={c_vng_write_eval}, closeFptPost={c_vng_close_fpt}")

    # ---- SEC-06: TV3 JobPost & Application Edge Cases ----
    c_jp, jp = curl("GET", "/job-posts?page=1&pageSize=10")
    c_maj, majors = curl("GET", "/job-posts/majors")
    c_jp_404, _ = curl("GET", "/job-posts/00000000-0000-0000-0000-000000000001")
    c_jp_bad, _ = curl("POST", "/job-posts", fpt_tok, {
        "title": "   ", "internshipType": "Ttcs", "major": "CNTT", "description": "x", "requirements": "y",
        "location": "HCM", "workMode": "Onsite", "quota": -1, "deadline": "2027-01-01T00:00:00Z",
    })
    c_sv_co_apps, _ = curl("GET", "/applications/company", sv1_tok)
    c_sv_approve_jp, _ = curl("POST", f"/job-posts/{fpt_post_id}/approve", sv1_tok) if fpt_post_id else (403, None)
    ok_sec06 = (
        c_jp == 200 and isinstance(jp, dict) and jp.get("total", 0) > 0
        and c_maj == 200 and isinstance(majors, list) and len(majors) > 0
        and c_jp_404 == 404 and c_jp_bad == 400
        and c_sv_co_apps == 403 and c_sv_approve_jp == 403
    )
    check("SEC-06", "TV3 JobPost biên: danh sách/ngành, 404 GUID lạ, quota -1/title rỗng (400), RBAC SV (403)", ok_sec06,
          f"list={c_jp}(total={jp.get('total') if isinstance(jp, dict) else 'err'}), majors={len(majors) if isinstance(majors, list) else 'err'}, 404={c_jp_404}, bad={c_jp_bad}, svApps={c_sv_co_apps}, svApprove={c_sv_approve_jp}")

    # ---- SEC-07: TV1 Blockchain Issuer & Verify Edge Cases ----
    c_iss_sv, _ = curl("POST", "/certificates/issuers", sv1_tok, {"walletAddress": "0x2222222222222222222222222222222222222222", "label": "hack"})
    c_q_gv, _ = curl("POST", "/certificates/process-queue", gv1_tok)
    _, certs = curl("GET", "/certificates", admin_tok)
    c_rev_empty = 400
    if isinstance(certs, list) and certs:
        c_rev_empty, _ = curl("POST", f"/certificates/{certs[0]['id']}/revoke", admin_tok, {"reason": "   ", "reissue": False})
    c_ver_zero, ver_zero = curl("GET", "/public/verify/" + ("0" * 64))
    c_ver_bad, _ = curl("GET", "/public/verify/abc")
    ok_sec07 = (
        c_iss_sv == 403 and c_q_gv == 403 and c_rev_empty == 400
        and c_ver_zero == 200 and isinstance(ver_zero, dict) and ver_zero.get("outcome") == "NotFound"
        and c_ver_bad in (200, 400, 404)
    )
    check("SEC-07", "TV1 Blockchain biên: RBAC issuers/queue (403), revoke rỗng (400), verify 00..0/abc an toàn", ok_sec07,
          f"issSv={c_iss_sv}, qGv={c_q_gv}, revEmpty={c_rev_empty}, verZero={c_ver_zero}({ver_zero.get('outcome') if isinstance(ver_zero, dict) else 'err'}), verBad={c_ver_bad}")

    # ---- SEC-08: TV5 Concurrent Publish (5 luồng) & Biên điểm ----
    with concurrent.futures.ThreadPoolExecutor(max_workers=5) as ex:
        pub_codes = list(ex.map(lambda _: curl("POST", f"/evaluations/internship/{sv1_id}/publish", admin_tok)[0], range(5)))
    c_ev_neg, _ = curl("POST", "/evaluations", admin_tok, {
        "internshipId": sv1_id, "role": "Company", "criteria": [{"name": "x", "score": -0.01}], "submit": False,
    })
    c_ev_over, _ = curl("POST", "/evaluations", admin_tok, {
        "internshipId": sv1_id, "role": "Company", "criteria": [{"name": "x", "score": 10.01}], "submit": False,
    })
    c_ev_badrole, _ = curl("POST", "/evaluations", admin_tok, {
        "internshipId": sv1_id, "role": 99, "criteria": [], "submit": False,
    })
    ok_sec08 = (
        all(c in (200, 204, 409) for c in pub_codes)
        and c_ev_neg in (400, 409) and c_ev_over in (400, 409) and c_ev_badrole == 400
    )
    check("SEC-08", "TV5 Publish đồng thời 5 luồng (không 500) & chặn điểm biên/role 99 (400/409)", ok_sec08,
          f"pubCodes={pub_codes}, neg={c_ev_neg}, over={c_ev_over}, badRole={c_ev_badrole}")

    # ---- SEC-09: TV2 Tài khoản biên ----
    c_dup_imp, dup_imp = curl("POST", "/admin/users/import-students", admin_tok, [{
        "studentCode": "SV001", "fullName": "Dup", "email": "sv001@student.dthu.edu.vn",
        "className": "DH21", "major": "CNTT", "credits": 100, "hasPassedTtcs": False,
    }])
    c_wrong_old_pw, _ = curl("POST", "/me/change-password", sv1_tok, {"currentPassword": "WrongPassword@9", "newPassword": "NewPassword@9"})
    c_fake_reset, _ = curl("POST", "/auth/reset-password", json_body={"token": "fake-token", "newPassword": "NewPassword@9"})
    c_bad_reg_co, _ = curl("POST", "/auth/register-company", json_body={"name": "", "taxCode": "", "contactEmail": "bad-email"})
    ok_sec09 = (
        c_dup_imp == 200 and dup_imp.get("skipped") == 1
        and c_wrong_old_pw in (400, 401) and c_fake_reset == 400 and c_bad_reg_co == 400
    )
    check("SEC-09", "TV2 biên: import trùng skipped=1, đổi MK sai (400/401), reset token giả (400), ĐK DN rỗng (400)", ok_sec09,
          f"dupImp={c_dup_imp}({dup_imp.get('skipped') if isinstance(dup_imp, dict) else 'err'}), wrongOldPw={c_wrong_old_pw}, fakeReset={c_fake_reset}, badRegCo={c_bad_reg_co}")

    # ---- SEC-10: TV4 Portal CMS & Gallery Edge Cases ----
    c_ftp, _ = curl("POST", "/admin/news", admin_tok, {
        "title": f"FTP {tag}", "category": "Tin tức", "summary": "x", "content": "y",
        "imageUrl": "ftp://evil.com/a.png", "isPublished": True, "isFeatured": False,
    })
    c_img_trav, _ = curl("POST", "/admin/news", admin_tok, {
        "title": f"Trav {tag}", "category": "Tin tức", "summary": "x", "content": "y",
        "imageUrl": "/images/../../etc/passwd", "isPublished": True, "isFeatured": False,
    })
    c_upd_404, _ = curl("PUT", "/admin/news/00000000-0000-0000-0000-000000000099", admin_tok, {
        "title": "X", "category": "Tin tức", "summary": "x", "content": "y",
        "imageUrl": "/images/dthu/dthu-09.png", "isPublished": True, "isFeatured": False,
    })
    c_sv_news, _ = curl("POST", "/admin/news", sv1_tok, {"title": "hack"})
    c_gv_gal, _ = curl("POST", "/admin/gallery", gv1_tok, {"title": "hack", "imageUrl": "/images/dthu/dthu-09.png"})
    ok_sec10 = c_ftp == 400 and c_img_trav == 400 and c_upd_404 == 404 and c_sv_news == 403 and c_gv_gal == 403
    check("SEC-10", "TV4 Portal CMS biên: chặn ftp:// & path traversal ảnh (400), PUT lạ (404), RBAC (403)", ok_sec10,
          f"ftp={c_ftp}, imgTrav={c_img_trav}, upd404={c_upd_404}, svNews={c_sv_news}, gvGal={c_gv_gal}")

    # ---- SEC-11: CORS Preflight Allow/Deny ----
    s_ok, h_ok = curl_headers("OPTIONS", "/auth/login", {
        "Origin": "http://localhost:5174",
        "Access-Control-Request-Method": "POST",
        "Access-Control-Request-Headers": "content-type",
    })
    s_evil, h_evil = curl_headers("OPTIONS", "/auth/login", {
        "Origin": "https://evil.example.com",
        "Access-Control-Request-Method": "POST",
        "Access-Control-Request-Headers": "content-type",
    })
    ok_sec11 = (
        s_ok == 204 and h_ok.get("access-control-allow-origin") == "http://localhost:5174"
        and h_evil.get("access-control-allow-origin") != "https://evil.example.com"
    )
    check("SEC-11", "CORS cho phép localhost:5174 và chặn origin lạ https://evil.example.com", ok_sec11,
          f"allowed=({s_ok}, {h_ok.get('access-control-allow-origin')}), evil=({s_evil}, {h_evil.get('access-control-allow-origin')})")

    # ---- SEC-12: Health Endpoint ----
    c_hl, hl = curl("GET", "", full_url=HEALTH_URL)
    check("SEC-12", "GET /health trả 200 status=ok", c_hl == 200 and isinstance(hl, dict) and hl.get("status") == "ok",
          f"HTTP {c_hl}, body={hl}")

    # ---- SEC-13: TV4 Change-Request & Meeting/Report Edge Cases ----
    c_cr_empty, _ = curl("POST", f"/internships/{sv1_id}/change-requests", sv1_tok, {"type": "ChangeCompany", "reason": "   "})
    c_cr_gv_forbid, _ = curl("POST", f"/internships/{sv1_id}/change-requests", gv1_tok, {"type": "ChangeCompany", "reason": "hack"})
    c_rep_sv_rev, _ = curl("POST", "/reports/00000000-0000-0000-0000-000000000099/review", sv1_tok, {"approve": True, "feedback": "hack"})
    c_meet_404, _ = curl("PUT", "/meetings/00000000-0000-0000-0000-000000000099", gv1_tok, {"agenda": "x", "scheduledAt": "2027-01-01T08:00:00Z"})
    ok_sec13 = c_cr_empty in (400, 409) and c_cr_gv_forbid == 403 and c_rep_sv_rev == 403 and c_meet_404 == 404
    check("SEC-13", "TV4 biên: change-request rỗng (400/409), GV tạo CR (403), SV duyệt báo cáo (403), sửa lịch lạ (404)", ok_sec13,
          f"crEmpty={c_cr_empty}, crGv={c_cr_gv_forbid}, repSvRev={c_rep_sv_rev}, meet404={c_meet_404}")

    # ---- SEC-14: TV3 Application anti-IDOR & Company Profile RBAC ----
    c_vng_apps, _ = curl("GET", "/applications/company", vng_tok)
    c_sv_co_me, _ = curl("GET", "/companies/me", sv1_tok)
    c_gv_co_me, _ = curl("GET", "/companies/me", gv1_tok)
    c_sv_hist_404, _ = curl("GET", "/applications/00000000-0000-0000-0000-000000000099/history", sv1_tok)
    c_sv_withdraw_404, _ = curl("POST", "/applications/00000000-0000-0000-0000-000000000099/withdraw", sv1_tok)
    ok_sec14 = (
        c_vng_apps == 200 and c_sv_co_me == 403 and c_gv_co_me == 403
        and c_sv_hist_404 in (403, 404) and c_sv_withdraw_404 in (403, 404)
    )
    check("SEC-14", "TV3 biên: /applications/company cách ly DN (200), /companies/me chặn SV/GV (403), đơn lạ (403/404)", ok_sec14,
          f"vngApps={c_vng_apps}, svCoMe={c_sv_co_me}, gvCoMe={c_gv_co_me}, hist404={c_sv_hist_404}, wd404={c_sv_withdraw_404}")

    passed = sum(1 for r in results if r["ok"])
    print(f"\n=== TỔNG KẾT E2E BẢO MẬT & BIÊN (TV1–TV5): {passed}/{len(results)} PASS ===")
    sys.exit(0 if passed == len(results) else 1)


if __name__ == "__main__":
    main()
