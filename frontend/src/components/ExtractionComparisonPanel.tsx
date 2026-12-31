import { useCallback, useEffect, useState } from 'react';
import { AlertTriangle, CheckCircle2, Loader2, ScanSearch } from 'lucide-react';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import { api, type ExtractionFlag, type ExtractionJobDto } from '@/lib/api';

interface Props {
  entityType: 'Internship' | 'Company';
  entityId: string;
  canTrigger?: boolean;
  onTrigger?: () => Promise<void>;
}

const statusLabel: Record<string, { text: string; variant: 'success' | 'warning' | 'destructive' | 'secondary' }> = {
  match: { text: 'Khớp', variant: 'success' },
  warning: { text: 'Gần khớp', variant: 'warning' },
  mismatch: { text: 'Lệch', variant: 'destructive' },
  missing: { text: 'Không đọc được', variant: 'secondary' },
  extracted: { text: 'Chỉ có OCR', variant: 'secondary' },
};

function flagBadge(flag: ExtractionFlag) {
  if (flag.severity === 'red') return <Badge variant="destructive">{flag.message}</Badge>;
  if (flag.severity === 'yellow') return <Badge variant="warning">{flag.message}</Badge>;
  return <Badge variant="success">{flag.message}</Badge>;
}

/**
 * Bảng đối chiếu 3 cột (Trường | Khai báo | OCR) dùng chung cho Giáo vụ duyệt
 * Giấy tiếp nhận thực tập (P1.1) và Giấy phép ĐKKD doanh nghiệp (P1.2).
 */
export function ExtractionComparisonPanel({ entityType, entityId, canTrigger = false, onTrigger }: Props) {
  const [job, setJob] = useState<ExtractionJobDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [running, setRunning] = useState(false);
  const [error, setError] = useState('');

  const load = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      setJob(await api.extractionForEntity(entityType, entityId));
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Chưa tải được dữ liệu đối chiếu OCR.');
    } finally {
      setLoading(false);
    }
  }, [entityType, entityId]);

  useEffect(() => {
    void load();
  }, [load]);

  async function handleTrigger() {
    if (!onTrigger) return;
    setRunning(true);
    setError('');
    try {
      await onTrigger();
      await load();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Không kích hoạt được tác vụ OCR.');
    } finally {
      setRunning(false);
    }
  }

  return (
    <div className="rounded-lg border bg-secondary/20 p-3">
      <div className="mb-2 flex flex-wrap items-center justify-between gap-2">
        <div className="flex items-center gap-2 text-small font-semibold">
          <ScanSearch className="size-4 text-primary" />
          <span>Đối chiếu OCR (Hỗ trợ duyệt — người duyệt chốt cuối)</span>
          {job && (
            <Badge variant={job.status === 'Succeeded' ? 'success' : job.status === 'Failed' ? 'destructive' : 'warning'}>
              {job.status} · {job.modelVersion ?? 'pending'}
              {job.cacheHit ? ' · cache' : ''}
            </Badge>
          )}
        </div>
        <div className="flex items-center gap-1.5">
          {canTrigger && onTrigger && (
            <Button type="button" size="xs" variant="outline" disabled={running} onClick={() => void handleTrigger()}>
              {running ? <Loader2 className="animate-spin" /> : <ScanSearch />}
              {job ? 'Quét lại' : 'Chạy OCR'}
            </Button>
          )}
          <Button type="button" size="xs" variant="ghost" disabled={loading} onClick={() => void load()}>
            Làm mới
          </Button>
        </div>
      </div>

      {error && <p className="text-micro text-destructive">{error}</p>}

      {loading ? (
        <p className="flex items-center gap-1.5 text-small text-muted-foreground">
          <Loader2 className="size-3.5 animate-spin" /> Đang tải kết quả đối chiếu OCR...
        </p>
      ) : !job ? (
        <p className="text-small text-muted-foreground">
          Chưa có kết quả OCR cho hồ sơ này (có thể do người dùng chưa đồng ý xử lý AI hoặc chưa quét).
        </p>
      ) : job.status === 'Pending' || job.status === 'Processing' ? (
        <p className="flex items-center gap-1.5 text-small text-muted-foreground">
          <Loader2 className="size-3.5 animate-spin" /> Đang xử lý OCR ở hàng đợi nền... vui lòng bấm Làm mới sau ít giây.
        </p>
      ) : (
        <div className="grid gap-2.5">
          {job.flags.length > 0 && (
            <div className="flex flex-wrap gap-1.5">
              {job.flags.map((f, idx) => (
                <span key={`${f.code}-${idx}`} className="inline-flex items-center gap-1">
                  {f.severity === 'green' ? (
                    <CheckCircle2 className="size-3.5 text-success" />
                  ) : (
                    <AlertTriangle className={`size-3.5 ${f.severity === 'red' ? 'text-destructive' : 'text-warning'}`} />
                  )}
                  {flagBadge(f)}
                </span>
              ))}
            </div>
          )}

          {job.comparison.length > 0 && (
            <div className="overflow-x-auto rounded-md border bg-background">
              <Table>
                <TableHeader>
                  <TableRow>
                    <TableHead className="w-40">Trường</TableHead>
                    <TableHead>Khai báo</TableHead>
                    <TableHead>OCR từ giấy</TableHead>
                    <TableHead className="w-32">Kết quả</TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {job.comparison.map((row) => {
                    const meta = statusLabel[row.status] ?? { text: row.status, variant: 'secondary' as const };
                    return (
                      <TableRow key={row.field}>
                        <TableCell className="font-medium">{row.label}</TableCell>
                        <TableCell className="text-small">{row.declaredValue || '—'}</TableCell>
                        <TableCell className="text-small">{row.extractedValue || '—'}</TableCell>
                        <TableCell>
                          <Badge variant={meta.variant}>{meta.text}</Badge>
                          {row.note && <span className="mt-0.5 block text-micro text-muted-foreground">{row.note}</span>}
                        </TableCell>
                      </TableRow>
                    );
                  })}
                </TableBody>
              </Table>
            </div>
          )}
        </div>
      )}
    </div>
  );
}
