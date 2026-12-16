#!/usr/bin/env python3
"""Nghiệm thu E2E toàn diện Phân hệ Thành viên 4 (Thực tập & Theo dõi quá trình)
trên dữ liệu thật: API ASP.NET Core (.NET 10) + SQL Server 2022 thật + Upload/Download tệp thật."""
import datetime
import json
import os
import subprocess
import sys
import tempfile

BASE = os.environ.get("BASE", "http://127.0.0.1:5098/api")
DB = os.environ.get("DEMO_DB", "Internship_E2E_TV4")
SQL_CONTAINER = os.environ.get("SQL_CONTAINER", "internship-sqlserver")
SQL_PASS = os.environ.get("SQL_PASS", "Internship@12345")
results = []


def curl(method, path, token=None, json_body=None, form=None, raw=False):
    cmd = ["curl", "-s", "-X", method, BASE + path, "-w", "\n%{http_code}"]
    if token:
        cmd += ["-H", f"Authorization: Bearer {token}"]
    if json_body is not None:
        cmd += ["-H", "Content-Type: application/json", "-d", json.dumps(json_body)]
    for k, v in (form or {}).items():
        cmd += ["-F", f"{k}={v}"]
    out = subprocess.run(cmd, capture_output=True, check=True).stdout
    body, _, code = out.rpartition(b"\n")
    code = int(code or 0)
    if raw:
        return code, body
    try:
        return code, json.loads(body or b"null")
    except json.JSONDecodeError:
        return code, body.decode(errors="replace")


def sql(q):
    return subprocess.run(
        [
            "docker", "exec", SQL_CONTAINER, "/opt/mssql-tools18/bin/sqlcmd",
            "-S", "localhost", "-U", "sa", "-P", SQL_PASS, "-C", "-d", DB,
            "-h", "-1", "-W", "-Q", "SET NOCOUNT ON; " + q,
        ],
        capture_output=True, text=True, check=True,
    ).stdout.strip()


def check(group, case, desc, ok, evidence):
    results.append(dict(group=group, case=case, desc=desc, ok=bool(ok), evidence=evidence))
    print(f"[{'PASS' if ok else 'FAIL'}] {group} {case} ({desc}): {evidence}")


def login(identifier, pw):
    code, d = curl("POST", "/auth/login", json_body={"identifier": identifier, "password": pw})
    assert code == 200 and isinstance(d, dict) and d.get("accessToken"), (identifier, code, d)
    return d["accessToken"], d["user"]


def make_temp_file(name, content_bytes):
    p = os.path.join(TMP_DIR, name)
    with open(p, "wb") as f:
        f.write(content_bytes)
    return p


TMP_DIR = tempfile.mkdtemp(prefix="tv4_e2e_")

# ---------------- Đăng nhập các vai trò thật từ DbSeeder ----------------
admin_tok, _ = login("admin@dthu.edu.vn", "Admin@123")
gv1_tok, gv1_u = login("luong.thai.ngoc@dthu.edu.vn", "Gv@12345")
gv2_tok, gv2_u = login("ho.sy.thang@dthu.edu.vn", "Gv@12345")
gv3_tok, gv3_u = login("le.minh.thu@dthu.edu.vn", "Gv@12345")
gv6_tok, gv6_u = login("huynh.le.uyen.minh@dthu.edu.vn", "Gv@12345")
sv1_tok, sv1_u = login("sv001@student.dthu.edu.vn", "Sv@12345")
sv2_tok, sv2_u = login("sv002@student.dthu.edu.vn", "Sv@12345")
sv3_tok, sv3_u = login("sv003@student.dthu.edu.vn", "Sv@12345")
sv4_tok, sv4_u = login("sv004@student.dthu.edu.vn", "Sv@12345")
sv5_tok, sv5_u = login("sv005@student.dthu.edu.vn", "Sv@12345")
vng_tok, vng_u = login("careers@vng-partner.vn", "Hr@12345")
fpt_tok, fpt_u = login("hr@fpt-demo.vn", "Hr@12345")

# Lấy các đợt và hồ sơ thực tập đã seed trong SQL Server
code, periods = curl("GET", "/periods", admin_tok)
assert code == 200 and len(periods) >= 2, (code, periods)
ttcs = next(p for p in periods if p["type"] == "Ttcs")
tttn = next(p for p in periods if p["type"] == "Tttn")

code, paged = curl("GET", "/internships?pageSize=50", admin_tok)
items = paged["items"]
intern1 = next(x for x in items if x["studentCode"] == "SV001")  # TTTN Passed FPT
intern2 = next(x for x in items if x["studentCode"] == "SV002")  # TTTN Active VNPT
intern3 = next(x for x in items if x["studentCode"] == "SV003")  # TTCS Active VNG

code, co_paged = curl("GET", "/companies?pageSize=500", admin_tok)
companies = co_paged["items"]
fpt_co = next(c for c in companies if c["taxCode"] == "0102100740")
vng_co = next(c for c in companies if c["taxCode"] == "0303490096")

# ---------------- TV4-E2E-01: Upload, Draft RBAC, BR-01, NeedsRevision, giữ tệp, Download JWT ----------------
acc_bytes = b"%PDF-1.4\n%TV4 E2E Acceptance Letter Real Test\n"
acc_path = make_temp_file("giay-tiep-nhan-sv004.pdf", acc_bytes)
code, up_acc = curl("POST", "/files?category=acceptance", sv4_tok, form={"file": "@" + acc_path})
assert code == 200 and up_acc.get("id"), (code, up_acc)
acc_url = up_acc["url"]

# Tạo bản Draft SelfFound (dùng companyId VNG để kiểm tra VNG không đọc được bản Draft)
draft_payload = {
    "periodId": ttcs["id"],
    "source": "SelfFound",
    "companyId": vng_co["id"],
    "positionTitle": "QA Automation Intern",
    "mentorName": "Nguyễn Minh Mentor",
    "mentorEmail": "mentor.qa@vng-partner.vn",
    "mentorPhone": "0909123456",
    "startDate": ttcs["startDate"],
    "endDate": ttcs["endDate"],
    "acceptanceLetterUrl": acc_url,
    "submit": False,
}
code, sv4_draft = curl("POST", "/internships", sv4_tok, draft_payload)
assert code == 200 and sv4_draft["status"] == "Draft", (code, sv4_draft)
sv4_id = sv4_draft["id"]

# RBAC: NTD VNG không được đọc hồ sơ Draft của chính DN mình
code_draft_vng, _ = curl("GET", f"/internships/{sv4_id}", vng_tok)

