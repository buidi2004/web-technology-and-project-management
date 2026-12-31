# Modal.com AI/Vision Worker (Nhóm P1 — NVIDIA L4 24 GB)

Worker Python **zero-retention** chạy serverless trên Modal.com cho:
- **P1.1**: Giấy tiếp nhận thực tập (`AcceptanceLetter`)
- **P1.2**: Giấy phép ĐKKD doanh nghiệp (`BusinessLicense`)
- **P1.3A**: OCR tài liệu PDF scan / hybrid cho kho tri thức RAG (`KbOcr`)

## Nguyên tắc bảo mật & chi phí
- **Zero-retention**: Không lưu ảnh gốc, `RawText`, hay dữ liệu người dùng vào Modal Volume, Dict hay log. Volume `dthu-internship-ocr-weights` chỉ cache trọng số model Hugging Face.
- **Scale-to-zero**: `min_containers=0`, `max_containers=1`, `scaledown_window=60` giây. **Không ping healthcheck** vào endpoint GPU.
- **Proxy Auth Token**: Endpoint bật `requires_proxy_auth=True`. Tách bạch **Member Token** (`ak-...`, chỉ dùng CLI deploy) và **Proxy Auth Token** (đặt ở biến môi trường server `.NET`).

## Triển khai

```bash
pip install modal
modal token set --token-id <MEMBER_TOKEN_ID> --token-secret <MEMBER_TOKEN_SECRET>
# Mặc định: Qwen/Qwen3.5-4B (BF16). Đổi sang SenOCR-Vi: VISION_MODEL_FAMILY=senocr
modal deploy ai-worker/modal_worker.py
```

Sau khi deploy, tạo **Proxy Auth Token** tại *Modal Settings → Proxy tokens*, rồi cấu hình trên backend `.NET 10` (qua biến môi trường hoặc `dotnet user-secrets`, **không commit vào Git**):

```bash
DocumentExtraction__Provider=modal
DocumentExtraction__ModalEndpoint=https://<workspace>--dthu-internship-ocr-p1-visionocrworker-extract.modal.run
DocumentExtraction__ModalProxyKey=<PROXY_KEY>
DocumentExtraction__ModalProxySecret=<PROXY_SECRET>
DocumentExtraction__ConsentRequired=true
```

## Kiểm thử logic cục bộ (không tốn credit GPU)

```bash
cd ai-worker && python3 -m unittest test_worker_logic.py
```
