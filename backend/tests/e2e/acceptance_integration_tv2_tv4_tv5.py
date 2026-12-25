#!/usr/bin/env python3
"""Kiểm thử E2E liên thông 3 phân hệ TV2 ↔ TV4 ↔ TV5 trên dữ liệu thật (ASP.NET Core .NET 10 + SQL Server 2022).

Chuỗi kịch bản:
  S1 (TV2 -> TV5): Tạo đợt TTCS nháp, mở đợt, xác nhận thông báo PeriodOpened tới SV/GV/DN.
  S2 (TV2 -> TV4): Import SV đủ 75 TC & SV thiếu 65 TC, kiểm tra eligibility, chặn thiếu TC (400), khóa/mở khóa JWT giữa luồng.
  S3 (TV4 -> TV5): Duyệt, phân công GVHD + FPT (Assigned notification), nộp nhật ký (pendingLogs), duyệt log, nộp báo cáo cuối,
                   chuyển sang Grading & kiểm tra AdminStats.missingCompanyEvaluations == 1 (BR-28).
  S4 (TV5 -> TV4 -> TV2): Chặn Reviewer trong TTCS (400), chấm đủ 3 phiếu TTCS (Company 7, Process 8, Report 6 -> 6.8),
                   Finalize -> chặn CloseAsync khi chưa công bố (409), ẩn điểm đồng bộ trên TV4/TV5 (BR-16),
                   Publish -> hiện điểm đồng bộ trên TV4/TV5 & EvaluationPublished, CloseAsync thành công (204).
  S5 (TV2 -> TV5): Đợt đã Closed -> chặn Unlock/Save/Finalize/Publish/PublishPeriod (409).
"""
import json
import os
import subprocess
import sys
import tempfile
from datetime import datetime, timedelta, timezone

BASE = os.environ.get("BASE", "http://127.0.0.1:5055/api").rstrip("/")
DB = os.environ.get("DEMO_DB", "Internship")
SQL_CONTAINER = os.environ.get("SQL_CONTAINER", "internship-sqlserver")
SQL_PASS = os.environ.get("SQL_PASS", "Internship@12345")
TMP_DIR = tempfile.mkdtemp(prefix="tv245_int_")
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
    assert code == 200 and isinstance(data, dict) and data.get("accessToken"), (identifier, code, data)
    return data["accessToken"], data["user"]


def make_pdf(filename, marker):
    path = os.path.join(TMP_DIR, filename)
    with open(path, "wb") as f:
        f.write(f"%PDF-1.4\n%{marker}\n%%EOF\n".encode("utf-8"))
    return path


def sql(query):
    proc = subprocess.run(
        ["docker", "exec", SQL_CONTAINER, "/opt/mssql-tools18/bin/sqlcmd",
         "-S", "localhost", "-U", "sa", "-P", SQL_PASS, "-C", "-d", DB, "-Q", query],
        capture_output=True, text=True,
    )
    if proc.returncode != 0:
        raise RuntimeError(proc.stderr or proc.stdout)


