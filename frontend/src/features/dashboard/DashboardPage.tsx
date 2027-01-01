import { useEffect, useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import {
  AlertTriangle,
  ArrowRight,
  BadgeCheck,
  BarChart3,
  BriefcaseBusiness,
  Building2,
  CalendarRange,
  CheckCircle2,
  ClipboardCheck,
  ClipboardList,
  Clock,
  FileText,
  GraduationCap,
  Megaphone,
  ShieldCheck,
  UserCheck,
} from 'lucide-react';
import { AppPage, ProgressLine, Stat, TypeBadge } from '@/components/shared';
import { ApplicationStatusBadge, InternshipStatusBadge, LogStatusBadge, PostStatusBadge } from '@/components/StatusBadge';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { EmptyState } from '@/components/ui/empty-state';
import { useStore } from '@/data/store';
import { api } from '@/lib/api';
import { formatDate, formatDateTime, totalWeeks, applicationStatusLabels, roleLabels } from '@/lib/format';
import type { Internship } from '@/data/types';

interface StudentDashboardSummary {
  activeApplications: number;
  pendingOffers: number;
  missingLogs: number | null;
  unreadNotifications: number;
  current?: { isScorePublished?: boolean; finalScore?: number | null } | null;
}

interface LecturerDashboardSummary {
  students: number;
  reviewStudents: number;
  pendingLogs: number;
  pendingProposals: number;
  toGrade: number;
  toReview: number;
}

interface CompanyDashboardSummary {
  posts: number;
  openPosts: number;
  byStatus: Record<string, number>;
  pendingOffers: number;
  applications: number;
  accepted: number;
  acceptRate: number;
  activeInterns: number;
}

function useStudentData() {
  const { state, session } = useStore();
  return useMemo(() => {
    const student = state.students.find((s) => s.id === session?.userId);
    if (!student) return null;
    const internships = state.internships.filter((i) => i.studentId === student.id);
    const current =
      internships.find((i) => !['passed', 'failed', 'rejected', 'cancelled', 'draft'].includes(i.status)) ??
      internships.find((i) => i.status === 'passed');
    const logs = current ? state.logs.filter((l) => l.internshipId === current.id) : [];
    const reports = current ? state.reports.filter((r) => r.internshipId === current.id) : [];
    const applications = state.applications.filter((a) => a.studentId === student.id);
    const offers = applications.filter((a) => a.status === 'offer');
    const periods = state.periods.filter((p) => p.status === 'open');
    const certs = state.certificates.filter((c) => c.studentId === student.id);
    return { student, internships, current, logs, reports, applications, offers, periods, certs };
  }, [state, session?.userId]);
}

function StudentDashboard() {
  const { state } = useStore();
  const data = useStudentData();
  const [remote, setRemote] = useState<StudentDashboardSummary | null>(null);

  useEffect(() => {
    let alive = true;
    api
      .dashboard('student')
      .then((res) => {
        if (alive && res && typeof res === 'object') setRemote(res as StudentDashboardSummary);
      })
      .catch(() => {
        // Giữ dữ liệu tính từ store khi API chưa sẵn sàng.
      });
    return () => {
      alive = false;
    };
  }, []);

  if (!data) return null;
  const { student, current, logs, reports, applications, offers, periods, certs } = data;

  const period = current ? state.periods.find((p) => p.id === current.periodId) : null;
  const company = current ? state.companies.find((c) => c.id === current.companyId) : undefined;
  const lecturer = current ? state.lecturers.find((l) => l.id === current.lecturerId) : undefined;
  const weeksNeeded = current ? totalWeeks(current.startDate, current.endDate) : 0;
  const approvedLogs = logs.filter((l) => ['approved', 'confirmed', 'submitted', 'late'].includes(l.status)).length;
  const missingLogs = remote?.missingLogs ?? Math.max(0, weeksNeeded - logs.length);
  const pendingLogs = logs.filter((l) => ['submitted', 'late', 'revision'].includes(l.status));
  const outline = reports.find((r) => r.type === 'outline');
  const finalReport = reports.find((r) => r.type === 'final');
  const activeApplications = applications.filter((a) => !['accepted', 'rejected', 'withdrawn', 'expired'].includes(a.status));
  const activeAppCount = remote?.activeApplications ?? activeApplications.length;
  const pendingOfferCount = remote?.pendingOffers ?? offers.length;
  const publishedScore =
    remote?.current?.isScorePublished && remote.current.finalScore != null
      ? Number(remote.current.finalScore)
      : current?.published
        ? current.finalScore
        : undefined;
  const isScorePublished = Boolean(remote?.current?.isScorePublished ?? current?.published);
  const passedCert = certs.find((c) => c.status === 'confirmed');

  const todos: { title: string; detail: string; to: string; tone: 'warning' | 'info' | 'success' }[] = [];
  if (!current || current.status === 'draft' || current.status === 'revision') {
    todos.push({ title: 'Hoàn thiện đăng ký thực tập', detail: 'Chọn đợt và gửi hồ sơ trước hạn.', to: '/app/dang-ky', tone: 'warning' });
  }
  if (offers.length > 0) {
    todos.push({
      title: `Bạn có ${offers.length} đề nghị nhận thực tập`,
      detail: 'Phản hồi trong 3 ngày để không bị hết hạn.',
      to: '/app/don-ung-tuyen',
      tone: 'warning',
    });
  }
  if (current && pendingLogs.length > 0) {
    todos.push({
      title: `${pendingLogs.length} nhật ký cần xử lý`,
      detail: 'Có nhật ký đang chờ nhận xét hoặc cần bổ sung.',
      to: '/app/nhat-ky',
      tone: 'info',
    });
  }
  if (current && !finalReport && current.status !== 'passed') {
    todos.push({ title: 'Nộp báo cáo cuối', detail: 'Chỉ mở khi đã nộp tối thiểu 80% nhật ký.', to: '/app/bao-cao', tone: 'warning' });
  }
  if (outline?.status === 'revision') {
    todos.push({ title: 'Chỉnh sửa đề cương', detail: outline.comment ?? 'Giảng viên yêu cầu bổ sung.', to: '/app/bao-cao', tone: 'warning' });
  }
  if (passedCert) {
    const shortId = passedCert.recordId.length > 20 ? `${passedCert.recordId.slice(0, 10)}…${passedCert.recordId.slice(-6)}` : passedCert.recordId;
    todos.push({ title: 'Chứng nhận số đã sẵn sàng', detail: `${shortId} · ${formatDate(passedCert.issuedAt)}`, to: '/app/chung-nhan-cua-toi', tone: 'success' });
  }
  if (todos.length === 0) {
    todos.push({ title: 'Mọi việc đang đúng tiến độ', detail: 'Theo dõi thông báo để không bỏ lỡ hạn nộp.', to: '/app/nhat-ky', tone: 'success' });
  }

  return (
    <AppPage
      wide
      title={`Xin chào, ${student.name}`}
      description={`${student.className} · ${student.major} · ${student.credits} tín chỉ`}
      actions={
        <Button size="toolbar" asChild>
          <Link to="/app/tin-thuc-tap"><BriefcaseBusiness /> Tìm nơi thực tập</Link>
        </Button>
      }
    >
      <section className="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
        <Stat label="Đợt đang mở" value={periods.length} unit="đợt" description={`Hạn gần nhất ${periods[0] ? formatDate(periods[0].registerEnd) : '—'}`} onClick={() => undefined} />
        <Stat label="Tiến độ nhật ký" value={weeksNeeded ? Math.round((approvedLogs / weeksNeeded) * 100) : 0} unit="%" description={`${approvedLogs}/${weeksNeeded} tuần`} />
        <Stat label="Đơn đang xử lý" value={activeAppCount} unit="đơn" description={`${applications.length} đơn đã nộp · ${pendingOfferCount} đề nghị`} />
        <Stat
          label={isScorePublished ? 'Điểm tổng kết' : 'Chứng nhận số'}
          value={isScorePublished ? (publishedScore !== undefined ? publishedScore.toFixed(1) : '—') : certs.filter((c) => c.status === 'confirmed').length}
          unit={isScorePublished ? '/10' : 'bản'}
          description={isScorePublished ? (publishedScore !== undefined && publishedScore >= 5 ? 'Đạt yêu cầu' : 'Chưa đạt') : 'Đã xác nhận blockchain'}
          highlight
        />
      </section>

      <div className="grid gap-3 lg:grid-cols-[minmax(0,1.6fr)_minmax(0,1fr)]">
        <Card>
          <CardHeader className="items-center justify-between">
            <CardTitle>Thực tập hiện tại</CardTitle>
            {current && <InternshipStatusBadge status={current.status} />}
          </CardHeader>
          <CardContent className="grid gap-3">
            {current && company ? (
              <>
                <div className="flex items-start gap-3">
                  <span className="grid size-12 flex-none place-items-center rounded-xl border border-primary/15 bg-accent text-lead font-bold text-primary">
                    {company.logoText}
                  </span>
                  <div className="min-w-0">
                    <strong className="block text-title leading-snug">{current.position}</strong>
                    <span className="text-body text-muted-foreground">{company.name}</span>
                    <div className="mt-1 flex flex-wrap gap-1.5">
                      <TypeBadge type={period?.type ?? 'TTCS'} />
                      <Badge variant="secondary">{current.source === 'application' ? 'Qua ứng tuyển' : current.source === 'self' ? 'Tự liên hệ' : 'Khoa phân công'}</Badge>
                    </div>
                  </div>
                </div>
                <dl className="grid gap-2 text-body sm:grid-cols-2">
                  <div><dt className="text-small text-muted-foreground">Thời gian</dt><dd className="m-0 font-medium">{formatDate(current.startDate)} – {formatDate(current.endDate)}</dd></div>
                  <div><dt className="text-small text-muted-foreground">Giảng viên hướng dẫn</dt><dd className="m-0 font-medium">{lecturer?.name ?? 'Chưa phân công'}</dd></div>
                  <div><dt className="text-small text-muted-foreground">Mentor tại doanh nghiệp</dt><dd className="m-0 font-medium">{current.mentorName || '—'}</dd></div>
                  <div><dt className="text-small text-muted-foreground">Đợt thực tập</dt><dd className="m-0 font-medium">{period?.name ?? period?.type ?? '—'}</dd></div>
                </dl>
                <ProgressLine
                  value={weeksNeeded ? (approvedLogs / weeksNeeded) * 100 : 0}
                  tone={approvedLogs / Math.max(1, weeksNeeded) >= 0.8 ? 'success' : 'warning'}
                  label={<><span>Nhật ký đã nộp</span><span>{approvedLogs}/{weeksNeeded} tuần · thiếu {missingLogs}</span></>}
                />
                <div className="flex flex-wrap gap-2">
                  <Button size="sm" asChild><Link to="/app/nhat-ky"><ClipboardCheck /> Nhật ký tuần</Link></Button>
                  <Button size="sm" variant="outline" asChild><Link to="/app/bao-cao"><FileText /> Báo cáo</Link></Button>
                  <Button size="sm" variant="ghost" asChild><Link to="/app/ket-qua">Kết quả <ArrowRight /></Link></Button>
                </div>
              </>
            ) : (
              <EmptyState
                title="Chưa có đăng ký thực tập"
                description="Chọn đợt đang mở để bắt đầu đăng ký nơi thực tập."
                action={<Button asChild><Link to="/app/dang-ky">Đăng ký thực tập</Link></Button>}
              />
            )}
          </CardContent>
        </Card>

        <Card>
          <CardHeader><CardTitle>Việc cần làm</CardTitle></CardHeader>
          <CardContent className="grid gap-2">
            {todos.slice(0, 5).map((todo) => (
              <Link
                key={todo.title}
                to={todo.to}
                className="flex items-start gap-2.5 rounded-lg border px-3 py-2.5 text-inherit no-underline transition-colors hover:border-primary/40 hover:bg-accent"
              >
                <span className={`mt-0.5 [&_svg]:size-4 ${todo.tone === 'warning' ? 'text-warning' : todo.tone === 'success' ? 'text-success' : 'text-info'}`}>
                  {todo.tone === 'warning' ? <AlertTriangle /> : todo.tone === 'success' ? <CheckCircle2 /> : <Clock />}
                </span>
                <span className="min-w-0 flex-1">
                  <span className="block text-body font-semibold">{todo.title}</span>
                  <span className="block break-words text-small text-muted-foreground">{todo.detail}</span>
                </span>
                <ArrowRight className="mt-0.5 size-4 flex-none text-muted-foreground" />
              </Link>
            ))}
          </CardContent>
        </Card>
      </div>

      <div className="grid gap-3 lg:grid-cols-[minmax(0,1.3fr)_minmax(0,1fr)]">
        <Card>
          <CardHeader className="items-center justify-between">
            <CardTitle>Đơn ứng tuyển gần đây</CardTitle>
            <Button size="sm" variant="ghost" asChild><Link to="/app/don-ung-tuyen">Xem tất cả</Link></Button>
          </CardHeader>
          <CardContent className="grid gap-2">
            {applications.length === 0 ? (
              <EmptyState title="Chưa có đơn ứng tuyển" description="Tìm tin phù hợp và ứng tuyển ngay." action={<Button size="sm" asChild><Link to="/app/tin-thuc-tap">Tìm tin</Link></Button>} />
            ) : (
              applications.slice(0, 4).map((app) => {
                const job = state.jobs.find((j) => j.id === app.jobPostId);
                const comp = job ? state.companies.find((c) => c.id === job.companyId) : undefined;
                return (
                  <div key={app.id} className="flex items-center gap-2.5 rounded-lg border px-3 py-2">
                    <span className="grid size-8 flex-none place-items-center rounded-md bg-secondary text-small font-bold text-primary">{comp?.logoText ?? 'DN'}</span>
                    <div className="min-w-0 flex-1">
                      <div className="truncate text-body font-semibold">{job?.title ?? app.jobTitle ?? 'Tin đã gỡ'}</div>
                      <div className="text-small text-muted-foreground">{comp?.shortName ?? app.companyName} · {formatDate(app.appliedAt)}</div>
                    </div>
                    <ApplicationStatusBadge status={app.status} />
                  </div>
                );
              })
            )}
          </CardContent>
        </Card>

        <Card>
          <CardHeader><CardTitle>Thông báo của bạn</CardTitle></CardHeader>
          <CardContent className="grid gap-2">
            {state.notifications.filter((n) => n.userId === student.id).slice(0, 4).map((n) => (
              <div key={n.id} className="rounded-lg border px-3 py-2">
                <div className="flex items-start justify-between gap-2">
                  <strong className="text-body font-semibold">{n.title}</strong>
                  {!n.read && <span className="mt-1 size-1.5 flex-none rounded-full bg-primary" aria-label="Chưa đọc" />}
                </div>
                <p className="m-0 mt-0.5 text-small text-muted-foreground">{n.body}</p>
                <span className="text-micro text-muted-foreground">{formatDateTime(n.time)}</span>
              </div>
            ))}
          </CardContent>
        </Card>
      </div>
    </AppPage>
  );
}

function internshipProgress(state: ReturnType<typeof useStore>['state'], internship: Internship) {
  const weeks = totalWeeks(internship.startDate, internship.endDate);
  const logs = state.logs.filter((l) => l.internshipId === internship.id);
  const eligible = logs.filter((l) => ['approved', 'confirmed', 'submitted', 'late'].includes(l.status));
  return { weeks, logs, eligible };
}

function LecturerDashboard() {
  const { state, session } = useStore();
  const [remote, setRemote] = useState<LecturerDashboardSummary | null>(null);

  useEffect(() => {
    let alive = true;
    api
      .dashboard('lecturer')
      .then((res) => {
        if (alive && res && typeof res === 'object') setRemote(res as LecturerDashboardSummary);
      })
      .catch(() => {
        // Giữ dữ liệu tính từ store khi API chưa sẵn sàng.
      });
    return () => {
      alive = false;
    };
  }, []);

  const data = useMemo(() => {
    const internships = state.internships.filter((i) => i.lecturerId === session?.userId);
    const reviewInternships = state.internships.filter((i) => i.reviewerId === session?.userId && ['active', 'grading', 'approved'].includes(i.status));
    const active = internships.filter((i) => ['active', 'grading', 'approved'].includes(i.status));
    const students = state.students.filter((s) => internships.some((i) => i.studentId === s.id));
    const pendingLogs = state.logs.filter(
      (l) => internships.some((i) => i.id === l.internshipId) && ['submitted', 'late'].includes(l.status),
    );
    const outlines = state.reports.filter(
      (r) => r.type === 'outline' && r.status === 'pending' && internships.some((i) => i.id === r.internshipId),
    );
    const toGrade = internships.filter((i) => i.status === 'grading' && !state.evaluations.some((e) => e.internshipId === i.id && e.evaluatorRole === 'lecturer' && e.locked));
    const laggingById = new Map(state.laggingStudents.map((x) => [x.internshipId, x.missingLogs]));
    const slow = active
      .filter((internship) => (laggingById.get(internship.id) ?? 0) >= 2)
      .map((internship) => {
        const student = state.students.find((s) => s.id === internship.studentId);
        const { weeks, eligible } = internshipProgress(state, internship);
        return { internship, student, weeks, eligible, missing: laggingById.get(internship.id) ?? 0 };
      })
      .sort((a, b) => b.missing - a.missing);
    return { internships, reviewInternships, active, students, pendingLogs, outlines, toGrade, slow };
  }, [state, session?.userId]);

  return (
    <AppPage
      wide
      title={`Xin chào, ${session?.name ?? ''}`}
      description={`${roleLabels.lecturer} · ${remote?.students ?? data.students.length} SV hướng dẫn · ${remote?.reviewStudents ?? data.reviewInternships.length} SV phản biện`}
      actions={<Button size="toolbar" asChild><Link to="/app/duyet-nhat-ky"><ClipboardList /> Nhật ký chờ xem</Link></Button>}
    >
      <section className="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
        <Stat label="Sinh viên hướng dẫn" value={remote?.students ?? data.students.length} unit="SV" description={`${data.active.length} đang thực tập`} />
        <Stat label="Nhật ký chờ xem" value={remote?.pendingLogs ?? data.pendingLogs.length} unit="bản" description="Cần nhận xét trong tuần" onClick={() => undefined} />
        <Stat label="Đề cương chờ duyệt" value={remote?.pendingProposals ?? data.outlines.length} unit="bản" description="Duyệt hoặc yêu cầu sửa" />
        <Stat
          label="Cần chấm điểm"
          value={(remote?.toGrade ?? data.toGrade.length) + (remote?.toReview ?? 0)}
          unit="SV"
          description={remote ? `${remote.toGrade} hướng dẫn · ${remote.toReview} phản biện` : 'Đã hết hạn nộp báo cáo'}
          highlight
        />
      </section>

      <div className="grid gap-3 lg:grid-cols-[minmax(0,1.3fr)_minmax(0,1fr)]">
        <Card>
          <CardHeader className="items-center justify-between">
            <CardTitle>Cảnh báo chậm tiến độ</CardTitle>
            <Badge variant={data.slow.length > 0 ? 'warning' : 'success'}>{data.slow.length > 0 ? `${data.slow.length} sinh viên` : 'Không có'}</Badge>
          </CardHeader>
          <CardContent className="grid gap-2">
            {data.slow.length === 0 ? (
              <p className="m-0 rounded-lg bg-success/10 px-3 py-3 text-body text-success">Tất cả sinh viên đang nộp nhật ký đúng tiến độ.</p>
            ) : (
              data.slow.map(({ internship, student, weeks, eligible, missing }) => (
                <div key={internship.id} className="flex items-center gap-3 rounded-lg border border-warning/30 bg-warning/5 px-3 py-2.5">
                  <AlertTriangle className="size-4 flex-none text-warning" />
                  <div className="min-w-0 flex-1">
                    <Link to={`/app/sinh-vien/${student?.id}`} className="text-body font-semibold text-foreground no-underline hover:text-primary">{student?.name}</Link>
                    <div className="text-small text-muted-foreground">{student?.code} · {state.companies.find((c) => c.id === internship.companyId)?.shortName} · thiếu {missing} tuần</div>
                  </div>
                  <div className="w-24 flex-none">
                    <ProgressLine value={(eligible.length / weeks) * 100} tone="warning" />
                    <span className="mt-0.5 block text-right text-micro text-muted-foreground">{eligible.length}/{weeks}</span>
                  </div>
                </div>
              ))
            )}
          </CardContent>
        </Card>

        <Card>
          <CardHeader className="items-center justify-between">
            <CardTitle>Chờ xử lý</CardTitle>
            <Button size="sm" variant="ghost" asChild><Link to="/app/duyet-nhat-ky">Mở danh sách</Link></Button>
          </CardHeader>
          <CardContent className="grid gap-2">
            {data.pendingLogs.slice(0, 5).map((log) => {
              const internship = state.internships.find((i) => i.id === log.internshipId);
              const student = state.students.find((s) => s.id === internship?.studentId);
              return (
                <Link key={log.id} to="/app/duyet-nhat-ky" className="flex items-center gap-2.5 rounded-lg border px-3 py-2 text-inherit no-underline hover:bg-accent">
                  <span className="grid size-8 flex-none place-items-center rounded-md bg-secondary text-small font-bold text-primary">{student?.name.slice(0, 2)}</span>
                  <div className="min-w-0 flex-1">
                    <div className="truncate text-body font-semibold">{student?.name} · Tuần {log.weekNo}</div>
                    <div className="truncate text-small text-muted-foreground">{log.content}</div>
                  </div>
                  <LogStatusBadge status={log.status} />
                </Link>
              );
            })}
            {data.pendingLogs.length === 0 && <p className="m-0 text-body text-muted-foreground">Không có nhật ký chờ xem.</p>}
          </CardContent>
        </Card>
      </div>

      <Card>
        <CardHeader className="items-center justify-between">
          <CardTitle>Sinh viên đang hướng dẫn</CardTitle>
          <Button size="sm" variant="outline" asChild><Link to="/app/sinh-vien">Quản lý sinh viên <ArrowRight /></Link></Button>
        </CardHeader>
        <CardContent>
          <div className="grid gap-2 sm:grid-cols-2 xl:grid-cols-3">
            {data.active.slice(0, 6).map((internship) => {
              const student = state.students.find((s) => s.id === internship.studentId);
              const company = state.companies.find((c) => c.id === internship.companyId);
              const { weeks, eligible } = internshipProgress(state, internship);
              return (
                <Link key={internship.id} to={`/app/sinh-vien/${student?.id}`} className="rounded-lg border p-3 text-inherit no-underline transition-colors hover:border-primary/40 hover:bg-accent">
                  <div className="flex items-center justify-between gap-2">
                    <strong className="truncate text-body font-semibold">{student?.name}</strong>
                    <span className="text-small font-semibold tabular-nums">{Math.round((eligible.length / weeks) * 100)}%</span>
                  </div>
                  <div className="mt-0.5 truncate text-small text-muted-foreground">{company?.shortName} · {internship.position}</div>
                  <ProgressLine value={(eligible.length / weeks) * 100} tone={eligible.length / weeks >= 0.8 ? 'success' : 'warning'} />
                  <div className="mt-1 flex items-center justify-between text-micro text-muted-foreground">
                    <span>{eligible.length}/{weeks} nhật ký</span>
                    <InternshipStatusBadge status={internship.status} />
                  </div>
                </Link>
              );
            })}
          </div>
        </CardContent>
      </Card>
    </AppPage>
  );
}

function EmployerDashboard() {
  const { state, session } = useStore();
  const [remote, setRemote] = useState<CompanyDashboardSummary | null>(null);
  const company = state.companies.find((c) => c.id === session?.userId);

  useEffect(() => {
    let alive = true;
    api
      .dashboard('company')
      .then((res) => {
        if (alive && res && typeof res === 'object') setRemote(res as CompanyDashboardSummary);
      })
      .catch(() => {
        // Giữ dữ liệu tính từ store khi API chưa sẵn sàng.
      });
    return () => {
      alive = false;
    };
  }, []);

  const data = useMemo(() => {
    const jobs = state.jobs.filter((j) => j.companyId === company?.id);
    const jobIds = jobs.map((j) => j.id);
    const applications = state.applications.filter((a) => jobIds.includes(a.jobPostId));
    const interns = state.internships.filter((i) => i.companyId === company?.id && ['active', 'grading', 'approved'].includes(i.status));
    const due = interns.filter((i) => !state.evaluations.some((e) => e.internshipId === i.id && e.evaluatorRole === 'company' && e.locked));
    const byStatus = remote?.byStatus ?? {};
    const pipeline = {
      sent: Number(byStatus.Sent ?? applications.filter((a) => a.status === 'sent').length),
      review: Number(byStatus.UnderReview ?? applications.filter((a) => a.status === 'review').length),
      interview: Number(byStatus.Interview ?? applications.filter((a) => a.status === 'interview').length),
      offer: Number(remote?.pendingOffers ?? byStatus.Offered ?? applications.filter((a) => a.status === 'offer').length),
    };
    return { jobs, applications, interns, due, pipeline };
  }, [state, company?.id, remote]);

  if (!company) return null;

  return (
    <AppPage
      wide
      title={`Xin chào, ${session?.name ?? ''}`}
      description={`${company.name} · ${company.field}`}
      actions={<Button size="toolbar" asChild><Link to="/app/tin-tuyen-dung"><Megaphone /> Quản lý tin</Link></Button>}
    >
      <section className="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
        <Stat label="Tin đang tuyển" value={remote?.openPosts ?? data.jobs.filter((j) => j.status === 'open').length} unit="tin" description={`${remote?.posts ?? data.jobs.length} tin tổng cộng`} />
        <Stat label="Đơn ứng tuyển" value={remote?.applications ?? data.applications.length} unit="đơn" description={remote ? `${remote.accepted} đã nhận (${remote.acceptRate}%)` : `${data.pipeline.sent} đơn mới chờ xem`} />
        <Stat label="Thực tập sinh" value={remote?.activeInterns ?? data.interns.filter((i) => i.status === 'active').length} unit="SV" description={`${data.interns.length} đang theo dõi`} />
        <Stat label="Cần đánh giá" value={data.due.length} unit="SV" description="Hạn chấm trước khi kết thúc 7 ngày" highlight />
      </section>

      <div className="grid gap-3 lg:grid-cols-[minmax(0,1fr)_minmax(0,1fr)]">
        <Card>
          <CardHeader className="items-center justify-between">
            <CardTitle>Phễu ứng viên</CardTitle>
            <Button size="sm" variant="ghost" asChild><Link to="/app/ung-vien">Xử lý ứng viên</Link></Button>
          </CardHeader>
          <CardContent className="grid gap-3">
            {(['sent', 'review', 'interview', 'offer'] as const).map((key) => {
              const max = Math.max(1, ...Object.values(data.pipeline));
              return (
                <div key={key} className="grid gap-1">
                  <div className="flex items-center justify-between text-body">
                    <span>{applicationStatusLabels[key]}</span>
                    <strong className="tabular-nums">{data.pipeline[key]}</strong>
                  </div>
                  <ProgressLine value={(data.pipeline[key] / max) * 100} tone={key === 'offer' ? 'success' : 'primary'} />
                </div>
              );
            })}
          </CardContent>
        </Card>

        <Card>
          <CardHeader className="items-center justify-between">
            <CardTitle>Đơn mới nhất</CardTitle>
            <Badge variant="warning">{data.pipeline.sent} chờ xem</Badge>
          </CardHeader>
          <CardContent className="grid gap-2">
            {data.applications.filter((a) => ['sent', 'review'].includes(a.status)).length === 0 ? (
              <p className="m-0 text-body text-muted-foreground">Chưa có đơn mới chờ xem xét.</p>
            ) : (
              data.applications.filter((a) => ['sent', 'review'].includes(a.status)).slice(0, 5).map((app) => {
                const student = state.students.find((s) => s.id === app.studentId);
                const job = state.jobs.find((j) => j.id === app.jobPostId);
                return (
                  <div key={app.id} className="flex items-center gap-2.5 rounded-lg border px-3 py-2">
                    <span className="grid size-8 flex-none place-items-center rounded-md bg-secondary text-small font-bold text-primary">{student?.name.slice(0, 2)}</span>
                    <div className="min-w-0 flex-1">
                      <div className="truncate text-body font-semibold">{student?.name}</div>
                      <div className="truncate text-small text-muted-foreground">{job?.title}</div>
                    </div>
                    <ApplicationStatusBadge status={app.status} />
                  </div>
                );
              })
            )}
          </CardContent>
        </Card>
      </div>

      <div className="grid gap-3 lg:grid-cols-2">
        <Card>
          <CardHeader><CardTitle>Hiệu quả tin tuyển dụng</CardTitle></CardHeader>
          <CardContent className="grid gap-2">
            {data.jobs.filter((j) => ['open', 'full', 'pending'].includes(j.status)).slice(0, 5).map((job) => {
              const count = state.applications.filter((a) => a.jobPostId === job.id).length;
              return (
                <div key={job.id} className="grid gap-1 rounded-lg border px-3 py-2">
                  <div className="flex items-start justify-between gap-2">
                    <strong className="text-body font-semibold">{job.title}</strong>
                    <PostStatusBadge status={job.status} />
                  </div>
                  <div className="flex items-center justify-between text-small text-muted-foreground">
                    <span>{count} đơn · {job.accepted}/{job.quota} chỉ tiêu</span>
                    <span>Hạn {formatDate(job.deadline)}</span>
                  </div>
                  <ProgressLine value={(job.accepted / job.quota) * 100} tone={job.accepted >= job.quota ? 'success' : 'primary'} />
                </div>
              );
            })}
          </CardContent>
        </Card>

        <Card>
          <CardHeader className="items-center justify-between">
            <CardTitle>Việc cần làm</CardTitle>
            <span className="text-small text-muted-foreground">Cập nhật hôm nay</span>
          </CardHeader>
          <CardContent className="grid gap-2">
            {[
              {
                icon: <UserCheck />,
                title: `${data.pipeline.sent} đơn mới cần xem xét`,
                detail: 'Chuyển sang “Đang xem xét” hoặc mời phỏng vấn.',
                to: '/app/ung-vien',
              },
              {
                icon: <FileText />,
                title: `${data.due.length} thực tập sinh chờ đánh giá`,
                detail: 'Phiếu đánh giá mở trước ngày kết thúc 7 ngày.',
                to: '/app/danh-gia',
              },
              {
                icon: <Megaphone />,
                title: 'Tin nháp chưa gửi duyệt',
                detail: 'Hoàn thiện mô tả và gửi Giáo vụ duyệt.',
                to: '/app/tin-tuyen-dung',
              },
              {
                icon: <Building2 />,
                title: 'Cập nhật hồ sơ doanh nghiệp',
                detail: 'Logo, giới thiệu và thông tin liên hệ hiển thị với sinh viên.',
                to: '/app/doanh-nghiep',
              },
            ].map((todo) => (
              <Link key={todo.title} to={todo.to} className="flex items-center gap-2.5 rounded-lg border px-3 py-2.5 text-inherit no-underline hover:bg-accent">
                <span className="grid size-8 flex-none place-items-center rounded-md bg-accent text-primary [&_svg]:size-4">{todo.icon}</span>
                <span className="min-w-0 flex-1">
                  <span className="block text-body font-semibold">{todo.title}</span>
                  <span className="block break-words text-small text-muted-foreground">{todo.detail}</span>
                </span>
                <ArrowRight className="size-4 flex-none text-muted-foreground" />
              </Link>
            ))}
          </CardContent>
        </Card>
      </div>
    </AppPage>
  );
}

function AdminDashboard() {
  const { state, session } = useStore();
  const data = useMemo(() => {
    const pendingRegs = state.internships.filter((i) => i.status === 'pending');
    const revisionRegs = state.internships.filter((i) => i.status === 'revision');
    const pendingCompanies = state.companies.filter((c) => c.status === 'pending');
    const pendingPosts = state.jobs.filter((j) => j.status === 'pending');
    const toGrade = state.internships.filter((i) => i.status === 'grading');
    const toPublish = state.internships.filter((i) => i.scoreLocked && !i.published);
    const failedTx = state.certificates.filter((c) => c.status === 'failed' || c.status === 'queued');
    const openPeriods = state.periods.filter((p) => p.status === 'open');
    const total = state.internships.filter((i) => !['draft', 'cancelled'].includes(i.status));
    return { pendingRegs, revisionRegs, pendingCompanies, pendingPosts, toGrade, toPublish, failedTx, openPeriods, total };
  }, [state]);

  const scoreBuckets = useMemo(() => {
    const scores = state.internships.filter((i) => i.finalScore !== undefined).map((i) => i.finalScore!);
    return [
      { label: 'Xuất sắc (9–10)', value: scores.filter((s) => s >= 9).length, tone: 'bg-success' },
      { label: 'Giỏi (8–8.9)', value: scores.filter((s) => s >= 8 && s < 9).length, tone: 'bg-primary' },
      { label: 'Khá (6.5–7.9)', value: scores.filter((s) => s >= 6.5 && s < 8).length, tone: 'bg-info' },
      { label: 'Trung bình (5–6.4)', value: scores.filter((s) => s >= 5 && s < 6.5).length, tone: 'bg-warning' },
      { label: 'Chưa đạt (<5)', value: scores.filter((s) => s < 5).length, tone: 'bg-destructive' },
    ];
  }, [state.internships]);

  const maxBucket = Math.max(1, ...scoreBuckets.map((b) => b.value));

  return (
    <AppPage
      wide
      title="Tổng quan Giáo vụ"
      description={`${data.openPeriods.length} đợt đang mở · ${data.total.length} hồ sơ thực tập trong hệ thống`}
      actions={<Button size="toolbar" asChild><Link to="/app/dot-thuc-tap"><CalendarRange /> Quản lý đợt</Link></Button>}
    >
      <section className="grid gap-3 sm:grid-cols-2 xl:grid-cols-3 2xl:grid-cols-6">
        <Stat label="Đăng ký chờ duyệt" value={data.pendingRegs.length} unit="hồ sơ" description={`${data.revisionRegs.length} cần bổ sung`} highlight />
        <Stat label="Doanh nghiệp chờ xác thực" value={data.pendingCompanies.length} unit="DN" description="Kiểm tra mã số thuế" />
        <Stat label="Tin chờ duyệt" value={data.pendingPosts.length} unit="tin" description="Đăng bởi doanh nghiệp" />
        <Stat label="Chờ công bố điểm" value={data.toPublish.length} unit="SV" description={`${data.toGrade.length} đang chấm`} />
        <Stat label="Giao dịch blockchain" value={data.failedTx.length} unit="bản ghi" description="Lỗi hoặc đang chờ" />
        <Stat label="Đợt đang mở" value={data.openPeriods.length} unit="đợt" description={data.openPeriods.map((p) => p.type).join(' · ') || undefined} />
      </section>

      <div className="grid gap-3 lg:grid-cols-[minmax(0,1.2fr)_minmax(0,1fr)]">
        <Card>
          <CardHeader><CardTitle>Hàng đợi cần xử lý</CardTitle></CardHeader>
          <CardContent className="grid gap-2 sm:grid-cols-2">
            {[
              { icon: <ClipboardCheck />, title: 'Duyệt đăng ký thực tập', count: data.pendingRegs.length, to: '/app/duyet-dang-ky', tone: 'warning' },
              { icon: <Building2 />, title: 'Xác thực doanh nghiệp', count: data.pendingCompanies.length, to: '/app/duyet-doanh-nghiep', tone: 'info' },
              { icon: <Megaphone />, title: 'Duyệt tin tuyển dụng', count: data.pendingPosts.length, to: '/app/duyet-doanh-nghiep', tone: 'info' },
              { icon: <BarChart3 />, title: 'Công bố điểm', count: data.toPublish.length, to: '/app/diem', tone: 'success' },
              { icon: <ShieldCheck />, title: 'Xử lý giao dịch lỗi', count: data.failedTx.length, to: '/app/chung-nhan', tone: 'destructive' },
              { icon: <GraduationCap />, title: 'Phân công GVHD', count: data.pendingRegs.filter((i) => !i.lecturerId).length, to: '/app/phan-cong', tone: 'warning' },
            ].map((item) => (
              <Link key={item.title} to={item.to} className="flex items-center gap-2.5 rounded-lg border px-3 py-2.5 text-inherit no-underline transition-colors hover:border-primary/40 hover:bg-accent">
                <span className={`grid size-9 flex-none place-items-center rounded-md [&_svg]:size-4 ${item.tone === 'warning' ? 'bg-warning/10 text-warning' : item.tone === 'destructive' ? 'bg-destructive/10 text-destructive' : item.tone === 'success' ? 'bg-success/10 text-success' : 'bg-accent text-primary'}`}>{item.icon}</span>
                <span className="min-w-0 flex-1 text-body font-semibold">{item.title}</span>
                <span className="text-lead font-bold tabular-nums">{item.count}</span>
              </Link>
            ))}
          </CardContent>
        </Card>

        <Card>
          <CardHeader className="items-center justify-between">
            <CardTitle>Phổ điểm hiện tại</CardTitle>
            <Badge variant="outline">{state.internships.filter((i) => i.finalScore !== undefined).length} hồ sơ có điểm</Badge>
          </CardHeader>
          <CardContent className="grid gap-2.5">
            {scoreBuckets.map((bucket) => (
              <div key={bucket.label} className="grid gap-1">
                <div className="flex items-center justify-between text-small">
                  <span className="text-muted-foreground">{bucket.label}</span>
                  <span className="font-semibold tabular-nums">{bucket.value}</span>
                </div>
                <div className="h-2 overflow-hidden rounded-full bg-muted">
                  <div className={`h-full rounded-full ${bucket.tone}`} style={{ width: `${(bucket.value / maxBucket) * 100}%` }} />
                </div>
              </div>
            ))}
            <Button variant="outline" size="sm" className="mt-1" asChild><Link to="/app/thong-ke">Xem báo cáo thống kê <ArrowRight /></Link></Button>
          </CardContent>
        </Card>
      </div>

      <div className="grid gap-3 lg:grid-cols-[minmax(0,1.3fr)_minmax(0,1fr)]">
        <Card>
          <CardHeader className="items-center justify-between">
            <CardTitle>Đợt thực tập</CardTitle>
            <Button size="sm" variant="ghost" asChild><Link to="/app/dot-thuc-tap">Cấu hình</Link></Button>
          </CardHeader>
          <CardContent className="grid gap-2">
            {state.periods.slice(0, 4).map((period) => (
              <div key={period.id} className="flex flex-wrap items-center gap-2 rounded-lg border px-3 py-2">
                <TypeBadge type={period.type} />
                <div className="min-w-0 flex-1">
                  <div className="truncate text-body font-semibold">{period.name}</div>
                  <div className="text-small text-muted-foreground">{formatDate(period.registerStart)} – {formatDate(period.registerEnd)} · ≥ {period.minCredits} TC</div>
                </div>
                <Badge variant={period.status === 'open' ? 'success' : period.status === 'upcoming' ? 'outline' : 'secondary'} dot>
                  {period.status === 'open' ? 'Đang mở' : period.status === 'upcoming' ? 'Sắp mở' : 'Đã đóng'}
                </Badge>
              </div>
            ))}
          </CardContent>
        </Card>

        <Card>
          <CardHeader><CardTitle>Thông báo hệ thống</CardTitle></CardHeader>
          <CardContent className="grid gap-2">
            {state.notifications.filter((n) => n.userId === session?.userId).slice(0, 5).map((n) => (
              <div key={n.id} className="rounded-lg border px-3 py-2">
                <strong className="block text-body font-semibold">{n.title}</strong>
                <p className="m-0 text-small text-muted-foreground">{n.body}</p>
                <span className="text-micro text-muted-foreground">{formatDateTime(n.time)}</span>
              </div>
            ))}
          </CardContent>
        </Card>
      </div>

      <div className="flex flex-wrap items-center justify-between gap-2 rounded-lg border bg-secondary/40 px-4 py-3">
        <div className="flex items-center gap-2 text-body text-muted-foreground">
          <BadgeCheck className="size-4 text-success" /> Dữ liệu vận hành đồng bộ trực tiếp với SQL Server, Qdrant Vector DB và Blockchain Polygon Amoy.
        </div>
        <span className="text-small text-muted-foreground">Cập nhật: {formatDateTime(new Date().toISOString())}</span>
      </div>
    </AppPage>
  );
}

export function DashboardPage() {
  const { session } = useStore();
  if (session?.role === 'student') return <StudentDashboard />;
  if (session?.role === 'lecturer') return <LecturerDashboard />;
  if (session?.role === 'employer') return <EmployerDashboard />;
  return <AdminDashboard />;
}
