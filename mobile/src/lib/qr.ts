export interface CertificateQrPayload {
  recordId: string;
  dataHash?: string;
}

const HEX64_RE = /^(?:0x)?([0-9a-fA-F]{64})$/;

function normalizeHex64(value: string): string | null {
  const match = HEX64_RE.exec(value.trim());
  return match ? match[1].toLowerCase() : null;
}

/**
 * Giải mã nội dung QR chứng nhận thực tập DThU:
 * - Đường dẫn web: https://.../verify?recordId=... hoặc /xac-minh?code=...&hash=...
 * - Tệp JSON chứng nhận: {"recordId":"...","dataHash":"..."}
 * - Chuỗi mã định danh 64 ký tự hex (có hoặc không có tiền tố 0x)
 */
export function parseCertificateQr(raw: string): CertificateQrPayload | null {
  const trimmed = raw.trim();
  if (!trimmed) return null;

  const direct = normalizeHex64(trimmed);
  if (direct) return { recordId: direct };

  if (trimmed.startsWith('{') && trimmed.endsWith('}')) {
    try {
      const parsed = JSON.parse(trimmed) as Record<string, unknown>;
      const rec = typeof parsed.recordId === 'string' ? normalizeHex64(parsed.recordId) : null;
      const hash = typeof parsed.dataHash === 'string' ? normalizeHex64(parsed.dataHash) : undefined;
      if (rec) return { recordId: rec, dataHash: hash ?? undefined };
    } catch {
      // Không phải JSON hợp lệ -> thử trích tham số URL
    }
  }

  const recordMatch = /[?&](?:recordId|code)=([^&#\s]+)/i.exec(trimmed);
  if (recordMatch) {
    const decoded = decodeURIComponent(recordMatch[1]);
    const rec = normalizeHex64(decoded);
    if (rec) {
      const hashMatch = /[?&](?:dataHash|hash)=([^&#\s]+)/i.exec(trimmed);
      const hash = hashMatch ? normalizeHex64(decodeURIComponent(hashMatch[1])) ?? undefined : undefined;
      return { recordId: rec, dataHash: hash };
    }
  }

  const pathMatch = /\/(?:verify|xac-minh)\/(?:0x)?([0-9a-fA-F]{64})(?:[/?#]|$)/i.exec(trimmed);
  if (pathMatch) {
    return { recordId: pathMatch[1].toLowerCase() };
  }

  return null;
}
