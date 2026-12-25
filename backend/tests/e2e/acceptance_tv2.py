#!/usr/bin/env python3
"""Nghiệm thu E2E toàn diện Phân hệ Thành viên 2 (Xác thực, Tài khoản, Hồ sơ/CV & Đợt thực tập)
trên dữ liệu thật: API ASP.NET Core (.NET 10) + SQL Server 2022 thật.

Cách chạy:
  BASE=http://127.0.0.1:5098/api python3 backend/tests/e2e/acceptance_tv2.py
"""
import json
import os
import subprocess
import sys
import tempfile
from datetime import datetime, timedelta, timezone

BASE = os.environ.get("BASE", "http://127.0.0.1:5000/api").rstrip("/")
TMP_DIR = tempfile.mkdtemp(prefix="tv2_e2e_")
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


def check(case_id, desc, ok, evidence):
    results.append({"case": case_id, "desc": desc, "ok": bool(ok), "evidence": str(evidence)})
    print(f"[{'PASS' if ok else 'FAIL'}] {case_id} ({desc}): {evidence}")


def login(identifier, pw):
    code, data = curl("POST", "/auth/login", json_body={"identifier": identifier, "password": pw})
    return code, data


def make_pdf(filename, marker):
    path = os.path.join(TMP_DIR, filename)
    with open(path, "wb") as f:
        f.write(f"%PDF-1.4\n%{marker}\n%%EOF\n".encode("utf-8"))
    return path


