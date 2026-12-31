#!/usr/bin/env python3
"""
E2E Acceptance Suite — Nhóm P1 OCR & Vision (P1.1, P1.2, P1.3A)
Chạy chống:
  - Live ASP.NET Core Minimal API (.NET 10)
  - Real SQL Server 2022 (schema tự tạo bảng document_extraction_jobs & cột kb_documents)
  - Real Qdrant Vector DB
  - Real HTTP Contract Server mô phỏng Modal.com GPU L4 (kiểm tra Modal-Key/Modal-Secret,
    zeroRetention=true, JSON schema, retry khi 500, graceful degradation khi sập).

Không ghi nội dung cá nhân nhạy cảm ra stdout.
"""

from __future__ import annotations

import base64
import json
import os
import sys
import threading
import time
import urllib.error
import urllib.parse
import urllib.request
import uuid
from dataclasses import dataclass, field
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from typing import Any

API_BASE = os.environ.get("API_BASE", "http://127.0.0.1:5000/api").rstrip("/")
MODAL_MOCK_PORT = int(os.environ.get("MODAL_MOCK_PORT", "18099"))
MODAL_KEY = os.environ.get("MODAL_KEY", "test-proxy-key")
MODAL_SECRET = os.environ.get("MODAL_SECRET", "test-proxy-secret")
EXPECT_MODAL = os.environ.get("EXPECT_MODAL", "1") == "1"


def make_valid_pdf_with_text(lines: list[str]) -> bytes:
    """Tạo tệp PDF 1.4 hợp lệ có lớp text thật (đọc được bởi PdfPig)."""
    stream_lines = ["BT", "/F1 11 Tf", "50 760 Td", "16 TL"]
    for i, line in enumerate(lines):
        escaped = line.replace("\\", "\\\\").replace("(", "\\(").replace(")", "\\)")
        if i == 0:
            stream_lines.append(f"({escaped}) Tj")
        else:
            stream_lines.append(f"T* ({escaped}) Tj")
    stream_lines.append("ET")
    stream_bytes = "\n".join(stream_lines).encode("latin-1", errors="replace")

    objects = [
        b"1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n",
        b"2 0 obj\n<< /Type /Pages /Kids [3 0 R] /Count 1 >>\nendobj\n",
        b"3 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Contents 4 0 R /Resources << /Font << /F1 5 0 R >> >> >>\nendobj\n",
        f"4 0 obj\n<< /Length {len(stream_bytes)} >>\nstream\n".encode("ascii") + stream_bytes + b"\nendstream\nendobj\n",
        b"5 0 obj\n<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>\nendobj\n",
    ]

    buf = bytearray(b"%PDF-1.4\n")
    offsets = [0]
    for obj in objects:
        offsets.append(len(buf))
        buf.extend(obj)
    xref_pos = len(buf)
    buf.extend(f"xref\n0 {len(objects) + 1}\n".encode("ascii"))
    buf.extend(b"0000000000 65535 f \n")
    for off in offsets[1:]:
        buf.extend(f"{off:010d} 00000 n \n".encode("ascii"))
    buf.extend(
        f"trailer\n<< /Size {len(objects) + 1} /Root 1 0 R >>\nstartxref\n{xref_pos}\n%%EOF\n".encode("ascii")
    )
    return bytes(buf)