def iso_utc(dt):
    return dt.astimezone(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")


def criteria(template, score):
    return [{"name": t["name"], "score": score} for t in template]


def main():
    tag = datetime.now(timezone.utc).strftime("%Y%m%d%H%M%S")
    admin_tok, _ = login("admin@dthu.edu.vn", "Admin@123")
    gv1_tok, gv1_user = login("luong.thai.ngoc@dthu.edu.vn", "Gv@12345")
    fpt_tok, _ = login("hr@fpt-demo.vn", "Hr@12345")

    # Lấy CompanyId của FPT Software
    _, companies_res = curl("GET", "/companies?q=FPT", admin_tok)
    fpt_company = next(c for c in companies_res["items"] if c["taxCode"] == "0102100740")
    fpt_id = fpt_company["id"]

    # ---- S1 (TV2 -> TV5): Tạo đợt TTCS nháp, mở đợt, xác nhận PeriodOpened ----
    now = datetime.now(timezone.utc)
    period_name = f"INT TV245 TTCS {tag}"
    c_p, period = curl("POST", "/periods", admin_tok, {
        "name": period_name,
        "type": "Ttcs",
        "registerStart": iso_utc(now - timedelta(days=1)),
        "registerEnd": iso_utc(now + timedelta(days=2)),
        "startDate": iso_utc(now - timedelta(days=46)),
        "endDate": iso_utc(now + timedelta(days=3)),
        "reportDeadline": iso_utc(now + timedelta(days=7)),
        "gradingDeadline": iso_utc(now + timedelta(days=14)),
        "config": {
            "minCredits": 70, "requirePassedTtcs": False, "minDurationWeeks": 6, "maxDurationWeeks": 8,
            "requireProposal": False, "minLogPercent": 80, "maxApplicationsPerStudent": 5, "offerExpiryDays": 3,
            "maxStudentsPerLecturer": 15, "maxReviewStudents": 15, "changeCompanyWindowWeeks": 2,
            "evaluationOpenBeforeEndDays": 7,
            "companyWeight": 0.4, "processWeight": 0.2, "reportWeight": 0.4, "reviewerWeight": 0.0, "passScore": 5.0,
        },
    })
    assert c_p in (200, 201) and period.get("id"), (c_p, period)
    pid = period["id"]
    _, pub_before = curl("GET", "/public/periods")
    hidden_draft = all(p["id"] != pid for p in (pub_before if isinstance(pub_before, list) else []))
    c_open, _ = curl("POST", f"/periods/{pid}/open", admin_tok)
    _, gv_notifs = curl("GET", "/notifications?take=20", gv1_tok)
    _, co_notifs = curl("GET", "/notifications?take=20", fpt_tok)
    gv_got_open = any(n["type"] == "PeriodOpened" and n.get("referenceId") == pid for n in gv_notifs.get("items", []))
    co_got_open = any(n["type"] == "PeriodOpened" and n.get("referenceId") == pid for n in co_notifs.get("items", []))
    check("INT-S1", "TV2→TV5: Đợt Draft ẩn public, mở đợt phát PeriodOpened tới GV & DN",
          hidden_draft and c_open == 204 and gv_got_open and co_got_open,
          f"hiddenDraft={hidden_draft}, open={c_open}, gvNotif={gv_got_open}, coNotif={co_got_open}")

    # ---- S2 (TV2 -> TV4): Import 2 SV (75 TC vs 65 TC), eligibility, lock/unlock JWT xuyên TV4 & TV5 ----
    ok_code = f"I75{tag[-7:]}"
    low_code = f"I65{tag[-7:]}"
    c_imp, imp = curl("POST", "/admin/users/import-students", admin_tok, [
        {"studentCode": ok_code, "fullName": f"SV Đủ TC {tag}", "email": f"{ok_code.lower()}@student.dthu.edu.vn",
         "className": "DH22CNTT01", "major": "Công nghệ thông tin", "credits": 75, "hasPassedTtcs": False},
        {"studentCode": low_code, "fullName": f"SV Thiếu TC {tag}", "email": f"{low_code.lower()}@student.dthu.edu.vn",
         "className": "DH22CNTT01", "major": "Công nghệ thông tin", "credits": 65, "hasPassedTtcs": False},
    ])
    assert c_imp == 200 and imp.get("created") == 2, (c_imp, imp)
    sv_ok_tok, sv_ok_user = login(f"{ok_code.lower()}@student.dthu.edu.vn", f"{ok_code}@123")
    sv_low_tok, _ = login(f"{low_code.lower()}@student.dthu.edu.vn", f"{low_code}@123")

    _, elig_ok = curl("GET", f"/periods/{pid}/eligibility", sv_ok_tok)
    _, elig_low = curl("GET", f"/periods/{pid}/eligibility", sv_low_tok)

    # Khóa SV đủ TC (TV2) -> JWT cũ bị 401 trên cả TV4 (/internships) và TV5 (/notifications, /dashboard/student)
    curl("PUT", f"/admin/users/{sv_ok_user['id']}/status", admin_tok, {"status": "Locked"})
    c_tv4_401, _ = curl("GET", "/internships", sv_ok_tok)
    c_tv5_n_401, _ = curl("GET", "/notifications", sv_ok_tok)
    c_tv5_d_401, _ = curl("GET", "/dashboard/student", sv_ok_tok)
    curl("PUT", f"/admin/users/{sv_ok_user['id']}/status", admin_tok, {"status": "Active"})
    sv_ok_tok, _ = login(f"{ok_code.lower()}@student.dthu.edu.vn", f"{ok_code}@123")

    acc_pdf = make_pdf("acc.pdf", f"INT acc {tag}")
    _, acc_ok = curl("POST", "/files?category=acceptance", sv_ok_tok, form={"file": f"@{acc_pdf}"})
    _, acc_low = curl("POST", "/files?category=acceptance", sv_low_tok, form={"file": f"@{acc_pdf}"})
    base_reg = {
        "periodId": pid, "source": "SelfFound", "companyName": "FPT Software Việt Nam",
        "companyTaxCode": "0102100740", "workAddress": "TP.HCM", "positionTitle": f"TTCS {tag}",
        "mentorName": "Phạm Minh Tuấn", "mentorEmail": "hr@fpt-demo.vn", "mentorPhone": "02873009999",
        "startDate": iso_utc(now - timedelta(days=46)), "endDate": iso_utc(now + timedelta(days=3)),
        "submit": True, "companyId": fpt_id,
    }
    c_reg_low, _ = curl("POST", "/internships", sv_low_tok, dict(base_reg, acceptanceLetterUrl=f"/api/files/{acc_low['id']}"))
    c_reg_ok, intern = curl("POST", "/internships", sv_ok_tok, dict(base_reg, acceptanceLetterUrl=f"/api/files/{acc_ok['id']}"))
    iid = intern.get("id") if isinstance(intern, dict) else None
    assert c_reg_ok in (200, 201) and iid, (c_reg_ok, intern)
    check("INT-S2", "TV2→TV4/TV5: Eligibility 75/65 TC, khóa JWT chặn 401 xuyên TV4 & TV5, chặn đăng ký thiếu TC (400)",
          elig_ok.get("eligible") is True and elig_low.get("eligible") is False
          and c_tv4_401 == 401 and c_tv5_n_401 == 401 and c_tv5_d_401 == 401
          and c_reg_low == 400 and c_reg_ok in (200, 201) and bool(iid),
          f"eligOk={elig_ok.get('eligible')}, eligLow={elig_low.get('eligible')}, 401s=({c_tv4_401},{c_tv5_n_401},{c_tv5_d_401}), regLow={c_reg_low}, regOk={c_reg_ok}")

    # ---- S3 (TV4 -> TV5): Duyệt, chặn CloseAsync, Assign (notification), nhật ký -> pendingLogs, FinalReport -> Grading & BR-28 ----
    c_close_pend, _ = curl("POST", f"/periods/{pid}/close", admin_tok)
    curl("POST", f"/internships/{iid}/approve", admin_tok, {"note": "Duyệt liên thông"})
    c_close_appr, _ = curl("POST", f"/periods/{pid}/close", admin_tok)
    curl("POST", f"/internships/{iid}/assign", admin_tok, {"lecturerId": gv1_user["id"]})
    curl("POST", f"/internships/{iid}/assign-company", admin_tok, {
        "companyId": fpt_id, "positionTitle": f"TTCS {tag}", "mentorName": "Phạm Minh Tuấn",
        "mentorEmail": "hr@fpt-demo.vn", "mentorPhone": "02873009999",
    })
    _, sv_notifs_asg = curl("GET", "/notifications?take=20", sv_ok_tok)
    got_assigned = any(n["type"] == "Assigned" for n in sv_notifs_asg.get("items", []))

    _, dl_before = curl("GET", "/dashboard/lecturer", gv1_tok)
    for w in range(1, 8):
        c_log, log_obj = curl("POST", f"/internships/{iid}/logs", sv_ok_tok, {
            "weekNo": w, "tasksDone": f"Tuần {w} liên thông", "results": f"KQ {w}", "nextWeekPlan": f"KH {w + 1}",
        })
        assert c_log in (200, 201), (w, c_log)
    _, dl_after_logs = curl("GET", "/dashboard/lecturer", gv1_tok)
    pending_delta = dl_after_logs.get("pendingLogs", 0) - dl_before.get("pendingLogs", 0)

    rep_pdf = make_pdf("rep.pdf", f"INT report {tag}")
    _, rep_up = curl("POST", "/files?category=report", sv_ok_tok, form={"file": f"@{rep_pdf}"})
    c_rep, _ = curl("POST", "/reports", sv_ok_tok, {"internshipId": iid, "type": "FinalReport", "attachmentId": rep_up["id"]})
    assert c_rep in (200, 201), c_rep

    # Dịch mốc thời gian của CHỈ đợt cách ly sang Grading
    sql(f"UPDATE Periods SET ReportDeadline = DATEADD(day, -1, GETUTCDATE()), EndDate = DATEADD(day, -2, GETUTCDATE()) WHERE Id = '{pid}'; "
        f"UPDATE Internships SET EndDate = DATEADD(day, -2, GETUTCDATE()) WHERE Id = '{iid}';")
    _, intern_g = curl("GET", f"/internships/{iid}", admin_tok)
    _, stats_grading = curl("GET", f"/admin/stats?periodId={pid}", admin_tok)
    check("INT-S3", "TV4→TV5: Chặn Close(409), Assigned notif, pendingLogs tăng +7, Grading & missingCompanyEvaluations=1 (BR-28)",
          c_close_pend == 409 and c_close_appr == 409 and got_assigned and pending_delta == 7
          and intern_g.get("status") == "Grading" and stats_grading.get("missingCompanyEvaluations") == 1,
          f"closePend={c_close_pend}, closeAppr={c_close_appr}, assigned={got_assigned}, pendingDelta={pending_delta}, "
          f"status={intern_g.get('status')}, missingCo={stats_grading.get('missingCompanyEvaluations')}")

    # ---- S4 (TV5 -> TV4 -> TV2): Chặn Reviewer TTCS, chấm 3 phiếu (6.8), BR-16 đồng bộ, chặn Close trước Publish, Publish -> Close OK ----
    _, t_co = curl("GET", "/evaluations/template/Company", fpt_tok)
    _, t_proc = curl("GET", "/evaluations/template/LecturerProcess", gv1_tok)
    _, t_rep = curl("GET", "/evaluations/template/LecturerReport", gv1_tok)
    _, t_rev = curl("GET", "/evaluations/template/Reviewer", gv1_tok)
    c_rev_block, _ = curl("POST", "/evaluations", gv1_tok, {
        "internshipId": iid, "role": "Reviewer", "criteria": criteria(t_rev, 7), "submit": True,
    })
    c_co, _ = curl("POST", "/evaluations", fpt_tok, {"internshipId": iid, "role": "Company", "criteria": criteria(t_co, 7.0), "submit": True})
    c_pr, _ = curl("POST", "/evaluations", gv1_tok, {"internshipId": iid, "role": "LecturerProcess", "criteria": criteria(t_proc, 8.0), "submit": True})
    c_rp, _ = curl("POST", "/evaluations", gv1_tok, {"internshipId": iid, "role": "LecturerReport", "criteria": criteria(t_rep, 6.0), "submit": True})
    _, stats_after_co = curl("GET", f"/admin/stats?periodId={pid}", admin_tok)
    c_fin, fin = curl("POST", f"/evaluations/internship/{iid}/finalize", admin_tok)

    # Trước khi Publish: chặn CloseAsync (409), ẩn điểm đồng bộ trên TV4 & TV5
    c_close_unpub, _ = curl("POST", f"/periods/{pid}/close", admin_tok)
    _, tv4_masked = curl("GET", f"/internships/{iid}", sv_ok_tok)
    _, tv5_dash_masked = curl("GET", "/dashboard/student", sv_ok_tok)
    _, tv5_eval_masked = curl("GET", f"/evaluations/internship/{iid}", sv_ok_tok)
    masked_ok = (
        tv4_masked.get("finalScore") is None and tv4_masked.get("companyScore") is None
        and tv5_dash_masked.get("current", {}).get("finalScore") is None
        and tv5_eval_masked == []
    )

    # Publish -> hiện điểm đồng bộ & CloseAsync thành công (204)
    c_pub, _ = curl("POST", f"/evaluations/internship/{iid}/publish", admin_tok)
    _, tv4_pub = curl("GET", f"/internships/{iid}", sv_ok_tok)
    _, tv5_dash_pub = curl("GET", "/dashboard/student", sv_ok_tok)
    _, tv5_eval_pub = curl("GET", f"/evaluations/internship/{iid}", sv_ok_tok)
    c_close_final, _ = curl("POST", f"/periods/{pid}/close", admin_tok)
    check("INT-S4", "TV5→TV4→TV2: TTCS 6.8, chặn Close trước Publish(409), BR-16 đồng bộ, Publish & Close(204)",
          c_rev_block in (400, 403) and c_co == 200 and c_pr == 200 and c_rp == 200
          and stats_after_co.get("missingCompanyEvaluations") == 0
          and c_fin == 200 and fin.get("finalScore") == 6.8 and fin.get("passed") is True
          and c_close_unpub == 409 and masked_ok and c_pub == 204
          and tv4_pub.get("finalScore") == 6.8 and tv5_dash_pub.get("current", {}).get("finalScore") == 6.8
          and len(tv5_eval_pub) == 3 and c_close_final == 204,
          f"revBlock={c_rev_block}, missingAfterCo={stats_after_co.get('missingCompanyEvaluations')}, fin={fin}, "
          f"closeUnpub={c_close_unpub}, masked={masked_ok}, pub={c_pub}, tv4Score={tv4_pub.get('finalScore')}, closeFinal={c_close_final}")

    # ---- S5 (TV2 -> TV5): Đợt đã Closed -> khóa toàn bộ ghi điểm TV5 (409) ----
    c_u_closed, _ = curl("POST", f"/evaluations/internship/{iid}/unlock", admin_tok, {"reason": "Thử mở khóa sau đóng đợt"})
    c_s_closed, _ = curl("POST", "/evaluations", fpt_tok, {"internshipId": iid, "role": "Company", "criteria": criteria(t_co, 9.0), "submit": True})
    c_f_closed, _ = curl("POST", f"/evaluations/internship/{iid}/finalize", admin_tok)
    c_p_closed, _ = curl("POST", f"/evaluations/internship/{iid}/publish", admin_tok)
    c_pp_closed, _ = curl("POST", f"/periods/{pid}/publish-scores", admin_tok)
    check("INT-S5", "TV2→TV5: Đợt đã Closed chặn toàn bộ Unlock/Save/Finalize/Publish/PublishPeriod (409)",
          c_u_closed == 409 and c_s_closed == 409 and c_f_closed == 409 and c_p_closed == 409 and c_pp_closed == 409,
          f"unlock={c_u_closed}, save={c_s_closed}, finalize={c_f_closed}, publish={c_p_closed}, publishPeriod={c_pp_closed}")

    passed = sum(1 for r in results if r["ok"])
    print(f"\n=== TỔNG KẾT E2E LIÊN THÔNG TV2↔TV4↔TV5: {passed}/{len(results)} PASS ===")
    sys.exit(0 if passed == len(results) else 1)


if __name__ == "__main__":
    main()