def main():
    tag = datetime.now(timezone.utc).strftime("%Y%m%d%H%M%S")
    c_ad, ad_data = login("admin@dthu.edu.vn", "Admin@123")
    assert c_ad == 200 and ad_data.get("accessToken"), (c_ad, ad_data)
    admin_tok = ad_data["accessToken"]
    admin_id = ad_data["user"]["id"]

    # TV2-E2E-01: Đăng nhập bằng email & MSSV viết hoa + /me
    c_email, sv1_email = login("sv001@student.dthu.edu.vn", "Sv@12345")
    c_code, sv1_code = login("SV001", "Sv@12345")
    sv1_tok = sv1_code.get("accessToken") if isinstance(sv1_code, dict) else None
    c_me, me_sv1 = curl("GET", "/me", sv1_tok)
    check(
        "TV2-E2E-01",
        "Đăng nhập email/MSSV hoa & /api/me trả đúng vai trò Student",
        c_email == 200 and c_code == 200 and c_me == 200 and me_sv1.get("role") == "Student",
        f"email={c_email}, code={c_code}, me={c_me}(role={me_sv1.get('role') if isinstance(me_sv1, dict) else 'err'})",
    )

    # TV2-E2E-02: forgot-password trả 503 sạch khi chưa cấu hình SMTP
    c_fp, _ = curl("POST", "/auth/forgot-password", json_body={"email": "sv001@student.dthu.edu.vn"})
    check("TV2-E2E-02", "Quên mật khẩu trả 503 sạch khi chưa cấu hình SMTP", c_fp == 503, f"HTTP {c_fp}")

    # TV2-E2E-03: Import hỗn hợp SV (giữ số 0 đầu) + trùng + sai email
    lead_zero_code = f"00{tag[-8:]}"
    dup_code = lead_zero_code
    bad_email_code = f"01{tag[-8:]}"
    rows = [
        {"studentCode": lead_zero_code, "fullName": f"SV TV2 {tag}", "email": f"tv2.{tag}@student.dthu.edu.vn",
         "className": "DH22CNTT01", "major": "Công nghệ thông tin", "credits": 120, "hasPassedTtcs": True},
        {"studentCode": dup_code, "fullName": "SV Trùng", "email": f"tv2.{tag}@student.dthu.edu.vn",
         "className": "DH22CNTT01", "major": "Công nghệ thông tin", "credits": 80, "hasPassedTtcs": False},
        {"studentCode": bad_email_code, "fullName": "SV Lỗi Email", "email": "not-an-email",
         "className": "DH22CNTT01", "major": "Công nghệ thông tin", "credits": 80, "hasPassedTtcs": False},
    ]
    c_imp, imp_res = curl("POST", "/admin/users/import-students", admin_tok, rows)
    c_list, users_res = curl("GET", f"/admin/users?q={lead_zero_code}&role=Student", admin_tok)
    found_sv = next((u for u in (users_res.get("items", []) if isinstance(users_res, dict) else []) if u.get("username") == lead_zero_code), None)
    check(
        "TV2-E2E-03",
        "Import hỗn hợp SV giữ số 0 đầu (created=1, skipped=1, failed=1)",
        c_imp == 200 and imp_res.get("created") == 1 and imp_res.get("skipped") == 1 and imp_res.get("failed") == 1
        and c_list == 200 and found_sv is not None,
        f"imp={imp_res}, foundLeadingZero={found_sv is not None}",
    )

    # TV2-E2E-04: Khóa tạm brute-force sau 5 lần sai & Giáo vụ mở khóa bằng PUT /status = Active (AuditLog)
    sv_id = found_sv["id"] if found_sv else None
    sv_email = f"tv2.{tag}@student.dthu.edu.vn"
    sv_pw = f"{lead_zero_code}@123"
    wrong_codes = [login(sv_email, "WrongPass@1")[0] for _ in range(5)]
    c_locked_try, _ = login(sv_email, sv_pw)
    c_unlock, _ = curl("PUT", f"/admin/users/{sv_id}/status", admin_tok, {"status": "Active"})
    c_after_unlock, unlocked_login = login(sv_email, sv_pw)
    sv_tok = unlocked_login.get("accessToken") if isinstance(unlocked_login, dict) else None
    c_audit, audit_res = curl("GET", f"/admin/audit-logs?action=UnlockBruteForceLockout&entityId={sv_id}", admin_tok)
    check(
        "TV2-E2E-04",
        "Khóa tạm brute-force (5 lần sai) & Giáo vụ mở khóa Active ghi AuditLog",
        all(c == 401 for c in wrong_codes) and c_locked_try in (401, 403, 423, 429)
        and c_unlock == 204 and c_after_unlock == 200
        and c_audit == 200 and audit_res.get("total", 0) >= 1,
        f"wrongs={wrong_codes}, duringLock={c_locked_try}, unlock={c_unlock}, after={c_after_unlock}, auditTotal={audit_res.get('total') if isinstance(audit_res, dict) else 'err'}",
    )

    # TV2-E2E-05: Khóa tài khoản thu hồi ngay JWT cũ (401) & chặn tự khóa Admin (400)
    c_self_lock, _ = curl("PUT", f"/admin/users/{admin_id}/status", admin_tok, {"status": "Locked"})
    c_lock_sv, _ = curl("PUT", f"/admin/users/{sv_id}/status", admin_tok, {"status": "Locked"})
    c_old_jwt, _ = curl("GET", "/me", sv_tok)
    c_restore_sv, _ = curl("PUT", f"/admin/users/{sv_id}/status", admin_tok, {"status": "Active"})
    c_relogin, relogin_data = login(sv_email, sv_pw)
    sv_tok = relogin_data.get("accessToken") if isinstance(relogin_data, dict) else sv_tok
    check(
        "TV2-E2E-05",
        "Khóa tài khoản thu hồi JWT cũ (401) & chặn tự khóa Admin (400)",
        c_self_lock in (400, 409) and c_lock_sv == 204 and c_old_jwt == 401 and c_restore_sv == 204 and c_relogin == 200,
        f"selfLock={c_self_lock}, lockSv={c_lock_sv}, oldJwt={c_old_jwt}, restore={c_restore_sv}, relogin={c_relogin}",
    )

    # TV2-E2E-06: Validation độ dài hồ sơ SV (400) + upload CV & anti-IDOR tải CV
    c_bad_phone, _ = curl("PUT", "/me/student-profile", sv_tok, {"phone": "0" * 31, "skills": "C#", "bio": "ok", "cvShareConsent": False})
    c_bad_skills, _ = curl("PUT", "/me/student-profile", sv_tok, {"phone": "0901234567", "skills": "x" * 1001, "bio": "ok", "cvShareConsent": False})
    c_bad_bio, _ = curl("PUT", "/me/student-profile", sv_tok, {"phone": "0901234567", "skills": "C#", "bio": "b" * 2001, "cvShareConsent": False})
    cv_pdf = make_pdf("cv-tv2.pdf", f"TV2 CV {tag}")
    c_cv_up, cv_up = curl("POST", "/files?category=cv", sv_tok, form={"file": f"@{cv_pdf}"})
    cv_id = cv_up.get("id") if isinstance(cv_up, dict) else None
    c_prof_ok, _ = curl("PUT", "/me/student-profile", sv_tok, {
        "phone": "0901234567",
        "skills": "C#, React, SQL Server",
        "bio": "Sinh viên TV2 E2E",
        "cvUrl": f"/api/files/{cv_id}",
        "cvShareConsent": True,
    })
    c_dl_own, _ = curl("GET", f"/files/{cv_id}", sv_tok)
    c_dl_other, _ = curl("GET", f"/files/{cv_id}", sv1_tok)
    check(
        "TV2-E2E-06",
        "Validation độ dài hồ sơ (400), upload CV thật & chặn IDOR tải CV (403)",
        c_bad_phone == 400 and c_bad_skills == 400 and c_bad_bio == 400
        and c_cv_up == 200 and c_prof_ok == 204 and c_dl_own == 200 and c_dl_other == 403,
        f"badPhone={c_bad_phone}, badSkills={c_bad_skills}, badBio={c_bad_bio}, cvUp={c_cv_up}, profOk={c_prof_ok}, own={c_dl_own}, other={c_dl_other}",
    )

    # TV2-E2E-07: Vòng đời đợt (Draft ẩn, giữ múi giờ Unspecified UTC, weights!=100 400, Open, Eligibility, Close)
    now = datetime.now(timezone.utc)
    base_d = now.date()
    reg_start_unspec = f"{(base_d - timedelta(days=1)).isoformat()}T00:00:00"
    reg_end_unspec = f"{(base_d + timedelta(days=5)).isoformat()}T00:00:00"
    start_unspec = f"{(base_d + timedelta(days=7)).isoformat()}T00:00:00"
    end_unspec = f"{(base_d + timedelta(days=70)).isoformat()}T00:00:00"
    rep_unspec = f"{(base_d + timedelta(days=77)).isoformat()}T00:00:00"
    grad_unspec = f"{(base_d + timedelta(days=90)).isoformat()}T00:00:00"

    bad_cfg = {
        "minCredits": 70, "requirePassedTtcs": False, "minDurationWeeks": 6, "maxDurationWeeks": 8,
        "requireProposal": False, "minLogPercent": 80, "maxApplicationsPerStudent": 5, "offerExpiryDays": 3,
        "maxStudentsPerLecturer": 15, "maxReviewStudents": 15, "changeCompanyWindowWeeks": 2, "evaluationOpenBeforeEndDays": 7,
        "companyWeight": 0.5, "processWeight": 0.2, "reportWeight": 0.4, "reviewerWeight": 0.0, "passScore": 5.0,
    }
    c_bad_w, _ = curl("POST", "/periods", admin_tok, {
        "name": f"TV2 Bad Weight {tag}", "type": "Ttcs",
        "registerStart": reg_start_unspec, "registerEnd": reg_end_unspec,
        "startDate": start_unspec, "endDate": end_unspec,
        "reportDeadline": rep_unspec, "gradingDeadline": grad_unspec,
        "config": bad_cfg,
    })
    good_cfg = dict(bad_cfg, companyWeight=0.4)
    c_cr_p, period = curl("POST", "/periods", admin_tok, {
        "name": f"E2E TV2 Period {tag}", "type": "Ttcs",
        "registerStart": reg_start_unspec, "registerEnd": reg_end_unspec,
        "startDate": start_unspec, "endDate": end_unspec,
        "reportDeadline": rep_unspec, "gradingDeadline": grad_unspec,
        "config": good_cfg,
    })
    pid = period.get("id") if isinstance(period, dict) else None
    utc_kept = isinstance(period, dict) and period.get("registerStart", "").endswith("T00:00:00Z")
    c_draft_hidden_sv, _ = curl("GET", f"/periods/{pid}", sv_tok)
    c_open_p, _ = curl("POST", f"/periods/{pid}/open", admin_tok)
    c_elig, elig = curl("GET", f"/periods/{pid}/eligibility", sv_tok)
    c_close_ok, _ = curl("POST", f"/periods/{pid}/close", admin_tok)
    check(
        "TV2-E2E-07",
        "Vòng đời đợt: weights!=100 (400), giữ UTC 00:00:00Z, Draft ẩn SV (404), Open, Eligibility & Close",
        c_bad_w == 400 and c_cr_p in (200, 201) and utc_kept and c_draft_hidden_sv == 404
        and c_open_p == 204 and c_elig == 200 and elig.get("eligible") is True and c_close_ok == 204,
        f"badW={c_bad_w}, cr={c_cr_p}, utcKept={utc_kept}, draftSv={c_draft_hidden_sv}, open={c_open_p}, elig={elig}, close={c_close_ok}",
    )

    # TV2-E2E-08: Negative RBAC cho endpoints TV2
    c_gv_ad, gv_data = login("luong.thai.ngoc@dthu.edu.vn", "Gv@12345")
    gv_tok = gv_data.get("accessToken") if c_gv_ad == 200 else None
    neg = [
        ("Guest -> /admin/users", curl("GET", "/admin/users")[0] == 401),
        ("Student -> /admin/users", curl("GET", "/admin/users", sv_tok)[0] == 403),
        ("Lecturer -> /admin/users/import-students", curl("POST", "/admin/users/import-students", gv_tok, [])[0] == 403),
        ("Student -> POST /periods", curl("POST", "/periods", sv_tok, {})[0] == 403),
        ("Lecturer -> POST /periods/{id}/open", curl("POST", f"/periods/{pid}/open", gv_tok)[0] == 403),
        ("Student -> POST /periods/{id}/close", curl("POST", f"/periods/{pid}/close", sv_tok)[0] == 403),
    ]
    failed_neg = [n for n, ok in neg if not ok]
    check(
        "TV2-E2E-08",
        "Ma trận Negative RBAC TV2 (6 kiểm tra)",
        len(failed_neg) == 0,
        f"passed={len(neg) - len(failed_neg)}/{len(neg)}, failed={failed_neg}",
    )

    passed = sum(1 for r in results if r["ok"])
    print(f"\n=== TỔNG KẾT E2E TV2: {passed}/{len(results)} PASS ===")
    sys.exit(0 if passed == len(results) else 1)


if __name__ == "__main__":
    main()
