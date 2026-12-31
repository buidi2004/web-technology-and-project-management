"""
Script đo kiểm Tuần 1 (CER tiếng Việt & Field Accuracy) trên tập mẫu đã ẩn danh.
Không gửi dữ liệu chưa ẩn danh. Không ghi payload nhạy cảm ra log.

Ví dụ cấu trúc thư mục mẫu:
  samples/
    sample_01.jpg
    sample_01.json   # {"companyName": "...", "companyTaxCode": "...", "rawText": "..."}
"""

from __future__ import annotations

import json
from pathlib import Path
from typing import Iterable


def levenshtein_distance(a: str, b: str) -> int:
    if a == b:
        return 0
    if not a:
        return len(b)
    if not b:
        return len(a)
    prev = list(range(len(b) + 1))
    for i, ca in enumerate(a, start=1):
        curr = [i]
        for j, cb in enumerate(b, start=1):
            cost = 0 if ca == cb else 1
            curr.append(min(prev[j] + 1, curr[j - 1] + 1, prev[j - 1] + cost))
        prev = curr
    return prev[-1]


def compute_cer(reference: str, hypothesis: str) -> float:
    ref = " ".join((reference or "").split())
    hyp = " ".join((hypothesis or "").split())
    if not ref:
        return 0.0 if not hyp else 1.0
    return round(levenshtein_distance(ref, hyp) / len(ref), 4)


def compute_field_accuracy(records: Iterable[tuple[dict[str, str | None], dict[str, str | None]]]) -> dict[str, float]:
    totals: dict[str, int] = {}
    matched: dict[str, int] = {}
    for expected, predicted in records:
        for key, exp_val in expected.items():
            if not exp_val:
                continue
            totals[key] = totals.get(key, 0) + 1
            pred_val = predicted.get(key)
            ok = (pred_val or "").strip().lower() == exp_val.strip().lower()
            matched[key] = matched.get(key, 0) + (1 if ok else 0)
    return {k: round(matched[k] * 100.0 / totals[k], 1) for k in sorted(totals)}


def load_ground_truth(sample_dir: Path) -> list[tuple[Path, dict]]:
    pairs: list[tuple[Path, dict]] = []
    for gt_path in sorted(sample_dir.glob("*.json")):
        for ext in (".jpg", ".jpeg", ".png", ".pdf"):
            candidate = gt_path.with_suffix(ext)
            if candidate.exists():
                pairs.append((candidate, json.loads(gt_path.read_text(encoding="utf-8"))))
                break
    return pairs