def make_hybrid_pdf(digital_lines: list[str]) -> bytes:
    """PDF 2 trang: Trang 1 có text digital đầy đủ, Trang 2 trống/scan (thiếu text → phải OCR)."""
    s1_lines = ["BT", "/F1 11 Tf", "50 760 Td", "16 TL"]
    for i, line in enumerate(digital_lines):
        escaped = line.replace("\\", "\\\\").replace("(", "\\(").replace(")", "\\)")
        s1_lines.append(f"({escaped}) Tj" if i == 0 else f"T* ({escaped}) Tj")
    s1_lines.append("ET")
    s1 = "\n".join(s1_lines).encode("latin-1", errors="replace")
    s2 = b""  # Trang scan không có lớp text

    objects = [
        b"1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n",
        b"2 0 obj\n<< /Type /Pages /Kids [3 0 R 6 0 R] /Count 2 >>\nendobj\n",
        b"3 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Contents 4 0 R /Resources << /Font << /F1 5 0 R >> >> >>\nendobj\n",
        f"4 0 obj\n<< /Length {len(s1)} >>\nstream\n".encode("ascii") + s1 + b"\nendstream\nendobj\n",
        b"5 0 obj\n<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>\nendobj\n",
        b"6 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Contents 7 0 R >>\nendobj\n",
        f"7 0 obj\n<< /Length {len(s2)} >>\nstream\n".encode("ascii") + s2 + b"\nendstream\nendobj\n",
    ]

    buf = bytearray(b"%PDF-1.4\n")
    offsets = [0]
    for obj in objects:
        offsets.append(len(buf))
        buf.extend(obj)
    xref_pos = len(buf)
    buf.extend(f"xref\n0 {len(objects) + 1}\n".encode("ascii"))
    buf.extend(b"0000000000 65535 f \n")
    for off in offsets[1:]:
        buf.extend(f"{off:010d} 00000 n \n".encode("ascii"))
    buf.extend(
        f"trailer\n<< /Size {len(objects) + 1} /Root 1 0 R >>\nstartxref\n{xref_pos}\n%%EOF\n".encode("ascii")
    )
    return bytes(buf)


def http_json(method: str, path: str, body: dict | None = None, token: str | None = None) -> tuple[int, Any]:
    url = path if path.startswith("http") else f"{API_BASE}{path}"
    headers = {"Accept": "application/json"}
    data = None
    if body is not None:
        data = json.dumps(body).encode("utf-8")
        headers["Content-Type"] = "application/json"
    if token:
        headers["Authorization"] = f"Bearer {token}"
    req = urllib.request.Request(url, data=data, headers=headers, method=method)
    try:
        with urllib.request.urlopen(req, timeout=30) as resp:
            raw = resp.read().decode("utf-8")
            return resp.status, (json.loads(raw) if raw else None)
    except urllib.error.HTTPError as e:
        raw = e.read().decode("utf-8")
        try:
            return e.code, json.loads(raw) if raw else None
        except json.JSONDecodeError:
            return e.code, raw


def http_multipart(path: str, file_name: str, file_bytes: bytes, content_type: str, token: str | None = None, fields: dict[str, str] | None = None) -> tuple[int, Any]:
    boundary = "----DthuP1Boundary" + uuid.uuid4().hex
    parts: list[bytes] = []
    for k, v in (fields or {}).items():
        parts.append(f"--{boundary}\r\nContent-Disposition: form-data; name=\"{k}\"\r\n\r\n{v}\r\n".encode("utf-8"))
    parts.append(
        f"--{boundary}\r\nContent-Disposition: form-data; name=\"file\"; filename=\"{file_name}\"\r\nContent-Type: {content_type}\r\n\r\n".encode("utf-8")
        + file_bytes
        + b"\r\n"
    )
    parts.append(f"--{boundary}--\r\n".encode("utf-8"))
    body = b"".join(parts)

    url = path if path.startswith("http") else f"{API_BASE}{path}"
    headers = {"Content-Type": f"multipart/form-data; boundary={boundary}", "Accept": "application/json"}
    if token:
        headers["Authorization"] = f"Bearer {token}"
    req = urllib.request.Request(url, data=body, headers=headers, method="POST")
    try:
        with urllib.request.urlopen(req, timeout=30) as resp:
            raw = resp.read().decode("utf-8")
            return resp.status, (json.loads(raw) if raw else None)
    except urllib.error.HTTPError as e:
        raw = e.read().decode("utf-8")
        try:
            return e.code, json.loads(raw) if raw else None
        except json.JSONDecodeError:
            return e.code, raw


