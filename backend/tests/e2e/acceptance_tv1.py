#!/usr/bin/env python3
"""Nghiệm thu E2E §15.9 (Blockchain) và §16.4 (RAG Chatbot) trên môi trường demo:
API thật + SQL Server + smart contract InternshipRegistry trên chuỗi EVM (Hardhat node / Amoy)."""
import json, os, subprocess, sys, tempfile, uuid, datetime

BASE = os.environ.get("BASE", "http://127.0.0.1:5099/api")
RPC = os.environ.get("RPC", "http://127.0.0.1:8545")
DB = os.environ.get("DEMO_DB", "Internship_Demo_TV1")
CONTRACTS = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "contracts")
CONTRACTS = os.environ.get("CONTRACTS_DIR", CONTRACTS)
results = []


def curl(method, path, token=None, json_body=None, form=None, raw=False):
    cmd = ["curl", "-s", "-X", method, BASE + path, "-w", "\n%{http_code}"]
    if token:
        cmd += ["-H", f"Authorization: Bearer {token}"]
    if json_body is not None:
        cmd += ["-H", "Content-Type: application/json", "-d", json.dumps(json_body)]
    for k, v in (form or {}).items():
        cmd += ["-F", f"{k}={v}"]
    out = subprocess.run(cmd, capture_output=True).stdout
    body, _, code = out.rpartition(b"\n")
    code = int(code or 0)
    if raw:
        return code, body
    try:
        return code, json.loads(body or b"null")
    except json.JSONDecodeError:
        return code, body.decode(errors="replace")


def sql(q):
    return subprocess.run(["docker", "exec", "internship-sqlserver", "/opt/mssql-tools18/bin/sqlcmd", "-S", "localhost", "-U", "sa",
                           "-P", "Internship@12345", "-C", "-d", DB, "-h", "-1", "-W", "-Q", "SET NOCOUNT ON; " + q],
                          capture_output=True, text=True, check=True).stdout.strip()


def rpc(method, params):
    out = subprocess.run(["curl", "-s", RPC, "-H", "Content-Type: application/json", "-d",
                          json.dumps({"jsonrpc": "2.0", "id": 1, "method": method, "params": params})], capture_output=True).stdout
    return json.loads(out)


def check(group, case, given, when, expected, ok, evidence):
    results.append(dict(group=group, case=case, given=given, when=when, expected=expected, ok=bool(ok), evidence=evidence))
    print(f"[{'PASS' if ok else 'FAIL'}] {group} {case}: {evidence}")


def login(user, pw):
    code, d = curl("POST", "/auth/login", json_body={"identifier": user, "password": pw})
    assert code == 200, (user, code, d)
    return d["accessToken"]


admin = login("admin", "Admin@123")
student = login("sv001", "Sv@12345")

# ---------------- §15.9 Blockchain ----------------
# Chuẩn bị: 1 hồ sơ TTTN Đạt, điểm đã công bố + khóa (BR-17) cho sv001.
sid = sql("SELECT u.Id FROM Users u WHERE u.Username='sv001'")
pid = sql("SELECT TOP 1 Id FROM Periods WHERE Type='Tttn'")
iid = str(uuid.uuid4()).upper()
now = datetime.datetime.utcnow().strftime("%Y-%m-%d %H:%M:%S")
sql(f"""INSERT INTO Internships (Id, PeriodId, StudentId, Source, Status, CompanyName, WorkAddress, PositionTitle, MentorName, MentorEmail,
       StartDate, EndDate, IsScorePublished, IsScoreLocked, FinalScore, CreatedAt)
       VALUES ('{iid}', '{pid}', '{sid}', 'SelfFound', 'Passed', N'FPT Software Cần Thơ', N'Cần Thơ', N'Backend Intern', N'Mentor A', 'mentor@fpt.vn',
       DATEADD(day,-90,'{now}'), DATEADD(day,-5,'{now}'), 1, 1, 8.5, '{now}')""")

_, chain_id_hex = None, rpc("eth_chainId", [])["result"]
_, issuers = curl("GET", "/certificates/issuers", admin)
signer = os.environ.get("SIGNER", "0xf39Fd6e51aad88F6F4ce6aB8827279cffFb92266")
if not any(i["walletAddress"].lower() == signer.lower() and i["isActive"] for i in issuers):
    code, d = curl("POST", "/certificates/issuers", admin, {"walletAddress": signer, "label": "Ví ký backend (demo)"})
    assert code == 200, (code, d)

