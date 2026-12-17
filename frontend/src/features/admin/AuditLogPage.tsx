import { useEffect, useMemo, useState } from 'react';
import { History, Search } from 'lucide-react';
import { AppPage, CsvButton } from '@/components/shared';
import { Badge } from '@/components/ui/badge';
import { Card } from '@/components/ui/card';
import { Input } from '@/components/ui/input';
import { NativeSelect } from '@/components/ui/native-select';
import { DataTable, type Column } from '@/components/blocks/shell';
import { api } from '@/lib/api';
import { useStore } from '@/data/store';
import { formatDateTime, roleLabels } from '@/lib/format';

type AuditKind = 'application' | 'internship' | 'log' | 'report' | 'evaluation' | 'certificate';

interface AuditEntry {
  id: string;
  time: string;
  actor: string;
  actorRole: string;
  action: string;
  target: string;
  kind: AuditKind;
  tone: 'info' | 'success' | 'warning' | 'destructive';
}

const kindLabels: Record<AuditKind, string> = {
  application: 'Ứng tuyển',
  internship: 'Thực tập',
  log: 'Nhật ký',
  report: 'Báo cáo',
  evaluation: 'Đánh giá',
  certificate: 'Chứng nhận',
};

const kindVariants: Record<AuditKind, 'info' | 'default' | 'warning' | 'violet' | 'success' | 'secondary'> = {
  application: 'info',
  internship: 'default',
  log: 'warning',
  report: 'violet',
  evaluation: 'secondary',
  certificate: 'success',
};

const applicationActions: Record<string, { action: string; tone: AuditEntry['tone']; by: 'student' | 'company' }> = {
  sent: { action: 'Nộp đơn ứng tuyển', tone: 'info', by: 'student' },
  review: { action: 'Chuyển đơn sang xem xét', tone: 'info', by: 'company' },
  interview: { action: 'Mời phỏng vấn', tone: 'warning', by: 'company' },
  offer: { action: 'Gửi đề nghị nhận thực tập', tone: 'success', by: 'company' },
  accepted: { action: 'Chấp nhận đề nghị nhận thực tập', tone: 'success', by: 'student' },
  rejected: { action: 'Từ chối đơn ứng tuyển', tone: 'destructive', by: 'company' },
  withdrawn: { action: 'Rút đơn ứng tuyển', tone: 'warning', by: 'student' },
  expired: { action: 'Đơn ứng tuyển hết hạn', tone: 'destructive', by: 'company' },
};

