#!/usr/bin/env python3
"""Nghiệm thu E2E toàn diện Phân hệ Thành viên 5 (Chấm điểm Rubric, Trung tâm Thông báo,
Thống kê & QA RBAC) trên API ASP.NET Core (.NET 10) + SQL Server 2022 thật.

Cách chạy:
  BASE=http://127.0.0.1:5055/api python3 backend/tests/e2e/acceptance_tv5.py
  # Tùy chọn: chỉ định hồ sơ riêng có chứng nhận hiệu lực cho BR-19:
  TV5_UNLOCK_INTERNSHIP_ID=<fixture-guid> BASE=http://127.0.0.1:5055/api python3 backend/tests/e2e/acceptance_tv5.py
  # Tùy chọn: xuất JSON kết quả chi tiết:
  REPORT_JSON=/tmp/tv5_e2e_report.json BASE=http://127.0.0.1:5055/api python3 backend/tests/e2e/acceptance_tv5.py
"""
import json
import os
import subprocess
import sys
import tempfile
import time
from datetime import datetime, timedelta, timezone

BASE = os.environ.get("BASE", "http://127.0.0.1:5000/api").rstrip("/")
REPORT_JSON = os.environ.get("REPORT_JSON", "").strip()
TMP_DIR = tempfile.mkdtemp(prefix="tv5_e2e_")

results = []
started_at = datetime.now(timezone.utc)


def curl(method, path, token=None, json_body=None, form=None):
    cmd = ["curl", "-sS", "-X", method, BASE + path, "-w", "\n%{http_code}\n%{time_total}"]
    if token:
        cmd += ["-H", f"Authorization: Bearer {token}"]
    if json_body is not None:
        cmd += ["-H", "Content-Type: application/json", "-d", json.dumps(json_body)]
    for k, v in (form or {}).items():
        cmd += ["-F", f"{k}={v}"]
    t0 = time.perf_counter()
    proc = subprocess.run(cmd, capture_output=True)
    wall_ms = round((time.perf_counter() - t0) * 1000.0, 2)
    if proc.returncode != 0:
        return 0, proc.stderr.decode(errors="replace").strip(), wall_ms
    lines = proc.stdout.rsplit(b"\n", 2)
    if len(lines) != 3:
        return 0, proc.stdout.decode(errors="replace"), wall_ms
    body, code_b, _time_b = lines
    status = int(code_b or 0)
    try:
        parsed = json.loads(body or b"null")
    except json.JSONDecodeError:
        parsed = body.decode(errors="replace")
    return status, parsed, wall_ms


def curl_raw(method, path, token=None):
    cmd = ["curl", "-sS", "-X", method, BASE + path, "-w", "\n%{http_code}"]
    if token:
        cmd += ["-H", f"Authorization: Bearer {token}"]
    proc = subprocess.run(cmd, capture_output=True)
    if proc.returncode != 0:
        return 0, b""
    body, _, code_b = proc.stdout.rpartition(b"\n")
    return int(code_b or 0), body


def check(case_id, desc, ok, evidence, group="core"):
    results.append({
        "case": case_id,
        "group": group,
        "desc": desc,
        "ok": bool(ok),
        "evidence": str(evidence),
    })
    print(f"[{'PASS' if ok else 'FAIL'}] {case_id} ({desc}): {evidence}")


def login(identifier, pw):
    code, data, _ = curl("POST", "/auth/login", json_body={"identifier": identifier, "password": pw})
    assert code == 200 and isinstance(data, dict) and data.get("accessToken"), (identifier, code, data)
    return data["accessToken"], data["user"]