# Submit chính thức sang Pending (SelfFound tự liên hệ thuần với MST hợp lệ)
submit_payload = {
    "periodId": ttcs["id"],
    "source": "SelfFound",
    "companyName": "Công ty Phần mềm Cửu Long",
    "companyTaxCode": "0311223344",
    "workAddress": "783 Phạm Hữu Lầu, TP. Cao Lãnh, Đồng Tháp",
    "positionTitle": "QA Automation Intern",
    "mentorName": "Nguyễn Minh Mentor",
    "mentorEmail": "mentor.qa@cuulong.vn",
    "mentorPhone": "0909123456",
    "startDate": ttcs["startDate"],
    "endDate": ttcs["endDate"],
    "acceptanceLetterUrl": acc_url,
    "submit": True,
}
code_sub, sv4_pending = curl("PUT", f"/internships/{sv4_id}", sv4_tok, submit_payload)
# BR-01: Nộp đơn thứ 2 cùng đợt -> 409 Conflict
code_br01, _ = curl("POST", "/internships", sv4_tok, submit_payload)
# Giáo vụ trả sửa NeedsRevision -> SV004 nộp lại KHÔNG gửi AcceptanceLetterUrl -> vẫn bảo toàn tệp cũ
code_rev, _ = curl("POST", f"/internships/{sv4_id}/request-revision", admin_tok, {"note": "Cập nhật số điện thoại mentor"})
resub_payload = dict(submit_payload, mentorPhone="0918222333", acceptanceLetterUrl=None)
code_resub, sv4_resub = curl("PUT", f"/internships/{sv4_id}", sv4_tok, resub_payload)
# Tải file thật kèm JWT và đối chiếu từng byte
code_dl, dl_bytes = curl("GET", acc_url.replace("/api", ""), sv4_tok, raw=True)

check(
    "TV4", "E2E-01", "Upload + Draft RBAC + BR-01 + NeedsRevision giữ tệp + Download JWT",
    code_draft_vng == 403
    and code_sub == 200 and sv4_pending["status"] == "Pending"
    and code_br01 == 409
    and code_rev == 200 and code_resub == 200
    and sv4_resub["acceptanceLetterUrl"] == acc_url
    and code_dl == 200 and dl_bytes == acc_bytes,
    f"vngDraft={code_draft_vng}, BR-01={code_br01}, preservedUrl={sv4_resub.get('acceptanceLetterUrl') == acc_url}, downloadBytes={len(dl_bytes)}",
)

# ---------------- TV4-E2E-02: BR-02 thiếu tín chỉ + FacultyAssigned + assign-company + duyệt ngoại lệ ----------------
sv5_self = dict(submit_payload, mentorEmail="mentor.sv5@cuulong.vn")
code_br02_block, _ = curl("POST", "/internships", sv5_tok, sv5_self)

# Tạo hồ sơ FacultyAssigned (lưu Draft -> chuyển Pending qua SQL để mô phỏng được duyệt ngoại lệ nếu SV thiếu TC, hoặc test luồng assign-company)
# Lưu ý: SaveAsync(Submit=true) kiểm tra điều kiện tín chỉ trừ khi đã có EligibilityExceptionReason, nên Giáo vụ có thể duyệt ngoại lệ từ Pending.
fa_draft_payload = {"periodId": ttcs["id"], "source": "FacultyAssigned", "submit": False}
code_fa, sv5_fa = curl("POST", "/internships", sv5_tok, fa_draft_payload)
assert code_fa == 200, (code_fa, sv5_fa)
sv5_id = sv5_fa["id"]
# Chuyển sang Pending như khi Khoa tiếp nhận hồ sơ đề nghị phân công / ngoại lệ
sql(f"UPDATE Internships SET Status = 'Pending' WHERE Id = '{sv5_id}'")

# SV gọi assign-company -> 403; Giáo vụ gọi -> 200
code_ac_sv, _ = curl("POST", f"/internships/{sv5_id}/assign-company", sv5_tok, {"companyId": fpt_co["id"], "positionTitle": "Intern"})
code_ac_ad, sv5_co = curl("POST", f"/internships/{sv5_id}/assign-company", admin_tok, {"companyId": fpt_co["id"], "positionTitle": "Fullstack Intern"})
# Duyệt thiếu exceptionReason cho SV thiếu TC -> 400; có exceptionReason -> 200 Approved
code_app_no_ex, _ = curl("POST", f"/internships/{sv5_id}/approve", admin_tok, {"note": "Duyệt"})
code_app_ex, sv5_app = curl("POST", f"/internships/{sv5_id}/approve", admin_tok, {"note": "Đồng ý", "exceptionReason": "Đạt 60/70 TC, học song song 2 môn"})

check(
    "TV4", "E2E-02", "BR-02 + FacultyAssigned + assign-company + Duyệt ngoại lệ",
    code_br02_block == 400
    and code_ac_sv == 403 and code_ac_ad == 200 and sv5_co["companyId"] == fpt_co["id"]
    and code_app_no_ex == 400 and code_app_ex == 200 and sv5_app["status"] == "Approved",
    f"sv5Block={code_br02_block}, assignCoSV={code_ac_sv}, assignCoAdmin={code_ac_ad}, noEx={code_app_no_ex}, withEx={sv5_app.get('status')}",
)

# ---------------- TV4-E2E-03: AD-04 ApproveBatch + Unregistered ----------------
code_batch, batch_res = curl("POST", "/internships/approve-batch", admin_tok, [sv4_id])
code_unreg_sv, _ = curl("GET", f"/periods/{ttcs['id']}/unregistered", sv4_tok)
code_unreg_ad, unreg_list = curl("GET", f"/periods/{ttcs['id']}/unregistered", admin_tok)
unreg_codes = {u["studentCode"] for u in (unreg_list if isinstance(unreg_list, list) else [])}

check(
    "TV4", "E2E-03", "AD-04 ApproveBatch + Danh sách SV chưa đăng ký",
    code_batch == 200 and batch_res.get("approved") == 1
    and code_unreg_sv == 403 and code_unreg_ad == 200
    and "SV004" not in unreg_codes and "SV001" in unreg_codes,
    f"approved={batch_res}, unregSV={code_unreg_sv}, unregCount={len(unreg_codes)}",
)

# ---------------- TV4-E2E-04: AD-05 BR-09 BR-10 BR-26 Phân công thủ công & tự động ----------------
code_br10, _ = curl("POST", f"/internships/{sv4_id}/assign", admin_tok, {"lecturerId": gv1_u["id"], "reviewerId": gv1_u["id"]})
code_asg, sv4_asg = curl("POST", f"/internships/{sv4_id}/assign", admin_tok, {"lecturerId": gv1_u["id"], "reviewerId": gv2_u["id"]})
code_auto, auto_res = curl("POST", f"/periods/{ttcs['id']}/auto-assign", admin_tok)
# Kiểm tra sv5 đã được auto-assign GVHD
_, sv5_after_auto = curl("GET", f"/internships/{sv5_id}", admin_tok)

