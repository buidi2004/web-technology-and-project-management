#!/usr/bin/env python3
"""Kiểm thử E2E chuyên sâu đa kịch bản phụ thuộc xuyên suốt TV1 ↔ TV2 ↔ TV4 ↔ TV5
trên dữ liệu thật: ASP.NET Core (.NET 10 Release) + SQL Server 2022 + Qdrant + Gemini RAG + Blockchain mô phỏng.

Cách chạy:
  BASE=http://127.0.0.1:5055/api python3 backend/tests/e2e/acceptance_full_tv1_tv2_tv4_tv5.py
"""
import json
import os
import subprocess
import sys
import tempfile
from datetime import datetime, timedelta, timezone

BASE = os.environ.get("BASE", "http://127.0.0.1:5055/api").rstrip("/")
TMP_DIR = tempfile.mkdtemp(prefix="tv1245_deep_")
results = []


def curl(method, path, token=None, json_body=None, form=None):
    cmd = ["curl", "-sS", "-X", method, BASE + path, "-w", "\n%{http_code}"]
    if token:
        cmd += ["-H", f"Authorization: Bearer {token}"]
    if json_body is not None:
        cmd += ["-H", "Content-Type: application/json", "-d", json.dumps(json_body)]
    for k, v in (form or {}).items():
        cmd += ["-F", f"{k}={v}"]
    out = subprocess.run(cmd, capture_output=True, check=True).stdout
    body, _, code = out.rpartition(b"\n")
    status = int(code or 0)
    try:
        return status, json.loads(body or b"null")
    except json.JSONDecodeError:
        return status, body.decode(errors="replace")


def curl_raw(method, path, token=None):
    cmd = ["curl", "-sS", "-X", method, BASE + path, "-w", "\n%{http_code}"]
    if token:
        cmd += ["-H", f"Authorization: Bearer {token}"]
    out = subprocess.run(cmd, capture_output=True, check=True).stdout
    body, _, code = out.rpartition(b"\n")
    return int(code or 0), body


def check(case_id, desc, ok, evidence):
    results.append({"case": case_id, "desc": desc, "ok": bool(ok), "evidence": str(evidence)})
    print(f"[{'PASS' if ok else 'FAIL'}] {case_id} ({desc}): {evidence}")


def login(identifier, pw):
    code, data = curl("POST", "/auth/login", json_body={"identifier": identifier, "password": pw})
    assert code == 200 and isinstance(data, dict) and data.get("accessToken"), (identifier, code, data)
    return data["accessToken"], data["user"]


def make_file(filename, content):
    path = os.path.join(TMP_DIR, filename)
    mode = "wb" if isinstance(content, (bytes, bytearray)) else "w"
    kwargs = {} if mode == "wb" else {"encoding": "utf-8"}
    with open(path, mode, **kwargs) as f:
        f.write(content)
    return path


