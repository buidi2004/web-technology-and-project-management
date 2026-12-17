#!/usr/bin/env python3
"""Kiểm thử tải 500 CCU thuần Python (không phụ thuộc k6/pip) — Thành viên 5 (QA Hệ thống).

Mô phỏng 500 người dùng đồng thời (Concurrent Users) cho kịch bản cao điểm
mở đợt đăng ký & công bố điểm, đo P50 / P95 / P99, RPS và tỷ lệ lỗi HTTP.

Cách chạy:
  BASE=http://127.0.0.1:5000/api CCU=500 REQUESTS_PER_USER=4 python3 backend/tests/load/load_test_500ccu.py
"""
import concurrent.futures
import json
import os
import random
import statistics
import sys
import time
import urllib.error
import urllib.request

BASE = os.environ.get("BASE", "http://127.0.0.1:5000/api").rstrip("/")
CCU = int(os.environ.get("CCU", "500"))
REQUESTS_PER_USER = int(os.environ.get("REQUESTS_PER_USER", "4"))
P95_BUDGET_MS = float(os.environ.get("P95_BUDGET_MS", "500"))


def http_req(method, path, token=None, payload=None, timeout=10.0):
    url = BASE + path
    headers = {}
    data = None
    if token:
        headers["Authorization"] = f"Bearer {token}"
    if payload is not None:
        headers["Content-Type"] = "application/json"
        data = json.dumps(payload).encode("utf-8")
    req = urllib.request.Request(url, data=data, headers=headers, method=method)
    t0 = time.perf_counter()
    try:
        with urllib.request.urlopen(req, timeout=timeout) as resp:
            resp.read()
            return resp.status, (time.perf_counter() - t0) * 1000.0
    except urllib.error.HTTPError as err:
        err.read()
        return err.code, (time.perf_counter() - t0) * 1000.0
    except Exception:
        return 0, (time.perf_counter() - t0) * 1000.0


def login(identifier, password):
    url = BASE + "/auth/login"
    data = json.dumps({"identifier": identifier, "password": password}).encode("utf-8")
    req = urllib.request.Request(url, data=data, headers={"Content-Type": "application/json"}, method="POST")
    with urllib.request.urlopen(req, timeout=10.0) as resp:
        return json.loads(resp.read().decode("utf-8"))["accessToken"]


def percentile(sorted_vals, pct):
    if not sorted_vals:
        return 0.0
    idx = min(len(sorted_vals) - 1, max(0, int(round((pct / 100.0) * (len(sorted_vals) - 1)))))
    return sorted_vals[idx]


def main():
    print(f"Đang chuẩn bị phiên đăng nhập mẫu tại {BASE} (CCU={CCU}, req/user={REQUESTS_PER_USER})...")
    tokens = {
        "student": login("sv001@student.dthu.edu.vn", "Sv@12345"),
        "lecturer": login("luong.thai.ngoc@dthu.edu.vn", "Gv@12345"),
        "admin": login("admin@dthu.edu.vn", "Admin@123"),
    }

    endpoints = [
        ("student_dashboard", "/dashboard/student", tokens["student"]),
        ("student_notifications", "/notifications?unreadOnly=false&take=20", tokens["student"]),
        ("public_portal", "/public/portal", None),
        ("public_jobs", "/job-posts?page=1&pageSize=20", None),
        ("lecturer_dashboard", "/dashboard/lecturer", tokens["lecturer"]),
        ("rubric_template", "/evaluations/template/LecturerReport", tokens["lecturer"]),
        ("admin_stats", "/admin/stats", tokens["admin"]),
    ]

    def worker(worker_id):
        rng = random.Random(worker_id)
        samples = []
        for _ in range(REQUESTS_PER_USER):
            name, path, tok = rng.choice(endpoints)
            code, ms = http_req("GET", path, tok)
            samples.append((name, code, ms))
        return samples

    t_start = time.perf_counter()
    all_samples = []
    with concurrent.futures.ThreadPoolExecutor(max_workers=CCU) as pool:
        futures = [pool.submit(worker, i) for i in range(CCU)]
        for fut in concurrent.futures.as_completed(futures):
            all_samples.extend(fut.result())
    elapsed_s = max(0.001, time.perf_counter() - t_start)

    latencies = sorted(ms for _, _, ms in all_samples)
    total = len(all_samples)
    ok_200 = sum(1 for _, code, _ in all_samples if code == 200)
    err_5xx = sum(1 for _, code, _ in all_samples if code == 0 or code >= 500)
    p50 = percentile(latencies, 50)
    p95 = percentile(latencies, 95)
    p99 = percentile(latencies, 99)
    avg = statistics.mean(latencies) if latencies else 0.0
    rps = total / elapsed_s

    report = {
        "base": BASE,
        "ccu": CCU,
        "totalRequests": total,
        "durationSeconds": round(elapsed_s, 2),
        "rps": round(rps, 1),
        "http200": ok_200,
        "errors5xxOrTimeout": err_5xx,
        "errorRatePercent": round((total - ok_200) * 100.0 / max(1, total), 2),
        "latencyMs": {
            "avg": round(avg, 2),
            "p50": round(p50, 2),
            "p95": round(p95, 2),
            "p99": round(p99, 2),
        },
        "slaPass": err_5xx == 0 and p95 <= P95_BUDGET_MS,
    }
    print(json.dumps(report, ensure_ascii=False, indent=2))
    sys.exit(0 if report["slaPass"] else 1)


if __name__ == "__main__":
    main()