check(
    "TV4", "E2E-04", "BR-09 / BR-10 / BR-26 Phân công & AutoAssign theo chuyên ngành",
    code_br10 == 400
    and code_asg == 200 and sv4_asg["lecturerId"] == gv1_u["id"] and sv4_asg["reviewerId"] == gv2_u["id"]
    and code_auto == 200 and auto_res.get("assigned", 0) >= 1 and bool(sv5_after_auto.get("lecturerId")),
    f"BR-10={code_br10}, sv4Lec={sv4_asg.get('lecturerName')}, autoAssign={auto_res}",
)

# ---------------- TV4-E2E-05: NTD-08 Lấy danh sách thành viên DN & Gán Mentor ----------------
code_mem, vng_members = curl("GET", "/companies/me/members", vng_tok)
mentor_uid = vng_members[0]["userId"]
code_gm, _ = curl("POST", f"/internships/{intern3['id']}/mentor/{mentor_uid}", vng_tok)
_, sv3_reloaded = curl("GET", f"/internships/{intern3['id']}", admin_tok)

check(
    "TV4", "E2E-05", "NTD-08 Thành viên DN & Gán Mentor thật",
    code_mem == 200 and len(vng_members) >= 1 and code_gm == 204 and sv3_reloaded["mentorEmail"] == vng_members[0]["email"],
    f"members={len(vng_members)}, assignMentor={code_gm}, mentorEmail={sv3_reloaded.get('mentorEmail')}",
)

# ---------------- TV4-E2E-06: BR-11, NTD-09, GV-05 & Chống IDOR AttachmentId ----------------
# Mở khóa sv4 sang Active với StartDate = 56 ngày trước để test nộp nhật ký & đề cương/báo cáo sạch
start_56 = (datetime.datetime.now(datetime.timezone.utc) - datetime.timedelta(days=56)).strftime("%Y-%m-%d %H:%M:%S")
end_future = (datetime.datetime.now(datetime.timezone.utc) + datetime.timedelta(days=10)).strftime("%Y-%m-%d %H:%M:%S")
sql(f"UPDATE Internships SET Status = 'Active', StartDate = '{start_56}', EndDate = '{end_future}' WHERE Id = '{sv4_id}'")
sql(f"UPDATE Periods SET ReportDeadline = DATEADD(day, 15, GETUTCDATE()) WHERE Id = '{ttcs['id']}'")

# SV002 upload tệp log; SV004 gắn ID tệp của SV002 -> chặn 403 IDOR!
log_path_other = make_temp_file("sv002-log.pdf", b"%PDF-1.4\nSV002 log\n")
code_up_other, up_other = curl("POST", "/files?category=log", sv2_tok, form={"file": "@" + log_path_other})
assert code_up_other == 200, (code_up_other, up_other)

log_body = {
    "weekNo": 1,
    "tasksDone": "Tìm hiểu quy trình kiểm thử tự động và viết test API đăng nhập.",
    "results": "Hoàn thành 12 test case Postman và báo cáo mentor.",
    "difficulties": "Chưa quen cấu trúc dữ liệu mẫu.",
    "nextWeekPlan": "Viết script hồi quy cho phân hệ thực tập.",
    "attachmentId": up_other["id"],
}
code_idor, _ = curl("POST", f"/internships/{sv4_id}/logs", sv4_tok, log_body)

# SV004 upload tệp của chính mình & nộp tuần 1
log_path_own = make_temp_file("sv004-log-w1.pdf", b"%PDF-1.4\nSV004 log w1\n")
code_up_own, up_own = curl("POST", "/files?category=log", sv4_tok, form={"file": "@" + log_path_own})
assert code_up_own == 200, (code_up_own, up_own)
log_body["attachmentId"] = up_own["id"]
code_log_ok, created_log = curl("POST", f"/internships/{sv4_id}/logs", sv4_tok, log_body)
log_id = created_log["id"]

# SV003 + VNG confirm trên intern3 tuần 3 (đã seed là Late), FPT thử confirm trên sv3 -> 403
_, sv3_logs = curl("GET", f"/internships/{intern3['id']}/logs", sv3_tok)
w3_log = next(l for l in sv3_logs if l["weekNo"] == 3)
code_mc_fpt, _ = curl("POST", f"/logs/{w3_log['id']}/mentor-confirm", fpt_tok, {"confirmed": True, "note": "Fake"})
code_mc_vng, _ = curl("POST", f"/logs/{w3_log['id']}/mentor-confirm", vng_tok, {"confirmed": True, "note": "Mentor VNG đã kiểm tra PR"})

# GVHD gv001 thấy tuần 1 sv004 trong /logs/pending; trả sửa không comment -> 400, có comment -> NeedsRevision -> SV nộp lại -> GV duyệt Đạt -> SV sửa lại -> 409
code_pend, pend_logs = curl("GET", "/logs/pending", gv1_tok)
in_pending = any(l["id"] == log_id for l in pend_logs)
code_rev_bad, _ = curl("POST", f"/logs/{log_id}/review", gv1_tok, {"approve": False, "comment": ""})
code_rev_need, _ = curl("POST", f"/logs/{log_id}/review", gv1_tok, {"approve": False, "comment": "Bổ sung ảnh log API"})
code_resub_log, _ = curl("POST", f"/internships/{sv4_id}/logs", sv4_tok, dict(log_body, results="Đã bổ sung ảnh kết quả Postman"))
code_rev_ok, log_approved = curl("POST", f"/logs/{log_id}/review", gv1_tok, {"approve": True, "comment": "Đạt yêu cầu tuần 1"})
code_edit_locked, _ = curl("POST", f"/internships/{sv4_id}/logs", sv4_tok, log_body)

check(
    "TV4", "E2E-06", "Chống IDOR + BR-11 + NTD-09 + GV-05 Nhật ký tuần thật",
    code_idor == 403
    and code_log_ok == 200 and created_log["isLate"] is True
    and code_mc_fpt == 403 and code_mc_vng == 204
    and code_pend == 200 and in_pending
    and code_rev_bad == 400 and code_rev_need == 200 and code_resub_log == 200
    and code_rev_ok == 200 and log_approved["status"] == "Approved"
    and code_edit_locked == 409,
    f"IDOR={code_idor}, mentorFPT={code_mc_fpt}, mentorVNG={code_mc_vng}, reviewLocked={code_edit_locked}",
)

