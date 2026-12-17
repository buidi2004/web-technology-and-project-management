import { useEffect, useState } from 'react';
import { mapJob } from '@/data/recruitment';
import type { JobPost } from '@/data/types';
import { api } from '@/lib/api';

export function useJobDetail(id?: string) {
  const [result, setResult] = useState<{ id: string; job?: JobPost; error?: string }>();
  useEffect(() => {
    if (!id) return;
    const controller = new AbortController();
    const { signal } = controller;
    api.jobDetail(id, signal).then(raw => {
      if (!signal.aborted) setResult({ id, job: mapJob(raw) });
    }).catch(err => {
      if (!signal.aborted) setResult({ id, error: err instanceof Error ? err.message : 'Không tải được tin.' });
    });
    return () => controller.abort();
  }, [id]);
  return result?.id === id ? result : undefined;
}
