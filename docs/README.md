# Tài liệu Dự án — Hệ thống Quản lý & Đăng ký Thực tập (DThU)

> Tài liệu phân tích nghiệp vụ tổng thể: [BA_He_thong_Quan_ly_Thuc_tap.md](../BA_He_thong_Quan_ly_Thuc_tap.md) (v1.6) · Hướng dẫn cài đặt: [SETUP.md](../SETUP.md) · Tổng quan repo: [README.md](../README.md)

## Cấu trúc thư mục `docs/`

```text
docs/
├── README.md        # Mục lục tài liệu (file này)
├── ba/              # Đặc tả nghiệp vụ chi tiết theo từng thành viên (5 file)
├── bao-cao/         # Báo cáo nghiệm thu theo từng thành viên (5 file)
├── chuyen-de/       # Báo cáo kỹ thuật chuyên đề, QA bảo mật, hiệu năng & audit (5 file)
└── exports/         # Bản xuất Word/PPTX lưu cục bộ (không commit binary lớn)
```

---

## 1. Đặc tả nghiệp vụ (`ba/`)

| Thành viên | Tài liệu BA | Phạm vi chính |
|---|---|---|
| **TV1 — Nhóm trưởng (Bùi Dĩ)** | [BA_ThanhVien1_NhomTruong.md](ba/BA_ThanhVien1_NhomTruong.md) | Blockchain, RAG Chatbot, Thực tập & Theo dõi, OCR P1, Live VPS/Netlify |
| **TV2** | [BA_ThanhVien2.md](ba/BA_ThanhVien2.md) | Xác thực JWT, Tài khoản/Import SV–GV & Đợt thực tập (`PeriodConfig`) |
| **TV3** | [BA_ThanhVien3.md](ba/BA_ThanhVien3.md) | Doanh nghiệp, Xác thực MST, Tuyển dụng, Ứng tuyển & Offer 72h |
| **TV4** | [BA_ThanhVien4.md](ba/BA_ThanhVien4.md) | Cổng thông tin DThU, Kho tệp (`FileService`), Biểu mẫu, `AuditLogs` & Mobile Expo |
| **TV5** | [BA_ThanhVien5.md](ba/BA_ThanhVien5.md) | Đánh giá Rubric, Thông báo (`Notifier`), Dashboard Thống kê & QA |

## 2. Báo cáo nghiệm thu thành viên (`bao-cao/`)

| Thành viên | Báo cáo nghiệm thu |
|---|---|
| **TV1 — Nhóm trưởng (Bùi Dĩ)** | [BaoCao_ThanhVien1_NhomTruong.md](bao-cao/BaoCao_ThanhVien1_NhomTruong.md) |
| **TV2** | [BaoCao_ThanhVien2.md](bao-cao/BaoCao_ThanhVien2.md) |
| **TV3** | [BaoCao_ThanhVien3.md](bao-cao/BaoCao_ThanhVien3.md) |
| **TV4** | [BaoCao_ThanhVien4.md](bao-cao/BaoCao_ThanhVien4.md) |
| **TV5** | [BaoCao_ThanhVien5.md](bao-cao/BaoCao_ThanhVien5.md) |

## 3. Báo cáo chuyên đề & kiểm thử (`chuyen-de/`)

| Tài liệu | Nội dung |
|---|---|
| [BaoCao_P1_OCR_Vision_TV1.md](chuyen-de/BaoCao_P1_OCR_Vision_TV1.md) | Phân hệ OCR & Vision Zero-Mock (Modal GPU `L4 → T4`, `qwen3.5-4b-bf16`, live VPS) |
| [BaoCao_KiemThu_E2E_BaoMat_Va_Bien.md](chuyen-de/BaoCao_KiemThu_E2E_BaoMat_Va_Bien.md) | Bộ kiểm thử bảo mật, RBAC/IDOR & biên dữ liệu (`SEC-01..SEC-14`) |
| [BaoCao_HieuNang_Va_ChiuTai_5000Req.md](chuyen-de/BaoCao_HieuNang_Va_ChiuTai_5000Req.md) | Kiểm thử chịu tải `5.000` request (`100 CCU`, `P95 356.92 ms`) |
| [loi-md-59.md](chuyen-de/loi-md-59.md) | Báo cáo rà soát đối chiếu BE ↔ FE (02/01/2027) |
| [TienDo_TV4_MinhChien.md](chuyen-de/TienDo_TV4_MinhChien.md) | Ghi chú tiến độ Minh Chiến (lưu từ `docs/TV4/README.md`) |

> **Lưu ý:** Các bản xuất Word/PPTX cục bộ (`loi-md-59.docx`, `loi-md-59.pptx`) đặt trong `docs/exports/` để giữ gọn cây thư mục tài liệu.
