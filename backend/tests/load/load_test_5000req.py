#!/usr/bin/env python3
"""Kiểm thử tải 5.000 request thực tế (chi tiết theo từng endpoint TV1/TV2/TV4/TV5).

Cách chạy:
  BASE=http://127.0.0.1:5055/api TOTAL=5000 CCU=100 REPORT_JSON=/tmp/load_before.json python3 backend/tests/load/load_test_5000req.py
"""
import collections
import concurrent.futures
import json
import os
import random
import statistics
import sys
import time
import urllib.error
import urllib.request

BASE = os.environ.get("BASE", "http://127.0.0.1:5055/api").rstrip("/")
TOTAL = int(os.environ.get("TOTAL", "5000"))
CCU = int(os.environ.get("CCU", "100"))
REPORT_JSON = os.environ.get("REPORT_JSON", "").strip()
P95_BUDGET_MS = float(os.environ.get("P95_BUDGET_MS", "500"))


def http_req(method, path, token=None, payload=None, timeout=15.0):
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
    with urllib.request.urlopen(req, timeout=15.0) as resp:
        return json.loads(resp.read().decode("utf-8"))["accessToken"]


def pct(sorted_vals, p):
    if not sorted_vals:
        return 0.0
    idx = min(len(sorted_vals) - 1, max(0, int(round((p / 100.0) * (len(sorted_vals) - 1)))))
    return sorted_vals[idx]


def summarize(vals):
    s = sorted(vals)
    return {
        "avg": round(statistics.mean(s), 2) if s else 0.0,
        "p50": round(pct(s, 50), 2),
        "p95": round(pct(s, 95), 2),
        "p99": round(pct(s, 99), 2),
        "max": round(s[-1], 2) if s else 0.0,
    }


def main():
    tokens = {
        "student": login("sv001@student.dthu.edu.vn", "Sv@12345"),
        "lecturer": login("luong.thai.ngoc@dthu.edu.vn", "Gv@12345"),
        "admin": login("admin@dthu.edu.vn", "Admin@123"),
    }

    # Phân bổ lưu lượng thực tế bám sát kịch bản cao điểm (TV1, TV2, TV4, TV5)
    weighted_endpoints = [
        ("public_portal", "/public/portal", None, 12),
        ("public_periods", "/public/periods", None, 10),
        ("public_jobs", "/job-posts?page=1&pageSize=20", None, 13),
        ("student_dashboard", "/dashboard/student", tokens["student"], 15),
        ("student_notifications", "/notifications?unreadOnly=false&take=20", tokens["student"], 15),
        ("lecturer_dashboard", "/dashboard/lecturer", tokens["lecturer"], 10),
        ("rubric_template", "/evaluations/template/LecturerReport", tokens["lecturer"], 8),
        ("admin_stats", "/admin/stats", tokens["admin"], 10),
        ("kb_stats", "/admin/kb/stats", tokens["admin"], 7),
    ]
    pool_choices = []
    for name, path, tok, weight in weighted_endpoints:
        pool_choices.extend([(name, path, tok)] * weight)

    rng = random.Random(42)
    jobs = [rng.choice(pool_choices) for _ in range(TOTAL)]

    # Warmup 1 lượt mỗi endpoint để bỏ chi phí JIT/cold-start
    for name, path, tok, _ in weighted_endpoints:
        http_req("GET", path, tok)

    t0 = time.perf_counter()
    results = []
    with concurrent.futures.ThreadPoolExecutor(max_workers=CCU) as pool:
        futs = [pool.submit(http_req, "GET", path, tok) for _, path, tok in jobs]
        for (name, _, _), fut in zip(jobs, futs):
            code, ms = fut.result()
            results.append((name, code, ms))
    elapsed = max(0.001, time.perf_counter() - t0)

    by_ep = collections.defaultdict(list)
    by_ep_ok = collections.Counter()
    by_ep_err = collections.Counter()
    all_ms = []
    total_ok = 0
    total_5xx = 0
    for name, code, ms in results:
        all_ms.append(ms)
        by_ep[name].append(ms)
        if code == 200:
            total_ok += 1
            by_ep_ok[name] += 1
        else:
            by_ep_err[name] += 1
            if code == 0 or code >= 500:
                total_5xx += 1

    ep_report = {}
    for name in sorted(by_ep.keys()):
        ep_report[name] = {
            "count": len(by_ep[name]),
            "http200": by_ep_ok[name],
            "errors": by_ep_err[name],
            "latencyMs": summarize(by_ep[name]),
        }

    overall = summarize(all_ms)
    report = {
        "base": BASE,
        "totalRequests": TOTAL,
        "ccu": CCU,
        "durationSeconds": round(elapsed, 2),
        "rps": round(TOTAL / elapsed, 1),
        "http200": total_ok,
        "errorsNon200": TOTAL - total_ok,
        "errors5xxOrTimeout": total_5xx,
        "errorRatePercent": round((TOTAL - total_ok) * 100.0 / max(1, TOTAL), 2),
        "latencyMs": overall,
        "slaPass": total_5xx == 0 and overall["p95"] <= P95_BUDGET_MS,
        "endpoints": ep_report,
    }
    if REPORT_JSON:
        with open(REPORT_JSON, "w", encoding="utf-8") as f:
            json.dump(report, f, ensure_ascii=False, indent=2)
    print(json.dumps(report, ensure_ascii=False, indent=2))
    sys.exit(0 if report["slaPass"] else 1)


if __name__ == "__main__":
    main()