def iso_utc(dt):
    return dt.astimezone(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")


def make_pdf(filename, marker):
    path = os.path.join(TMP_DIR, filename)
    content = (
        f"%PDF-1.4\n"
        f"% {marker}\n"
        f"1 0 obj << /Type /Catalog /Pages 2 0 R >> endobj\n"
        f"2 0 obj << /Type /Pages /Kids [3 0 R] /Count 1 >> endobj\n"
        f"3 0 obj << /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] >> endobj\n"
        f"%%EOF\n"
    ).encode("utf-8")
    with open(path, "wb") as f:
        f.write(content)
    return path


def upload_file(token, category, pdf_path):
    return curl("POST", f"/files?category={category}", token, form={"file": f"@{pdf_path}"})


def create_isolated_period(admin_tok, tag):
    """Tạo & mở một đợt TTTN thật để sinh viên đăng ký hợp lệ qua API."""
    now = datetime.now(timezone.utc)
    payload = {
        "name": f"E2E TV5 TTTN {tag}",
        "type": "Tttn",
        "registerStart": iso_utc(now - timedelta(days=1)),
        "registerEnd": iso_utc(now + timedelta(days=1)),
        "startDate": iso_utc(now - timedelta(days=90)),
        "endDate": iso_utc(now + timedelta(days=2)),
        "reportDeadline": iso_utc(now + timedelta(days=7)),
        "gradingDeadline": iso_utc(now + timedelta(days=14)),
        "config": {
            "minCredits": 110,
            "requirePassedTtcs": True,
            "minDurationWeeks": 10,
            "maxDurationWeeks": 15,
            "requireProposal": False,
            "minLogPercent": 80,
            "maxApplicationsPerStudent": 5,
            "offerExpiryDays": 3,
            "maxStudentsPerLecturer": 15,
            "maxReviewStudents": 15,
            "changeCompanyWindowWeeks": 2,
            "evaluationOpenBeforeEndDays": 7,
            "companyWeight": 0.3,
            "processWeight": 0.0,
            "reportWeight": 0.3,
            "reviewerWeight": 0.4,
            "passScore": 5.0,
        },
    }
    c, p, _ = curl("POST", "/periods", admin_tok, payload)
    assert c in (200, 201) and isinstance(p, dict) and p.get("id"), (c, p)
    c_open, _, _ = curl("POST", f"/periods/{p['id']}/open", admin_tok)
    assert c_open in (200, 204), c_open
    return p


def advance_isolated_period_to_grading(period_id):
    """Chỉ dịch mốc ReportDeadline/EndDate của ĐỢT CÁCH LY E2E về quá khứ để RefreshStatusesAsync tự chuyển sang Grading."""
    sql = (
        f"UPDATE Periods SET ReportDeadline = DATEADD(day, -1, GETUTCDATE()), EndDate = DATEADD(day, -2, GETUTCDATE()) "
        f"WHERE Id = '{period_id}'; "
        f"UPDATE Internships SET EndDate = DATEADD(day, -2, GETUTCDATE()) WHERE PeriodId = '{period_id}';"
    )
    cmd = [
        "docker", "exec", "internship-sqlserver",
        "/opt/mssql-tools18/bin/sqlcmd",
        "-S", "localhost", "-U", "sa", "-P", "Internship@12345",
        "-d", "Internship", "-C", "-Q", sql,
    ]
    proc = subprocess.run(cmd, capture_output=True, text=True)
    if proc.returncode != 0:
        raise RuntimeError(f"Cannot advance isolated period {period_id}: {proc.stderr or proc.stdout}")


def import_student(admin_tok, code, full_name, email):
    rows = [{
        "studentCode": code,
        "fullName": full_name,
        "email": email,
        "className": "DH21CNTT01",
        "major": "Công nghệ thông tin",
        "credits": 120,
        "hasPassedTtcs": True,
    }]
    c, res, _ = curl("POST", "/admin/users/import-students", admin_tok, rows)
    assert c == 200 and isinstance(res, dict) and res.get("created") == 1, (c, res)
    return login(email, f"{code}@123")


def create_grading_internship(admin_tok, sv_tok, period_id, fpt_company_id, gv_id, reviewer_id, tag):
    """Tạo hồ sơ thực tập thật, duyệt, phân công GVHD/GVPB, gán FPT, và nộp báo cáo cuối PDF."""
    now = datetime.now(timezone.utc)
    acc_pdf = make_pdf(f"acceptance_{tag}.pdf", f"TV5 Acceptance Letter {tag}")
    c_acc, acc_up, _ = upload_file(sv_tok, "acceptance", acc_pdf)
    assert c_acc == 200 and isinstance(acc_up, dict) and acc_up.get("id"), (c_acc, acc_up)

    c_cr, intern, _ = curl("POST", "/internships", sv_tok, {
        "periodId": period_id,
        "source": "SelfFound",
        "companyName": "FPT Software Việt Nam",
        "companyTaxCode": "0102100740",
        "workAddress": "Khu Công nghệ cao, TP. Thủ Đức",
        "positionTitle": f"Thực tập sinh E2E TV5 {tag}",
        "mentorName": "Phạm Minh Tuấn",
        "mentorEmail": "hr@fpt-demo.vn",
        "mentorPhone": "02873009999",
        "startDate": iso_utc(now - timedelta(days=90)),
        "endDate": iso_utc(now + timedelta(days=2)),
        "acceptanceLetterUrl": f"/api/files/{acc_up['id']}",
        "submit": True,
        "companyId": fpt_company_id,
    })
    assert c_cr in (200, 201) and isinstance(intern, dict) and intern.get("id"), (c_cr, intern)
    iid = intern["id"]

    c_ap, _, _ = curl("POST", f"/internships/{iid}/approve", admin_tok, {"note": f"Duyệt E2E {tag}"})
    assert c_ap in (200, 204), c_ap

    c_as, _, _ = curl("POST", f"/internships/{iid}/assign", admin_tok, {"lecturerId": gv_id, "reviewerId": reviewer_id})
    assert c_as in (200, 204), c_as

    c_co, _, _ = curl("POST", f"/internships/{iid}/assign-company", admin_tok, {
        "companyId": fpt_company_id,
        "positionTitle": f"Thực tập sinh E2E TV5 {tag}",
        "mentorName": "Phạm Minh Tuấn",
        "mentorEmail": "hr@fpt-demo.vn",
        "mentorPhone": "02873009999",
    })
    assert c_co in (200, 204), c_co

    # Nộp 12/14 nhật ký tuần thật (>= 80% theo BR-12) trước khi nộp báo cáo cuối
    for w in range(1, 13):
        c_log, _, _ = curl("POST", f"/internships/{iid}/logs", sv_tok, {
            "weekNo": w,
            "tasksDone": f"Tuần {w}: Triển khai chức năng E2E TV5",
            "results": f"Hoàn thành task tuần {w}",
            "nextWeekPlan": f"Kế hoạch tuần {w + 1}",
        })
        assert c_log in (200, 201), (w, c_log)

    # Nộp báo cáo cuối thật để không rơi vào ngoại lệ noReport
    report_pdf = make_pdf(f"final_report_{tag}.pdf", f"TV5 Final Report {tag}")
    c_up, up, _ = upload_file(sv_tok, "report", report_pdf)
    assert c_up == 200 and isinstance(up, dict) and up.get("id"), (c_up, up)
    c_rep, rep, _ = curl("POST", "/reports", sv_tok, {
        "internshipId": iid,
        "type": "FinalReport",
        "attachmentId": up["id"],
    })
    assert c_rep in (200, 201), (c_rep, rep)

    # Trả về hồ sơ Active; sẽ chuyển đồng thời cả đợt sang Grading sau khi cả A và B nộp báo cáo
    c_get, detail, _ = curl("GET", f"/internships/{iid}", admin_tok)
    assert c_get == 200 and isinstance(detail, dict), (c_get, detail)
    return detail


def criteria_list(template, score_map_or_val):
    out = []
    for t in template:
        name = t["name"]
        val = score_map_or_val[name] if isinstance(score_map_or_val, dict) else score_map_or_val
        out.append({"name": name, "score": val})
    return out


def main():
    tag = datetime.now(timezone.utc).strftime("%Y%m%d%H%M%S")

    # Đăng nhập các vai trò từ DbSeeder
    admin_tok, _ = login("admin@dthu.edu.vn", "Admin@123")
    gv1_tok, gv1_user = login("luong.thai.ngoc@dthu.edu.vn", "Gv@12345")   # GVHD SV001 (Passed)
    gv3_tok, gv3_user = login("le.minh.thu@dthu.edu.vn", "Gv@12345")       # GVHD SV002 (Active), GVPB SV001
    gv6_tok, gv6_user = login("huynh.le.uyen.minh@dthu.edu.vn", "Gv@12345")# GVHD SV003 (Active), GVPB SV002
    sv1_tok, _ = login("sv001@student.dthu.edu.vn", "Sv@12345")
    sv2_tok, _ = login("sv002@student.dthu.edu.vn", "Sv@12345")
    fpt_tok, _ = login("hr@fpt-demo.vn", "Hr@12345")

    # ---- TV5-E2E-01: Rubric templates 4 vai trò (tổng 100%, không trọng số âm) + invalid role 400 ----
    roles = ["Company", "LecturerProcess", "LecturerReport", "Reviewer"]
    templates = {}
    sums = {}
    non_neg = True
    for role in roles:
        c, tpl, _ = curl("GET", f"/evaluations/template/{role}", gv1_tok)
        if c == 200 and isinstance(tpl, list) and tpl:
            templates[role] = tpl
            sums[role] = sum(item["weight"] for item in tpl)
            if any(item["weight"] <= 0 for item in tpl):
                non_neg = False
        else:
            sums[role] = -1
    c_bad_role, _, _ = curl("GET", "/evaluations/template/UnknownRole", gv1_tok)
    check(
        "TV5-E2E-01",
        "Rubric templates 4 vai trò tổng 100%, không âm & chặn role sai (400)",
        all(v == 100 for v in sums.values()) and non_neg and c_bad_role in (400, 404),
        f"sums={sums}, badRole={c_bad_role}",
    )

    # ---- TV5-E2E-02: Upload & download phiếu đánh giá có ký tên + chống IDOR tệp ----
    pdf_path = make_pdf("phieu-danh-gia-ky-ten.pdf", f"TV5 Signed Evaluation {tag}")
    c_up, up, _ = upload_file(fpt_tok, "evaluation", pdf_path)
    eval_file_id = up.get("id") if isinstance(up, dict) else None
    c_dl_owner, body_owner = curl_raw("GET", f"/files/{eval_file_id}", fpt_tok) if eval_file_id else (0, b"")
    c_dl_admin, _ = curl_raw("GET", f"/files/{eval_file_id}", admin_tok) if eval_file_id else (0, b"")
    c_dl_sv2, _ = curl_raw("GET", f"/files/{eval_file_id}", sv2_tok) if eval_file_id else (0, b"")
    c_dl_guest, _ = curl_raw("GET", f"/files/{eval_file_id}") if eval_file_id else (0, b"")
    check(
        "TV5-E2E-02",
        "Upload/download phiếu đánh giá (evaluation) & chống IDOR tải tệp",
        c_up == 200 and bool(eval_file_id) and c_dl_owner == 200 and body_owner.startswith(b"%PDF-")
        and c_dl_admin == 200 and c_dl_sv2 == 403 and c_dl_guest == 401,
        f"up={c_up}, owner={c_dl_owner}(pdf={body_owner.startswith(b'%PDF-')}), admin={c_dl_admin}, sv2={c_dl_sv2}, guest={c_dl_guest}",
    )

    # ---- TV5-E2E-03: Tải đợt & hồ sơ nền cho kiểm thử TV5 ----
    c_p, periods, _ = curl("GET", "/periods", admin_tok)
    c_i, paged, _ = curl("GET", "/internships?pageSize=50", admin_tok)
    items = paged.get("items", []) if isinstance(paged, dict) else []
    check(
        "TV5-E2E-03",
        "Tải đợt & hồ sơ nền cho kiểm thử TV5",
        c_p == 200 and c_i == 200 and len(periods) >= 2 and len(items) >= 3,
        f"periods={len(periods) if isinstance(periods, list) else 'err'}, internships={len(items)}",
    )

    sv1_intern = next((x for x in items if x.get("studentCode") == "SV001"), None)
    sv2_intern = next((x for x in items if x.get("studentCode") == "SV002"), None)
    tttn_period = next((p for p in periods if p.get("type") == "Tttn" and p.get("name", "").startswith("Thực tập")), None) if isinstance(periods, list) else None
    fpt_company_id = sv1_intern.get("companyId") if sv1_intern else None
    check("TV5-E2E-FIXTURE-01", "Seed fixture SV001 có hồ sơ thực tập", sv1_intern is not None,
          sv1_intern.get("id") if sv1_intern else "missing SV001 internship")
    check("TV5-E2E-FIXTURE-02", "Seed fixture SV002 có hồ sơ thực tập", sv2_intern is not None,
          sv2_intern.get("id") if sv2_intern else "missing SV002 internship")

    # ---- TV5-E2E-04: SV001 xem phiếu sau công bố, chặn IDOR SV002 & cô lập vai trò DN ----
    if sv1_intern:
        c_own, evals_sv1, _ = curl("GET", f"/evaluations/internship/{sv1_intern['id']}", sv1_tok)
        c_idor, _, _ = curl("GET", f"/evaluations/internship/{sv1_intern['id']}", sv2_tok)
        c_co, evals_co, _ = curl("GET", f"/evaluations/internship/{sv1_intern['id']}", fpt_tok)
        only_company = isinstance(evals_co, list) and len(evals_co) > 0 and all(e.get("evaluatorRole") == "Company" for e in evals_co)
        no_draft = isinstance(evals_sv1, list) and len(evals_sv1) > 0 and all(not e.get("isDraft") for e in evals_sv1)
        check(
            "TV5-E2E-04",
            "SV001 xem phiếu sau công bố, chặn IDOR SV002 (403) & DN chỉ thấy phiếu Company",
            c_own == 200 and no_draft and c_idor == 403 and c_co == 200 and only_company,
            f"own={c_own}(count={len(evals_sv1) if isinstance(evals_sv1, list) else 'err'}), idor={c_idor}, co={c_co}(onlyCompany={only_company})",
        )

    # ---- TV5-E2E-05: BR-16 ẩn điểm chưa công bố với SV002 ----
    if sv2_intern:
        c_unpub, evals_sv2, _ = curl("GET", f"/evaluations/internship/{sv2_intern['id']}", sv2_tok)
        check(
            "TV5-E2E-05",
            "BR-16 ẩn điểm chưa công bố với SV002",
            c_unpub == 200 and evals_sv2 == [],
            f"HTTP {c_unpub}, count={len(evals_sv2) if isinstance(evals_sv2, list) else 'err'}",
        )

    # ---- TV5-E2E-07: Broadcast phân quyền GVHD thật (gv003 -> SV002, KHÔNG gửi sang SV001), Admin theo đợt & chặn SV/DN ----
    gv_title = f"TV5 QA Broadcast GV {tag}"
    ad_title = f"TV5 QA Broadcast Admin {tag}"
    c_br_empty, _, _ = curl("POST", "/notifications/broadcast", gv3_tok, {"title": "   ", "message": "x"})
    c_br_gv, br_gv, _ = curl("POST", "/notifications/broadcast", gv3_tok, {"title": gv_title, "message": "Nhắc kiểm tra điểm quá trình"})
    c_br_ad, br_ad, _ = curl("POST", "/notifications/broadcast", admin_tok, {
        "title": ad_title,
        "message": "Lịch công bố điểm cuối đợt",
        "periodId": tttn_period["id"] if tttn_period else None,
    })
    c_br_sv, _, _ = curl("POST", "/notifications/broadcast", sv1_tok, {"title": "Hack", "message": "Unauthorized"})
    c_br_co, _, _ = curl("POST", "/notifications/broadcast", fpt_tok, {"title": "Hack", "message": "Unauthorized"})
    # Kiểm chứng GVHD broadcast chỉ tới SV002 (GVHD=gv003), không tới SV001 (GVHD=gv001)
    _, n_sv1_check, _ = curl("GET", "/notifications?unreadOnly=false&take=30", sv1_tok)
    _, n_sv2_check, _ = curl("GET", "/notifications?unreadOnly=false&take=30", sv2_tok)
    sv1_got_gv = any(x.get("title") == gv_title for x in (n_sv1_check.get("items", []) if isinstance(n_sv1_check, dict) else []))
    sv2_got_gv = any(x.get("title") == gv_title and x.get("type") == "LecturerBroadcast" for x in (n_sv2_check.get("items", []) if isinstance(n_sv2_check, dict) else []))
    gv_sent = br_gv.get("sent", 0) if isinstance(br_gv, dict) else 0
    ad_sent = br_ad.get("sent", 0) if isinstance(br_ad, dict) else 0
    check(
        "TV5-E2E-07",
        "Broadcast GVHD (gv003→SV002, cô lập SV001), Admin theo đợt, chặn rỗng (400) & SV/DN (403)",
        c_br_empty == 400 and c_br_gv == 200 and gv_sent >= 1 and sv2_got_gv and not sv1_got_gv
        and c_br_ad == 200 and ad_sent >= 1 and c_br_sv == 403 and c_br_co == 403,
        f"empty={c_br_empty}, gv={c_br_gv}(sent={gv_sent}, sv2={sv2_got_gv}, sv1={sv1_got_gv}), admin={c_br_ad}(sent={ad_sent}), sv={c_br_sv}, co={c_br_co}",
    )

    # ---- TV5-E2E-08: Thông báo cá nhân, unreadOnly, chống đọc chéo IDOR & mark-one ----
    c_n1, n_sv1, _ = curl("GET", "/notifications?unreadOnly=false&take=20", sv1_tok)
    c_n2, n_sv2, _ = curl("GET", "/notifications?unreadOnly=true&take=20", sv2_tok)
    idor_read_ok = False
    mark_one_ok = False
    unread_filter_ok = False
    if c_n2 == 200 and isinstance(n_sv2, dict) and n_sv2.get("items"):
        unread_filter_ok = all(not x.get("isRead") for x in n_sv2["items"])
        target_id = n_sv2["items"][0]["id"]
        before_unread = n_sv2["unread"]
        curl("POST", f"/notifications/{target_id}/read", sv1_tok)
        _, n_sv2_after_idor, _ = curl("GET", "/notifications?unreadOnly=true&take=20", sv2_tok)
        idor_read_ok = n_sv2_after_idor.get("unread") == before_unread
        c_mark, _, _ = curl("POST", f"/notifications/{target_id}/read", sv2_tok)
        _, n_sv2_after_own, _ = curl("GET", "/notifications?unreadOnly=true&take=20", sv2_tok)
        mark_one_ok = c_mark in (200, 204) and n_sv2_after_own.get("unread") == before_unread - 1
    check(
        "TV5-E2E-08",
        "Thông báo cá nhân, unreadOnly, chống IDOR đọc chéo & đánh dấu đọc đơn lẻ",
        c_n1 == 200 and c_n2 == 200 and unread_filter_ok and idor_read_ok and mark_one_ok,
        f"sv1={c_n1}, sv2={c_n2}, unreadOnly={unread_filter_ok}, idor_safe={idor_read_ok}, markOne={mark_one_ok}",
    )

    # ---- TV5-E2E-11..12: Luồng ghi dữ liệu thật cách ly (BR-14, BR-15, BR-16, BR-19, BR-27, BR-28) ----
    # Tạo 1 đợt TTTN riêng (đã qua EndDate -> status Grading) + 2 SV mới (1 cho BR-27/16/15/19, 1 cho BR-14 điểm liệt 0 & BR-28)
    iso_period = create_isolated_period(admin_tok, tag)
    iso_pid = iso_period["id"]
    sv_a_code = f"E2EA{tag[-6:]}"
    sv_b_code = f"E2EB{tag[-6:]}"
    sv_a_tok, _ = import_student(admin_tok, sv_a_code, f"SV Kiểm Thử A {tag}", f"{sv_a_code.lower()}@student.dthu.edu.vn")
    sv_b_tok, _ = import_student(admin_tok, sv_b_code, f"SV Kiểm Thử B {tag}", f"{sv_b_code.lower()}@student.dthu.edu.vn")

    intern_a = create_grading_internship(admin_tok, sv_a_tok, iso_pid, fpt_company_id, gv1_user["id"], gv3_user["id"], f"A-{tag}")
    intern_b = create_grading_internship(admin_tok, sv_b_tok, iso_pid, fpt_company_id, gv1_user["id"], gv3_user["id"], f"B-{tag}")
    aid = intern_a["id"]
    bid = intern_b["id"]
    advance_isolated_period_to_grading(iso_pid)
    c_ga, intern_a, _ = curl("GET", f"/internships/{aid}", admin_tok)
    c_gb, intern_b, _ = curl("GET", f"/internships/{bid}", admin_tok)
    assert c_ga == 200 and intern_a.get("status") == "Grading", (c_ga, intern_a.get("status"))
    assert c_gb == 200 and intern_b.get("status") == "Grading", (c_gb, intern_b.get("status"))

    # TV5-E2E-11: Rubric Draft -> Validation -> Submit/Lock -> File Reuse 409 -> Wrong Lecturer 403 -> Admin Override BR-28
    # 1. Missing criterion when submit=true -> 400
    c_miss, _, _ = curl("POST", "/evaluations", fpt_tok, {
        "internshipId": aid,
        "role": "Company",
        "criteria": [{"name": templates["Company"][0]["name"], "score": 8}],
        "comment": "Thiếu tiêu chí",
        "submit": True,
        "signedFileAttachmentId": None,
    })
    # 2. Out-of-range score (>10) -> 400
    c_range, _, _ = curl("POST", "/evaluations", fpt_tok, {
        "internshipId": aid,
        "role": "Company",
        "criteria": criteria_list(templates["Company"], 11),
        "comment": "Điểm > 10",
        "submit": True,
        "signedFileAttachmentId": None,
    })
    # 3. Draft save -> 200 (isDraft=true, isLocked=false)
    c_draft, d_draft, _ = curl("POST", "/evaluations", fpt_tok, {
        "internshipId": aid,
        "role": "Company",
        "criteria": criteria_list(templates["Company"], 4.5),
        "comment": "Lưu nháp E2E",
        "submit": False,
        "signedFileAttachmentId": None,
    })
    # 4. Submit & lock Company = 4.90 kèm tệp ký tên thật
    c_sub_co, d_sub_co, _ = curl("POST", "/evaluations", fpt_tok, {
        "internshipId": aid,
        "role": "Company",
        "criteria": criteria_list(templates["Company"], 4.9),
        "comment": "Phiếu DN chốt E2E",
        "submit": True,
        "signedFileAttachmentId": eval_file_id,
    })
    # 5. Modify locked evaluation -> 409
    c_relock, _, _ = curl("POST", "/evaluations", fpt_tok, {
        "internshipId": aid,
        "role": "Company",
        "criteria": criteria_list(templates["Company"], 9),
        "comment": "Sửa khi đã khóa",
        "submit": True,
        "signedFileAttachmentId": None,
    })
    # 6. Wrong lecturer (gv6 không phải GVHD của intern_a) -> 403
    c_wrong_gv, _, _ = curl("POST", "/evaluations", gv6_tok, {
        "internshipId": aid,
        "role": "LecturerReport",
        "criteria": criteria_list(templates["LecturerReport"], 7),
        "comment": "GV khác chấm chéo",
        "submit": True,
        "signedFileAttachmentId": None,
    })
    # 7. Reuse same signedFileAttachmentId on another evaluation (intern_b) -> 409
    c_reuse_file, _, _ = curl("POST", "/evaluations", fpt_tok, {
        "internshipId": bid,
        "role": "Company",
        "criteria": criteria_list(templates["Company"], 9),
        "comment": "Tái sử dụng tệp ký tên",
        "submit": True,
        "signedFileAttachmentId": eval_file_id,
    })
    # 8. Admin override Company score (BR-28) on intern_b = 10.00
    c_override, d_override, _ = curl("POST", "/evaluations", admin_tok, {
        "internshipId": bid,
        "role": "Company",
        "criteria": criteria_list(templates["Company"], 10),
        "comment": "BR-28 Giáo vụ nhập thay do DN chậm nộp",
        "submit": True,
        "signedFileAttachmentId": None,
    })
    check(
        "TV5-E2E-11",
        "Vòng đời Rubric: validate (400), nháp, nộp khóa+PDF, sửa khi khóa (409), tái dùng tệp (409), GV sai (403), BR-28 Admin override",
        c_miss == 400 and c_range == 400
        and c_draft == 200 and d_draft.get("isDraft") is True and d_draft.get("isLocked") is False
        and c_sub_co == 200 and d_sub_co.get("isLocked") is True and d_sub_co.get("score") == 4.9
        and c_relock == 409 and c_wrong_gv == 403 and c_reuse_file == 409
        and c_override == 200 and d_override.get("score") == 10.0,
        f"miss={c_miss}, range={c_range}, draft={c_draft}, sub={c_sub_co}(score={d_sub_co.get('score') if isinstance(d_sub_co, dict) else 'err'}), "
        f"relock={c_relock}, wrongGv={c_wrong_gv}, reuseFile={c_reuse_file}, override={c_override}",
        group="lifecycle",
    )

    # ---- TV5-E2E-12: BR-27 (4.95 -> 5.0 half-up), BR-16 sau Finalize trước Publish, PublishPeriod, BR-14 (điểm liệt 0) ----
    # intern_a: Company=4.90 (30%=1.47), LecturerReport=5.00 (30%=1.50), Reviewer=4.95 (40%=1.98) -> 4.95 -> half-up 5.0 (PASSED!)
    c_rep_a, _, _ = curl("POST", "/evaluations", gv1_tok, {
        "internshipId": aid,
        "role": "LecturerReport",
        "criteria": criteria_list(templates["LecturerReport"], 5.0),
        "comment": "Báo cáo đạt ngưỡng",
        "submit": True,
        "signedFileAttachmentId": None,
    })
    rev_scores = {
        templates["Reviewer"][0]["name"]: 5.0,   # 20% -> 1.00
        templates["Reviewer"][1]["name"]: 5.0,   # 40% -> 2.00
        templates["Reviewer"][2]["name"]: 4.8,   # 20% -> 0.96
        templates["Reviewer"][3]["name"]: 4.95,  # 20% -> 0.99  (total = 4.95)
    }
    c_rev_a, d_rev_a, _ = curl("POST", "/evaluations", gv3_tok, {
        "internshipId": aid,
        "role": "Reviewer",
        "criteria": criteria_list(templates["Reviewer"], rev_scores),
        "comment": "Kiểm thử làm tròn BR-27 4.95 -> 5.0",
        "submit": True,
        "signedFileAttachmentId": None,
    })
    c_fin_a, fin_a, _ = curl("POST", f"/evaluations/internship/{aid}/finalize", admin_tok)
    # BR-16: Đã Finalize nhưng CHƯA Publish -> SV không thấy phiếu & dashboard che finalScore
    c_br16_evals, br16_evals, _ = curl("GET", f"/evaluations/internship/{aid}", sv_a_tok)
    c_br16_dash, br16_dash, _ = curl("GET", "/dashboard/student", sv_a_tok)
    br16_hidden = (
        c_br16_evals == 200 and br16_evals == []
        and c_br16_dash == 200 and isinstance(br16_dash, dict)
        and br16_dash.get("current", {}).get("isScorePublished") is False
        and br16_dash.get("current", {}).get("finalScore") is None
    )

    # intern_b: Company=10.0, LecturerReport=10.0, Reviewer=0.0 -> avg 6.0 >= 5.0 nhưng BR-14 FAILED!
    curl("POST", "/evaluations", gv1_tok, {
        "internshipId": bid,
        "role": "LecturerReport",
        "criteria": criteria_list(templates["LecturerReport"], 10.0),
        "comment": "Báo cáo 10",
        "submit": True,
        "signedFileAttachmentId": None,
    })
    curl("POST", "/evaluations", gv3_tok, {
        "internshipId": bid,
        "role": "Reviewer",
        "criteria": criteria_list(templates["Reviewer"], 0.0),
        "comment": "Điểm liệt 0 kiểm thử BR-14",
        "submit": True,
        "signedFileAttachmentId": None,
    })
    c_fin_b, fin_b, _ = curl("POST", f"/evaluations/internship/{bid}/finalize", admin_tok)

    # Publish cả đợt -> published == 2, SV A nhận thông báo EvaluationPublished & xem được điểm 5.0
    c_pub_p, pub_p, _ = curl("POST", f"/periods/{iso_pid}/publish-scores", admin_tok)
    _, n_sva, _ = curl("GET", "/notifications?unreadOnly=false&take=20", sv_a_tok)
    sva_notif_ok = any(x.get("type") == "EvaluationPublished" and "5.0" in x.get("message", "") for x in (n_sva.get("items", []) if isinstance(n_sva, dict) else []))
    _, sva_evals_after, _ = curl("GET", f"/evaluations/internship/{aid}", sv_a_tok)
    _, sva_dash_after, _ = curl("GET", "/dashboard/student", sv_a_tok)

    check(
        "TV5-E2E-12",
        "BR-27 (4.95→5.0 half-up), BR-16 (ẩn sau Finalize), PublishPeriod (EvaluationPublished) & BR-14 (liệt 0 → Failed)",
        c_rep_a == 200 and c_rev_a == 200 and d_rev_a.get("score") == 4.95
        and c_fin_a == 200 and fin_a.get("finalScore") == 5.0 and fin_a.get("passed") is True
        and br16_hidden
        and c_fin_b == 200 and fin_b.get("finalScore") == 6.0 and fin_b.get("passed") is False and bool(fin_b.get("failReason"))
        and c_pub_p == 200 and pub_p.get("published") == 2 and sva_notif_ok
        and isinstance(sva_evals_after, list) and len(sva_evals_after) == 3
        and sva_dash_after.get("current", {}).get("finalScore") == 5.0,
        f"revA={d_rev_a.get('score') if isinstance(d_rev_a, dict) else 'err'}, finA={fin_a}, br16Hidden={br16_hidden}, "
        f"finB={fin_b}, pubPeriod={pub_p}, notifOk={sva_notif_ok}",
        group="lifecycle",
    )

    # ---- TV5-E2E-06: BR-15 & BR-19 (chứng nhận hiệu lực thật -> chặn unlock 409 -> revoke -> unlock 204 -> chặn finalize còn nháp 409 -> resubmit -> finalize -> publish) ----
    unlock_id = os.environ.get("TV5_UNLOCK_INTERNSHIP_ID", "").strip()
    if unlock_id:
        c_empty, _, _ = curl("POST", f"/evaluations/internship/{unlock_id}/unlock", admin_tok, {"reason": "   "})
        c_cert, body_cert, _ = curl("POST", f"/evaluations/internship/{unlock_id}/unlock", admin_tok, {"reason": "Kiểm thử BR-19"})
        check(
            "TV5-E2E-06",
            "BR-15 thiếu lý do (400) & BR-19 chặn hồ sơ có cert hiệu lực (409)",
            c_empty == 400 and c_cert == 409,
            f"empty={c_empty}, unlock={c_cert}, detail={body_cert}",
        )
    else:
        c_issue, cert, _ = curl("POST", f"/certificates/issue/{aid}", admin_tok)
        cert_id = cert.get("id") if isinstance(cert, dict) else None
        c_empty, _, _ = curl("POST", f"/evaluations/internship/{aid}/unlock", admin_tok, {"reason": "   "})
        c_blocked, _, _ = curl("POST", f"/evaluations/internship/{aid}/unlock", admin_tok, {"reason": "Kiểm thử BR-19"})
        c_revoke, _, _ = curl("POST", f"/certificates/{cert_id}/revoke", admin_tok, {"reason": "Thu hồi để phúc khảo E2E TV5", "reissue": False}) if cert_id else (0, None, 0)
        c_unlock_ok, _, _ = curl("POST", f"/evaluations/internship/{aid}/unlock", admin_tok, {"reason": "Phúc khảo E2E TV5 sau thu hồi QR"})
        c_fin_draft, _, _ = curl("POST", f"/evaluations/internship/{aid}/finalize", admin_tok)
        # Nộp lại cả 3 phiếu sau mở khóa (nâng điểm GVHD lên 7.0 -> 0.3*4.9 + 0.3*7.0 + 0.4*4.95 = 1.47+2.10+1.98 = 5.55 -> 5.6)
        curl("POST", "/evaluations", fpt_tok, {"internshipId": aid, "role": "Company", "criteria": criteria_list(templates["Company"], 4.9), "comment": "Nộp lại DN", "submit": True, "signedFileAttachmentId": None})
        curl("POST", "/evaluations", gv1_tok, {"internshipId": aid, "role": "LecturerReport", "criteria": criteria_list(templates["LecturerReport"], 7.0), "comment": "Phúc khảo báo cáo 7.0", "submit": True, "signedFileAttachmentId": None})
        curl("POST", "/evaluations", gv3_tok, {"internshipId": aid, "role": "Reviewer", "criteria": criteria_list(templates["Reviewer"], rev_scores), "comment": "Nộp lại PB", "submit": True, "signedFileAttachmentId": None})
        c_fin_again, fin_again, _ = curl("POST", f"/evaluations/internship/{aid}/finalize", admin_tok)
        c_pub_again, _, _ = curl("POST", f"/evaluations/internship/{aid}/publish", admin_tok)
        check(
            "TV5-E2E-06",
            "BR-15 & BR-19 đầy đủ trên hồ sơ thật (issue→thiếu lý do 400→chặn 409→revoke→unlock 204→chặn chốt nháp 409→resubmit→republish)",
            c_issue in (200, 201) and bool(cert_id) and c_empty == 400 and c_blocked == 409
            and c_revoke in (200, 204) and c_unlock_ok in (200, 204) and c_fin_draft == 409
            and c_fin_again == 200 and fin_again.get("finalScore") == 5.6 and fin_again.get("passed") is True
            and c_pub_again in (200, 204),
            f"issue={c_issue}, empty={c_empty}, blocked={c_blocked}, revoke={c_revoke}, unlock={c_unlock_ok}, "
            f"finDraft={c_fin_draft}, finAgain={fin_again}, pubAgain={c_pub_again}",
        )

    # ---- TV5-E2E-09: Dashboard SV, GV & Admin Stats khớp công thức & số liệu thật ----
    c_ds1, ds1, _ = curl("GET", "/dashboard/student", sv1_tok)
    c_ds2, ds2, _ = curl("GET", "/dashboard/student", sv2_tok)
    c_dl3, dl3, _ = curl("GET", "/dashboard/lecturer", gv3_tok)
    c_dl6, dl6, _ = curl("GET", "/dashboard/lecturer", gv6_tok)
    c_da, da, _ = curl("GET", "/admin/stats", admin_tok)
    c_da_iso, da_iso, _ = curl("GET", f"/admin/stats?periodId={iso_pid}", admin_tok)

    def stats_consistent(s):
        if not isinstance(s, dict):
            return False
        decided = s.get("passedCount", 0) + s.get("failedCount", 0)
        exp_pass = 0 if decided == 0 else round(s["passedCount"] * 100.0 / decided, 1)
        exp_placed = 0 if s.get("students", 0) == 0 else round(s["placed"] * 100.0 / s["students"], 1)
        return (
            s.get("passRate") == exp_pass
            and s.get("placedRate") == exp_placed
            and s.get("publishedCount", 0) <= s.get("finalizedCount", 0)
            and "missingCompanyEvaluations" in s
            and s.get("verifiedCompanies", 0) > 0
        )

    ds_ok = (
        c_ds1 == 200 and ds1.get("current", {}).get("finalScore") == 8.9 and "unreadNotifications" in ds1
        and c_ds2 == 200 and ds2.get("current", {}).get("finalScore") is None
    )
    dl_ok = (
        c_dl3 == 200 and dl3.get("students", 0) >= 1 and "lagging" in dl3
        and c_dl6 == 200 and dl6.get("reviewStudents", 0) >= 1
    )
    da_ok = (
        c_da == 200 and stats_consistent(da)
        and c_da_iso == 200 and stats_consistent(da_iso)
        and da_iso.get("passedCount") == 1 and da_iso.get("failedCount") == 1 and da_iso.get("passRate") == 50.0
    )
    check(
        "TV5-E2E-09",
        "Dashboard SV, GV & Admin Stats khớp số liệu thật (passRate=50% đợt cách ly, BR-16 SV)",
        ds_ok and dl_ok and da_ok,
        f"ds1Score={ds1.get('current', {}).get('finalScore')}, ds2Score={ds2.get('current', {}).get('finalScore')}, "
        f"gv3Sv={dl3.get('students')}, gv6Review={dl6.get('reviewStudents')}, "
        f"isoStats=(passed={da_iso.get('passedCount')}, failed={da_iso.get('failedCount')}, passRate={da_iso.get('passRate')})",
    )

    # ---- TV5-E2E-10: Ma trận Negative RBAC 4 vai trò + Khách ----
    neg_checks = [
        ("Guest -> /notifications", curl("GET", "/notifications")[0] == 401),
        ("Guest -> /admin/stats", curl("GET", "/admin/stats")[0] == 401),
        ("Guest -> /admin/email-outbox/failed", curl("GET", "/admin/email-outbox/failed")[0] == 401),
        ("Guest -> /dashboard/student", curl("GET", "/dashboard/student")[0] == 401),
        ("Guest -> /dashboard/lecturer", curl("GET", "/dashboard/lecturer")[0] == 401),
        ("Student -> /admin/stats", curl("GET", "/admin/stats", sv1_tok)[0] == 403),
        ("Student -> /dashboard/lecturer", curl("GET", "/dashboard/lecturer", sv1_tok)[0] == 403),
        ("Student -> /notifications/broadcast", curl("POST", "/notifications/broadcast", sv1_tok, {"title": "x", "message": "y"})[0] == 403),
        ("Student -> POST /evaluations", curl("POST", "/evaluations", sv1_tok, {"internshipId": aid, "role": "Company", "criteria": [], "submit": False})[0] == 403),
        ("Lecturer -> /dashboard/student", curl("GET", "/dashboard/student", gv1_tok)[0] == 403),
        ("Lecturer -> /admin/email-outbox/failed", curl("GET", "/admin/email-outbox/failed", gv1_tok)[0] == 403),
        ("Company -> /admin/stats", curl("GET", "/admin/stats", fpt_tok)[0] == 403),
        ("Company -> /notifications/broadcast", curl("POST", "/notifications/broadcast", fpt_tok, {"title": "x", "message": "y"})[0] == 403),
        ("Student -> finalize", curl("POST", f"/evaluations/internship/{aid}/finalize", sv1_tok)[0] == 403),
        ("Lecturer -> publish", curl("POST", f"/evaluations/internship/{aid}/publish", gv1_tok)[0] == 403),
        ("Lecturer -> unlock", curl("POST", f"/evaluations/internship/{aid}/unlock", gv1_tok, {"reason": "hack"})[0] == 403),
        ("Company -> finalize", curl("POST", f"/evaluations/internship/{aid}/finalize", fpt_tok)[0] == 403),
    ]
    failed_neg = [name for name, ok in neg_checks if not ok]
    check(
        "TV5-E2E-10",
        "Ma trận Negative RBAC 4 vai trò + Khách (17 kiểm tra)",
        len(failed_neg) == 0,
        f"passed={len(neg_checks) - len(failed_neg)}/{len(neg_checks)}, failed={failed_neg}",
    )

    # ---- TV5-E2E-13: AuditLogs & Email Outbox API ----
    c_em, em_list, _ = curl("GET", "/admin/email-outbox/failed?take=20", admin_tok)
    required_actions = ["SubmitEvaluation", "AdminOverrideEvaluation", "FinalizeScore", "PublishScores", "UnlockScore", "BroadcastNotification"]
    missing_audits = []
    for act in required_actions:
        c_au, au, _ = curl("GET", f"/admin/audit-logs?action={act}&pageSize=5", admin_tok)
        if c_au != 200 or not isinstance(au, dict) or au.get("total", 0) < 1:
            missing_audits.append(act)
    check(
        "TV5-E2E-13",
        "Email Outbox Admin API & đầy đủ AuditLogs TV5 (6 hành động bắt buộc)",
        c_em == 200 and isinstance(em_list, list) and len(missing_audits) == 0,
        f"emailOutbox={c_em}(failedCount={len(em_list) if isinstance(em_list, list) else 'err'}), missingAudits={missing_audits}",
        group="audit",
    )

    passed = sum(1 for r in results if r["ok"])
    duration_s = round((datetime.now(timezone.utc) - started_at).total_seconds(), 2)
    summary = {
        "base": BASE,
        "runAt": started_at.isoformat(),
        "durationSeconds": duration_s,
        "passed": passed,
        "total": len(results),
        "failed": len(results) - passed,
        "isolatedPeriodId": iso_pid,
        "isolatedInternships": {"a": aid, "b": bid},
        "cases": results,
    }
    if REPORT_JSON:
        with open(REPORT_JSON, "w", encoding="utf-8") as f:
            json.dump(summary, f, ensure_ascii=False, indent=2)
    print(f"\n=== TỔNG KẾT E2E TV5: {passed}/{len(results)} PASS ({duration_s}s) ===")
    sys.exit(0 if passed == len(results) else 1)


if __name__ == "__main__":
    main()
