import { useMemo, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import {
  AlertTriangle,
  ArrowLeft,
  BellRing,
  CalendarClock,
  CheckCircle2,
  ClipboardList,
  Download,
  FileText,
  GraduationCap,
  Mail,
  Phone,
  Printer,
  Send,
  ShieldCheck,
  UserRound,
} from 'lucide-react';
import { AppPage, CsvButton, EmptyBlock, Field, InfoRow, ProgressLine, ScoreCell, SectionTitle, Stat } from '@/components/shared';
import { InternshipStatusBadge, LogStatusBadge, ReportStatusBadge } from '@/components/StatusBadge';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { DataTable, type Column } from '@/components/blocks/shell';
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { EmptyState } from '@/components/ui/empty-state';
import { Input } from '@/components/ui/input';
import { Textarea } from '@/components/ui/textarea';
import { NativeSelect } from '@/components/ui/native-select';
import { Progress } from '@/components/ui/progress';
import { useStore } from '@/data/store';
import { api } from '@/lib/api';
import { criteriaTemplates } from '@/lib/rubric';
import { useRubricTemplate, type RubricApiRole } from '@/lib/use-rubric-template';
import type { Criterion, Internship, Report, WeeklyLog } from '@/data/types';
import { formatDate, formatDateTime, formatScore, totalWeeks } from '@/lib/format';

function useLecturerInternships() {
  const { state, session } = useStore();
  const lecturers = state.lecturers;
  const lecturer = lecturers.find((l) => l.id === session?.userId);
  const internships = state.internships.filter((i) => i.lecturerId === session?.userId);
  return { lecturer, internships, session };
}

function studentOf(state: ReturnType<typeof useStore>['state'], internship: Internship) {
  return state.students.find((s) => s.id === internship.studentId);
}

function weeklyLogDeadlineMs(startIso: string, weekNo: number): number {
  const d = new Date(startIso);
  if (Number.isNaN(d.getTime())) return Number.POSITIVE_INFINITY;
  const utcDayStart = Date.UTC(d.getUTCFullYear(), d.getUTCMonth(), d.getUTCDate());
  const weekStart = new Date(utcDayStart + (weekNo - 1) * 7 * 86_400_000);
  const daysUntilSunday = (7 - weekStart.getUTCDay()) % 7;
  return weekStart.getTime() + daysUntilSunday * 86_400_000 + (16 * 3600 + 59 * 60 + 59) * 1000;
}

function logStats(state: ReturnType<typeof useStore>['state'], internship: Internship, nowMs?: number) {
  const weeks = totalWeeks(internship.startDate, internship.endDate);
  const logs = state.logs.filter((l) => l.internshipId === internship.id);
  const eligible = logs.filter((l) => ['approved', 'confirmed', 'submitted', 'late'].includes(l.status)).length;
  const submittedWeeks = new Set(logs.map((l) => l.weekNo));
  let overdueMissing = 0;
  if (internship.status === 'active' && nowMs !== undefined) {
    for (let w = 1; w <= weeks; w++) {
      if (weeklyLogDeadlineMs(internship.startDate, w) < nowMs && !submittedWeeks.has(w)) {
        overdueMissing++;
      }
    }
  }
  return { weeks, logs, eligible, missing: overdueMissing };
}

/* ------------------------------------------------------------------ */
/* Danh sách sinh viên                                                 */
/* ------------------------------------------------------------------ */

export function LecturerStudentsPage() {
  const { state, sendGroupNotice } = useStore();
  const { internships } = useLecturerInternships();
  const [nowMs] = useState(() => Date.now());
  const [noticeOpen, setNoticeOpen] = useState(false);
  const [noticeTitle, setNoticeTitle] = useState('Nhắc tiến độ thực tập');
  const [noticeBody, setNoticeBody] = useState('');
  const [noticeError, setNoticeError] = useState('');

  const laggingByInternshipId = useMemo(
    () => new Map(state.laggingStudents.map((x) => [x.internshipId, x.missingLogs])),
    [state.laggingStudents],
  );
  const slow = internships.filter((i) => (laggingByInternshipId.get(i.id) ?? 0) >= 2);
  const pendingLogs = internships.reduce(
    (total, i) => total + state.logs.filter((l) => l.internshipId === i.id && ['submitted', 'late'].includes(l.status)).length,
    0,
  );
  const grading = internships.filter((i) => i.status === 'grading').length;

  const columns: Column<Internship>[] = [
    {
      key: 'student',
      header: 'Sinh viên',
      cell: (i) => {
        const student = studentOf(state, i);
        return (
          <div className="min-w-0">
            <Link to={`/app/sinh-vien/${student?.id ?? ''}`} className="block truncate font-semibold text-foreground no-underline hover:text-primary">
              {student?.name}
            </Link>
            <span className="block truncate text-small text-muted-foreground">{student?.code} · {student?.className}</span>
          </div>
        );
      },
    },
    {
      key: 'company',
      header: 'Nơi thực tập',
      cell: (i) => (
        <div className="min-w-0">
          <span className="block truncate text-body font-medium">{state.companies.find((c) => c.id === i.companyId)?.shortName ?? i.companyName ?? '—'}</span>
          <span className="block truncate text-small text-muted-foreground">{i.position}</span>
        </div>
      ),
    },
    {
      key: 'progress',
      header: 'Nhật ký',
      width: 150,
      cell: (i) => {
        const { weeks, eligible } = logStats(state, i, nowMs);
        const missing = laggingByInternshipId.get(i.id) ?? 0;
        return (
          <div className="grid gap-1">
            <span className="flex items-center gap-1.5 text-small tabular-nums">
              {eligible}/{weeks} tuần
              {missing >= 2 && <Badge variant="warning">Chậm {missing} tuần</Badge>}
            </span>
            <Progress value={(eligible / Math.max(1, weeks)) * 100} tone={eligible / Math.max(1, weeks) >= 0.8 ? 'success' : 'warning'} />
          </div>
        );
      },
    },
    { key: 'period', header: 'Đợt', width: 130, cell: (i) => <span className="text-small text-muted-foreground">{state.periods.find((p) => p.id === i.periodId)?.code ?? '—'}</span> },
    { key: 'score', header: 'Điểm', width: 80, align: 'center', cell: (i) => <ScoreCell score={i.finalScore} /> },
    { key: 'status', header: 'Trạng thái', width: 130, cell: (i) => <InternshipStatusBadge status={i.status} /> },
    {
      key: '__actions',
      header: '',
      width: 90,
      cell: (i) => (
        <Button size="xs" variant="outline" asChild>
          <Link to={`/app/sinh-vien/${i.studentId}`}>Chi tiết</Link>
        </Button>
      ),
    },
  ];

  return (
    <AppPage
      title="Sinh viên hướng dẫn"
      description={`${internships.length} sinh viên được phân công`}
      actions={
        <div className="flex flex-wrap gap-2">
          <Button variant="outline" size="toolbar" onClick={() => { setNoticeOpen(true); setNoticeError(''); }} disabled={internships.length === 0}>
            <BellRing /> Gửi thông báo nhóm
          </Button>
          <CsvButton
            filename="bang-diem-giang-vien.csv"
            rows={[
              ['MSSV', 'Họ tên', 'Lớp', 'Đợt', 'Doanh nghiệp', 'Nhật ký hợp lệ', 'Tổng tuần', 'Điểm', 'Trạng thái'],
              ...internships.map((i) => {
                const student = studentOf(state, i);
                const stats = logStats(state, i, nowMs);
                return [
                  student?.code ?? '',
                  student?.name ?? '',
                  student?.className ?? '',
                  state.periods.find((p) => p.id === i.periodId)?.code ?? '',
                  state.companies.find((c) => c.id === i.companyId)?.name ?? i.companyName ?? i.mentorName,
                  stats.eligible,
                  stats.weeks,
                  i.finalScore?.toFixed(1) ?? '',
                  i.status,
                ];
              }),
            ]}
          />
        </div>
      }
      wide
    >
      <div className="grid gap-2 sm:grid-cols-2 xl:grid-cols-4">
        <Stat label="Sinh viên hướng dẫn" value={internships.length} unit="sinh viên" onClick={() => undefined} />
        <Stat label="Chậm tiến độ" value={slow.length} unit="sinh viên" description="Thiếu từ 2 nhật ký" highlight={slow.length > 0} onClick={() => undefined} />
        <Stat label="Nhật ký chờ xem" value={pendingLogs} unit="nhật ký" onClick={() => undefined} />
        <Stat label="Sắp hạn chấm điểm" value={grading} unit="hồ sơ" onClick={() => undefined} />
      </div>

      <Card>
        <DataTable
          label="Sinh viên hướng dẫn"
          columns={columns}
          rows={internships}
          getRowId={(i) => i.id}
          minWidthClass="min-w-[56rem]"
          emptyTitle="Chưa được phân công sinh viên"
          emptyDescription="Giáo vụ sẽ phân công sinh viên hướng dẫn cho bạn theo đợt."
        />
      </Card>

      <Dialog open={noticeOpen} onOpenChange={setNoticeOpen}>
        <DialogContent className="sm:max-w-lg">
          <DialogHeader>
            <DialogTitle>Gửi thông báo nhóm</DialogTitle>
            <DialogDescription>Thông báo sẽ được gửi đến {internships.length} sinh viên bạn đang hướng dẫn.</DialogDescription>
          </DialogHeader>
          <div className="grid gap-3">
            <Field label="Tiêu đề" htmlFor="notice-title" required>
              <Input id="notice-title" value={noticeTitle} onChange={(e) => { setNoticeTitle(e.target.value); setNoticeError(''); }} />
            </Field>
            <Field label="Nội dung" htmlFor="notice-body" required hint={`${noticeBody.length}/500 ký tự`}>
              <Textarea
                id="notice-body"
                className="min-h-24 w-full rounded-md border border-input bg-background px-3 py-2 text-control outline-none focus-visible:border-primary focus-visible:shadow-focus-field"
                maxLength={500}
                value={noticeBody}
                onChange={(e) => { setNoticeBody(e.target.value); setNoticeError(''); }}
                placeholder="Ví dụ: Các em nộp bổ sung nhật ký tuần 10–11 trước 17h thứ Sáu."
              />
            </Field>
            {slow.length > 0 && (
              <p className="m-0 flex items-start gap-1.5 rounded-lg border border-warning/40 bg-warning/5 px-3 py-2 text-small text-warning">
                <AlertTriangle className="mt-0.5 size-3.5 flex-none" />
                {slow.length} sinh viên đang chậm tiến độ: {slow.map((i) => studentOf(state, i)?.name).filter(Boolean).join(', ')}.
              </p>
            )}
            {noticeError && <p className="m-0 text-small text-destructive">{noticeError}</p>}
          </div>
          <DialogFooter>
            <Button variant="outline" onClick={() => setNoticeOpen(false)}>Hủy</Button>
            <Button
              onClick={() => {
                if (noticeTitle.trim().length < 3 || noticeBody.trim().length < 10) {
                  setNoticeError('Vui lòng nhập tiêu đề và nội dung ít nhất 10 ký tự.');
                  return;
                }
                sendGroupNotice(internships.map((i) => i.studentId), noticeTitle.trim(), noticeBody.trim());
                setNoticeOpen(false);
                setNoticeBody('');
              }}
            >
              <Send /> Gửi thông báo
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </AppPage>
  );
}

/* ------------------------------------------------------------------ */
/* Chi tiết sinh viên                                                  */
/* ------------------------------------------------------------------ */

export function LecturerStudentDetailPage() {
  const { id } = useParams<{ id: string }>();
  const { state, decideCancellation } = useStore();
  const { internships, session } = useLecturerInternships();
  const internship = internships.find((i) => i.studentId === id);
  const student = state.students.find((s) => s.id === id);
  const [crNote, setCrNote] = useState('');
  const [submittingCr, setSubmittingCr] = useState(false);
  const [nowMs] = useState(() => Date.now());

  if (!student || !internship) {
    return (
      <AppPage title="Không tìm thấy sinh viên">
        <Card>
          <EmptyState title="Sinh viên không thuộc danh sách hướng dẫn" description="Bạn chỉ xem được sinh viên do mình phụ trách." action={<Button asChild><Link to="/app/sinh-vien">Về danh sách</Link></Button>} />
        </Card>
      </AppPage>
    );
  }

  const { weeks, logs, eligible, missing } = logStats(state, internship, nowMs);
  const reports = state.reports.filter((r) => r.internshipId === internship.id);
  const evaluations = state.evaluations.filter((e) => e.internshipId === internship.id);
  const company = state.companies.find((c) => c.id === internship.companyId);
  const period = state.periods.find((p) => p.id === internship.periodId);

  return (
    <AppPage
      wide
      title={student.name}
      description={`${student.code} · ${student.className} · ${student.major}`}
      leading={<Button size="icon-sm" variant="ghost" aria-label="Quay lại" asChild><Link to="/app/sinh-vien"><ArrowLeft /></Link></Button>}
      actions={<Button size="toolbar" asChild><Link to="/app/cham-diem"><GraduationCap /> Chấm điểm</Link></Button>}
    >
      <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
        <Stat label="Tiến độ nhật ký" value={Math.round((eligible / Math.max(1, weeks)) * 100)} unit="%" description={`${eligible}/${weeks} tuần · thiếu ${missing}`} />
        <Stat label="Điểm doanh nghiệp" value={formatScore(evaluations.find((e) => e.evaluatorRole === 'company')?.score)} unit="/10" />
        <Stat label="Điểm tổng kết" value={formatScore(internship.finalScore)} unit="/10" highlight={internship.published} />
        <Stat label="Trạng thái" value={<InternshipStatusBadge status={internship.status} />} description={period?.code} />
      </div>

      <div className="grid gap-3 lg:grid-cols-[minmax(0,1fr)_minmax(0,1fr)]">
        <Card>
          <CardHeader><CardTitle>Thông tin sinh viên</CardTitle></CardHeader>
          <CardContent className="grid gap-2">
            <InfoRow label="Email" value={student.email} icon={<Mail />} />
            <InfoRow label="Điện thoại" value={student.phone} icon={<Phone />} />
            <InfoRow label="Tín chỉ tích lũy" value={`${student.credits} · GPA ${student.gpa.toFixed(2)}`} icon={<GraduationCap />} />
            <InfoRow label="Địa chỉ" value={student.address ?? '—'} icon={<UserRound />} />
            <div className="flex flex-wrap gap-1.5">
              {student.skills.map((skill) => <Badge key={skill} variant="outline">{skill}</Badge>)}
            </div>
            {student.summary && <p className="m-0 rounded-md bg-secondary/60 px-3 py-2 text-small text-muted-foreground">{student.summary}</p>}
          </CardContent>
        </Card>

        <Card>
          <CardHeader className="items-center justify-between">
            <CardTitle>Kỳ thực tập</CardTitle>
            <InternshipStatusBadge status={internship.status} />
          </CardHeader>
          <CardContent className="grid gap-2">
            <InfoRow label="Doanh nghiệp" value={company?.name ?? internship.companyName ?? '—'} icon={<CalendarClock />} />
            <InfoRow label="Vị trí" value={internship.position} />
            <InfoRow label="Mentor" value={`${internship.mentorName} · ${internship.mentorEmail}`} />
            <InfoRow label="Thời gian" value={`${formatDate(internship.startDate)} – ${formatDate(internship.endDate)}`} />
            <ProgressLine value={(eligible / Math.max(1, weeks)) * 100} tone={eligible / Math.max(1, weeks) >= 0.8 ? 'success' : 'warning'} label={<><span>Nhật ký</span><span>{eligible}/{weeks}</span></>} />
          </CardContent>
        </Card>
      </div>

      <Card>
        <CardHeader><CardTitle>Nhật ký gần đây</CardTitle></CardHeader>
        <CardContent className="grid gap-2">
          {logs.slice().sort((a, b) => b.weekNo - a.weekNo).slice(0, 4).map((log) => (
            <div key={log.id} className="flex items-start gap-2.5 rounded-lg border px-3 py-2">
              <span className="grid size-7 flex-none place-items-center rounded-md bg-secondary text-small font-bold">{log.weekNo}</span>
              <div className="min-w-0 flex-1">
                <p className="m-0 line-clamp-2 text-body">{log.content}</p>
                <span className="text-small text-muted-foreground">{formatDate(log.submittedAt)}</span>
              </div>
              <LogStatusBadge status={log.status} />
            </div>
          ))}
          {logs.length === 0 && <EmptyBlock>Sinh viên chưa nộp nhật ký.</EmptyBlock>}
          <Button size="sm" variant="outline" className="w-fit" asChild><Link to="/app/duyet-nhat-ky"><ClipboardList /> Duyệt nhật ký</Link></Button>
        </CardContent>
      </Card>

      <div className="grid gap-3 lg:grid-cols-2">
        <Card>
          <CardHeader><CardTitle>Đề cương & báo cáo</CardTitle></CardHeader>
          <CardContent className="grid gap-2">
            {reports.length === 0 && <EmptyBlock>Chưa có tài liệu.</EmptyBlock>}
            {reports.map((report) => (
              <div key={report.id} className="flex flex-wrap items-center gap-2 rounded-lg border px-3 py-2">
                <FileText className="size-4 text-primary" />
                <span className="min-w-0 flex-1 truncate text-body">{report.fileName}</span>
                {report.fileUrl && (
                  <Button type="button" size="xs" variant="ghost" title="Tải tài liệu" onClick={() => void api.downloadFile(report.fileUrl!, report.fileName)}>
                    <Download />
                  </Button>
                )}
                <Badge variant="outline">v{report.version}</Badge>
                <ReportStatusBadge status={report.status} />
              </div>
            ))}
            <Button size="sm" variant="outline" className="w-fit" asChild><Link to="/app/de-cuong">Duyệt đề cương</Link></Button>
          </CardContent>
        </Card>

        <Card>
          <CardHeader><CardTitle>Phiếu đánh giá</CardTitle></CardHeader>
          <CardContent className="grid gap-2">
            {evaluations.length === 0 && <EmptyBlock>Chưa có phiếu đánh giá.</EmptyBlock>}
            {evaluations.map((evaluation) => (
              <div key={evaluation.id} className="grid gap-1 rounded-lg border px-3 py-2">
                <div className="flex items-center justify-between gap-2">
                  <strong className="text-body">
                    {evaluation.evaluatorRole === 'company'
                      ? 'Doanh nghiệp'
                      : evaluation.evaluatorRole === 'lecturer_process'
                        ? 'GVHD — Quá trình'
                        : evaluation.evaluatorRole === 'lecturer'
                          ? 'GVHD — Báo cáo'
                          : 'Giảng viên phản biện'}
                  </strong>
                  <ScoreCell score={evaluation.score} />
                </div>
                <span className="text-small text-muted-foreground">{evaluation.comment}</span>
              </div>
            ))}
          </CardContent>
        </Card>
      </div>

      {internship.cancelRequest && (
        <Card>
          <CardHeader className="items-center justify-between">
            <CardTitle>Yêu cầu đổi / hủy nơi thực tập (Cấp 1 · GVHD)</CardTitle>
            <Badge
              variant={
                internship.cancelRequest.status === 'pending'
                  ? 'warning'
                  : internship.cancelRequest.status === 'lecturer_approved'
                    ? 'secondary'
                    : internship.cancelRequest.status === 'approved'
                      ? 'success'
                      : 'destructive'
              }
            >
              {internship.cancelRequest.status === 'pending'
                ? 'Chờ GVHD duyệt'
                : internship.cancelRequest.status === 'lecturer_approved'
                  ? 'GVHD đã duyệt · chờ Giáo vụ'
                  : internship.cancelRequest.status === 'approved'
                    ? 'Đã duyệt'
                    : 'Đã từ chối'}
            </Badge>
          </CardHeader>
          <CardContent className="grid gap-3">
            <div className="grid gap-2 sm:grid-cols-2">
              <InfoRow label="Loại yêu cầu" value={internship.cancelRequest.kind === 'cancel' ? 'Hủy thực tập' : 'Đổi nơi thực tập'} />
              <InfoRow label="Ngày gửi" value={formatDate(internship.cancelRequest.requestedAt)} />
              <InfoRow className="sm:col-span-2" label="Lý do sinh viên nêu" value={internship.cancelRequest.reason} />
              {internship.cancelRequest.newCompanyName && (
                <InfoRow
                  className="sm:col-span-2"
                  label="Đơn vị thực tập mới"
                  value={`${internship.cancelRequest.newCompanyName}${internship.cancelRequest.newCompanyTaxCode ? ` · MST ${internship.cancelRequest.newCompanyTaxCode}` : ''}${internship.cancelRequest.newAddress ? ` · ${internship.cancelRequest.newAddress}` : ''}`}
                />
              )}
            </div>
            {internship.cancelRequest.status === 'pending' &&
              internship.lecturerId === session?.userId &&
              ['approved', 'active'].includes(internship.status) && (
              <div className="grid gap-2 border-t pt-3">
                <Field label="Nhận xét của GVHD" htmlFor="gv-cr-note" hint="Tùy chọn">
                  <Textarea
                    id="gv-cr-note"
                    value={crNote}
                    onChange={(e) => setCrNote(e.target.value)}
                    placeholder="Ví dụ: Đồng ý cho sinh viên chuyển đơn vị thực tập, giữ nguyên nhật ký các tuần trước."
                  />
                </Field>
                <div className="flex flex-wrap gap-2">
                  <Button
                    size="sm"
                    disabled={submittingCr}
                    onClick={async () => {
                      setSubmittingCr(true);
                      try {
                        await decideCancellation(internship.id, true, crNote.trim() || undefined);
                      } catch {
                        // Error toast handled by store
                      } finally {
                        setSubmittingCr(false);
                      }
                    }}
                  >
                    <CheckCircle2 /> Duyệt chuyển Giáo vụ
                  </Button>
                  <Button
                    size="sm"
                    variant="destructive"
                    disabled={submittingCr}
                    onClick={async () => {
                      setSubmittingCr(true);
                      try {
                        await decideCancellation(internship.id, false, crNote.trim() || undefined);
                      } catch {
                        // Error toast handled by store
                      } finally {
                        setSubmittingCr(false);
                      }
                    }}
                  >
                    Từ chối yêu cầu
                  </Button>
                </div>
              </div>
            )}
          </CardContent>
        </Card>
      )}
    </AppPage>
  );
}

/* ------------------------------------------------------------------ */
/* Duyệt đề cương                                                      */
/* ------------------------------------------------------------------ */

export function OutlineReviewsPage() {
  const { state, reviewReport } = useStore();
  const { internships, session } = useLecturerInternships();
  const [selected, setSelected] = useState<Report | null>(null);
  const [comment, setComment] = useState('');
  const [decision, setDecision] = useState<'approved' | 'revision'>('approved');
  const [submitting, setSubmitting] = useState(false);

  const reports = useMemo(
    () =>
      state.reports
        .filter((r) => r.type === 'outline' && internships.some((i) => i.id === r.internshipId))
        .sort((a, b) => (a.status === 'pending' ? -1 : 1) - (b.status === 'pending' ? -1 : 1)),
    [state.reports, internships],
  );

  const latestVersionByInternship = useMemo(() => {
    const map = new Map<string, number>();
    for (const r of reports) {
      map.set(r.internshipId, Math.max(map.get(r.internshipId) ?? 0, r.version));
    }
    return map;
  }, [reports]);

  function open(report: Report, next: 'approved' | 'revision') {
    setSelected(report);
    setDecision(next);
    setComment(next === 'approved' ? 'Đề cương đạt yêu cầu, triển khai theo kế hoạch.' : '');
  }

  const columns: Column<Report>[] = [
    {
      key: 'student',
      header: 'Sinh viên',
      cell: (r) => {
        const internship = internships.find((i) => i.id === r.internshipId);
        const student = internship ? studentOf(state, internship) : undefined;
        return (
          <div className="min-w-0">
            <span className="block truncate font-semibold">{student?.name}</span>
            <span className="block truncate text-small text-muted-foreground">{student?.code} · {student?.className ?? internship?.position}</span>
          </div>
        );
      },
    },
    {
      key: 'file',
      header: 'Tệp',
      cell: (r) => (
        <div className="flex items-center gap-1.5">
          <span className="block max-w-56 truncate text-small">{r.fileName}</span>
          {r.fileUrl && (
            <Button
              type="button"
              size="xs"
              variant="ghost"
              title="Tải tệp đề cương"
              onClick={() => void api.downloadFile(r.fileUrl!, r.fileName)}
            >
              <Download />
            </Button>
          )}
        </div>
      ),
    },
    { key: 'version', header: 'Phiên bản', width: 90, cell: (r) => <Badge variant="outline">v{r.version}</Badge> },
    { key: 'submittedAt', header: 'Nộp', width: 110, cell: (r) => <span className="text-small tabular-nums">{formatDate(r.submittedAt)}</span> },
    { key: 'status', header: 'Trạng thái', width: 120, cell: (r) => <ReportStatusBadge status={r.status} /> },
    {
      key: '__actions',
      header: '',
      width: 160,
      cell: (r) => {
        const internship = internships.find((i) => i.id === r.internshipId);
        const closed = internship?.status === 'cancelled' || internship?.status === 'rejected';
        const isLatest = r.version >= (latestVersionByInternship.get(r.internshipId) ?? r.version);
        const isSupervisor = internship?.lecturerId === session?.userId;
        return (
          <div className="flex justify-end gap-1.5">
            {r.status === 'locked' ? (
              <span className="text-small text-muted-foreground">Đã khóa</span>
            ) : closed ? (
              <span className="text-small text-muted-foreground">Hồ sơ đã đóng</span>
            ) : !isLatest ? (
              <span className="text-small text-muted-foreground">Bản cũ</span>
            ) : !isSupervisor ? (
              <span className="text-small text-muted-foreground">Chỉ xem (GVPB)</span>
            ) : r.status === 'pending' ? (
              <>
                <Button size="xs" onClick={() => open(r, 'approved')}>Duyệt</Button>
                <Button size="xs" variant="outline" onClick={() => open(r, 'revision')}>Yêu cầu sửa</Button>
              </>
            ) : (
              <Button size="xs" variant="ghost" onClick={() => open(r, 'revision')}>Gửi nhận xét</Button>
            )}
          </div>
        );
      },
    },
  ];

  return (
    <AppPage title="Duyệt đề cương" description={`${reports.filter((r) => r.status === 'pending').length} đề cương chờ duyệt`}>
      <Card>
        <DataTable
          label="Đề cương của sinh viên"
          columns={columns}
          rows={reports}
          getRowId={(r) => r.id}
          minWidthClass="min-w-[48rem]"
          emptyTitle="Chưa có đề cương"
          emptyDescription="Đề cương sinh viên nộp sẽ xuất hiện ở đây."
        />
      </Card>

      <Dialog open={!!selected} onOpenChange={(open) => !open && setSelected(null)}>
        <DialogContent className="sm:max-w-lg">
          <DialogHeader>
            <DialogTitle>{decision === 'approved' ? 'Duyệt đề cương' : 'Yêu cầu chỉnh sửa đề cương'}</DialogTitle>
            <DialogDescription className="flex flex-wrap items-center gap-2">
              <span>{selected?.fileName}</span>
              {selected?.fileUrl && (
                <Button
                  type="button"
                  size="xs"
                  variant="outline"
                  onClick={() => void api.downloadFile(selected.fileUrl!, selected.fileName)}
                >
                  <Download /> Tải tệp
                </Button>
              )}
            </DialogDescription>
          </DialogHeader>
          <Field label="Nhận xét cho sinh viên" htmlFor="outline-comment" required={decision === 'revision'} hint="Nêu rõ điểm cần bổ sung để sinh viên sửa đúng.">
            <Textarea
              id="outline-comment"
              className="min-h-24 w-full rounded-md border border-input bg-background px-3 py-2 text-control outline-none focus-visible:border-primary focus-visible:shadow-focus-field"
              value={comment}
              onChange={(e) => setComment(e.target.value)}
            />
          </Field>
          <DialogFooter>
            <Button variant="outline" onClick={() => setSelected(null)}>Hủy</Button>
            <Button
              disabled={submitting || (decision === 'revision' && !comment.trim())}
              onClick={async () => {
                if (!selected) return;
                if (decision === 'revision' && !comment.trim()) return;
                setSubmitting(true);
                try {
                  await reviewReport(selected.id, decision, comment.trim() || 'Đề cương đạt yêu cầu.');
                  setSelected(null);
                } catch {
                  // Error toast handled by store; keep modal open with comment preserved
                } finally {
                  setSubmitting(false);
                }
              }}
            >
              {decision === 'approved' ? 'Duyệt đề cương' : 'Gửi yêu cầu sửa'}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </AppPage>
  );
}

/* ------------------------------------------------------------------ */
/* Duyệt nhật ký                                                       */
/* ------------------------------------------------------------------ */

export function LogReviewsPage() {
  const { state, reviewLog } = useStore();
  const { internships, session } = useLecturerInternships();
  const [selected, setSelected] = useState<WeeklyLog | null>(null);
  const [comment, setComment] = useState('');
  const [studentFilter, setStudentFilter] = useState('');
  const [decision, setDecision] = useState<'approved' | 'revision'>('approved');
  const [submitting, setSubmitting] = useState(false);

  const logs = useMemo(
    () =>
      state.logs
        .filter((l) => internships.some((i) => i.id === l.internshipId))
        .filter((l) => (studentFilter ? internships.find((i) => i.id === l.internshipId)?.studentId === studentFilter : true))
        .sort((a, b) => {
          const pendingA = ['submitted', 'late'].includes(a.status) ? 0 : 1;
          const pendingB = ['submitted', 'late'].includes(b.status) ? 0 : 1;
          return pendingA - pendingB || b.weekNo - a.weekNo;
        }),
    [state.logs, internships, studentFilter],
  );

  function decide(log: WeeklyLog, status: 'approved' | 'revision') {
    setSelected(log);
    setComment(status === 'approved' ? 'Đã xem, tiếp tục phát huy.' : '');
    setDecision(status);
  }

  const columns: Column<WeeklyLog>[] = [
    {
      key: 'student',
      header: 'Sinh viên',
      cell: (l) => {
        const internship = internships.find((i) => i.id === l.internshipId);
        const student = internship ? studentOf(state, internship) : undefined;
        return (
          <div className="min-w-0">
            <span className="block truncate font-semibold">{student?.name}</span>
            <span className="block truncate text-small text-muted-foreground">{student?.className}</span>
          </div>
        );
      },
    },
    {
      key: 'content',
      header: 'Nội dung',
      cell: (l) => <span className="line-clamp-2 max-w-md text-small text-muted-foreground">{l.content}</span>,
    },
    { key: 'week', header: 'Tuần', width: 70, align: 'center', cell: (l) => <span className="font-semibold tabular-nums">{l.weekNo}</span> },
    { key: 'submittedAt', header: 'Nộp', width: 110, cell: (l) => <span className="text-small tabular-nums">{formatDate(l.submittedAt)}</span> },
    { key: 'status', header: 'Trạng thái', width: 130, cell: (l) => <LogStatusBadge status={l.status} /> },
    {
      key: '__actions',
      header: '',
      width: 170,
      cell: (l) => (
        <div className="flex justify-end gap-1.5">
          <Button
            size="xs"
            variant="outline"
            onClick={() => {
              setSelected(l);
              setComment(l.lecturerComment ?? '');
              setDecision(l.status === 'revision' ? 'revision' : 'approved');
            }}
          >
            Xem
          </Button>
          {['submitted', 'late'].includes(l.status) && (
            <>
              <Button size="xs" onClick={() => decide(l, 'approved')}>Duyệt</Button>
              <Button size="xs" variant="outline" onClick={() => decide(l, 'revision')}>Sửa</Button>
            </>
          )}
        </div>
      ),
    },
  ];

  return (
    <AppPage
      title="Nhật ký chờ xem"
      description={`${logs.filter((l) => ['submitted', 'late'].includes(l.status)).length} nhật ký chờ nhận xét`}
      actions={
        <NativeSelect className="w-56" aria-label="Lọc theo sinh viên" value={studentFilter} onChange={(e) => setStudentFilter(e.target.value)}>
          <option value="">Tất cả sinh viên</option>
          {internships.map((i) => {
            const student = studentOf(state, i);
            return <option key={i.id} value={i.studentId}>{student?.name}</option>;
          })}
        </NativeSelect>
      }
    >
      <Card>
        <DataTable
          label="Nhật ký tuần"
          columns={columns}
          rows={logs}
          getRowId={(l) => l.id}
          minWidthClass="min-w-[56rem]"
          emptyTitle="Không có nhật ký"
          emptyDescription="Nhật ký sinh viên nộp sẽ xuất hiện ở đây để bạn nhận xét."
        />
      </Card>

      <Dialog open={!!selected} onOpenChange={(open) => !open && setSelected(null)}>
        <DialogContent className="sm:max-w-2xl">
          <DialogHeader>
            <DialogTitle>Nhật ký tuần {selected?.weekNo}</DialogTitle>
            <DialogDescription>
              {selected ? state.students.find((s) => s.id === internships.find((i) => i.id === selected.internshipId)?.studentId)?.name : ''}
              {selected && ` · nộp ${formatDateTime(selected.submittedAt)}`}
            </DialogDescription>
          </DialogHeader>
          {selected && (
            <div className="grid gap-2.5 text-body">
              <div><div className="text-micro font-semibold tracking-wide text-muted-foreground uppercase">Công việc</div><p className="m-0 mt-0.5 whitespace-pre-line">{selected.content}</p></div>
              <div className="grid gap-2 sm:grid-cols-2">
                <div><div className="text-micro font-semibold tracking-wide text-muted-foreground uppercase">Kết quả</div><p className="m-0 mt-0.5 text-muted-foreground">{selected.result}</p></div>
                <div><div className="text-micro font-semibold tracking-wide text-muted-foreground uppercase">Khó khăn</div><p className="m-0 mt-0.5 text-muted-foreground">{selected.difficulty}</p></div>
                <div className="sm:col-span-2"><div className="text-micro font-semibold tracking-wide text-muted-foreground uppercase">Kế hoạch tuần sau</div><p className="m-0 mt-0.5 text-muted-foreground">{selected.plan}</p></div>
              </div>
              {(selected.attachmentUrl || selected.fileName) && (
                selected.attachmentUrl ? (
                  <button
                    type="button"
                    onClick={() => void api.downloadFile(selected.attachmentUrl!, selected.fileName ?? `minh-chung-tuan-${selected.weekNo}`)}
                    className="flex w-fit cursor-pointer items-center gap-1.5 text-small text-primary hover:underline"
                  >
                    <FileText className="size-3.5" /> {selected.fileName ?? 'Tải tệp minh chứng'}
                  </button>
                ) : (
                  <span className="flex items-center gap-1.5 text-small text-primary"><FileText className="size-3.5" /> {selected.fileName}</span>
                )
              )}
              <div className="flex flex-wrap items-center gap-2 rounded-lg border px-3 py-2 text-small">
                <span className="font-medium text-foreground">Xác nhận của Mentor:</span>
                {selected.mentorConfirmed ? (
                  <Badge variant="success">Đã xác nhận</Badge>
                ) : (
                  <Badge variant="warning">Chưa xác nhận</Badge>
                )}
                {selected.mentorNote && <span className="text-muted-foreground">· {selected.mentorNote}</span>}
              </div>
              {selected.status !== 'approved' && (
                <Field label="Quyết định" htmlFor="log-decision" required>
                  <NativeSelect
                    id="log-decision"
                    value={decision}
                    onChange={(e) => setDecision(e.target.value as 'approved' | 'revision')}
                  >
                    <option value="approved">Duyệt Đạt</option>
                    <option value="revision">Yêu cầu bổ sung</option>
                  </NativeSelect>
                </Field>
              )}
              <Field label="Nhận xét của giảng viên" htmlFor="log-comment" required={selected.status !== 'approved' && decision === 'revision'}>
                <Textarea
                  id="log-comment"
                  className="min-h-20 w-full rounded-md border border-input bg-background px-3 py-2 text-control outline-none focus-visible:border-primary focus-visible:shadow-focus-field"
                  disabled={selected.status === 'approved'}
                  value={comment}
                  onChange={(e) => setComment(e.target.value)}
                />
              </Field>
            </div>
          )}
          <DialogFooter>
            <Button variant="outline" onClick={() => setSelected(null)}>Đóng</Button>
            {selected && selected.status !== 'approved' && (() => {
              const intern = internships.find((i) => i.id === selected.internshipId);
              const canEdit = intern?.lecturerId === session?.userId && intern?.status !== 'cancelled' && intern?.status !== 'rejected';
              return canEdit ? (
                <Button
                  disabled={submitting || (decision === 'revision' && !comment.trim())}
                  onClick={async () => {
                    if (!selected) return;
                    if (decision === 'revision' && !comment.trim()) return;
                    setSubmitting(true);
                    try {
                      await reviewLog(selected.id, decision, comment.trim() || 'Đạt yêu cầu.');
                      setSelected(null);
                    } catch {
                      // Error toast handled by store
                    } finally {
                      setSubmitting(false);
                    }
                  }}
                >
                  {decision === 'approved' ? <><CheckCircle2 /> Duyệt nhật ký</> : <><Send /> Gửi yêu cầu bổ sung</>}
                </Button>
              ) : null;
            })()}
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </AppPage>
  );
}

/* ------------------------------------------------------------------ */
/* Chấm điểm                                                           */
/* ------------------------------------------------------------------ */

const LECTURER_PROCESS_FALLBACK = criteriaTemplates.lecturerProcessCriteria([8]);
const LECTURER_REPORT_FALLBACK = criteriaTemplates.lecturerCriteria([8, 8, 8, 8]);

export function LecturerGradingPage() {
  const { state, session, gradeInternship, recordEvaluationHash, sendGroupNotice } = useStore();
  const { internships } = useLecturerInternships();
  const [selectedId, setSelectedId] = useState('');
  const [mode, setMode] = useState<'lecturer_process' | 'lecturer' | 'reviewer'>('lecturer');
  const [openBroadcast, setOpenBroadcast] = useState(false);
  const [noticeTitle, setNoticeTitle] = useState('');
  const [noticeBody, setNoticeBody] = useState('');
  const grading = internships.filter((i) => ['active', 'grading', 'approved'].includes(i.status));
  const reviewing = state.internships.filter((i) => i.reviewerId === session?.userId);
  const pool = mode === 'reviewer' ? reviewing : grading;
  const internship = pool.find((i) => i.id === selectedId) ?? pool[0];
  const evaluatorRole = mode;
  const apiTemplateRole: RubricApiRole =
    mode === 'lecturer_process' ? 'LecturerProcess' : mode === 'reviewer' ? 'Reviewer' : 'LecturerReport';
  const fallbackTemplate = mode === 'lecturer_process' ? LECTURER_PROCESS_FALLBACK : LECTURER_REPORT_FALLBACK;
  const templateCriteria = useRubricTemplate(apiTemplateRole, fallbackTemplate);
  const lockedEvaluation = internship
    ? state.evaluations.find((e) => e.internshipId === internship.id && e.evaluatorRole === evaluatorRole && e.locked)
    : undefined;
  const companyEvaluation = internship
    ? state.evaluations.find((e) => e.internshipId === internship.id && e.evaluatorRole === 'company')
    : undefined;

  const [scores, setScores] = useState<Record<string, number>>({});
  const [comment, setComment] = useState('');
  const [initializedFor, setInitializedFor] = useState('');

  const criteria: Criterion[] = useMemo(() => {
    if (!internship) return [];
    const existing = state.evaluations.find((e) => e.internshipId === internship.id && e.evaluatorRole === evaluatorRole);
    if (existing?.criteria.length) return existing.criteria;
    return templateCriteria;
  }, [state.evaluations, internship, evaluatorRole, templateCriteria]);

  if (internship && initializedFor !== `${internship.id}-${evaluatorRole}`) {
    const existing = state.evaluations.find((e) => e.internshipId === internship.id && e.evaluatorRole === evaluatorRole);
    setScores(Object.fromEntries(criteria.map((c) => [c.label, existing?.criteria.find((x) => x.label === c.label)?.score ?? c.score])));
    setComment(existing?.comment ?? '');
    setInitializedFor(`${internship.id}-${evaluatorRole}`);
  }

  const student = internship ? studentOf(state, internship) : undefined;
  const total = criteria.reduce((sum, criterion) => sum + ((scores[criterion.label] ?? 0) * criterion.weight) / 100, 0);

  function submit(lock: boolean) {
    if (!internship) return;
    const nextCriteria = criteria.map((criterion) => ({ ...criterion, score: scores[criterion.label] ?? criterion.score }));
    gradeInternship(internship.id, evaluatorRole, nextCriteria, comment.trim() || 'Đã chấm theo rubric.', lock);
  }

  const pageTitle =
    mode === 'reviewer'
      ? 'Chấm phản biện (GVPB)'
      : mode === 'lecturer_process'
        ? 'Chấm điểm quá trình (TTCS)'
        : 'Chấm điểm báo cáo (GVHD)';

  if (!internship) {
    return (
      <AppPage title={pageTitle}>
        <div className="flex flex-wrap gap-2">
          <Button size="sm" variant={mode === 'lecturer_process' ? 'default' : 'outline'} onClick={() => { setMode('lecturer_process'); setSelectedId(''); }}>Quá trình (TTCS)</Button>
          <Button size="sm" variant={mode === 'lecturer' ? 'default' : 'outline'} onClick={() => { setMode('lecturer'); setSelectedId(''); }}>Báo cáo (GVHD)</Button>
          <Button size="sm" variant={mode === 'reviewer' ? 'default' : 'outline'} onClick={() => { setMode('reviewer'); setSelectedId(''); }}>Phản biện ({reviewing.length})</Button>
        </div>
        <Card>
          <EmptyState
            title={mode === 'reviewer' ? 'Chưa được phân công phản biện' : 'Không có sinh viên cần chấm'}
            description={mode === 'reviewer' ? 'Giáo vụ sẽ phân công báo cáo cần phản biện cho bạn.' : 'Sinh viên đang thực tập hoặc chờ chấm sẽ xuất hiện ở đây.'}
          />
        </Card>
      </AppPage>
    );
  }

  return (
    <AppPage
      title={pageTitle}
      description={student ? `${student.name} · ${internship.position}` : ''}
      actions={
        <div className="flex flex-wrap items-center gap-2">
          <div className="flex gap-1 rounded-lg border p-0.5">
            <Button size="xs" variant={mode === 'lecturer_process' ? 'default' : 'ghost'} onClick={() => { setMode('lecturer_process'); setSelectedId(''); }}>Quá trình</Button>
            <Button size="xs" variant={mode === 'lecturer' ? 'default' : 'ghost'} onClick={() => { setMode('lecturer'); setSelectedId(''); }}>Báo cáo</Button>
            <Button size="xs" variant={mode === 'reviewer' ? 'default' : 'ghost'} onClick={() => { setMode('reviewer'); setSelectedId(''); }}>Phản biện {reviewing.length > 0 && `(${reviewing.length})`}</Button>
          </div>
          <Button size="xs" variant="outline" onClick={() => setOpenBroadcast(true)}>
            <BellRing /> Nhắc nhở nhóm SV
          </Button>
          <CsvButton
            filename={`bang-diem-${mode}.csv`}
            rows={[
              ['MSSV', 'Họ tên', 'Vị trí', 'Điểm', 'Trạng thái'],
              ...pool.map((i) => {
                const st = studentOf(state, i);
                const ev = state.evaluations.find((e) => e.internshipId === i.id && e.evaluatorRole === evaluatorRole);
                return [
                  st?.code ?? '',
                  st?.name ?? '',
                  i.position,
                  ev ? ev.score.toFixed(2) : '',
                  ev?.locked ? 'Đã khóa' : 'Nháp',
                ];
              }),
            ]}
          />
          <Button size="xs" variant="outline" onClick={() => window.print()}>
            <Printer /> In PDF
          </Button>
          <NativeSelect className="w-72" aria-label="Chọn sinh viên" value={internship.id} onChange={(e) => setSelectedId(e.target.value)}>
            {pool.map((i) => (
              <option key={i.id} value={i.id}>{studentOf(state, i)?.name} · {i.position}</option>
            ))}
          </NativeSelect>
        </div>
      }
    >
      <div className="grid gap-3 lg:grid-cols-[minmax(0,1.5fr)_minmax(0,1fr)]">
        <Card>
          <CardHeader className="items-center justify-between">
            <CardTitle>
              {mode === 'reviewer'
                ? 'Phiếu chấm phản biện (GVPB)'
                : mode === 'lecturer_process'
                  ? 'Phiếu chấm điểm quá trình (TTCS)'
                  : 'Phiếu chấm báo cáo của GVHD'}
            </CardTitle>
            <Badge variant={lockedEvaluation ? 'success' : 'warning'}>{lockedEvaluation ? 'Đã khóa' : 'Chưa nộp'}</Badge>
          </CardHeader>
          <CardContent className="grid gap-3">
            {criteria.map((criterion) => (
              <div key={criterion.label} className="grid gap-1">
                <div className="flex items-center justify-between gap-2 text-body">
                  <span className="font-medium">{criterion.label}</span>
                  <span className="text-small text-muted-foreground">{criterion.weight}%</span>
                </div>
                <div className="flex items-center gap-3">
                  <input
                    type="range"
                    min={0}
                    max={10}
                    step={0.5}
                    value={scores[criterion.label] ?? 0}
                    disabled={!!lockedEvaluation}
                    onChange={(e) => setScores((s) => ({ ...s, [criterion.label]: Number(e.target.value) }))}
                    className="h-2 flex-1 accent-primary"
                    aria-label={criterion.label}
                  />
                  <span className="w-12 rounded-md bg-secondary px-2 py-1 text-center text-body font-semibold tabular-nums">{(scores[criterion.label] ?? 0).toFixed(1)}</span>
                </div>
              </div>
            ))}
            <Field label="Nhận xét tổng hợp" htmlFor="grade-comment">
              <Textarea
                id="grade-comment"
                className="min-h-24 w-full rounded-md border border-input bg-background px-3 py-2 text-control outline-none focus-visible:border-primary focus-visible:shadow-focus-field"
                value={comment}
                disabled={!!lockedEvaluation}
                onChange={(e) => setComment(e.target.value)}
                placeholder="Đánh giá thái độ, chuyên môn, báo cáo và đề xuất..."
              />
            </Field>
            <div className="flex flex-wrap items-center justify-between gap-2 rounded-lg bg-secondary/60 px-3 py-2">
              <span className="text-body text-muted-foreground">Điểm có trọng số (BR-27)</span>
              <span className="text-title font-bold tabular-nums text-primary">{total.toFixed(2)}</span>
            </div>
            {!lockedEvaluation && (
              <div className="flex justify-end gap-2">
                <Button variant="outline" onClick={() => submit(false)}>Lưu nháp</Button>
                <Button onClick={() => submit(true)}><CheckCircle2 /> Nộp điểm</Button>
              </div>
            )}
            {lockedEvaluation && (
              <div className="grid gap-2 rounded-lg border border-success/30 bg-success/5 p-3">
                <p className="m-0 text-small text-muted-foreground">Điểm đã khóa. Liên hệ Giáo vụ nếu cần mở khóa để chỉnh sửa.</p>
                {(() => {
                  const hashKind = mode === 'reviewer' ? 'reviewer_eval' : 'lecturer_eval';
                  const rec = state.evaluationHashes.find((h) => h.internshipId === internship.id && h.kind === hashKind);
                  return rec ? (
                    <div className="flex flex-wrap items-center justify-between gap-2 text-micro">
                      <span className="flex items-center gap-1 font-semibold text-success"><ShieldCheck className="size-3.5" /> Đã xác thực phiếu chấm trên chuỗi</span>
                      <span className="font-mono text-muted-foreground">{rec.txHash.slice(0, 18)}…</span>
                    </div>
                  ) : (
                    <Button
                      size="xs"
                      variant="outline"
                      className="w-fit"
                      onClick={() => void recordEvaluationHash(internship.id, hashKind, mode === 'reviewer' ? 'Phiếu phản biện' : 'Phiếu GVHD')}
                    >
                      <ShieldCheck /> Ghi mã băm xác thực phiếu chấm
                    </Button>
                  );
                })()}
              </div>
            )}
          </CardContent>
        </Card>

        <div className="grid content-start gap-3">
          <Card>
            <CardHeader><CardTitle>Điểm doanh nghiệp</CardTitle></CardHeader>
            <CardContent className="grid gap-2">
              {companyEvaluation ? (
                <>
                  <div className="flex items-center justify-between">
                    <span className="text-body text-muted-foreground">Điểm trung bình</span>
                    <ScoreCell score={companyEvaluation.score} />
                  </div>
                  {companyEvaluation.criteria.map((c) => (
                    <div key={c.label} className="flex items-center justify-between gap-2 text-small">
                      <span className="truncate text-muted-foreground">{c.label} ({c.weight}%)</span>
                      <span className="font-semibold tabular-nums">{c.score.toFixed(1)}</span>
                    </div>
                  ))}
                  <p className="m-0 mt-1 border-t pt-2 text-small text-muted-foreground">“{companyEvaluation.comment}”</p>
                </>
              ) : (
                <EmptyBlock>Doanh nghiệp chưa gửi phiếu đánh giá.</EmptyBlock>
              )}
            </CardContent>
          </Card>

          <Card>
            <CardHeader><CardTitle>Tóm tắt kỳ thực tập</CardTitle></CardHeader>
            <CardContent className="grid gap-2">
              <InfoRow label="Doanh nghiệp" value={state.companies.find((c) => c.id === internship.companyId)?.name ?? internship.companyName ?? '—'} />
              <InfoRow label="Thời gian" value={`${formatDate(internship.startDate)} – ${formatDate(internship.endDate)}`} />
              <InfoRow label="Đợt" value={state.periods.find((p) => p.id === internship.periodId)?.name ?? '—'} />
              <InfoRow label="Trạng thái" value={<InternshipStatusBadge status={internship.status} />} />
              <SectionTitle title="Nhật ký" description={`${logStats(state, internship).eligible}/${logStats(state, internship).weeks} tuần hợp lệ`} />
              <Progress value={(logStats(state, internship).eligible / Math.max(1, logStats(state, internship).weeks)) * 100} tone="success" />
            </CardContent>
          </Card>
        </div>
      </div>

      <Dialog open={openBroadcast} onOpenChange={setOpenBroadcast}>
        <DialogContent className="sm:max-w-lg">
          <DialogHeader>
            <DialogTitle>Gửi thông báo nhắc nhở nhóm sinh viên</DialogTitle>
            <DialogDescription>
              Thông báo sẽ được gửi đến toàn bộ {grading.length} sinh viên bạn đang hướng dẫn (POST /api/notifications/broadcast).
            </DialogDescription>
          </DialogHeader>
          <div className="grid gap-3">
            <Field label="Tiêu đề" htmlFor="grading-notice-title" required>
              <Input
                id="grading-notice-title"
                value={noticeTitle}
                onChange={(e) => setNoticeTitle(e.target.value)}
                placeholder="Ví dụ: Nhắc hoàn thiện báo cáo trước lịch chấm điểm"
              />
            </Field>
            <Field label="Nội dung" htmlFor="grading-notice-body" required>
              <Textarea
                id="grading-notice-body"
                className="min-h-24 w-full rounded-md border border-input bg-background px-3 py-2 text-control outline-none focus-visible:border-primary focus-visible:shadow-focus-field"
                value={noticeBody}
                onChange={(e) => setNoticeBody(e.target.value)}
                placeholder="Nhập nội dung dặn dò gửi tới sinh viên..."
              />
            </Field>
          </div>
          <DialogFooter>
            <Button variant="outline" onClick={() => setOpenBroadcast(false)}>Hủy</Button>
            <Button
              disabled={!noticeTitle.trim() || !noticeBody.trim()}
              onClick={() => {
                void sendGroupNotice(grading.map((i) => i.studentId), noticeTitle.trim(), noticeBody.trim());
                setNoticeTitle('');
                setNoticeBody('');
                setOpenBroadcast(false);
              }}
            >
              <Send /> Gửi thông báo
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </AppPage>
  );
}
