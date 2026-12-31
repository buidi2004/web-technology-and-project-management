"""Kiểm thử logic thuần cho Modal worker & benchmark helper (không cần GPU/Modal)."""

import base64
import unittest

from benchmark_models import compute_cer, compute_field_accuracy
from modal_worker import (
    ACCEPTANCE_FIELDS,
    BUSINESS_LICENSE_FIELDS,
    chunk_pages,
    extract_json_object,
    normalize_tax_code_enterprise,
    select_pdf_pages,
    validate_request_payload,
)


class ModalWorkerLogicTests(unittest.TestCase):
    def test_extract_json_strips_fences_and_filters_unknown_keys(self):
        raw = '```json\n{"companyName":"FPT Software","companyTaxCode":"0101234567","extra":"drop"}\n```'
        parsed = extract_json_object(raw, ACCEPTANCE_FIELDS)
        self.assertEqual(parsed["companyName"], "FPT Software")
        self.assertEqual(parsed["companyTaxCode"], "0101234567")
        self.assertNotIn("extra", parsed)
        self.assertIsNone(parsed["mentorEmail"])

    def test_extract_json_handles_malformed_text(self):
        parsed = extract_json_object("Không có JSON ở đây", BUSINESS_LICENSE_FIELDS)
        self.assertTrue(all(v is None for v in parsed.values()))

    def test_tax_code_enterprise_locks_10_and_13_digits(self):
        self.assertEqual(normalize_tax_code_enterprise("0312-345-678"), "0312345678")
        self.assertEqual(normalize_tax_code_enterprise("0312345678-001"), "0312345678001")
        self.assertIsNone(normalize_tax_code_enterprise("087204001234"))  # 12 số bị khóa
        self.assertIsNone(normalize_tax_code_enterprise("12345"))

    def test_select_pdf_pages_and_chunking(self):
        self.assertEqual(select_pdf_pages(50, [2, 5, 31, 2, 0]), [2, 5])
        self.assertEqual(chunk_pages(list(range(1, 18)), 8), [list(range(1, 9)), list(range(9, 17)), [17]])

    def test_validate_request_payload(self):
        b64 = base64.b64encode(b"%PDF-1.7 test").decode("ascii")
        task, name, data, pages, existing = validate_request_payload(
            {"taskType": "AcceptanceLetter", "fileName": "giay.pdf", "fileBase64": b64, "targetPages": [1]}
        )
        self.assertEqual(task, "AcceptanceLetter")
        self.assertEqual(name, "giay.pdf")
        self.assertTrue(data.startswith(b"%PDF-"))
        self.assertEqual(pages, [1])
        self.assertIsNone(existing)

        with self.assertRaises(ValueError):
            validate_request_payload({"taskType": "Invalid", "fileBase64": b64})

    def test_benchmark_metrics(self):
        self.assertEqual(compute_cer("Thực tập", "Thực tập"), 0.0)
        self.assertGreater(compute_cer("Thực tập", "Thuc tap"), 0.0)
        acc = compute_field_accuracy(
            [
                ({"taxCode": "0312345678", "name": "ABC"}, {"taxCode": "0312345678", "name": "XYZ"}),
                ({"taxCode": "0101234567", "name": "DEF"}, {"taxCode": "0101234567", "name": "DEF"}),
            ]
        )
        self.assertEqual(acc, {"name": 50.0, "taxCode": 100.0})


if __name__ == "__main__":
    unittest.main()
