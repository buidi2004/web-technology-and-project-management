import { useEffect, useState } from 'react';
import type { Criterion } from '@/data/types';
import { api } from '@/lib/api';

export type RubricApiRole = 'Company' | 'LecturerProcess' | 'LecturerReport' | 'Reviewer';

/** Cache theo phiên: template rubric gần như không đổi, tránh gọi lại API mỗi lần đổi sinh viên. */
const templateCache = new Map<RubricApiRole, Criterion[]>();

/**
 * Tải bộ tiêu chí rubric chuẩn từ GET /api/evaluations/template/{role}.
 * Trong lúc tải hoặc khi API lỗi sẽ dùng `fallback` (template tĩnh trong rubric.ts).
 * `fallback` nên là hằng số cấp module để giữ ổn định tham chiếu.
 */
export function useRubricTemplate(role: RubricApiRole, fallback: Criterion[]): Criterion[] {
  const [loaded, setLoaded] = useState<Partial<Record<RubricApiRole, Criterion[]>>>(() => Object.fromEntries(templateCache));

  useEffect(() => {
    if (templateCache.has(role)) return;
    let alive = true;
    api
      .evaluationTemplate(role)
      .then((rows) => {
        if (!Array.isArray(rows) || rows.length === 0) return;
        const mapped: Criterion[] = rows.map((row) => ({
          label: String(row.name ?? ''),
          weight: Number(row.weight ?? 0),
          score: 8,
        }));
        templateCache.set(role, mapped);
        if (alive) setLoaded((prev) => ({ ...prev, [role]: mapped }));
      })
      .catch((err: unknown) => {
        console.warn(`[useRubricTemplate] Không tải được rubric chuẩn cho ${role}, tạm dùng mẫu cục bộ.`, err);
      });
    return () => {
      alive = false;
    };
  }, [role]);

  return loaded[role] ?? templateCache.get(role) ?? fallback;
}