# ---------------- TV4-E2E-07: BR-24 Cảnh báo chậm tiến độ ----------------
code_lag_sv, _ = curl("GET", "/lagging-students", sv4_tok)
code_lag_gv, lag_gv = curl("GET", "/lagging-students", gv1_tok)
code_lag_ad, lag_ad = curl("GET", "/lagging-students", admin_tok)
sv4_lagging = next((x for x in lag_gv if x["internshipId"] == sv4_id), None)

check(
    "TV4", "E2E-07", "BR-24 Cảnh báo chậm tiến độ trên SQL Server",
    code_lag_sv == 403 and code_lag_gv == 200 and code_lag_ad == 200
    and sv4_lagging is not None and sv4_lagging["missingLogs"] >= 2,
    f"sv={code_lag_sv}, gv={code_lag_gv}, sv4MissingLogs={sv4_lagging['missingLogs'] if sv4_lagging else None}",
)

# ---------------- TV4-E2E-08: BR-12, BR-23, UC-GV-01 Đề cương & Báo cáo cuối + Chặn sửa Locked ----------------
# Trên SV002 (TTTN đã duyệt đề cương nhưng mới 4/12 nhật ký < 80%): thử nộp FinalReport -> bị chặn 409 (BR-12)
fin_path = make_temp_file("bao-cao-cuoi.pdf", b"%PDF-1.4\nBao cao thuc tap\n")
code_up_fin, up_fin = curl("POST", "/files?category=report", sv2_tok, form={"file": "@" + up_other["id"] if False else "@" + fin_path})
assert code_up_fin == 200, (code_up_fin, up_fin)
code_br12_block, _ = curl("POST", "/reports", sv2_tok, {"internshipId": intern2["id"], "type": "FinalReport", "attachmentId": up_fin["id"]})

# Trên SV001 (Proposal đã Locked): GV001 thử review lại -> bị chặn 409 Conflict
_, sv1_reports = curl("GET", f"/internships/{intern1['id']}/reports", gv1_tok)
sv1_locked_prop = next(r for r in sv1_reports if r["type"] == "Proposal" and r["status"] == "Locked")
code_rev_locked_rep, _ = curl("POST", f"/reports/{sv1_locked_prop['id']}/review", gv1_tok, {"approve": False, "feedback": "Sửa lại"})

# Trên SV004 (9 tuần, bật RequireProposal=true): nộp Proposal v1 -> NeedsRevision -> nộp v2 -> Approved -> đủ 8/9 tuần -> FinalReport thành công!
sql(f"UPDATE Periods SET ConfigJson = '{{\"MinCredits\":70,\"RequirePassedTtcs\":false,\"MinDurationWeeks\":6,\"MaxDurationWeeks\":8,\"RequireProposal\":true,\"MinLogPercent\":80,\"ChangeCompanyWindowWeeks\":2,\"MaxStudentsPerLecturer\":15,\"MaxReviewStudents\":15,\"WeightCompany\":0.4,\"WeightProcess\":0.2,\"WeightReport\":0.2,\"WeightReviewer\":0.2}}' WHERE Id = '{ttcs['id']}'")
prop1_path = make_temp_file("decuong-v1.pdf", b"%PDF-1.4\nDe cuong v1\n")
_, up_p1 = curl("POST", "/files?category=proposal", sv4_tok, form={"file": "@" + prop1_path})
code_p1, rep_p1 = curl("POST", "/reports", sv4_tok, {"internshipId": sv4_id, "type": "Proposal", "attachmentId": up_p1["id"]})
code_rp_bad, _ = curl("POST", f"/reports/{rep_p1['id']}/review", gv1_tok, {"approve": False, "feedback": ""})
code_rp_need, _ = curl("POST", f"/reports/{rep_p1['id']}/review", gv1_tok, {"approve": False, "feedback": "Bổ sung mục tiêu chương 2"})

prop2_path = make_temp_file("decuong-v2.docx", b"PK\x03\x04De cuong v2")
_, up_p2 = curl("POST", "/files?category=proposal", sv4_tok, form={"file": "@" + prop2_path})
code_p2, rep_p2 = curl("POST", "/reports", sv4_tok, {"internshipId": sv4_id, "type": "Proposal", "attachmentId": up_p2["id"]})
code_rp_ok, rep_p2_app = curl("POST", f"/reports/{rep_p2['id']}/review", gv1_tok, {"approve": True, "feedback": "Đề cương đạt"})
# Nộp thêm tuần 2..8 cho sv4 (tổng 8/9 hoặc 8/10 tuần >= 80%)
_, sv4_info = curl("GET", f"/internships/{sv4_id}", sv4_tok)
total_w = sv4_info["totalWeeks"]
needed_logs = (total_w * 80 + 99) // 100
for w in range(2, needed_logs + 1):
    sql(f"INSERT INTO WeeklyLogs (Id, InternshipId, WeekNo, TasksDone, Results, SubmittedAt, IsLate, Status, MentorConfirmed, CreatedAt) VALUES (NEWID(), '{sv4_id}', {w}, N'Task {w}', N'OK', GETUTCDATE(), 0, 'Submitted', 0, GETUTCDATE())")

fin4_path = make_temp_file("baocao-sv004.pdf", b"%PDF-1.4\nFinal Report SV004\n")
_, up_f4 = curl("POST", "/files?category=report", sv4_tok, form={"file": "@" + fin4_path})
code_fin4, rep_f4 = curl("POST", "/reports", sv4_tok, {"internshipId": sv4_id, "type": "FinalReport", "attachmentId": up_f4["id"]})

check(
    "TV4", "E2E-08", "BR-12 / BR-23 Đề cương & Báo cáo cuối + Chặn sửa Locked",
    code_br12_block == 409
    and code_rev_locked_rep == 409
    and code_p1 == 200 and rep_p1["version"] == 1
    and code_rp_bad == 400 and code_rp_need == 200
    and code_p2 == 200 and rep_p2["version"] == 2 and code_rp_ok == 200 and rep_p2_app["status"] == "Approved"
    and code_fin4 == 200 and rep_f4["type"] == "FinalReport" and len(rep_f4["fileSha256"]) == 64,
    f"BR-12Block={code_br12_block}, reviewLocked={code_rev_locked_rep}, propV2={rep_p2.get('version')}, finalV1={rep_f4.get('version')}",
)