@dataclass
class ModalServerState:
    calls: list[dict[str, Any]] = field(default_factory=list)
    fail_next_count: int = 0
    down: bool = False


def start_modal_contract_server(state: ModalServerState) -> ThreadingHTTPServer:
    class Handler(BaseHTTPRequestHandler):
        def log_message(self, format: str, *args: Any) -> None:
            return

        def do_POST(self) -> None:  # noqa: N802
            if state.down:
                self.send_response(503)
                self.end_headers()
                self.wfile.write(b"unavailable")
                return

            key = self.headers.get("Modal-Key")
            secret = self.headers.get("Modal-Secret")
            if key != MODAL_KEY or secret != MODAL_SECRET:
                self.send_response(401)
                self.end_headers()
                self.wfile.write(b"unauthorized")
                return

            if self.headers.get("Transfer-Encoding", "").lower() == "chunked":
                chunks: list[bytes] = []
                while True:
                    size_line = self.rfile.readline().strip()
                    chunk_len = int(size_line, 16)
                    if chunk_len == 0:
                        self.rfile.readline()
                        break
                    chunks.append(self.rfile.read(chunk_len))
                    self.rfile.readline()
                raw_body = b"".join(chunks)
            else:
                length = int(self.headers.get("Content-Length", "0"))
                raw_body = self.rfile.read(length)
            payload = json.loads(raw_body.decode("utf-8"))
            state.calls.append(
                {
                    "taskType": payload.get("taskType"),
                    "fileName": payload.get("fileName"),
                    "zeroRetention": payload.get("zeroRetention"),
                    "targetPages": payload.get("targetPages"),
                    "hasDigitalText": bool(payload.get("existingDigitalText")),
                    "sizeBytes": len(base64.b64decode(payload.get("fileBase64", ""))),
                }
            )

            if state.fail_next_count > 0:
                state.fail_next_count -= 1
                self.send_response(500)
                self.end_headers()
                self.wfile.write(b"simulated gpu oom")
                return

            task = payload.get("taskType")
            file_name = str(payload.get("fileName", ""))
            if task == "AcceptanceLetter":
                if "mismatch" in file_name:
                    resp = {
                        "rawText": "Cong ty TNHH ABC MST 087204001234 MSSV 0023999999 123 Le Loi Quan 1 TPHCM",
                        "structured": {
                            "companyName": "Công ty TNHH ABC",
                            "companyTaxCode": "087204001234",
                            "workAddress": "123 Lê Lợi, Quận 1, TP.HCM",
                            "positionTitle": "Backend Intern",
                            "mentorName": "Trần Văn A",
                            "mentorEmail": "mentor@abc.vn",
                            "mentorPhone": "+84 901 234 567",
                            "startDate": "15/02/2027",
                            "endDate": "15/04/2027",
                            "studentCode": "0023999999",
                            "studentName": "Nguyễn Khác",
                        },
                        "modelVersion": "qwen3.5-4b-bf16",
                        "latencyMs": 1420,
                        "pageCount": 1,
                        "ocrPageCount": 1,
                        "warnings": [],
                    }
                else:
                    resp = {
                        "rawText": "Giay tiep nhan thuc tap FPT Software MST 0101234567 Cao Lanh Dong Thap mentor@fpt-demo.vn 0901234567 sv001",
                        "structured": {
                            "companyName": "FPT Software",
                            "companyTaxCode": "0101234567",
                            "workAddress": "Phường 1, Cao Lãnh, Đồng Tháp",
                            "positionTitle": "Thực tập sinh .NET",
                            "mentorName": "Nguyễn Văn Mentor",
                            "mentorEmail": "mentor@fpt-demo.vn",
                            "mentorPhone": "0901234567",
                            "startDate": "2027-02-01",
                            "endDate": "2027-04-30",
                            "studentCode": "sv001",
                            "studentName": None,
                        },
                        "modelVersion": "qwen3.5-4b-bf16",
                        "latencyMs": 1180,
                        "pageCount": 1,
                        "ocrPageCount": 0,
                        "warnings": [],
                    }
            elif task == "BusinessLicense":
                resp = {
                    "rawText": "Giay chung nhan DKKD Cong ty Co phan Cong nghe E2E P1 MST 0399887766 Phuong 1 Cao Lanh Dong Thap Le Thi Dai Dien",
                    "structured": {
                        "taxCode": "0399887766",
                        "name": "Công ty Cổ phần Công nghệ E2E P1",
                        "address": "Phường 1, Cao Lãnh, Đồng Tháp",
                        "representativeName": "Lê Thị Đại Diện",
                        "issueDate": "2024-05-10",
                        "businessType": "Cổ phần",
                    },
                    "modelVersion": "qwen3.5-4b-bf16",
                    "latencyMs": 1650,
                    "pageCount": 1,
                    "ocrPageCount": 1,
                    "warnings": [],
                }
            else:
                resp = {
                    "rawText": "# Thông báo Quy chế OCR P1.3A\nTừ khóa kiểm thử độc nhất: DTHU-OCR-HYBRID-2027.\nSinh viên thực tập phải nộp giấy tiếp nhận có đóng dấu trước ngày khai mạc đợt.",
                    "structured": {"mode": "Hybrid", "ocrPages": len(payload.get("targetPages") or [1])},
                    "modelVersion": "qwen3.5-4b-bf16",
                    "latencyMs": 2100,
                    "pageCount": 2,
                    "ocrPageCount": len(payload.get("targetPages") or [1]),
                    "warnings": [],
                }

            body = json.dumps(resp).encode("utf-8")
            self.send_response(200)
            self.send_header("Content-Type", "application/json")
            self.send_header("Content-Length", str(len(body)))
            self.end_headers()
            self.wfile.write(body)

    server = ThreadingHTTPServer(("0.0.0.0", MODAL_MOCK_PORT), Handler)
    threading.Thread(target=server.serve_forever, daemon=True).start()
    return server