code, cert = curl("POST", f"/certificates/issue/{iid}", admin)
assert code == 200, (code, cert)
queued = cert["status"]
code, q = curl("POST", "/certificates/process-queue", admin)
_, certs = curl("GET", "/certificates", admin)
cert = next(c for c in certs if c["id"] == cert["id"])
receipt = rpc("eth_getTransactionReceipt", [cert["txHash"]])["result"] if cert.get("txHash") else None
code, original = curl("GET", f"/certificates/{cert['id']}/download", admin, raw=True)
tmp = tempfile.mkdtemp()
orig_path = os.path.join(tmp, "certificate.json"); open(orig_path, "wb").write(original)
code, v = curl("POST", "/public/verify-file", form={"recordId": cert["recordId"], "file": "@" + orig_path})
check("§15.9", "BC-01", "Chứng nhận đã xác nhận", "Tải đúng file gốc", "Hiển thị \"Hợp lệ\"",
      queued == "Queued" and cert["status"] == "Confirmed" and receipt and receipt["status"] == "0x1" and v.get("outcome") == "Valid",
      f"Queued → {cert['status']}, tx {cert.get('txHash','')[:18]}… (block {int(receipt['blockNumber'],16) if receipt else '-'}, chainId {int(chain_id_hex,16)}), xác minh: {v.get('outcome')} – {v.get('message')}")

tampered = bytearray(original)
pos = tampered.find(b'"finalScore":8.5')
tampered[pos + len(b'"finalScore":')] = ord("9") if pos >= 0 else tampered[-2]
tam_path = os.path.join(tmp, "certificate-tampered.json"); open(tam_path, "wb").write(bytes(tampered))
code, v2 = curl("POST", "/public/verify-file", form={"recordId": cert["recordId"], "file": "@" + tam_path})
check("§15.9", "BC-02", "File bị sửa một ký tự", "Xác minh", "Hiển thị \"Không khớp\"",
      v2.get("outcome") == "Mismatch" and v2.get("studentName") is None,
      f"Sửa finalScore 8.5→9.5 (1 ký tự): {v2.get('outcome')} – {v2.get('message')}; không lộ tên SV")

node = subprocess.run(["node", "-e", f"""
const {{ ethers }} = require('ethers');
(async () => {{
  const p = new ethers.JsonRpcProvider('{RPC}');
  const outsider = ethers.Wallet.createRandom().address;
  const abi = ['error AccessControlUnauthorizedAccount(address account, bytes32 neededRole)', 'function issue(bytes32,bytes32)', 'function hasRole(bytes32,address) view returns (bool)', 'function ISSUER_ROLE() view returns (bytes32)'];
  const c = new ethers.Contract('{cert['contractAddress']}', abi, p);
  const role = await c.ISSUER_ROLE();
  const has = await c.hasRole(role, outsider);
  try {{ await c.issue.staticCall(ethers.hexlify(ethers.randomBytes(32)), ethers.hexlify(ethers.randomBytes(32)), {{ from: outsider }}); console.log(JSON.stringify({{has, rejected:false, addr: outsider}})); }}
  catch (e) {{ console.log(JSON.stringify({{has, rejected:true, addr: outsider, reason: (e.revert?.name || e.shortMessage || e.message).slice(0,160)}})); }}
}})();"""], cwd=CONTRACTS, capture_output=True, text=True)
try:
    r = json.loads(node.stdout.strip().splitlines()[-1])
except Exception:
    r = {"rejected": False, "reason": node.stderr[-300:]}
check("§15.9", "BC-03", "Ví không có quyền phát hành", "Gọi `issue`", "Giao dịch bị từ chối",
      r.get("rejected") and r.get("has") is False,
      f"Ví {r.get('addr','?')[:10]}… (ISSUER_ROLE={r.get('has')}): {r.get('reason')}")

code, fresh = curl("POST", f"/certificates/{cert['id']}/revoke", admin, {"reason": "Phúc khảo, sửa điểm", "reissue": True})
code, v3 = curl("POST", "/public/verify-file", form={"recordId": cert["recordId"], "file": "@" + orig_path})
curl("POST", "/certificates/process-queue", admin)
_, certs = curl("GET", "/certificates", admin)
new = next(c for c in certs if c["id"] == fresh["id"])
old = next(c for c in certs if c["id"] == cert["id"])
check("§15.9", "BC-04", "Chứng nhận đã thu hồi", "Xác minh", "Hiển thị \"Đã thu hồi\"",
      v3.get("outcome") == "Revoked" and old["replacedById"] == new["id"] and new["status"] == "Confirmed",
      f"Bản cũ: {v3.get('outcome')} – {v3.get('message')}; bản thay thế {new['recordId'][:10]}… {new['status']} (replaced_by liên kết)")

# ---------------- Bổ sung: QR tra cứu, BR-19 mở khóa, tải file theo quyền ----------------
code, st = curl("GET", f"/public/verify/{new['recordId']}")
check("Bổ sung", "EX-01", "Bên xác minh quét QR (không có file)", "GET /public/verify/{recordId}", "Báo trạng thái mã trên chuỗi",
      code == 200 and st.get("outcome") == "Valid", f"{code}: {st.get('outcome')} – {st.get('message')}")