def main():
    tag = datetime.now(timezone.utc).strftime("%Y%m%d%H%M%S")
    admin_tok, _ = login("admin@dthu.edu.vn", "Admin@123")
    gv1_tok, _ = login("luong.thai.ngoc@dthu.edu.vn", "Gv@12345")
    sv1_tok, _ = login("sv001@student.dthu.edu.vn", "Sv@12345")
    sv2_tok, _ = login("sv002@student.dthu.edu.vn", "Sv@12345")

    # ---- Kịch bản A (TV1 + TV5): BR-17 chặn cấp cert chưa Passed/Published, cấp thật, verify QR, tampered file, anti-IDOR, revoke ----
    _, paged = curl("GET", "/internships?pageSize=100", admin_tok)
    items = paged.get("items", []) if isinstance(paged, dict) else []
    sv2_intern = next((x for x in items if x.get("studentCode") == "SV002"), None)
    failed_intern = next((x for x in items if x.get("status") == "Failed"), None)
    c_block_sv2, _ = curl("POST", f"/certificates/issue/{sv2_intern['id']}", admin_tok) if sv2_intern else (0, None)
    c_block_fail, _ = curl("POST", f"/certificates/issue/{failed_intern['id']}", admin_tok) if failed_intern else (0, None)
    check(
        "DEP-A1",
        "BR-17 chặn cấp chứng nhận Blockchain cho hồ sơ Active (SV002) & Failed",
        c_block_sv2 == 409 and (failed_intern is None or c_block_fail == 409),
        f"activeBlock={c_block_sv2}, failedBlock={c_block_fail if failed_intern else 'skipped(no failed fixture)'}",
    )

    # Xử lý hàng đợi Blockchain để chắc chắn cert được ghi vào ledger mô phỏng, rồi kiểm tra QR + download + tamper
    curl("POST", "/certificates/process-queue", admin_tok)
    _, certs = curl("GET", "/certificates", admin_tok)
    sample_cert = next((c for c in (certs if isinstance(certs, list) else []) if c.get("status") in ("Confirmed", "Revoked")), None)
    if sample_cert:
        rec_id = sample_cert["recordId"]
        cid = sample_cert["id"]
        c_ver, ver = curl("GET", f"/public/verify/{rec_id}")
        c_dl_ad, dl_bytes = curl_raw("GET", f"/certificates/{cid}/download", admin_tok)
        c_dl_sv2, _ = curl_raw("GET", f"/certificates/{cid}/download", sv2_tok)
        c_dl_guest, _ = curl_raw("GET", f"/certificates/{cid}/download")
        tampered = make_file("tampered.json", b'{"tampered":true}')
        c_tamp, tamp = curl("POST", "/public/verify-file", form={"recordId": rec_id, "file": f"@{tampered}"})
        tamp_outcome = tamp.get("outcome") if isinstance(tamp, dict) else None
        ver_outcome = ver.get("outcome") if isinstance(ver, dict) else None
        tamp_rejected = c_tamp == 200 and tamp_outcome in ("Mismatch", "Tampered", "Invalid", "Revoked", "NotFound")
        ver_ok = c_ver == 200 and ver_outcome in ("Valid", "Revoked", "NotFound")
        check(
            "DEP-A2",
            "QR Verify công khai, download cert (Admin 200 / SV khác 403 / Guest 401) & phát hiện tệp giả mạo",
            ver_ok and c_dl_ad == 200 and len(dl_bytes) > 10
            and c_dl_sv2 == 403 and c_dl_guest == 401 and tamp_rejected,
            f"verify={c_ver}(outcome={ver_outcome}), dlAd={c_dl_ad}, dlSv2={c_dl_sv2}, dlGuest={c_dl_guest}, tamper={c_tamp}(outcome={tamp_outcome})",
        )
    else:
        check("DEP-A2", "Cần ít nhất 1 certificate trong DB", False, "no certificates found")

    # ---- Kịch bản B (TV4 Portal CMS + Pre-serialized UTF-8 JSON PublicPortalCache invalidation + XSS guard) ----
    c_xss, _ = curl("POST", "/admin/news", admin_tok, {
        "title": f"XSS Test {tag}", "category": "Tin tức", "summary": "Test", "content": "Test",
        "imageUrl": "javascript:alert(1)", "isPublished": True, "isFeatured": False,
    })
    news_title = f"E2E Portal Cache {tag}"
    news_title_upd = f"E2E Portal Cache Updated {tag}"
    c_cn, created_news = curl("POST", "/admin/news", admin_tok, {
        "title": news_title, "category": "Thông báo", "summary": "Cache invalidation check",
        "content": "Nội dung kiểm tra cache byte JSON", "imageUrl": "/images/dthu/dthu-09.png",
        "isPublished": True, "isFeatured": False, "authorName": "QA Bot",
    })
    nid = created_news.get("id") if isinstance(created_news, dict) else None
    _, p1 = curl("GET", "/public/portal")
    seen_after_create = any(n.get("id") == nid and n.get("title") == news_title for n in (p1.get("news", []) if isinstance(p1, dict) else []))

    c_un, _ = curl("PUT", f"/admin/news/{nid}", admin_tok, {
        "title": news_title_upd, "category": "Thông báo", "summary": "Updated",
        "content": "Nội dung đã cập nhật", "imageUrl": "/images/dthu/dthu-09.png",
        "isPublished": True, "isFeatured": False, "authorName": "QA Bot",
    })
    _, p2 = curl("GET", "/public/portal")
    seen_after_update = any(n.get("id") == nid and n.get("title") == news_title_upd for n in (p2.get("news", []) if isinstance(p2, dict) else []))

    c_dn, _ = curl("DELETE", f"/admin/news/{nid}", admin_tok)
    _, p3 = curl("GET", "/public/portal")
    gone_after_delete = all(n.get("id") != nid for n in (p3.get("news", []) if isinstance(p3, dict) else []))
    check(
        "DEP-B1",
        "TV4 Portal CMS: chặn javascript: XSS (400) & vô hiệu hóa cache JSON byte tức thì khi Tạo/Sửa/Xóa",
        c_xss == 400 and c_cn in (200, 201) and seen_after_create and c_un == 200 and seen_after_update
        and c_dn in (200, 204) and gone_after_delete,
        f"xss={c_xss}, create={c_cn}(seen={seen_after_create}), update={c_un}(seen={seen_after_update}), del={c_dn}(gone={gone_after_delete})",
    )

    # ---- Kịch bản C (TV1 KB CRUD + Search + Deactivate + Delete + Chat anti-IDOR + Guard) ----
    kb_marker = f"DTHU-E2E-MAGIC-{tag}"
    c_kb_cr, kb_doc = curl("POST", "/admin/kb/documents", admin_tok, {
        "title": f"Tài liệu E2E {tag}",
        "category": "Hướng dẫn",
        "visibilityRoles": ["Student", "Lecturer", "Admin"],
        "summary": f"Quy định tạm thời mã {kb_marker} dành cho kiểm thử tự động.",
        "content": f"Mã kiểm thử duy nhất là {kb_marker}. Hạn nộp biểu mẫu phụ trợ là 17h00 thứ Sáu.",
        "isActive": True,
    })
    kid = kb_doc.get("id") if isinstance(kb_doc, dict) else None
    c_kb_s1, s1 = curl("GET", f"/admin/kb/search?q={kb_marker}&role=Student", admin_tok)
    found_when_active = c_kb_s1 == 200 and isinstance(s1, list) and any(kb_marker in json.dumps(x, ensure_ascii=False) for x in s1)
    c_kb_off, _ = curl("PATCH", f"/admin/kb/documents/{kid}", admin_tok, {"isActive": False})
    c_kb_s2, s2 = curl("GET", f"/admin/kb/search?q={kb_marker}&role=Student", admin_tok)
    hidden_when_inactive = c_kb_s2 == 200 and isinstance(s2, list) and not any(kb_marker in json.dumps(x, ensure_ascii=False) for x in s2)
    c_kb_del, _ = curl("DELETE", f"/admin/kb/documents/{kid}", admin_tok)

    # Chat validation & anti-IDOR
    c_sess, sess = curl("POST", "/chat/sessions", sv1_tok)
    sid = sess.get("id") if isinstance(sess, dict) else None
    c_empty_chat, _ = curl("POST", f"/chat/sessions/{sid}/messages", sv1_tok, {"content": "   "})
    c_idor_read, _ = curl("GET", f"/chat/sessions/{sid}/messages", sv2_tok)
    c_idor_send, _ = curl("POST", f"/chat/sessions/{sid}/messages", gv1_tok, {"content": "xâm nhập"})
    check(
        "DEP-C1",
        "TV1 KB vòng đời (Tạo→Search thấy→Tắt→Search ẩn→Xóa) & RAG Chat chặn rỗng (400)/IDOR (403)",
        c_kb_cr in (200, 201) and found_when_active and c_kb_off == 200 and hidden_when_inactive and c_kb_del in (200, 204)
        and c_empty_chat == 400 and c_idor_read == 403 and c_idor_send == 403,
        f"kbCr={c_kb_cr}, activeFound={found_when_active}, off={c_kb_off}, inactiveHidden={hidden_when_inactive}, del={c_kb_del}, "
        f"emptyChat={c_empty_chat}, idorRead={c_idor_read}, idorSend={c_idor_send}",
    )

    # ---- Kịch bản D (TV4 FormTemplates + PDF Download + AuditLogs + RBAC) ----
    form_pdf = make_file(f"form_{tag}.pdf", b"%PDF-1.4\n%TV4 Form Template E2E\n%%EOF\n")
    c_fup, fup = curl("POST", "/files?category=form", admin_tok, form={"file": f"@{form_pdf}"})
    fid = fup.get("id") if isinstance(fup, dict) else None
    c_fsv_block, _ = curl("POST", "/forms", sv1_tok, {"title": "Hack", "category": "Chung", "attachmentId": fid})
    c_fcr, fobj = curl("POST", "/forms", admin_tok, {
        "title": f"Biểu mẫu E2E {tag}", "category": "Đăng ký thực tập", "description": "Kiểm thử TV4", "attachmentId": fid,
    })
    c_flist, flist = curl("GET", "/forms", sv1_tok)
    form_visible_sv = c_flist == 200 and isinstance(flist, list) and any(x.get("title") == f"Biểu mẫu E2E {tag}" for x in flist)
    c_fdl_sv, fbytes = curl_raw("GET", f"/files/{fid}", sv1_tok)
    # Verify AuditLogs recorded TV4 CMS & Form actions
    missing_audits = []
    for act in ["CreatePortalNews", "UpdatePortalNews", "DeletePortalNews", "AddFormTemplate"]:
        c_au, au = curl("GET", f"/admin/audit-logs?action={act}&pageSize=5", admin_tok)
        if c_au != 200 or not isinstance(au, dict) or au.get("total", 0) < 1:
            missing_audits.append(act)
    check(
        "DEP-D1",
        "TV4 FormTemplates (SV 403 ghi, đọc & tải PDF 200) & đầy đủ 4 AuditLogs",
        c_fup == 200 and c_fsv_block == 403 and c_fcr in (200, 201) and form_visible_sv
        and c_fdl_sv == 200 and fbytes.startswith(b"%PDF-") and len(missing_audits) == 0,
        f"fup={c_fup}, svBlock={c_fsv_block}, fcr={c_fcr}, visibleSv={form_visible_sv}, dlSv={c_fdl_sv}(pdf={fbytes.startswith(b'%PDF-')}), missingAudits={missing_audits}",
    )

    passed = sum(1 for r in results if r["ok"])
    print(f"\n=== TỔNG KẾT E2E CHUYÊN SÂU TV1↔TV2↔TV4↔TV5: {passed}/{len(results)} PASS ===")
    sys.exit(0 if passed == len(results) else 1)


if __name__ == "__main__":
    main()