def wait_for_job(job_id: str, token: str, timeout_s: float = 45.0) -> dict[str, Any]:
    deadline = time.time() + timeout_s
    last: dict[str, Any] = {}
    while time.time() < deadline:
        code, data = http_json("GET", f"/extractions/{job_id}", token=token)
        assert code == 200, f"GET /extractions/{job_id} -> {code}: {data}"
        last = data
        if data["status"] not in ("Pending", "Processing"):
            return data
        time.sleep(1.5)
    raise AssertionError(f"Job {job_id} timeout, last={last.get('status')}")


def run() -> int:
    state = ModalServerState()
    server = start_modal_contract_server(state)
    results: list[tuple[str, bool, str]] = []

    def check(name: str, fn: Any) -> None:
        t0 = time.perf_counter()
        try:
            detail = fn() or "OK"
            ms = int((time.perf_counter() - t0) * 1000)
            results.append((name, True, f"{detail} ({ms} ms)"))
            print(f"[PASS] {name}: {detail} ({ms} ms)")
        except Exception as exc:
            ms = int((time.perf_counter() - t0) * 1000)
            results.append((name, False, f"{exc} ({ms} ms)"))
            print(f"[FAIL] {name}: {exc} ({ms} ms)")

    ctx: dict[str, Any] = {}

    try:
        def t_health() -> str:
            code, data = http_json("GET", API_BASE.replace("/api", "") + "/health")
            assert code == 200 and data.get("status") == "ok", f"{code} {data}"
            return "API healthy"

        def t_login_all() -> str:
            for key, ident, pwd in [
                ("admin", "admin@dthu.edu.vn", "Admin@123"),
                ("sv1", "sv001", "Sv@12345"),
                ("sv3", "sv003", "Sv@12345"),
                ("gv1", "gv001", "Gv@12345"),
            ]:
                code, data = http_json("POST", "/auth/login", {"identifier": ident, "password": pwd})
                assert code == 200 and data.get("accessToken"), f"Login {key} -> {code}: {data}"
                ctx[key] = data["accessToken"]
            return "4 roles authenticated"

        def t_consent_required() -> str:
            pdf = make_valid_pdf_with_text([
                "GIAY TIEP NHAN THUC TAP SINH VIEN",
                "Cong ty: FPT Software - MST: 0101234567",
                "Dia chi: Phuong 1, Cao Lanh, Dong Thap",
                "Email mentor: mentor@fpt-demo.vn - SDT: 0901234567",
                "Thoi gian: 01/02/2027 den 30/04/2027",
                "Sinh vien thuc tap: sv001 - CNTT",
            ])
            code, up = http_multipart("/files?category=acceptance", "giay_tiep_nhan_real.pdf", pdf, "application/pdf", token=ctx["sv1"])
            assert code == 200, f"upload -> {code}: {up}"
            ctx["sv1_pdf_id"] = up["id"]
            ctx["sv1_pdf_sha"] = up["sha256"]

            code, err = http_json("POST", "/extractions", {"fileId": up["id"], "taskType": "AcceptanceLetter", "consentGranted": False}, token=ctx["sv1"])
            assert code == 400, f"Expected 400 without consent, got {code}: {err}"
            return "Rejected 400 when consentGranted=false"

        def t_p11_end_to_end_and_cache() -> str:
            code, job = http_json("POST", "/extractions", {"fileId": ctx["sv1_pdf_id"], "taskType": "AcceptanceLetter", "consentGranted": True}, token=ctx["sv1"])
            assert code == 200 and job["status"] == "Pending", f"create -> {code}: {job}"
            ctx["sv1_job_id"] = job["id"]

            done = wait_for_job(job["id"], ctx["sv1"])
            assert done["status"] in ("Succeeded", "NeedsReview"), f"status={done['status']} err={done.get('error')}"
            assert done["aiJson"], "missing aiJson"
            assert done["pageCount"] == 1

            # Cache hit test (same SHA-256 + task + model + prompt)
            code, cached = http_json("POST", "/extractions", {"fileId": ctx["sv1_pdf_id"], "taskType": "AcceptanceLetter", "consentGranted": True}, token=ctx["sv1"])
            assert code == 200 and cached["cacheHit"] is True and cached["latencyMs"] == 0, f"Expected cacheHit=True: {cached}"

            # Record FinalJson to measure Field Accuracy
            code, final = http_json("POST", f"/extractions/{job['id']}/final", {
                "finalFields": {
                    "companyTaxCode": "0101234567",
                    "companyName": "FPT Software",
                    "mentorEmail": "mentor@fpt-demo.vn",
                }
            }, token=ctx["sv1"])
            assert code == 200 and final["finalJson"], f"final -> {code}: {final}"
            return f"status={done['status']}, model={done['modelVersion']}, latency={done['latencyMs']}ms, cacheHit=True"

        def t_p11_mismatch_and_12digit_flags() -> str:
            pdf = make_valid_pdf_with_text([
                "GIAY TIEP NHAN - MISMATCH TEST",
                "Cong ty TNHH ABC - MST 087204001234",
                "Dia chi: 123 Le Loi, Quan 1, TP.HCM",
                "MSSV: 0023999999",
            ])
            code, up = http_multipart("/files?category=acceptance", "giay_mismatch_12digit.pdf", pdf, "application/pdf", token=ctx["sv1"])
            assert code == 200
            code, job = http_json("POST", "/extractions", {"fileId": up["id"], "taskType": "AcceptanceLetter", "consentGranted": True}, token=ctx["sv1"])
            assert code == 200
            done = wait_for_job(job["id"], ctx["sv1"])
            codes = {f["code"] for f in done["flags"]}
            assert done["status"] == "NeedsReview", f"Expected NeedsReview, got {done['status']}"
            assert "MST_12_UNSUPPORTED" in codes, f"Missing MST_12_UNSUPPORTED in {codes}"
            assert "OLD_ADMIN_ADDRESS" in codes, f"Missing OLD_ADMIN_ADDRESS in {codes}"
            return f"Flags={sorted(codes)}"

        def t_rbac_negative() -> str:
            # Cross-student IDOR
            c1, _ = http_json("GET", f"/extractions/{ctx['sv1_job_id']}", token=ctx["sv3"])
            assert c1 == 403, f"IDOR sv3 read sv1 job -> {c1}"
            # Student accessing Admin stats
            c2, _ = http_json("GET", "/extractions/stats", token=ctx["sv1"])
            assert c2 == 403, f"sv1 read stats -> {c2}"
            # Student triggering BusinessLicense OCR
            c3, _ = http_json("POST", "/extractions", {"fileId": ctx["sv1_pdf_id"], "taskType": "BusinessLicense", "consentGranted": True}, token=ctx["sv1"])
            assert c3 == 403, f"sv1 create BusinessLicense -> {c3}"
            # Lecturer triggering AcceptanceLetter OCR
            c4, _ = http_json("POST", "/extractions", {"fileId": ctx["sv1_pdf_id"], "taskType": "AcceptanceLetter", "consentGranted": True}, token=ctx["gv1"])
            assert c4 == 403, f"gv1 create AcceptanceLetter -> {c4}"
            # Anonymous accessing extraction
            c5, _ = http_json("GET", f"/extractions/{ctx['sv1_job_id']}")
            assert c5 == 401, f"anon read job -> {c5}"
            return "5/5 negative RBAC/IDOR checks passed (403/401)"

        def t_p12_company_registration_auto_ocr() -> str:
            uniq = uuid.uuid4().hex[:6]
            tax = "0399887766"
            pdf = make_valid_pdf_with_text([
                "GIAY CHUNG NHAN DANG KY DOANH NGHIEP",
                f"Ma so doanh nghiep: {tax}",
                "Ten cong ty: Cong ty Co phan Cong nghe E2E P1",
                "Dia chi: Phuong 1, Cao Lanh, Dong Thap",
                "Nguoi dai dien: Le Thi Dai Dien",
            ])
            # Anonymous upload (existing allowed category=company)
            code, up = http_multipart("/files?category=company", f"gpkd_{uniq}.pdf", pdf, "application/pdf")
            assert code == 200, f"anon company upload -> {code}: {up}"

            email = f"hr-e2e-{uniq}@p1ocr.vn"
            code, reg = http_json("POST", "/auth/register-company", {
                "taxCode": tax,
                "name": "Công ty Cổ phần Công nghệ E2E P1",
                "address": "Phường 1, Cao Lãnh, Đồng Tháp",
                "representativeName": "Lê Thị Đại Diện",
                "contactEmail": email,
                "contactPhone": "02773888123",
                "industry": "CNTT",
                "proofDocumentUrl": up["url"],
                "fullName": "HR E2E",
                "email": email,
                "password": "Password@123",
                "position": "HR",
            })
            assert code == 201 and reg.get("companyId"), f"register-company -> {code}: {reg}"
            cid = reg["companyId"]
            ctx["company_id"] = cid

            # Duplicate MST rejected immediately without waiting for OCR
            dup_code, _ = http_json("POST", "/auth/register-company", {
                "taxCode": tax, "name": "Dup", "address": "Addr", "representativeName": "Rep",
                "contactEmail": f"dup-{uniq}@p1ocr.vn", "proofDocumentUrl": up["url"],
                "fullName": "Dup", "email": f"dup-{uniq}@p1ocr.vn", "password": "Password@123",
            })
            assert dup_code == 409, f"Expected 409 duplicate MST, got {dup_code}"

            # Admin views auto-created job & comparison table
            deadline = time.time() + 45
            job = None
            while time.time() < deadline:
                c, j = http_json("GET", f"/extractions/entity/Company/{cid}", token=ctx["admin"])
                if c == 200 and j and j["status"] not in ("Pending", "Processing"):
                    job = j
                    break
                time.sleep(1.5)
            assert job is not None, "Auto-created BusinessLicense job not completed"
            assert len(job["comparison"]) >= 4, f"Expected 4 comparison rows, got {job['comparison']}"
            return f"Auto job {job['status']}, {len(job['comparison'])} comparison rows, dup MST=409"

        def t_p13a_hybrid_pdf_ocr_and_qdrant() -> str:
            marker = "DTHU-OCR-HYBRID-2027"
            hybrid = make_hybrid_pdf([
                "THONG BAO QUY CHE THUC TAP SO 99",
                "Day la trang so 1 dang van ban so (digital text) cua Khoa CNTT DTHU.",
                "Trang so 2 la ban scan hinh anh can OCR tren GPU L4 de doc toan van.",
            ])
            code, doc = http_multipart(
                "/admin/kb/documents/upload",
                f"quy_che_hybrid_{uuid.uuid4().hex[:5]}.pdf",
                hybrid,
                "application/pdf",
                token=ctx["admin"],
                fields={
                    "title": "Quy chế kiểm thử Hybrid OCR P1.3A",
                    "category": "Quy chế",
                    "visibilityRoles": "Student,Admin",
                    "summary": "Tài liệu test E2E hybrid PDF",
                },
            )
            assert code == 200 and doc.get("id"), f"kb upload -> {code}: {doc}"
            doc_id = doc["id"]
            ctx["kb_doc_id"] = doc_id

            # Trigger OCR (only page 2 lacks digital text)
            code, ocr_job = http_json("POST", f"/admin/kb/documents/{doc_id}/ocr", token=ctx["admin"])
            assert code == 200 and ocr_job["pageCount"] == 2 and ocr_job["ocrPageCount"] == 1, f"ocr_job={ocr_job}"

            done = wait_for_job(ocr_job["id"], ctx["admin"])
            assert done["status"] in ("Succeeded", "NeedsReview"), f"kb ocr status={done['status']}"
            assert marker in (done["rawText"] or ""), "OCR output missing expected marker"

            # Admin approves OCR text -> indexed to Qdrant
            code, approved = http_json(
                "POST",
                f"/admin/kb/documents/{doc_id}/approve-ocr",
                {"content": done["rawText"], "summary": "Đã duyệt OCR P1.3A"},
                token=ctx["admin"],
            )
            assert code == 200 and approved["ocrStatus"] == "Ready" and approved["chunkCount"] > 0, f"approved={approved}"

            # Verify searchable in Qdrant RAG as Student
            q = urllib.parse.urlencode({"q": marker, "role": "Student"})
            code, hits = http_json("GET", f"/admin/kb/search?{q}", token=ctx["admin"])
            assert code == 200 and any(h["documentId"] == doc_id for h in hits), f"Document not found in RAG search: {hits}"

            # Cleanup test doc from SQL & Qdrant
            http_json("DELETE", f"/admin/kb/documents/{doc_id}", token=ctx["admin"])
            return f"pageCount=2, ocrPageCount=1, chunks={approved['chunkCount']}, Qdrant search HIT"

        def t_modal_contract_and_retry() -> str:
            if not EXPECT_MODAL:
                return "SKIPPED (mock mode)"
            assert len(state.calls) >= 2, f"Expected Modal calls >= 2, got {len(state.calls)}"
            assert all(c["zeroRetention"] is True for c in state.calls), f"zeroRetention not True: {state.calls}"

            # Verify retry on transient 500
            state.fail_next_count = 1
            pdf = make_valid_pdf_with_text(["RETRY TEST PDF", "MST 0101234567", "Test retry after 500"])
            code, up = http_multipart("/files?category=acceptance", "retry_test.pdf", pdf, "application/pdf", token=ctx["sv1"])
            assert code == 200
            code, job = http_json("POST", "/extractions", {"fileId": up["id"], "taskType": "AcceptanceLetter", "consentGranted": True}, token=ctx["sv1"])
            assert code == 200
            done = wait_for_job(job["id"], ctx["sv1"], timeout_s=60)
            assert done["attemptCount"] >= 2 and done["status"] in ("Succeeded", "NeedsReview"), f"retry failed: {done}"
            return f"{len(state.calls)} Modal calls verified (Proxy Auth + zeroRetention=True), retry after 500 OK (attempts={done['attemptCount']})"

        def t_real_app_data_images() -> str:
            # Test 1 real JPG from repo logo (non-PII!)
            logo_path = os.path.join(os.getcwd(), "logo-dai-hoc-dong-thap-inkythuatso-01-21-10-06-06.jpg")
            if not os.path.exists(logo_path):
                return "SKIPPED (logo file missing)"
            with open(logo_path, "rb") as f:
                jpg = f.read()
            code, up = http_multipart("/files?category=acceptance", "real_jpg_sample.jpg", jpg, "image/jpeg", token=ctx["sv1"])
            assert code == 200
            code, job = http_json("POST", "/extractions", {"fileId": up["id"], "taskType": "AcceptanceLetter", "consentGranted": True}, token=ctx["sv1"])
            assert code == 200
            done = wait_for_job(job["id"], ctx["sv1"])
            assert done["status"] in ("Succeeded", "NeedsReview"), f"jpg status={done['status']}"
            return f"Real JPG ({len(jpg)//1024}KB) processed: {done['status']}"

        def t_stats_and_graceful_down() -> str:
            code, stats = http_json("GET", "/extractions/stats", token=ctx["admin"])
            assert code == 200 and stats["totalJobs"] >= 3, f"stats={stats}"
            assert stats["cacheHits"] >= 1, f"Expected cacheHits>=1: {stats}"
            assert len(stats["fieldAccuracies"]) >= 1, f"Expected fieldAccuracies: {stats}"

            # Simulate Modal down -> core API must remain healthy with 0 HTTP 500
            state.down = True
            c_health, _ = http_json("GET", API_BASE.replace("/api", "") + "/health")
            c_list, _ = http_json("GET", "/internships", token=ctx["admin"])
            c_chat, sess = http_json("POST", "/chat/sessions")
            assert c_health == 200 and c_list == 200 and c_chat == 200 and sess.get("id"), f"Core API degraded: {c_health}/{c_list}/{c_chat}"
            return (
                f"totalJobs={stats['totalJobs']}, cacheHits={stats['cacheHits']}, "
                f"provider={stats['activeProvider']}, avgLatency={stats['avgLatencyMs']}ms, "
                f"fieldAcc={stats['fieldAccuracies']}, core API healthy when Modal down"
            )

        check("1. API Health", t_health)
        check("2. Multi-role Login (Admin/SV/GV)", t_login_all)
        check("3. P1.1 Consent Enforcement (400)", t_consent_required)
        check("4. P1.1 Digital PDF -> Worker -> Cache Hit -> FinalJson", t_p11_end_to_end_and_cache)
        check("5. P1.1 Mismatch + MST 12-digit + Pre-2025 Address Flags", t_p11_mismatch_and_12digit_flags)
        check("6. Negative RBAC & IDOR (5 checks)", t_rbac_negative)
        check("7. P1.2 Company Register -> Auto OCR -> Dup MST 409", t_p12_company_registration_auto_ocr)
        check("8. P1.3A Hybrid PDF (2p/1 OCR) -> Approve -> Qdrant Search", t_p13a_hybrid_pdf_ocr_and_qdrant)
        check("9. Modal Contract (Auth + Zero-Retention + 500 Retry)", t_modal_contract_and_retry)
        check("10. Real JPG Upload -> OCR Pipeline", t_real_app_data_images)
        check("11. Stats FieldAccuracy & Core API Resilience when GPU Down", t_stats_and_graceful_down)
    finally:
        server.shutdown()

    passed = sum(1 for _, ok, _ in results if ok)
    total = len(results)
    print(f"\n=== SUMMARY: {passed}/{total} PASSED ===")
    return 0 if passed == total else 1


if __name__ == "__main__":
    sys.exit(run())
