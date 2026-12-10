import { useMemo, useState } from 'react';
import { AlertTriangle, CheckCircle2, ClipboardCheck, XCircle } from 'lucide-react';
import { AppPage, Field, InfoRow, Stat, TypeBadge } from '@/components/shared';
import { InternshipStatusBadge } from '@/components/StatusBadge';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Card } from '@/components/ui/card';
import { DataTable, type Column } from '@/components/blocks/shell';
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { NativeSelect } from '@/components/ui/native-select';
import { Textarea } from '@/components/ui/textarea';
import { useStore } from '@/data/store';
import type { Internship } from '@/data/types';
import { formatDate } from '@/lib/format';

export function AdminRequestsPage() {
  const { state, decideCancellation } = useStore();
  const [selected, setSelected] = useState<Internship | null>(null);
  const [approve, setApprove] = useState(true);
  const [response, setResponse] = useState('');

  const rows = useMemo(
    () =>
      state.internships
        .filter((i) => i.cancelRequest)
        .sort((a, b) => {
          const pending = (i: Internship) => (i.cancelRequest?.status === 'pending' ? 0 : 1);
          if (pending(a) !== pending(b)) return pending(a) - pending(b);
          return (b.cancelRequest?.requestedAt ?? '').localeCompare(a.cancelRequest?.requestedAt ?? '');
        }),
    [state.internships],
  );

  const pending = rows.filter((i) => i.cancelRequest?.status === 'pending');
  const approved = rows.filter((i) => i.cancelRequest?.status === 'approved');
  const rejected = rows.filter((i) => i.cancelRequest?.status === 'rejected');

  const columns: Column<Internship>[] = [
    {
      key: 'student',
      header: 'Sinh viên',
      cell: (i) => {
        const student = state.students.find((s) => s.id === i.studentId);
        return (
          <div className="min-w-0">
            <span className="block truncate font-semibold">{student?.name}</span>
            <span className="block truncate text-small text-muted-foreground">{student?.code} · {student?.className}</span>
          </div>
        );
      },
    },
    {
      key: 'internship',
      header: 'Nơi thực tập',
      cell: (i) => (
        <div className="min-w-0">
          <span className="block truncate text-body">{state.companies.find((c) => c.id === i.companyId)?.shortName ?? i.mentorName}</span>
          <span className="block truncate text-small text-muted-foreground">{i.position}</span>
        </div>
      ),
    },
    {
      key: 'kind',
      header: 'Loại yêu cầu',
      width: 130,
      cell: (i) => (
        <Badge variant={i.cancelRequest?.kind === 'cancel' ? 'destructive' : 'warning'}>
          {i.cancelRequest?.kind === 'cancel' ? 'Hủy thực tập' : 'Đổi nơi'}
        </Badge>
      ),
    },
    {
      key: 'reason',
      header: 'Lý do',
      cell: (i) => <span className="block max-w-72 truncate text-small text-muted-foreground">{i.cancelRequest?.reason}</span>,
    },
    { key: 'time', header: 'Ngày gửi', width: 110, cell: (i) => <span className="text-small tabular-nums">{formatDate(i.cancelRequest?.requestedAt)}</span> },
    {
      key: 'status',
      header: 'Trạng thái',
      width: 140,
      cell: (i) => {
        const status = i.cancelRequest?.status;
        return (
          <Badge variant={status === 'pending' ? 'warning' : status === 'approved' ? 'success' : 'destructive'}>
            {status === 'pending' ? 'Chờ xử lý' : status === 'approved' ? 'Đã duyệt' : 'Từ chối'}
          </Badge>
        );
      },
    },
    {
      key: '__actions',
      header: '',
      width: 100,
      cell: (i) =>
        i.cancelRequest?.status === 'pending' ? (
          <Button
            size="xs"
            variant="outline"
            onClick={() => {
              setSelected(i);
              setApprove(true);
              setResponse('');
            }}
          >
            Xử lý
          </Button>
        ) : (
          <span className="text-small text-muted-foreground">—</span>
        ),
    },
  ];

  const student = selected ? state.students.find((s) => s.id === selected.studentId) : undefined;
  const period = selected ? state.periods.find((p) => p.id === selected.periodId) : undefined;

  return (
    <AppPage title="Yêu cầu đổi / hủy" description={`${pending.length} yêu cầu đang chờ xử lý`} wide>
      <div className="grid gap-2 sm:grid-cols-3">
        <Stat label="Chờ xử lý" value={pending.length} unit="yêu cầu" highlight onClick={() => undefined} />
        <Stat label="Đã duyệt" value={approved.length} unit="yêu cầu" onClick={() => undefined} />
        <Stat label="Đã từ chối" value={rejected.length} unit="yêu cầu" onClick={() => undefined} />
      </div>

      <Card>
        <DataTable
          label="Yêu cầu đổi hoặc hủy nơi thực tập"
          columns={columns}
          rows={rows}
          getRowId={(i) => i.id}
          minWidthClass="min-w-[66rem]"
          emptyTitle="Chưa có yêu cầu"
          emptyDescription="Sinh viên gửi yêu cầu đổi hoặc hủy nơi thực tập sẽ xuất hiện tại đây."
        />
      </Card>

      <Dialog open={!!selected} onOpenChange={(open) => !open && setSelected(null)}>
        <DialogContent className="sm:max-w-xl">
          <DialogHeader>
            <DialogTitle>Xử lý yêu cầu · {student?.name}</DialogTitle>
            <DialogDescription>{selected?.cancelRequest?.kind === 'cancel' ? 'Hủy thực tập' : 'Đổi nơi thực tập'} · gửi {formatDate(selected?.cancelRequest?.requestedAt)}</DialogDescription>
          </DialogHeader>
          {selected && (
            <div className="grid gap-3">
              <div className="grid gap-2 sm:grid-cols-2">
                <InfoRow label="Sinh viên" value={`${student?.name} · ${student?.code}`} />
                <InfoRow label="Đợt" value={period ? `${period.code} · ${period.name}` : '—'} />
                <InfoRow label="Nơi thực tập" value={state.companies.find((c) => c.id === selected.companyId)?.name ?? selected.mentorName} />
                <InfoRow label="Trạng thái hiện tại" value={<InternshipStatusBadge status={selected.status} />} />
                <InfoRow className="sm:col-span-2" label="Lý do" value={selected.cancelRequest?.reason} />
                {period && <InfoRow label="Loại thực tập" value={<TypeBadge type={period.type} />} />}
              </div>
              <div className="flex items-start gap-2 rounded-lg border border-warning/40 bg-warning/5 px-3 py-2 text-small text-warning">
                <AlertTriangle className="mt-0.5 size-4 flex-none" />
                Duyệt yêu cầu sẽ chuyển trạng thái thực tập sang <strong>Đã hủy</strong> và thông báo cho sinh viên. Nhật ký và báo cáo cũ vẫn được giữ.
              </div>
              <div className="grid gap-3 sm:grid-cols-2">
                <Field label="Quyết định" htmlFor="request-decision" required>
                  <NativeSelect id="request-decision" value={approve ? 'approve' : 'reject'} onChange={(e) => setApprove(e.target.value === 'approve')}>
                    <option value="approve">Duyệt yêu cầu</option>
                    <option value="reject">Từ chối yêu cầu</option>
                  </NativeSelect>
                </Field>
                <Field label="Phản hồi cho sinh viên" htmlFor="request-response" className="sm:col-span-2" hint="Không bắt buộc">
                  <Textarea
                    id="request-response"
                    className="min-h-16 w-full rounded-md border border-input bg-background px-3 py-2 text-control outline-none focus-visible:border-primary focus-visible:shadow-focus-field"
                    value={response}
                    onChange={(e) => setResponse(e.target.value)}
                    placeholder="Ví dụ: Đã chuyển em sang Công ty ABC, giữ nguyên nhật ký các tuần trước."
                  />
                </Field>
              </div>
            </div>
          )}
          <DialogFooter>
            <Button variant="outline" onClick={() => setSelected(null)}>Đóng</Button>
            <Button
              variant={approve ? 'default' : 'destructive'}
              onClick={() => {
                if (!selected) return;
                decideCancellation(selected.id, approve, response.trim() || undefined);
                setSelected(null);
              }}
            >
              {approve ? <CheckCircle2 /> : <XCircle />}
              {approve ? 'Duyệt yêu cầu' : 'Từ chối'}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>

      <p className="m-0 flex items-center gap-1.5 text-micro text-muted-foreground">
        <ClipboardCheck className="size-3.5" />
        Lịch sử yêu cầu được lưu cùng hồ sơ thực tập để phục vụ kiểm toán.
      </p>
    </AppPage>
  );
}