# ---------------- TV4-E2E-09: GV-07 Lịch hẹn & Biên bản ----------------
code_m_bad, _ = curl("POST", "/meetings", gv1_tok, {"internshipId": sv4_id, "scheduledAt": "2027-01-10T02:00:00Z", "locationOrLink": "Google Meet", "agenda": "  "})
code_m_ok, m_res = curl("POST", "/meetings", gv1_tok, {"internshipId": sv4_id, "scheduledAt": "2027-01-10T02:00:00Z", "locationOrLink": "Phòng B2.04 ĐH Đồng Tháp", "agenda": "Kiểm tra tiến độ hoàn thành báo cáo"})
mid = m_res["id"]
code_m_upd, m_upd = curl("PUT", f"/meetings/{mid}", gv1_tok, {"minutes": "SV đã hoàn thiện 100% chức năng và chuẩn bị bảo vệ."})
code_m_list, m_list = curl("GET", f"/internships/{sv4_id}/meetings", sv4_tok)

check(
    "TV4", "E2E-09", "GV-07 Tạo lịch hẹn & Cập nhật biên bản thật",
    code_m_bad == 400 and code_m_ok == 200 and code_m_upd == 200
    and code_m_list == 200 and any(x["id"] == mid and "100%" in (x.get("minutes") or "") for x in m_list),
    f"emptyAgenda={code_m_bad}, meetingId={mid}, minutesSaved={bool(m_upd.get('minutes'))}",
)

# ---------------- TV4-E2E-10: BR-13 Đổi nơi thực tập 2 cấp + RBAC /change-requests ----------------
code_cr_vng, _ = curl("GET", "/change-requests", vng_tok)
# SV003 bắt đầu 16 ngày trước (> 2 tuần) -> bị chặn 409 ngoài cửa sổ 2 tuần
code_cr_late, _ = curl("POST", f"/internships/{intern3['id']}/change-requests", sv3_tok, {
    "type": "ChangeCompany", "reason": "Chuyển công ty gần nhà", "newCompanyName": "Công ty Mới", "newCompanyTaxCode": "0312345678", "newAddress": "Cao Lãnh",
})

# Đưa StartDate của SV003 về 5 ngày trước để test trọn vẹn luồng duyệt 2 cấp trên hồ sơ SystemOffer (có ApplicationId & MentorUserId)
start_5 = (datetime.datetime.now(datetime.timezone.utc) - datetime.timedelta(days=5)).strftime("%Y-%m-%d %H:%M:%S")
sql(f"UPDATE Internships SET StartDate = '{start_5}' WHERE Id = '{intern3['id']}'")
code_cr_empty, _ = curl("POST", f"/internships/{intern3['id']}/change-requests", sv3_tok, {
    "type": "ChangeCompany", "reason": "Chuyển đơn vị", "newCompanyName": "", "newCompanyTaxCode": None, "newAddress": None,
})
code_cr_tax, _ = curl("POST", f"/internships/{intern3['id']}/change-requests", sv3_tok, {
    "type": "ChangeCompany", "reason": "Chuyển đơn vị", "newCompanyName": "Đồng Tháp Tech", "newCompanyTaxCode": "123", "newAddress": "Cao Lãnh",
})
code_cr_ok, cr_created = curl("POST", f"/internships/{intern3['id']}/change-requests", sv3_tok, {
    "type": "ChangeCompany", "reason": "Chuyển sang đơn vị phù hợp chuyên ngành tại Cao Lãnh",
    "newCompanyName": "Công ty TNHH Đồng Tháp Tech", "newCompanyTaxCode": "0312345678", "newAddress": "TP. Cao Lãnh, Đồng Tháp",
})
cr_id = cr_created["id"]

# Giáo vụ không được duyệt nhảy cóc trước GVHD -> 409
code_cr_skip, _ = curl("POST", f"/change-requests/{cr_id}/decision", admin_tok, {"approve": True, "note": "Duyệt tắt"})
# GVHD duyệt cấp 1 -> LecturerApproved; SV không được tạo đơn mới -> 409; Giáo vụ duyệt cấp 2 -> Approved
code_cr_gv, _ = curl("POST", f"/change-requests/{cr_id}/decision", gv6_tok, {"approve": True, "note": "GVHD đồng ý chuyển đơn vị"})
code_cr_dup, _ = curl("POST", f"/internships/{intern3['id']}/change-requests", sv3_tok, {
    "type": "CancelInternship", "reason": "Xin hủy khi đang chờ Giáo vụ",
})
code_cr_ad, _ = curl("POST", f"/change-requests/{cr_id}/decision", admin_tok, {"approve": True, "note": "Giáo vụ chấp thuận"})
_, sv3_after_cr = curl("GET", f"/internships/{intern3['id']}", admin_tok)
_, sv3_logs_after = curl("GET", f"/internships/{intern3['id']}/logs", sv3_tok)

check(
    "TV4", "E2E-10", "BR-13 Đổi nơi 2 cấp + Bảo toàn nhật ký + RBAC /change-requests",
    code_cr_vng == 403 and code_cr_late == 409
    and code_cr_empty == 400 and code_cr_tax == 400 and code_cr_ok == 200
    and code_cr_skip == 409 and code_cr_gv == 204 and code_cr_dup == 409 and code_cr_ad == 204
    and sv3_after_cr["companyName"] == "Công ty TNHH Đồng Tháp Tech"
    and sv3_after_cr["companyId"] is None
    and len(sv3_logs_after) == 3,
    f"vngCR={code_cr_vng}, lateCR={code_cr_late}, skipC2={code_cr_skip}, gvC1={code_cr_gv}, adC2={code_cr_ad}, newCo={sv3_after_cr.get('companyName')}, logsKept={len(sv3_logs_after)}",
)

# ---------------- TV4-E2E-11: SV-14 Đánh giá doanh nghiệp 1–5 sao ----------------
code_fb_active, _ = curl("POST", f"/internships/{intern2['id']}/feedback", sv2_tok, {"rating": 5, "comment": "Đang thực tập"})
# Đưa sv4 (đang gắn Công ty Phần mềm / nếu dùng sv5 có fpt_co đã Passed) sang Passed để test đủ 400/204/409
sql(f"UPDATE Internships SET Status = 'Passed' WHERE Id = '{sv5_id}'")
code_fb_bad, _ = curl("POST", f"/internships/{sv5_id}/feedback", sv5_tok, {"rating": 6, "comment": "Quá điểm"})
code_fb_ok, _ = curl("POST", f"/internships/{sv5_id}/feedback", sv5_tok, {"rating": 5, "comment": "Môi trường FPT rất chuyên nghiệp"})
code_fb_dup, _ = curl("POST", f"/internships/{sv5_id}/feedback", sv5_tok, {"rating": 4, "comment": "Đánh giá lần 2"})

check(
    "TV4", "E2E-11", "SV-14 Đánh giá doanh nghiệp 1–5 sao",
    code_fb_active == 409 and code_fb_bad == 400 and code_fb_ok == 204 and code_fb_dup == 409,
    f"active={code_fb_active}, rating6={code_fb_bad}, valid={code_fb_ok}, dup={code_fb_dup}",
)

