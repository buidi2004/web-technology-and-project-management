#!/usr/bin/env python3
"""Nghiệm thu E2E toàn diện Phân hệ Thành viên 5 (Chấm điểm Rubric, Trung tâm Thông báo, Thống kê & QA RBAC)
trên API ASP.NET Core (.NET 10) + SQL Server 2022 thật.

Cách chạy:
  TV5_UNLOCK_INTERNSHIP_ID=<fixture-guid> BASE=http://127.0.0.1:5000/api python3 backend/tests/e2e/acceptance_tv5.py
"""
import json
import os
import subprocess
import sys
import tempfile

BASE = os.environ.get("BASE", "http://127.0.0.1:5000/api").rstrip("/")
results = []
TMP_DIR = tempfile.mkdtemp(prefix="tv5_e2e_")


def curl(method, path, token=None, json_body=None, form=None):
    cmd = ["curl", "-s", "-X", method, BASE + path, "-w", "\n%{http_code}"]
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
    assert code == 200 and isinstance(data, dict) and data.get("accessToken"), (identifier, code, data)
    return data["accessToken"], data["user"]


def main():
    # Đăng nhập 4 vai trò từ DbSeeder
    admin_tok, _ = login("admin@dthu.edu.vn", "Admin@123")
    gv1_tok, _ = login("luong.thai.ngoc@dthu.edu.vn", "Gv@12345")
    sv1_tok, _ = login("sv001@student.dthu.edu.vn", "Sv@12345")
    sv2_tok, _ = login("sv002@student.dthu.edu.vn", "Sv@12345")
    fpt_tok, _ = login("hr@fpt-demo.vn", "Hr@12345")

    # TV5-E2E-01: Rubric templates cho 4 vai trò (tổng trọng số = 100%)
    roles = ["Company", "LecturerProcess", "LecturerReport", "Reviewer"]
    sums = {}
    for role in roles:
        c, tpl = curl("GET", f"/evaluations/template/{role}", gv1_tok)
        sums[role] = sum(item["weight"] for item in tpl) if c == 200 and isinstance(tpl, list) else -1
    check("TV5-E2E-01", "Rubric templates 4 vai trò tổng 100%", all(v == 100 for v in sums.values()), sums)

    # TV5-E2E-02: Upload phiếu đánh giá có ký tên (/api/files?category=evaluation)
    pdf_path = os.path.join(TMP_DIR, "phieu-danh-gia-ky-ten.pdf")
    with open(pdf_path, "wb") as f:
        f.write(b"%PDF-1.4\n%TV5 Signed Evaluation Attachment\n")
    c, up = curl("POST", "/files?category=evaluation", fpt_tok, form={"file": f"@{pdf_path}"})
    check("TV5-E2E-02", "Upload phiếu đánh giá có ký tên (evaluation)", c == 200 and isinstance(up, dict) and up.get("id"), f"HTTP {c}")

    # Lấy danh sách đợt và hồ sơ thực tập
    c_p, periods = curl("GET", "/periods", admin_tok)
    c_i, paged = curl("GET", "/internships?pageSize=50", admin_tok)
    items = paged.get("items", []) if isinstance(paged, dict) else []
    check("TV5-E2E-03", "Tải đợt & hồ sơ nền cho kiểm thử TV5", c_p == 200 and c_i == 200 and len(items) > 0, f"periods={len(periods)}, internships={len(items)}")

    sv1_intern = next((x for x in items if x.get("studentCode") == "SV001"), None)
    sv2_intern = next((x for x in items if x.get("studentCode") == "SV002"), None)
    check("TV5-E2E-FIXTURE-01", "Seed fixture SV001 có hồ sơ thực tập", sv1_intern is not None,
          sv1_intern.get("id") if sv1_intern else "missing SV001 internship")
    check("TV5-E2E-FIXTURE-02", "Seed fixture SV002 có hồ sơ thực tập", sv2_intern is not None,
          sv2_intern.get("id") if sv2_intern else "missing SV002 internship")

    # TV5-E2E-04: BR-16 bảo mật điểm trước công bố + chống IDOR xem phiếu đánh giá
    if sv1_intern:
        c_own, evals_sv1 = curl("GET", f"/evaluations/internship/{sv1_intern['id']}", sv1_tok)
        c_idor, _ = curl("GET", f"/evaluations/internship/{sv1_intern['id']}", sv2_tok)
        check("TV5-E2E-04", "SV001 xem phiếu sau công bố & chặn IDOR SV002 (403)", c_own == 200 and c_idor == 403, f"own={c_own}, idor={c_idor}")

    if sv2_intern:
        c_unpub, evals_sv2 = curl("GET", f"/evaluations/internship/{sv2_intern['id']}", sv2_tok)
        check("TV5-E2E-05", "BR-16 ẩn điểm chưa công bố với SV002", c_unpub == 200 and evals_sv2 == [], f"HTTP {c_unpub}, count={len(evals_sv2) if isinstance(evals_sv2, list) else 'err'}")

    # TV5-E2E-06: BR-15 & BR-19 chỉ dùng hồ sơ riêng đã có chứng nhận hiệu lực.
    unlock_id = os.environ.get("TV5_UNLOCK_INTERNSHIP_ID")
    if unlock_id:
        c_empty, _ = curl("POST", f"/evaluations/internship/{unlock_id}/unlock", admin_tok, {"reason": "   "})
        c_cert, body_cert = curl("POST", f"/evaluations/internship/{unlock_id}/unlock", admin_tok, {"reason": "Kiểm thử BR-19"})
        check("TV5-E2E-06", "BR-15 thiếu lý do (400) & BR-19 chặn hồ sơ có cert hiệu lực (409)",
              c_empty == 400 and c_cert == 409, f"empty={c_empty}, unlock={c_cert}, detail={body_cert}")
    else:
        check("TV5-E2E-06", "Cần fixture riêng có chứng nhận hiệu lực cho BR-19", False,
              "missing TV5_UNLOCK_INTERNSHIP_ID")

    # TV5-E2E-07: Trung tâm thông báo — lọc chưa đọc, chống IDOR đánh dấu đọc chéo, broadcast GVHD & Admin
    c_br_gv, br_gv = curl("POST", "/notifications/broadcast", gv1_tok, {"title": "TV5 QA Broadcast GV", "message": "Nhắc kiểm tra điểm quá trình"})
    c_br_ad, br_ad = curl("POST", "/notifications/broadcast", admin_tok, {"title": "TV5 QA Broadcast Admin", "message": "Lịch công bố điểm cuối đợt"})
    c_br_sv, _ = curl("POST", "/notifications/broadcast", sv1_tok, {"title": "Hack", "message": "Unauthorized"})
    check("TV5-E2E-07", "Broadcast phân quyền GVHD/Admin (200) & chặn SV (403)", c_br_gv == 200 and c_br_ad == 200 and c_br_sv == 403, f"gv={c_br_gv}/{br_gv}, admin={c_br_ad}/{br_ad}, sv={c_br_sv}")

    c_n1, n_sv1 = curl("GET", "/notifications?unreadOnly=false&take=20", sv1_tok)
    c_n2, n_sv2 = curl("GET", "/notifications?unreadOnly=true&take=20", sv2_tok)
    idor_read_ok = True
    if c_n2 == 200 and isinstance(n_sv2, dict) and n_sv2.get("items"):
        target_id = n_sv2["items"][0]["id"]
        before_unread = n_sv2["unread"]
        # SV1 cố đánh dấu đã đọc thông báo của SV2 -> unread của SV2 không đổi
        curl("POST", f"/notifications/{target_id}/read", sv1_tok)
        _, n_sv2_after = curl("GET", "/notifications?unreadOnly=true&take=20", sv2_tok)
        idor_read_ok = n_sv2_after.get("unread") == before_unread
    check("TV5-E2E-08", "Thông báo cá nhân & chống đánh dấu đọc chéo IDOR", c_n1 == 200 and c_n2 == 200 and idor_read_ok, f"sv1={c_n1}, sv2={c_n2}, idor_safe={idor_read_ok}")

    # TV5-E2E-09: 3 API Dashboard & Admin Stats khớp schema TV5
    c_ds, ds = curl("GET", "/dashboard/student", sv1_tok)
    c_dl, dl = curl("GET", "/dashboard/lecturer", gv1_tok)
    c_da, da = curl("GET", "/admin/stats", admin_tok)
    ds_ok = c_ds == 200 and isinstance(ds, dict) and "unreadNotifications" in ds
    dl_ok = c_dl == 200 and isinstance(dl, dict) and "reviewStudents" in dl and "lagging" in dl
    da_ok = c_da == 200 and isinstance(da, dict) and "passRate" in da and "missingCompanyEvaluations" in da
    check("TV5-E2E-09", "Dashboard SV, GV & Admin Stats trả đúng schema TV5", ds_ok and dl_ok and da_ok, f"sv={c_ds}, gv={c_dl}, admin={c_da}")

    # TV5-E2E-10: Ma trận Negative RBAC 4 vai trò + Khách (401/403)
    neg_checks = [
        ("Guest -> /notifications", curl("GET", "/notifications")[0] == 401),
        ("Guest -> /admin/stats", curl("GET", "/admin/stats")[0] == 401),
        ("Student -> /admin/stats", curl("GET", "/admin/stats", sv1_tok)[0] == 403),
        ("Student -> /dashboard/lecturer", curl("GET", "/dashboard/lecturer", sv1_tok)[0] == 403),
        ("Lecturer -> /dashboard/student", curl("GET", "/dashboard/student", gv1_tok)[0] == 403),
        ("Company -> /admin/stats", curl("GET", "/admin/stats", fpt_tok)[0] == 403),
        ("Company -> /notifications/broadcast", curl("POST", "/notifications/broadcast", fpt_tok, {"title": "x", "message": "y"})[0] == 403),
    ]
    if sv1_intern:
        neg_checks.append(("Student -> finalize", curl("POST", f"/evaluations/internship/{sv1_intern['id']}/finalize", sv1_tok)[0] == 403))
        neg_checks.append(("Lecturer -> publish", curl("POST", f"/evaluations/internship/{sv1_intern['id']}/publish", gv1_tok)[0] == 403))
    failed_neg = [name for name, ok in neg_checks if not ok]
    check("TV5-E2E-10", "Ma trận Negative RBAC 4 vai trò + Khách", len(failed_neg) == 0, f"passed={len(neg_checks)-len(failed_neg)}/{len(neg_checks)}, failed={failed_neg}")

    passed = sum(1 for r in results if r["ok"])
    print(f"\n=== TỔNG KẾT E2E TV5: {passed}/{len(results)} PASS ===")
    sys.exit(0 if passed == len(results) else 1)


if __name__ == "__main__":
    main()