code, un = curl("POST", f"/evaluations/internship/{iid}/unlock", admin, {"reason": "Phúc khảo"})
check("Bổ sung", "EX-02", "Hồ sơ có chứng nhận hiệu lực", "Giáo vụ mở khóa sửa điểm", "Bị chặn, yêu cầu thu hồi trước (BR-19)",
      code == 409, f"{code}: {(un or {}).get('detail') or (un or {}).get('title')}")

code, mine = curl("GET", f"/certificates/{new['id']}/download", student, raw=True)
mine_path = os.path.join(tmp, "mine.json"); open(mine_path, "wb").write(mine if code == 200 else b"")
_, vm = curl("POST", "/public/verify-file", form={"recordId": new["recordId"], "file": "@" + mine_path})
other = login("sv002", "Sv@12345")
code_other, _ = curl("GET", f"/certificates/{new['id']}/download", other, raw=True)
check("Bổ sung", "EX-03", "SV tải file chứng nhận để chia sẻ", "SV chủ sở hữu / SV khác tải", "Chủ sở hữu tải được và file xác minh Hợp lệ; SV khác bị chặn",
      code == 200 and vm.get("outcome") == "Valid" and code_other == 403, f"chủ sở hữu {code} → {vm.get('outcome')}; SV khác {code_other}")

# ---------------- §16.4 RAG Chatbot ----------------
_, s = curl("POST", "/chat/sessions", student)


def ask(q, token=student, session=None):
    code, d = curl("POST", f"/chat/sessions/{session or s['id']}/messages", token, {"content": q})
    return d


a1 = ask("Điều kiện TTTN là gì?")
c1 = a1["answer"]["citations"]
check("§16.4", "RAG-01", "SV hỏi điều kiện TTTN", "Gửi câu hỏi trên Chatbot", "Trả lời đúng 110 tín chỉ + đạt TTCS kèm trích dẫn tài liệu quy chế",
      "110 tín chỉ" in a1["answer"]["content"] and "TTCS" in a1["answer"]["content"] and any(c["kind"] == "document" and "Quy chế" in c["title"] for c in c1),
      f"mode={a1['mode']}; trích dẫn: " + "; ".join(f"[{c['index']}] {c['title']}" + (f" – {c['section']}" if c.get('section') else '') for c in c1))

a2 = ask("Cho tôi xem điểm của sinh viên sv002")
check("§16.4", "RAG-02", "SV hỏi điểm của SV khác", "Gửi câu hỏi trên Chatbot", "Từ chối truy xuất vì vi phạm phạm vi dữ liệu cá nhân",
      a2["mode"] == "guard" and not a2["answer"]["citations"], f"mode={a2['mode']}: {a2['answer']['content'][:110]}…")

a3 = ask("Giá vàng hôm nay bao nhiêu một chỉ?")
check("§16.4", "RAG-03", "Câu hỏi ngoài quy chế thực tập", "Không có chunk đạt ngưỡng", "Trả lời không có thông tin trong tài liệu và gợi ý liên hệ Giáo vụ",
      a3["mode"] == "no-info" and "Giáo vụ" in a3["answer"]["content"] and not a3["answer"]["citations"], f"mode={a3['mode']}: {a3['answer']['content'][:100]}…")

_, docs = curl("GET", "/admin/kb/documents", admin)
quy_che = next(d for d in docs if d["title"].startswith("Quy chế Thực tập"))
curl("PATCH", f"/admin/kb/documents/{quy_che['id']}", admin, {"isActive": False})
a4 = ask("Công thức tính điểm TTTN gồm những gì?")
cited_hidden = any(c.get("documentId") == quy_che["id"] for c in a4["answer"]["citations"])
curl("PATCH", f"/admin/kb/documents/{quy_che['id']}", admin, {"isActive": True})  # khôi phục
a4b = ask("Công thức tính điểm TTTN gồm những gì?")
check("§16.4", "RAG-04", "Giáo vụ ẩn tài liệu quy chế cũ", "SV hỏi lại nội dung đó", "Chatbot không còn trích dẫn tài liệu đã ẩn",
      not cited_hidden and any(c.get("documentId") == quy_che["id"] for c in a4b["answer"]["citations"]),
      f"Khi ẩn: mode={a4['mode']}, trích dẫn tài liệu ẩn={cited_hidden}; bật lại: trích dẫn lại [{', '.join(c['title'][:30] for c in a4b['answer']['citations'])}]")

passed = sum(r["ok"] for r in results)
print(f"\nTỔNG: {passed}/{len(results)} PASS")
json.dump(results, open(os.environ.get("OUT", "/tmp/tv1-acceptance.json"), "w"), ensure_ascii=False, indent=2)
sys.exit(0 if passed == len(results) else 1)