# ---------------- TV4-E2E-12: BR-16 Masking điểm & Hủy không xóa cứng ----------------
# Chấm thử điểm ẩn (IsScorePublished=0) trên sv2 -> SV002 thấy null, Giáo vụ thấy điểm thật (decimal(4,1))
sql(f"UPDATE Internships SET FinalScore = 8.8, IsScorePublished = 0 WHERE Id = '{intern2['id']}'")
_, sv2_masked = curl("GET", f"/internships/{intern2['id']}", sv2_tok)
_, ad_unmasked = curl("GET", f"/internships/{intern2['id']}", admin_tok)

# Hủy hồ sơ sv4: thiếu lý do -> 400; có lý do -> 204; bản ghi vẫn tồn tại với Status = Cancelled (BR-16)
code_can_bad, _ = curl("POST", f"/internships/{sv4_id}/cancel", admin_tok, {"reason": ""})
code_can_ok, _ = curl("POST", f"/internships/{sv4_id}/cancel", admin_tok, {"reason": "Sinh viên xin bảo lưu học kỳ"})
code_can_get, sv4_cancelled = curl("GET", f"/internships/{sv4_id}", admin_tok)

check(
    "TV4", "E2E-12", "BR-16 Masking điểm chưa công bố & Hủy mềm không xóa cứng",
    sv2_masked.get("finalScore") is None and ad_unmasked.get("finalScore") == 8.8
    and code_can_bad == 400 and code_can_ok == 204
    and code_can_get == 200 and sv4_cancelled["status"] == "Cancelled" and sv4_cancelled["studentCode"] == "SV004",
    f"sv2Masked={sv2_masked.get('finalScore')}, adminScore={ad_unmasked.get('finalScore')}, afterCancel={sv4_cancelled.get('status')}",
)

# ---------------- TV4-E2E-13: Assign trên Passed + AssignCompany đổi DN xóa MentorUserId ----------------
code_asg_passed, _ = curl("POST", f"/internships/{intern1['id']}/assign", admin_tok, {"lecturerId": gv2_u["id"], "reviewerId": gv3_u["id"]})
sql(f"UPDATE Internships SET MentorUserId = '{mentor_uid}' WHERE Id = '{intern2['id']}'")
code_ac_switch, intern2_sw = curl("POST", f"/internships/{intern2['id']}/assign-company", admin_tok, {"companyId": vng_co["id"], "positionTitle": "Cloud Backend Intern"})
mentor_after_switch = sql(f"SELECT ISNULL(CAST(MentorUserId AS NVARCHAR(64)), 'NULL') FROM Internships WHERE Id = '{intern2['id']}'")
unverified_cid = sql("SELECT TOP 1 Id FROM Companies WHERE VerifyStatus <> 'Verified'")
code_unverified = 409
if unverified_cid:
    code_unverified, _ = curl("POST", f"/internships/{intern2['id']}/assign-company", admin_tok, {"companyId": unverified_cid})

check(
    "TV4", "E2E-13", "Assign chặn Passed + AssignCompany đổi DN xóa Mentor cũ",
    code_asg_passed == 409 and code_ac_switch == 200
    and intern2_sw.get("companyId") == vng_co["id"] and mentor_after_switch == "NULL"
    and code_unverified == 409,
    f"assignPassed={code_asg_passed}, switchCo={code_ac_switch}, mentorAfter={mentor_after_switch}, unverifiedCo={code_unverified}",
)

# ---------------- TV4-E2E-14: Report v1 cũ, Cancelled Report/Meeting & Proposal quá hạn Grading ----------------
lec_tok_map = {gv1_u["id"]: gv1_tok, gv2_u["id"]: gv2_tok, gv3_u["id"]: gv3_tok, gv6_u["id"]: gv6_tok}
intern2_lec_tok = lec_tok_map.get(intern2.get("lecturerId"), gv2_tok)
if intern2.get("lecturerId") not in lec_tok_map:
    curl("POST", f"/internships/{intern2['id']}/assign", admin_tok, {"lecturerId": gv2_u["id"]})
    intern2_lec_tok = gv2_tok

# Tạo 2 bản Proposal liên tiếp trên intern3 (đang Active, chưa có đề cương) -> chặn duyệt bản v1 cũ (409)
p3_v1_path = make_temp_file("sv3-prop-v1.pdf", b"%PDF-1.4\nSV3 Prop v1\n")
_, up_p3_v1 = curl("POST", "/files?category=proposal", sv3_tok, form={"file": "@" + p3_v1_path})
code_p3_v1, rep3_v1 = curl("POST", "/reports", sv3_tok, {"internshipId": intern3["id"], "type": "Proposal", "attachmentId": up_p3_v1["id"]})
p3_v2_path = make_temp_file("sv3-prop-v2.pdf", b"%PDF-1.4\nSV3 Prop v2\n")
_, up_p3_v2 = curl("POST", "/files?category=proposal", sv3_tok, form={"file": "@" + p3_v2_path})
code_p3_v2, rep3_v2 = curl("POST", "/reports", sv3_tok, {"internshipId": intern3["id"], "type": "Proposal", "attachmentId": up_p3_v2["id"]})
code_rev_obsolete, _ = curl("POST", f"/reports/{rep3_v1['id']}/review", gv6_tok, {"approve": True, "feedback": "Duyệt bản cũ"})

# Chặn duyệt báo cáo & cập nhật lịch hẹn trên hồ sơ sv4 đã Cancelled
code_rev_can_rep, _ = curl("POST", f"/reports/{rep_p2['id']}/review", gv1_tok, {"approve": False, "feedback": "Sửa sau hủy"})
code_upd_can_meet, _ = curl("PUT", f"/meetings/{mid}", gv1_tok, {"minutes": "Cập nhật sau hủy"})

# Chặn nộp Proposal mới khi hồ sơ đã sang Grading / quá ReportDeadline
sql(f"UPDATE Internships SET Status = 'Grading' WHERE Id = '{intern3['id']}'")
p3_late_path = make_temp_file("sv3-prop-grading.pdf", b"%PDF-1.4\nSV3 Prop Grading\n")
_, up_p3_late = curl("POST", "/files?category=proposal", sv3_tok, form={"file": "@" + p3_late_path})
code_prop_grading, _ = curl("POST", "/reports", sv3_tok, {"internshipId": intern3["id"], "type": "Proposal", "attachmentId": up_p3_late["id"]})
sql(f"UPDATE Internships SET Status = 'Active' WHERE Id = '{intern3['id']}'")