export function AdminAuditPage() {
  const { state } = useStore();
  const [kind, setKind] = useState<'all' | AuditKind>('all');
  const [query, setQuery] = useState('');
  const [remoteEntries, setRemoteEntries] = useState<AuditEntry[]>([]);

  useEffect(() => {
    void api
      .adminAuditLogs('?pageSize=100')
      .then((res) => {
        const mapped: AuditEntry[] = (res.items as Array<Record<string, unknown>>).map((a) => ({
          id: String(a.id),
          time: String(a.createdAt ?? new Date().toISOString()),
          actor: String(a.actorEmail ?? 'Hệ thống'),
          actorRole: 'Backend API',
          action: String(a.action ?? ''),
          target: `${String(a.entityType ?? '')} ${String(a.entityId ?? '').slice(0, 8)}`.trim(),
          kind: 'internship',
          tone: 'info',
        }));
        setRemoteEntries(mapped);
      })
      .catch(() => undefined);
  }, []);

  const entries = useMemo<AuditEntry[]>(() => {
    const list: AuditEntry[] = [...remoteEntries];

    for (const app of state.applications) {
      const student = state.students.find((s) => s.id === app.studentId);
      const job = state.jobs.find((j) => j.id === app.jobPostId);
      const company = state.companies.find((c) => c.id === job?.companyId);
      const created = applicationActions.sent;
      list.push({
        id: `app-${app.id}-sent`,
        time: app.appliedAt,
        actor: student?.name ?? app.studentId,
        actorRole: roleLabels.student,
        action: created.action,
        target: job?.title ?? app.jobPostId,
        kind: 'application',
        tone: created.tone,
      });
      const current = applicationActions[app.status];
      if (current && app.status !== 'sent' && app.updatedAt) {
        const byCompany = current.by === 'company';
        list.push({
          id: `app-${app.id}-${app.status}`,
          time: app.updatedAt,
          actor: byCompany ? company?.shortName ?? company?.name ?? 'Doanh nghiệp' : student?.name ?? app.studentId,
          actorRole: byCompany ? roleLabels.employer : roleLabels.student,
          action: current.action,
          target: `${student?.name ?? app.studentId} · ${job?.title ?? app.jobPostId}`,
          kind: 'application',
          tone: current.tone,
        });
      }
    }

    for (const log of state.logs) {
      const internship = state.internships.find((i) => i.id === log.internshipId);
      const student = state.students.find((s) => s.id === internship?.studentId);
      list.push({
        id: `log-${log.id}-submit`,
        time: log.submittedAt,
        actor: student?.name ?? internship?.studentId ?? '—',
        actorRole: roleLabels.student,
        action: `Nộp nhật ký tuần ${log.weekNo}${log.status === 'late' ? ' (trễ hạn)' : ''}`,
        target: internship?.position ?? log.internshipId,
        kind: 'log',
        tone: log.status === 'late' ? 'warning' : 'info',
      });
      if (log.mentorConfirmed) {
        list.push({
          id: `log-${log.id}-mentor`,
          time: log.submittedAt,
          actor: internship?.mentorName ?? 'Mentor',
          actorRole: roleLabels.employer,
          action: `Xác nhận nhật ký tuần ${log.weekNo}`,
          target: student?.name ?? internship?.studentId ?? '—',
          kind: 'log',
          tone: 'success',
        });
      }
      if (log.lecturerComment) {
        list.push({
          id: `log-${log.id}-review`,
          time: log.submittedAt,
          actor: state.lecturers.find((l) => l.id === internship?.lecturerId)?.name ?? 'Giảng viên',
          actorRole: roleLabels.lecturer,
          action: `Nhận xét nhật ký tuần ${log.weekNo}`,
          target: student?.name ?? internship?.studentId ?? '—',
          kind: 'log',
          tone: log.status === 'revision' ? 'warning' : 'success',
        });
      }
    }

    for (const report of state.reports) {
      const internship = state.internships.find((i) => i.id === report.internshipId);
      const student = state.students.find((s) => s.id === internship?.studentId);
      list.push({
        id: `report-${report.id}-submit`,
        time: report.submittedAt,
        actor: student?.name ?? internship?.studentId ?? '—',
        actorRole: roleLabels.student,
        action: `Nộp ${report.type === 'outline' ? 'đề cương' : 'báo cáo cuối kỳ'} phiên bản ${report.version}`,
        target: internship?.position ?? report.internshipId,
        kind: 'report',
        tone: 'info',
      });
      if (report.status === 'approved' || report.status === 'revision') {
        list.push({
          id: `report-${report.id}-review`,
          time: report.submittedAt,
          actor: state.lecturers.find((l) => l.id === internship?.lecturerId)?.name ?? 'Giảng viên',
          actorRole: roleLabels.lecturer,
          action: report.status === 'approved' ? `Duyệt ${report.type === 'outline' ? 'đề cương' : 'báo cáo'}` : `Yêu cầu sửa ${report.type === 'outline' ? 'đề cương' : 'báo cáo'}`,
          target: student?.name ?? internship?.studentId ?? '—',
          kind: 'report',
          tone: report.status === 'approved' ? 'success' : 'warning',
        });
      }
    }

    for (const evaluation of state.evaluations) {
      const internship = state.internships.find((i) => i.id === evaluation.internshipId);
      const student = state.students.find((s) => s.id === internship?.studentId);
      const roleLabel =
        evaluation.evaluatorRole === 'company'
          ? roleLabels.employer
          : evaluation.evaluatorRole === 'lecturer_process' || evaluation.evaluatorRole === 'lecturer'
            ? roleLabels.lecturer
            : 'Phản biện';
      list.push({
        id: `eval-${evaluation.id}`,
        time: evaluation.submittedAt,
        actor: state.companies.find((c) => c.id === internship?.companyId)?.shortName ?? roleLabel,
        actorRole: roleLabel,
        action: `Nộp phiếu đánh giá (${evaluation.score.toFixed(1)}/10)`,
        target: student?.name ?? internship?.studentId ?? '—',
        kind: 'evaluation',
        tone: 'info',
      });
    }

    for (const cert of state.certificates) {
      const internship = state.internships.find((i) => i.id === cert.internshipId);
      const student = state.students.find((s) => s.id === cert.studentId);
      list.push({
        id: `cert-${cert.id}-issue`,
        time: cert.issuedAt,
        actor: 'Phòng Đào tạo',
        actorRole: roleLabels.admin,
        action: `Cấp chứng nhận ${cert.recordId}`,
        target: student?.name ?? cert.studentId,
        kind: 'certificate',
        tone: 'info',
      });
      if (cert.status === 'confirmed') {
        list.push({
          id: `cert-${cert.id}-chain`,
          time: cert.issuedAt,
          actor: 'Blockchain Amoy',
          actorRole: 'Hệ thống',
          action: 'Ghi giao dịch thành công',
          target: cert.txHash,
          kind: 'certificate',
          tone: 'success',
        });
      }
      if (cert.status === 'failed') {
        list.push({
          id: `cert-${cert.id}-failed`,
          time: cert.issuedAt,
          actor: 'Blockchain Amoy',
          actorRole: 'Hệ thống',
          action: 'Ghi giao dịch thất bại',
          target: student?.name ?? cert.studentId,
          kind: 'certificate',
          tone: 'destructive',
        });
      }
      if (cert.status === 'revoked') {
        list.push({
          id: `cert-${cert.id}-revoked`,
          time: cert.issuedAt,
          actor: 'Phòng Đào tạo',
          actorRole: roleLabels.admin,
          action: `Thu hồi chứng nhận${cert.reason ? ` — ${cert.reason}` : ''}`,
          target: `${student?.name ?? cert.studentId} · ${cert.recordId}`,
          kind: 'certificate',
          tone: 'destructive',
        });
      }
      void internship;
    }

    return list.sort((a, b) => b.time.localeCompare(a.time));
  }, [remoteEntries, state]);

  const rows = useMemo(() => {
    const needle = query.trim().toLowerCase();
    return entries.filter(
      (e) =>
        (kind === 'all' || e.kind === kind) &&
        (!needle ||
          e.action.toLowerCase().includes(needle) ||
          e.target.toLowerCase().includes(needle) ||
          e.actor.toLowerCase().includes(needle)),
    );
  }, [entries, kind, query]);

  const columns: Column<AuditEntry>[] = [
    {
      key: 'time',
      header: 'Thời gian',
      width: 150,
      cell: (e) => <span className="text-small tabular-nums text-muted-foreground">{formatDateTime(e.time)}</span>,
    },
    {
      key: 'actor',
      header: 'Người thực hiện',
      cell: (e) => (
        <div className="min-w-0">
          <span className="block truncate font-medium">{e.actor}</span>
          <span className="block truncate text-small text-muted-foreground">{e.actorRole}</span>
        </div>
      ),
    },
    {
      key: 'action',
      header: 'Hành động',
      cell: (e) => (
        <span className={e.tone === 'destructive' ? 'text-destructive' : e.tone === 'warning' ? 'text-warning' : undefined}>
          {e.action}
        </span>
      ),
    },
    { key: 'target', header: 'Đối tượng', cell: (e) => <span className="block max-w-72 truncate text-small text-muted-foreground">{e.target}</span> },
    { key: 'kind', header: 'Loại', width: 120, cell: (e) => <Badge variant={kindVariants[e.kind]}>{kindLabels[e.kind]}</Badge> },
  ];

  return (
    <AppPage
      title="Nhật ký hệ thống"
      description={`${rows.length} bản ghi kiểm toán · lịch sử duyệt, sửa điểm và ghi blockchain`}
      actions={<CsvButton filename="nhat-ky-he-thong.csv" rows={[['Thời gian', 'Người thực hiện', 'Vai trò', 'Hành động', 'Đối tượng', 'Loại'], ...rows.map((r) => [formatDateTime(r.time), r.actor, r.actorRole, r.action, r.target, kindLabels[r.kind]])]} />}
      wide
    >
      <Card className="p-3">
        <div className="flex flex-wrap items-center gap-2">
          <div className="relative min-w-56 flex-1">
            <Search className="pointer-events-none absolute top-1/2 left-3 size-4 -translate-y-1/2 text-muted-foreground" />
            <Input
              className="pl-9"
              placeholder="Tìm theo hành động, người thực hiện, đối tượng..."
              value={query}
              onChange={(e) => setQuery(e.target.value)}
            />
          </div>
          <NativeSelect className="w-52" value={kind} onChange={(e) => setKind(e.target.value as typeof kind)}>
            <option value="all">Tất cả loại</option>
            {(Object.keys(kindLabels) as AuditKind[]).map((k) => (
              <option key={k} value={k}>{kindLabels[k]}</option>
            ))}
          </NativeSelect>
        </div>
      </Card>

      <Card>
        <DataTable
          label="Nhật ký hệ thống"
          columns={columns}
          rows={rows}
          getRowId={(e) => e.id}
          minWidthClass="min-w-[58rem]"
          emptyTitle="Chưa có bản ghi"
          emptyDescription="Các thao tác duyệt, chấm điểm, cấp chứng nhận sẽ được ghi nhận tại đây."
        />
      </Card>

      <p className="m-0 flex items-start gap-2 rounded-lg border border-dashed px-3 py-2 text-small text-muted-foreground">
        <History className="mt-0.5 size-4 flex-none" />
        Nhật ký kiểm toán ghi lại ai làm gì, lúc nào. Bản ghi được giữ lại kể cả khi hồ sơ bị sửa hoặc điểm bị mở khóa.
      </p>
    </AppPage>
  );
}