check(
    "TV4", "E2E-14", "Chặn duyệt v1 cũ, Cancelled Report/Meeting & Proposal quá hạn Grading",
    code_p3_v1 == 200 and code_p3_v2 == 200
    and code_rev_obsolete == 409 and code_rev_can_rep == 409
    and code_upd_can_meet == 409 and code_prop_grading == 409,
    f"obsoleteV1={code_rev_obsolete}, cancelledRep={code_rev_can_rep}, cancelledMeet={code_upd_can_meet}, proposalGrading={code_prop_grading}",
)

# ---------------- TV4-E2E-15: Chặn duyệt ChangeRequest sau khi hồ sơ bị Cancelled ----------------
code_cr2, cr2_created = curl("POST", f"/internships/{intern3['id']}/change-requests", sv3_tok, {
    "type": "CancelInternship", "reason": "Xin dừng thực tập để bảo lưu",
})
assert code_cr2 == 200, (code_cr2, cr2_created)
code_can_i3, _ = curl("POST", f"/internships/{intern3['id']}/cancel", admin_tok, {"reason": "Khoa hủy trực tiếp trước"})
code_cr2_stale, _ = curl("POST", f"/change-requests/{cr2_created['id']}/decision", admin_tok, {"approve": True, "note": "Thử duyệt đơn cũ"})

check(
    "TV4", "E2E-15", "DecideChangeRequest chặn duyệt yêu cầu tồn đọng sau khi hồ sơ đã Cancelled",
    code_can_i3 == 204 and code_cr2_stale == 409,
    f"directCancel={code_can_i3}, staleDecision={code_cr2_stale}",
)

# ---------------- TV4-E2E-16: Dashboard Lecturer nhất quán với /logs/pending (loại Cancelled) ----------------
# Thêm 1 log chưa duyệt vào sv4 (đã Cancelled) và kiểm tra cả /logs/pending lẫn /dashboard/lecturer đều KHÔNG đếm log đó
sql(f"INSERT INTO WeeklyLogs (Id, InternshipId, WeekNo, TasksDone, Results, SubmittedAt, IsLate, Status, MentorConfirmed, CreatedAt) VALUES (NEWID(), '{sv4_id}', 12, N'Orphan log', N'OK', GETUTCDATE(), 0, 'Submitted', 0, GETUTCDATE())")
code_p_gv1, pend_gv1 = curl("GET", "/logs/pending", gv1_tok)
code_dash_gv1, dash_gv1 = curl("GET", "/dashboard/lecturer", gv1_tok)
expected_pend = sum(1 for x in pend_gv1 if x["internshipId"] != sv4_id)
no_sv4_in_pend = all(x["internshipId"] != sv4_id for x in pend_gv1)

check(
    "TV4", "E2E-16", "DashboardService.LecturerAsync & /logs/pending nhất quán loại bỏ Cancelled",
    code_p_gv1 == 200 and code_dash_gv1 == 200
    and no_sv4_in_pend and dash_gv1.get("pendingLogs") == expected_pend,
    f"pendingApi={len(pend_gv1)}, dashPendingLogs={dash_gv1.get('pendingLogs')}, dashPendingProps={dash_gv1.get('pendingProposals')}",
)

# ---------------- TV4-E2E-17: Tìm kiếm, lọc & phân trang đa vai trò GET /api/internships ----------------
c_flt_ad, flt_ad = curl("GET", f"/internships?periodId={tttn['id']}&status=Passed&q=SV001&page=1&pageSize=2", admin_tok)
c_flt_gv, flt_gv = curl("GET", "/internships?q=SV001&pageSize=2", gv1_tok)
c_flt_sv, flt_sv = curl("GET", "/internships?pageSize=20", sv1_tok)
c_flt_dn, flt_dn = curl("GET", "/internships?pageSize=20", vng_tok)

check(
    "TV4", "E2E-17", "Tìm kiếm, lọc & phân trang đa vai trò GET /api/internships",
    c_flt_ad == 200 and flt_ad.get("total", 0) >= 1 and len(flt_ad.get("items", [])) <= 2
    and flt_ad["items"][0]["studentCode"] == "SV001"
    and c_flt_gv == 200 and all(x.get("lecturerId") == gv1_u["id"] or x.get("reviewerId") == gv1_u["id"] for x in flt_gv["items"])
    and c_flt_sv == 200 and all(x["studentId"] == sv1_u["id"] for x in flt_sv["items"])
    and c_flt_dn == 200 and all(x.get("companyId") == vng_co["id"] and x["status"] != "Draft" for x in flt_dn["items"]),
    f"adminMatch={flt_ad.get('total')}, gvItems={len(flt_gv.get('items', []))}, svItems={len(flt_sv.get('items', []))}, vngItems={len(flt_dn.get('items', []))}",
)

# ---------------- TV4-E2E-18: Ma trận RBAC GVPB (Reviewer) + Nộp lại NeedsRevision xóa LecturerComment ----------------
# Gán gv1=GVHD và gv3=GVPB trên intern2 (Active): GVPB đọc được (200), nhưng KHÔNG được duyệt log/báo cáo hay tạo lịch hẹn (403)
code_re_asg, _ = curl("POST", f"/internships/{intern2['id']}/assign", admin_tok, {"lecturerId": gv1_u["id"], "reviewerId": gv3_u["id"]})
assert code_re_asg == 200, code_re_asg

c_rev_get_i, _ = curl("GET", f"/internships/{intern2['id']}", gv3_tok)
c_rev_get_l, _ = curl("GET", f"/internships/{intern2['id']}/logs", gv3_tok)
c_rev_get_r, sv2_reps = curl("GET", f"/internships/{intern2['id']}/reports", gv3_tok)
c_rev_get_m, _ = curl("GET", f"/internships/{intern2['id']}/meetings", gv3_tok)

# Trên intern2 (Active): sv2 nộp tuần 5 -> GVPB gv3 thử duyệt/hẹn (403) -> GVHD gv1 trả bổ sung -> sv2 nộp lại -> LecturerComment=None & quay lại /logs/pending
sql(f"UPDATE Internships SET StartDate = '{start_56}' WHERE Id = '{intern2['id']}'")
w5_body = {"weekNo": 5, "tasksDone": "Viết module tích hợp", "results": "Đã xong bước 1", "difficulties": None, "nextWeekPlan": "Test API", "attachmentId": None}
c_w5_1, w5_created = curl("POST", f"/internships/{intern2['id']}/logs", sv2_tok, w5_body)
assert c_w5_1 == 200, (c_w5_1, w5_created)

c_rev_post_l, _ = curl("POST", f"/logs/{w5_created['id']}/review", gv3_tok, {"approve": True, "comment": "GVPB thử duyệt"})
c_rev_post_r, _ = curl("POST", f"/reports/{sv2_reps[0]['id']}/review", gv3_tok, {"approve": True, "feedback": "GVPB thử duyệt"})
c_rev_post_m, _ = curl("POST", "/meetings", gv3_tok, {"internshipId": intern2["id"], "scheduledAt": "2027-01-12T02:00:00Z", "locationOrLink": "Zoom", "agenda": "GVPB hẹn"})

c_w5_need, w5_need = curl("POST", f"/logs/{w5_created['id']}/review", gv1_tok, {"approve": False, "comment": "Thiếu kết quả đo lường"})
c_w5_resub, w5_resub = curl("POST", f"/internships/{intern2['id']}/logs", sv2_tok, dict(w5_body, results="Đã bổ sung đầy đủ bảng kết quả"))
_, pend_i2 = curl("GET", "/logs/pending", gv1_tok)

check(
    "TV4", "E2E-18", "RBAC GVPB (đọc 200/ghi 403) & Nộp lại NeedsRevision xóa LecturerComment",
    c_rev_get_i == 200 and c_rev_get_l == 200 and c_rev_get_r == 200 and c_rev_get_m == 200
    and c_rev_post_l == 403 and c_rev_post_r == 403 and c_rev_post_m == 403
    and c_w5_need == 200 and c_w5_resub == 200
    and w5_resub.get("lecturerComment") is None
    and any(x["id"] == w5_created["id"] for x in pend_i2),
    f"revReads={(c_rev_get_i, c_rev_get_l, c_rev_get_r, c_rev_get_m)}, revWrites={(c_rev_post_l, c_rev_post_r, c_rev_post_m)}, clearedComment={w5_resub.get('lecturerComment') is None}",
)

# ---------------- TV4-E2E-19: Edge-case Guards (Assign rỗng, Date lỗi, Mentor bỏ xác nhận sau duyệt, Trim nhật ký) ----------------
c_asg_empty, _ = curl("POST", f"/internships/{intern2['id']}/assign", admin_tok, {})
c_meet_bad_date, _ = curl("POST", "/meetings", gv1_tok, {"internshipId": intern2["id"], "scheduledAt": "1990-01-01T00:00:00Z", "locationOrLink": "Phòng A", "agenda": "Kiểm tra"})
c_w5_app, _ = curl("POST", f"/logs/{w5_created['id']}/review", gv1_tok, {"approve": True, "comment": "Đạt"})
c_mentor_unconfirm, _ = curl("POST", f"/logs/{w5_created['id']}/mentor-confirm", vng_tok, {"confirmed": False, "note": "Thử bỏ xác nhận"})
c_w6_trim, w6_trimmed = curl("POST", f"/internships/{intern2['id']}/logs", sv2_tok, {
    "weekNo": 6, "tasksDone": "  Hoàn thiện giao diện  ", "results": "  Chạy ổn định  ",
    "difficulties": "   ", "nextWeekPlan": "  Viết báo cáo  ", "attachmentId": None,
})

check(
    "TV4", "E2E-19", "Edge Guards: Assign rỗng, Date lịch hẹn <2000, Mentor unconfirm Approved, Trim log",
    c_asg_empty == 400 and c_meet_bad_date == 400
    and c_w5_app == 200 and c_mentor_unconfirm == 409
    and c_w6_trim == 200 and w6_trimmed.get("tasksDone") == "Hoàn thiện giao diện"
    and w6_trimmed.get("difficulties") is None,
    f"asgEmpty={c_asg_empty}, badDate={c_meet_bad_date}, mentorUnconfirm={c_mentor_unconfirm}, trimmed={w6_trimmed.get('tasksDone')}",
)

# ---------------- TV4-E2E-20: Ma trận bảo mật RBAC 15 check qua 3 vai trò SV / NTD / GV ----------------
neg_checks = [
    ("SV approve", curl("POST", f"/internships/{intern2['id']}/approve", sv2_tok, {"note": "x"})[0]),
    ("SV reject", curl("POST", f"/internships/{intern2['id']}/reject", sv2_tok, {"note": "x"})[0]),
    ("SV assign", curl("POST", f"/internships/{intern2['id']}/assign", sv2_tok, {"lecturerId": gv1_u["id"]})[0]),
    ("SV assign-company", curl("POST", f"/internships/{intern2['id']}/assign-company", sv2_tok, {"companyId": fpt_co["id"]})[0]),
    ("SV cancel", curl("POST", f"/internships/{intern2['id']}/cancel", sv2_tok, {"reason": "x"})[0]),
    ("SV review log", curl("POST", f"/logs/{w6_trimmed['id']}/review", sv2_tok, {"approve": True, "comment": "x"})[0]),
    ("SV review report", curl("POST", f"/reports/{sv2_reps[0]['id']}/review", sv2_tok, {"approve": True, "feedback": "x"})[0]),
    ("SV create meeting", curl("POST", "/meetings", sv2_tok, {"internshipId": intern2["id"], "scheduledAt": "2027-01-12T02:00:00Z", "locationOrLink": "Zoom", "agenda": "x"})[0]),
    ("DN approve", curl("POST", f"/internships/{intern2['id']}/approve", vng_tok, {"note": "x"})[0]),
    ("DN assign", curl("POST", f"/internships/{intern2['id']}/assign", vng_tok, {"lecturerId": gv1_u["id"]})[0]),
    ("DN review log", curl("POST", f"/logs/{w6_trimmed['id']}/review", vng_tok, {"approve": True, "comment": "x"})[0]),
    ("DN lagging", curl("GET", "/lagging-students", vng_tok)[0]),
    ("GV approve", curl("POST", f"/internships/{intern2['id']}/approve", gv1_tok, {"note": "x"})[0]),
    ("GV assign-company", curl("POST", f"/internships/{intern2['id']}/assign-company", gv1_tok, {"companyId": fpt_co["id"]})[0]),
    ("GV cancel", curl("POST", f"/internships/{intern2['id']}/cancel", gv1_tok, {"reason": "x"})[0]),
]

check(
    "TV4", "E2E-20", "Ma trận bảo mật Negative RBAC 15 kịch bản (SV / DN / GV -> 403)",
    len(neg_checks) == 15 and all(code == 403 for _, code in neg_checks),
    f"total={len(neg_checks)}, all403={all(code == 403 for _, code in neg_checks)}, codes={[c for _, c in neg_checks]}",
)

passed = sum(1 for r in results if r["ok"])
print(f"\nSUMMARY TV4 REAL SQL E2E: {passed}/{len(results)} PASS")
if passed != len(results):
    sys.exit(1)
