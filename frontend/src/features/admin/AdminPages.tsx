import { useCallback, useEffect, useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import {
  AlertTriangle,
  ArrowRight,
  CheckCircle2,
  Download,
  Plus,
  RefreshCw,
  Search,
  ShieldCheck,
  Trash2,
  Upload,
  Wallet,
} from 'lucide-react';
import { AppPage, CsvButton, EmptyBlock, Field, InfoRow, ProgressLine, ScoreCell, Stat, TypeBadge } from '@/components/shared';
import { ExtractionComparisonPanel } from '@/components/ExtractionComparisonPanel';
import { CertificateStatusBadge, CompanyStatusBadge, InternshipStatusBadge, PeriodStatusBadge, PostStatusBadge } from '@/components/StatusBadge';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { DataTable, type Column } from '@/components/blocks/shell';
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { Checkbox } from '@/components/ui/checkbox';
import { Input } from '@/components/ui/input';
import { NativeSelect } from '@/components/ui/native-select';
import { Progress } from '@/components/ui/progress';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import { Textarea } from '@/components/ui/textarea';
import { useStore } from '@/data/store';
import type { AdminStatsDto, Certificate, Company, Internship, Issuer, JobPost, Period } from '@/data/types';
import { api } from '@/lib/api';
import { formatDate, formatDateTime, formatScore, roleLabels } from '@/lib/format';
import { criteriaTemplates } from '@/lib/rubric';
import { gradeLabel } from '@/features/student/StudentPages';

/* ------------------------------------------------------------------ */
/* Đợt thực tập                                                        */
/* ------------------------------------------------------------------ */

const emptyPeriod = {
  code: '',
  name: '',
  type: 'TTCS' as Period['type'],
  registerStart: '',
  registerEnd: '',
  startDate: '',
  endDate: '',
  reportDeadline: '',
  gradingDeadline: '',
  minCredits: 70,
  requireTtcs: false,
  minWeeks: 6,
  maxWeeks: 8,
  minLogPercent: 80,
  maxStudentsPerLecturer: 15,
  maxReviewStudents: 15,
  maxApplicationsPerStudent: 5,
  offerExpiryDays: 3,
  changeCompanyWindowWeeks: 2,
  evaluationOpenBeforeEndDays: 7,
  passScore: 5,
  weightCompany: 40,
  weightProcess: 20,
  weightReport: 40,
  weightReviewer: 0,
};

function dateForForm(value?: string) {
  if (!value) return '';
  return new Intl.DateTimeFormat('sv-SE', { timeZone: 'Asia/Ho_Chi_Minh' }).format(new Date(value));
}

export function AdminPeriodsPage() {
  const { state, createPeriod, updatePeriod, togglePeriod } = useStore();
  const [open, setOpen] = useState(false);
  const [editingPeriod, setEditingPeriod] = useState<Period | null>(null);
  const [values, setValues] = useState(emptyPeriod);
  const [errors, setErrors] = useState<Record<string, string>>({});

  function set<K extends keyof typeof emptyPeriod>(key: K, value: (typeof emptyPeriod)[K]) {
    setValues((v) => ({ ...v, [key]: value }));
    setErrors((e) => ({ ...e, [key]: '' }));
  }

  const [savingPeriod, setSavingPeriod] = useState(false);

  async function submit() {
    const next: Record<string, string> = {};
    if (!values.name.trim()) next.name = 'Nhập tên đợt';
    if (!values.registerStart) next.registerStart = 'Chọn ngày mở đăng ký';
    if (!values.registerEnd) next.registerEnd = 'Chọn ngày đóng đăng ký';
    if (!values.startDate) next.startDate = 'Chọn ngày bắt đầu';
    if (!values.endDate) next.endDate = 'Chọn ngày kết thúc';
    if (values.registerStart && values.registerEnd && values.registerStart > values.registerEnd) next.registerEnd = 'Ngày đóng phải sau ngày mở';
    if (values.startDate && values.endDate && values.startDate > values.endDate) next.endDate = 'Ngày kết thúc phải sau ngày bắt đầu';
    setErrors(next);
    if (Object.keys(next).length > 0) return;
    const { weightCompany, weightProcess, weightReport, weightReviewer, ...fields } = values;
    const total = weightCompany + weightProcess + weightReport + weightReviewer;
    if (Math.abs(total - 100) > 0.000001) {
      setErrors({ weights: 'Tổng trọng số phải bằng 100%.' });
      return;
    }
    function dateTime(value: string, endOfDay = false) {
      return value ? value + (endOfDay ? 'T23:59:59.999+07:00' : 'T00:00:00+07:00') : '';
    }
    function keepTime(value: string, original?: string, endOfDay = false) {
      return original && dateForForm(original) === value ? original : dateTime(value, endOfDay);
    }
    const payload = {
      ...fields,
      registerStart: keepTime(fields.registerStart, editingPeriod?.registerStart),
      registerEnd: keepTime(fields.registerEnd, editingPeriod?.registerEnd, true),
      startDate: keepTime(fields.startDate, editingPeriod?.startDate),
      endDate: keepTime(fields.endDate, editingPeriod?.endDate, true),
      reportDeadline: keepTime(fields.reportDeadline || fields.endDate, editingPeriod?.reportDeadline, true),
      gradingDeadline: keepTime(fields.gradingDeadline || fields.reportDeadline || fields.endDate, editingPeriod?.gradingDeadline, true),
      weights: { company: weightCompany, process: weightProcess, report: weightReport, reviewer: weightReviewer },
    };
    setSavingPeriod(true);
    try {
      if (editingPeriod) await updatePeriod(editingPeriod.id, payload);
      else await createPeriod(payload);
      setOpen(false);
    } catch (error) {
      setErrors({ submit: error instanceof Error ? error.message : 'Không lưu được đợt thực tập.' });
    } finally {
      setSavingPeriod(false);
    }
  }

  const columns: Column<Period>[] = [
    {
      key: 'name',
      header: 'Đợt thực tập',
      cell: (p) => (
        <div className="min-w-0">
          <div className="flex items-center gap-1.5">
            <TypeBadge type={p.type} />
            <span className="truncate font-semibold">{p.name}</span>
          </div>
          <span className="block truncate text-small text-muted-foreground">{p.code} · ≥ {p.minCredits} TC{p.requireTtcs ? ' · đã học TTCS' : ''}</span>
        </div>
      ),
    },
    { key: 'register', header: 'Đăng ký', width: 190, cell: (p) => <span className="text-small tabular-nums">{formatDate(p.registerStart)} – {formatDate(p.registerEnd)}</span> },
    { key: 'time', header: 'Thực tập', width: 190, cell: (p) => <span className="text-small tabular-nums">{formatDate(p.startDate)} – {formatDate(p.endDate)}</span> },
    { key: 'weeks', header: 'Tuần', width: 70, align: 'center', cell: (p) => <span className="tabular-nums">{p.minWeeks}</span> },
    {
      key: 'registrations',
      header: 'Hồ sơ',
      width: 130,
      cell: (p) => {
        const list = state.internships.filter((i) => i.periodId === p.id);
        return <span className="text-small tabular-nums">{list.length} hồ sơ · {list.filter((i) => i.status === 'approved' || i.status === 'active').length} duyệt</span>;
      },
    },
    { key: 'status', header: 'Trạng thái', width: 140, cell: (p) => <PeriodStatusBadge status={p.status} /> },
    {
      key: '__actions',
      header: '',
      width: 190,
      cell: (p) => (
        <div className="flex justify-end gap-1.5">
          <Button
            size="xs"
            variant="outline"
            onClick={() => {
              setErrors({});
              setEditingPeriod(p);
              setValues({
                code: p.code,
                name: p.name,
                type: p.type,
                registerStart: dateForForm(p.registerStart),
                registerEnd: dateForForm(p.registerEnd),
                startDate: dateForForm(p.startDate),
                endDate: dateForForm(p.endDate),
                reportDeadline: dateForForm(p.reportDeadline),
                gradingDeadline: dateForForm(p.gradingDeadline),
                minCredits: p.minCredits,
                requireTtcs: p.requireTtcs,
                minWeeks: p.minWeeks,
                maxWeeks: p.maxWeeks ?? (p.type === 'TTTN' ? 15 : 8),
                minLogPercent: p.minLogPercent ?? 80,
                maxStudentsPerLecturer: p.maxStudentsPerLecturer ?? 15,
                maxReviewStudents: p.maxReviewStudents ?? 15,
                maxApplicationsPerStudent: p.maxApplicationsPerStudent ?? 5,
                offerExpiryDays: p.offerExpiryDays ?? 3,
                changeCompanyWindowWeeks: p.changeCompanyWindowWeeks ?? 2,
                evaluationOpenBeforeEndDays: p.evaluationOpenBeforeEndDays ?? 7,
                passScore: p.passScore ?? 5,
                weightCompany: p.weights?.company ?? (p.type === 'TTTN' ? 30 : 40),
                weightProcess: p.weights?.process ?? (p.type === 'TTTN' ? 0 : 20),
                weightReport: p.weights?.report ?? (p.type === 'TTTN' ? 30 : 40),
                weightReviewer: p.weights?.reviewer ?? (p.type === 'TTTN' ? 40 : 0),
              });
              setOpen(true);
            }}
          >
            Cấu hình
          </Button>
          <Button size="xs" variant={p.status === 'open' ? 'outline' : 'default'} disabled={p.status === 'closed'} onClick={() => void togglePeriod(p.id).catch(() => undefined)}>
            {p.status === 'open' ? 'Đóng đợt' : p.status === 'closed' ? 'Đã đóng' : 'Mở đăng ký'}
          </Button>
        </div>
      ),
    },
  ];

  return (
    <AppPage
      title="Đợt thực tập"
      description={`${state.periods.length} đợt · ${state.periods.filter((p) => p.status === 'open').length} đang mở`}
      actions={<Button size="toolbar" onClick={() => { setEditingPeriod(null); setValues(emptyPeriod); setErrors({}); setOpen(true); }}><Plus /> Tạo đợt</Button>}
    >
      <Card>
        <DataTable
          label="Danh sách đợt thực tập"
          columns={columns}
          rows={state.periods}
          getRowId={(p) => p.id}
          minWidthClass="min-w-[64rem]"
          emptyTitle="Chưa có đợt thực tập"
          emptyDescription="Tạo đợt đầu tiên để sinh viên đăng ký."
        />
      </Card>

      <Dialog open={open} onOpenChange={setOpen}>
        <DialogContent className="max-h-[90dvh] overflow-y-auto sm:max-w-2xl">
          <DialogHeader>
            <DialogTitle>{editingPeriod ? 'Cấu hình đợt thực tập' : 'Tạo đợt thực tập'}</DialogTitle>
            <DialogDescription>{editingPeriod ? 'Ngày và giờ áp dụng theo múi giờ Việt Nam.' : 'Đợt mới được tạo ở trạng thái nháp. Mở đăng ký khi đã sẵn sàng.'}</DialogDescription>
          </DialogHeader>
          <div className="grid gap-3 sm:grid-cols-2">
            <Field label="Loại" htmlFor="per-type" required>
              <NativeSelect id="per-type" value={values.type} disabled={Boolean(editingPeriod)} onChange={(event) => {
                const type = event.target.value as Period['type'];
                const tttn = type === 'TTTN';
                setValues((previous) => ({
                  ...previous, type, minCredits: tttn ? 110 : 70, requireTtcs: tttn, minWeeks: tttn ? 10 : 6,
                  maxWeeks: tttn ? 15 : 8, weightCompany: tttn ? 30 : 40, weightProcess: tttn ? 0 : 20,
                  weightReport: tttn ? 30 : 40, weightReviewer: tttn ? 40 : 0,
                }));
                setErrors({});
              }}>
                <option value="TTCS">Thực tập công sở</option>
                <option value="TTTN">Thực tập tốt nghiệp</option>
              </NativeSelect>
            </Field>
            <Field label="Tên đợt" htmlFor="per-name" required error={errors.name} className="sm:col-span-2">
              <Input id="per-name" value={values.name} onChange={(e) => set('name', e.target.value)} placeholder="Thực tập công sở – Học kỳ 2 (2026–2027)" />
            </Field>
            <Field label="Mở đăng ký" htmlFor="per-rs" required error={errors.registerStart}>
              <Input id="per-rs" type="date" value={values.registerStart} onChange={(e) => set('registerStart', e.target.value)} />
            </Field>
            <Field label="Đóng đăng ký" htmlFor="per-re" required error={errors.registerEnd}>
              <Input id="per-re" type="date" value={values.registerEnd} onChange={(e) => set('registerEnd', e.target.value)} />
            </Field>
            <Field label="Bắt đầu thực tập" htmlFor="per-sd" required error={errors.startDate}>
              <Input id="per-sd" type="date" value={values.startDate} onChange={(e) => set('startDate', e.target.value)} />
            </Field>
            <Field label="Kết thúc thực tập" htmlFor="per-ed" required error={errors.endDate}>
              <Input id="per-ed" type="date" value={values.endDate} onChange={(e) => set('endDate', e.target.value)} />
            </Field>
            <Field label="Hạn nộp báo cáo" htmlFor="per-report">
              <Input id="per-report" type="date" value={values.reportDeadline} onChange={(e) => set('reportDeadline', e.target.value)} />
            </Field>
            <Field label="Hạn chấm điểm" htmlFor="per-grading">
              <Input id="per-grading" type="date" value={values.gradingDeadline} onChange={(e) => set('gradingDeadline', e.target.value)} />
            </Field>
            <Field label="Tín chỉ tối thiểu" htmlFor="per-min" required>
              <Input id="per-min" type="number" min={0} value={values.minCredits} onChange={(e) => set('minCredits', Number(e.target.value))} />
            </Field>
            <Field label="Số tuần tối thiểu" htmlFor="per-weeks" required>
              <Input id="per-weeks" type="number" min={1} value={values.minWeeks} onChange={(e) => set('minWeeks', Number(e.target.value))} />
            </Field>
            <Field label="Số tuần tối đa" htmlFor="per-max-weeks">
              <Input id="per-max-weeks" type="number" min={1} value={values.maxWeeks} onChange={(e) => set('maxWeeks', Number(e.target.value))} />
            </Field>
            <Field label="Tỷ lệ nhật ký tối thiểu (%)" htmlFor="per-log-pct">
              <Input id="per-log-pct" type="number" min={0} max={100} value={values.minLogPercent} onChange={(e) => set('minLogPercent', Number(e.target.value))} />
            </Field>
            <Field label="Trần SV / GVHD" htmlFor="per-max-gv">
              <Input id="per-max-gv" type="number" min={1} value={values.maxStudentsPerLecturer} onChange={(e) => set('maxStudentsPerLecturer', Number(e.target.value))} />
            </Field>
            <Field label="Trần SV / GVPB" htmlFor="per-max-pb">
              <Input id="per-max-pb" type="number" min={1} value={values.maxReviewStudents} onChange={(e) => set('maxReviewStudents', Number(e.target.value))} />
            </Field>
            <Field label="Đơn ứng tuyển tối đa / SV" htmlFor="per-max-app">
              <Input id="per-max-app" type="number" min={1} value={values.maxApplicationsPerStudent} onChange={(e) => set('maxApplicationsPerStudent', Number(e.target.value))} />
            </Field>
            <Field label="Hạn phản hồi Offer (ngày)" htmlFor="per-offer-days">
              <Input id="per-offer-days" type="number" min={1} value={values.offerExpiryDays} onChange={(e) => set('offerExpiryDays', Number(e.target.value))} />
            </Field>
            <Field label="Cửa sổ đổi DN (tuần)" htmlFor="per-change-wk">
              <Input id="per-change-wk" type="number" min={0} value={values.changeCompanyWindowWeeks} onChange={(e) => set('changeCompanyWindowWeeks', Number(e.target.value))} />
            </Field>
            <Field label="Mở phiếu DN trước kết thúc (ngày)" htmlFor="per-eval-days">
              <Input id="per-eval-days" type="number" min={0} value={values.evaluationOpenBeforeEndDays} onChange={(e) => set('evaluationOpenBeforeEndDays', Number(e.target.value))} />
            </Field>
            <Field label="Điểm đạt tối thiểu" htmlFor="per-pass-score">
              <Input id="per-pass-score" type="number" min={0} max={10} step="0.1" value={values.passScore} onChange={(e) => set('passScore', Number(e.target.value))} />
            </Field>
            <div className="grid grid-cols-2 gap-2 sm:col-span-2 sm:grid-cols-4">
              <Field label="% DN" htmlFor="w-co">
                <Input id="w-co" type="number" min={0} max={100} step="any" value={values.weightCompany} onChange={(e) => set('weightCompany', Number(e.target.value))} />
              </Field>
              <Field label="% Quá trình" htmlFor="w-pr">
                <Input id="w-pr" type="number" min={0} max={100} step="any" value={values.weightProcess} onChange={(e) => set('weightProcess', Number(e.target.value))} />
              </Field>
              <Field label="% Báo cáo" htmlFor="w-rp">
                <Input id="w-rp" type="number" min={0} max={100} step="any" value={values.weightReport} onChange={(e) => set('weightReport', Number(e.target.value))} />
              </Field>
              <Field label="% Phản biện" htmlFor="w-rv">
                <Input id="w-rv" type="number" min={0} max={100} step="any" value={values.weightReviewer} onChange={(e) => set('weightReviewer', Number(e.target.value))} />
              </Field>
            </div>
            <label className="flex items-center gap-2 text-body sm:col-span-2">
              <Checkbox checked={values.requireTtcs} onCheckedChange={(v) => set('requireTtcs', Boolean(v))} />
              Yêu cầu đã hoàn thành Thực tập công sở
            </label>
            {(errors.weights || errors.submit) && (
              <p role="alert" className="text-small text-destructive sm:col-span-2">{errors.weights || errors.submit}</p>
            )}
          </div>
          <DialogFooter>
            <Button variant="outline" onClick={() => setOpen(false)}>Hủy</Button>
            <Button disabled={savingPeriod} onClick={() => void submit()}>{editingPeriod ? 'Lưu cấu hình' : 'Tạo đợt'}</Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </AppPage>
  );
}

/* ------------------------------------------------------------------ */
/* Duyệt đăng ký                                                       */
/* ------------------------------------------------------------------ */

export function AdminRegistrationsPage() {
  const { state, decideRegistration, assignWaitingCompany, approveInternshipsBatch, cancelInternship } = useStore();
  const [selected, setSelected] = useState<Internship | null>(null);
  const [decision, setDecision] = useState<'approved' | 'rejected' | 'revision'>('approved');
  const [lecturerId, setLecturerId] = useState('');
  const [reason, setReason] = useState('');
  const [exceptionReason, setExceptionReason] = useState('');
  const [cancelReason, setCancelReason] = useState('');
  const [cancelError, setCancelError] = useState('');
  const [assignCompanyTarget, setAssignCompanyTarget] = useState<Internship | null>(null);
  const [assignCompanyId, setAssignCompanyId] = useState('');
  const [assignPosition, setAssignPosition] = useState('Thực tập sinh');
  const [search, setSearch] = useState('');
  const [formError, setFormError] = useState('');
  const [submitting, setSubmitting] = useState(false);
  const [unregisteredStudents, setUnregisteredStudents] = useState<
    Array<{ userId: string; studentCode: string; fullName: string; major: string; credits: number }>
  >([]);

  const rows = useMemo(() => {
    const query = search.trim().toLowerCase();
    return state.internships
      .filter((i) => ['waiting_assignment', 'pending', 'revision', 'approved'].includes(i.status))
      .filter((i) => {
        if (!query) return true;
        const student = state.students.find((s) => s.id === i.studentId);
        const period = state.periods.find((p) => p.id === i.periodId);
        const companyName = state.companies.find((c) => c.id === i.companyId)?.name ?? i.companyName;
        return [i.id, student?.name, student?.code, companyName, i.mentorName, period?.name]
          .some((value) => String(value ?? '').toLowerCase().includes(query));
      })
      .sort((a, b) => {
        const order = (s: string) => (s === 'waiting_assignment' ? 0 : s === 'pending' ? 1 : 2);
        return order(a.status) - order(b.status);
      });
  }, [search, state.companies, state.internships, state.periods, state.students]);

  const openPeriod = state.periods.find((p) => p.status === 'open');
  useEffect(() => {
    if (!openPeriod?.id) return;
    let cancelled = false;
    void api
      .unregisteredStudents(openPeriod.id)
      .then((list) => {
        if (!cancelled) setUnregisteredStudents(list);
      })
      .catch(() => {
        if (!cancelled) setUnregisteredStudents([]);
      });
    return () => {
      cancelled = true;
    };
  }, [openPeriod?.id, state.internships.length]);
  const visibleUnregistered = openPeriod ? unregisteredStudents : [];

  function open(internship: Internship, next: 'approved' | 'rejected' | 'revision') {
    setSelected(internship);
    setDecision(next);
    setLecturerId(internship.lecturerId ?? '');
    setReason(next === 'approved' ? '' : internship.note ?? '');
    setExceptionReason(internship.exceptionReason ?? '');
    setCancelReason('');
    setCancelError('');
    setFormError('');
  }

  const columns: Column<Internship>[] = [
    {
      key: 'student',
      header: 'Sinh viên',
      cell: (i) => {
        const student = state.students.find((s) => s.id === i.studentId);
        return (
          <div className="min-w-0">
            <span className="block truncate font-semibold">{student?.name}</span>
            <span className="block truncate text-small text-muted-foreground">{student?.code} · {student?.className || student?.major} · {student?.credits ?? 0} TC</span>
          </div>
        );
      },
    },
    {
      key: 'period',
      header: 'Đợt',
      width: 150,
      cell: (i) => {
        const period = state.periods.find((p) => p.id === i.periodId);
        return <div className="grid gap-0.5"><TypeBadge type={period?.type ?? 'TTCS'} /><span className="text-small text-muted-foreground">{period?.code}</span></div>;
      },
    },
    {
      key: 'company',
      header: 'Nơi thực tập',
      cell: (i) => (
        <div className="min-w-0">
          <span className="block truncate text-body">{state.companies.find((c) => c.id === i.companyId)?.shortName ?? i.companyName ?? i.mentorName}</span>
          <span className="block truncate text-small text-muted-foreground">{i.position}</span>
        </div>
      ),
    },
    { key: 'lecturer', header: 'GVHD', width: 150, cell: (i) => <span className="text-small">{state.lecturers.find((l) => l.id === i.lecturerId)?.name ?? <span className="text-warning">Chưa phân công</span>}</span> },
    { key: 'status', header: 'Trạng thái', width: 120, cell: (i) => <InternshipStatusBadge status={i.status} /> },
    {
      key: '__actions',
      header: '',
      width: 170,
      cell: (i) =>
        i.status === 'waiting_assignment' || (i.source === 'assigned' && !i.companyId && i.status === 'pending') ? (
          <div className="flex items-center gap-1.5">
            <Button
              size="xs"
              onClick={() => {
                setAssignCompanyTarget(i);
                setAssignCompanyId(state.companies.find((c) => c.status === 'verified')?.id ?? '');
                setAssignPosition(i.position || 'Thực tập sinh');
              }}
            >
              Gán DN
            </Button>
            <Button size="xs" variant="outline" onClick={() => open(i, 'approved')}>
              Xem
            </Button>
          </div>
        ) : (
          <Button size="xs" variant="outline" onClick={() => open(i, 'approved')}>
            {i.status === 'pending' ? 'Xử lý' : 'Xem'}
          </Button>
        ),
    },
  ];

  const student = selected ? state.students.find((s) => s.id === selected.studentId) : undefined;
  const period = selected ? state.periods.find((p) => p.id === selected.periodId) : undefined;
  const eligible = student && period ? student.credits >= period.minCredits && (!period.requireTtcs || student.passedTtcs) : false;

  const pendingIds = useMemo(() => rows.filter((r) => r.status === 'pending').map((r) => r.id), [rows]);

  return (
    <AppPage
      title="Duyệt đăng ký thực tập"
      description={`${rows.filter((i) => i.status === 'pending').length} hồ sơ chờ duyệt`}
      wide
      actions={
        pendingIds.length > 0 ? (
          <Button size="toolbar" onClick={() => void approveInternshipsBatch(pendingIds).catch(() => undefined)}>
            <CheckCircle2 /> Duyệt tất cả ({pendingIds.length})
          </Button>
        ) : undefined
      }
    >
      <Card>
        <CardContent className="border-b p-4">
          <Field label="Tìm sinh viên / mã sinh viên / hồ sơ" htmlFor="registration-search" hint="Tìm theo tên, mã sinh viên, mã hồ sơ hoặc đợt thực tập">
            <Input
              id="registration-search"
              value={search}
              onChange={(e) => setSearch(e.target.value)}
              placeholder="Nhập tên hoặc mã sinh viên..."
            />
          </Field>
        </CardContent>
        <DataTable
          label="Hồ sơ đăng ký thực tập"
          columns={columns}
          rows={rows}
          getRowId={(i) => i.id}
          minWidthClass="min-w-[62rem]"
          emptyTitle="Không có hồ sơ chờ duyệt"
          emptyDescription="Hồ sơ sinh viên gửi sẽ xuất hiện ở đây."
        />
      </Card>

      {openPeriod && visibleUnregistered.length > 0 && (
        <Card>
          <CardHeader>
            <CardTitle>Sinh viên chưa đăng ký trong đợt {openPeriod.code} ({visibleUnregistered.length})</CardTitle>
          </CardHeader>
          <CardContent className="grid gap-2 sm:grid-cols-2 lg:grid-cols-3">
            {visibleUnregistered.slice(0, 12).map((st) => (
              <div key={st.userId} className="flex items-center justify-between gap-2 rounded-lg border px-3 py-2 text-small">
                <div className="min-w-0">
                  <div className="truncate font-semibold">{st.fullName}</div>
                  <div className="truncate text-micro text-muted-foreground">{st.studentCode} · {st.major} · {st.credits} TC</div>
                </div>
                <Badge variant="warning">Chưa ĐK</Badge>
              </div>
            ))}
          </CardContent>
        </Card>
      )}

      <Dialog open={!!selected} onOpenChange={(open) => !open && setSelected(null)}>
        <DialogContent className="sm:max-w-2xl">
          <DialogHeader>
            <DialogTitle>Xử lý đăng ký · {student?.name}</DialogTitle>
            <DialogDescription>{period?.name} · {selected?.position}</DialogDescription>
          </DialogHeader>
          {selected && student && period && (
            <div className="grid gap-3">
              <div className={`rounded-lg border px-3 py-2.5 text-small ${eligible ? 'border-success/30 bg-success/5 text-success' : 'border-warning/40 bg-warning/5 text-warning'}`}>
                <strong className="flex items-center gap-1.5">{eligible ? <CheckCircle2 className="size-4" /> : <AlertTriangle className="size-4" />}{eligible ? 'Hồ sơ đủ điều kiện' : 'Hồ sơ chưa đủ điều kiện'}</strong>
                <span className="text-muted-foreground">Yêu cầu ≥ {period.minCredits} TC (có {student.credits}){period.requireTtcs ? ` · TTCS ${student.passedTtcs ? 'đạt' : 'chưa đạt'}` : ''}</span>
              </div>
              <div className="grid gap-2 sm:grid-cols-2">
                <InfoRow label="Doanh nghiệp" value={state.companies.find((c) => c.id === selected.companyId)?.name ?? selected.companyName ?? selected.mentorName} />
                <InfoRow label="Mentor" value={selected.mentorName} />
                <InfoRow label="Thời gian" value={`${formatDate(selected.startDate)} – ${formatDate(selected.endDate)}`} />
                <InfoRow
                  label="Giấy tiếp nhận"
                  value={
                    selected.acceptanceLetterUrl ? (
                      <button
                        type="button"
                        onClick={() => void api.downloadFile(selected.acceptanceLetterUrl!, selected.acceptanceFileName ?? 'giay-tiep-nhan.pdf')}
                        className="cursor-pointer text-left text-primary hover:underline"
                      >
                        {selected.acceptanceFileName ?? 'Tải giấy tiếp nhận'}
                      </button>
                    ) : (
                      selected.acceptanceFileName ?? 'Chưa nộp'
                    )
                  }
                />
                {selected.note && <InfoRow className="sm:col-span-2" label="Ghi chú" value={selected.note} />}
                {selected.exceptionReason && <InfoRow className="sm:col-span-2" label="Lý do ngoại lệ (BR-02)" value={selected.exceptionReason} />}
                {selected.rejectReason && <InfoRow className="sm:col-span-2" label="Lý do từ chối" value={<span className="text-destructive">{selected.rejectReason}</span>} />}
                {selected.cancellationReason && <InfoRow className="sm:col-span-2" label="Lý do hủy hồ sơ" value={<span className="text-destructive">{selected.cancellationReason}</span>} />}
              </div>
              {selected.acceptanceLetterUrl && (
                <ExtractionComparisonPanel entityType="Internship" entityId={selected.id} />
              )}
              <div className="grid gap-3 sm:grid-cols-2">
                {selected.status === 'pending' ? (
                  <>
                    <Field label="Quyết định" htmlFor="reg-decision" required>
                      <NativeSelect id="reg-decision" value={decision} onChange={(e) => { setDecision(e.target.value as typeof decision); setFormError(''); }}>
                        <option value="approved">Duyệt hồ sơ</option>
                        <option value="revision">Yêu cầu bổ sung</option>
                        <option value="rejected">Từ chối</option>
                      </NativeSelect>
                    </Field>
                    <Field label="Giảng viên hướng dẫn" htmlFor="reg-lecturer" hint="Tùy chọn — có thể phân công ngay hoặc tại mục Phân công">
                      <NativeSelect id="reg-lecturer" value={lecturerId} onChange={(e) => setLecturerId(e.target.value)}>
                        <option value="">Chưa phân công</option>
                        {state.lecturers.map((l) => {
                          const cnt = state.internships.filter(
                            (x) => x.periodId === selected.periodId && x.lecturerId === l.id && !['rejected', 'cancelled', 'draft'].includes(x.status),
                          ).length;
                          const cap = Math.min(l.maxStudents, period.maxStudentsPerLecturer ?? l.maxStudents);
                          const full = cnt >= cap && l.id !== selected.lecturerId;
                          return (
                            <option key={l.id} value={l.id} disabled={full}>
                              {l.name} ({cnt}/{cap}) · {l.department}{full ? ' · Đủ chỉ tiêu' : ''}
                            </option>
                          );
                        })}
                      </NativeSelect>
                    </Field>
                    {decision === 'approved' && !eligible && (
                      <Field label="Lý do cấp ngoại lệ (BR-02)" htmlFor="reg-exception" required className="sm:col-span-2">
                        <Input
                          id="reg-exception"
                          value={exceptionReason}
                          onChange={(e) => { setExceptionReason(e.target.value); setFormError(''); }}
                          placeholder="VD: Khoa đồng ý cho đăng ký song song môn còn thiếu..."
                        />
                      </Field>
                    )}
                    {decision !== 'approved' && (
                      <Field label="Lý do / nội dung cần bổ sung" htmlFor="reg-reason" required className="sm:col-span-2">
                        <Textarea
                          id="reg-reason"
                          className="min-h-20 w-full rounded-md border border-input bg-background px-3 py-2 text-control outline-none focus-visible:border-primary focus-visible:shadow-focus-field"
                          value={reason}
                          onChange={(e) => { setReason(e.target.value); setFormError(''); }}
                        />
                      </Field>
                    )}
                    {formError && <p role="alert" className="m-0 text-small text-destructive sm:col-span-2">{formError}</p>}
                  </>
                ) : (
                  <p className="m-0 rounded-lg border bg-secondary/40 px-3 py-2 text-small text-muted-foreground sm:col-span-2">
                    Hồ sơ hiện không ở trạng thái <strong>Chờ duyệt</strong> nên đang mở ở chế độ chỉ xem. Vào mục <strong>Phân công</strong> để cập nhật GVHD/GVPB nếu cần.
                  </p>
                )}
                {!['passed', 'failed', 'cancelled', 'rejected'].includes(selected.status) && (
                  <div className="grid gap-2 rounded-lg border border-destructive/30 bg-destructive/5 p-3 sm:col-span-2">
                    <strong className="text-small font-semibold text-destructive">Hủy hồ sơ trực tiếp (Giáo vụ)</strong>
                    <div className="flex flex-col gap-2 sm:flex-row sm:items-center">
                      <Input
                        aria-label="Lý do hủy hồ sơ thực tập"
                        value={cancelReason}
                        onChange={(e) => { setCancelReason(e.target.value); setCancelError(''); }}
                        placeholder="Nhập lý do hủy hồ sơ (bắt buộc)..."
                        className="flex-1 bg-background"
                      />
                      <Button
                        type="button"
                        size="sm"
                        variant="destructive"
                        disabled={submitting}
                        onClick={async () => {
                          if (!cancelReason.trim()) {
                            setCancelError('Vui lòng nhập lý do hủy hồ sơ.');
                            return;
                          }
                          setSubmitting(true);
                          setCancelError('');
                          try {
                            await cancelInternship(selected.id, cancelReason.trim());
                            setSelected(null);
                          } catch (err) {
                            setCancelError(err instanceof Error ? err.message : 'Không hủy được hồ sơ.');
                          } finally {
                            setSubmitting(false);
                          }
                        }}
                      >
                        Hủy hồ sơ
                      </Button>
                    </div>
                    {cancelError && <p role="alert" className="m-0 text-small text-destructive">{cancelError}</p>}
                  </div>
                )}
              </div>
            </div>
          )}
          <DialogFooter>
            <Button variant="outline" onClick={() => setSelected(null)}>Đóng</Button>
            {selected?.status === 'pending' && (
              <Button
                disabled={submitting}
                onClick={async () => {
                  if (!selected || !student || !period) return;
                  if (decision === 'approved' && !eligible && !exceptionReason.trim()) {
                    setFormError('Sinh viên chưa đủ điều kiện, vui lòng nhập lý do cấp ngoại lệ (BR-02).');
                    return;
                  }
                  if (decision !== 'approved' && !reason.trim()) {
                    setFormError('Vui lòng nhập lý do hoặc nội dung cần sinh viên bổ sung.');
                    return;
                  }
                  setSubmitting(true);
                  try {
                    await decideRegistration(selected.id, decision, lecturerId || undefined, reason.trim() || undefined, exceptionReason.trim() || undefined);
                    setSelected(null);
                  } catch (err) {
                    setFormError(err instanceof Error ? err.message : 'Không xử lý được hồ sơ.');
                  } finally {
                    setSubmitting(false);
                  }
                }}
              >
                {decision === 'approved' ? 'Duyệt hồ sơ' : decision === 'revision' ? 'Gửi yêu cầu bổ sung' : 'Từ chối'}
              </Button>
            )}
          </DialogFooter>
        </DialogContent>
      </Dialog>

      <Dialog open={!!assignCompanyTarget} onOpenChange={(o) => !o && setAssignCompanyTarget(null)}>
        <DialogContent className="sm:max-w-md">
          <DialogHeader>
            <DialogTitle>Phân công nơi thực tập cho sinh viên</DialogTitle>
            <DialogDescription>
              Chuyển hồ sơ từ “Chờ phân công nơi thực tập” sang “Chờ duyệt” sau khi gán doanh nghiệp.
            </DialogDescription>
          </DialogHeader>
          <div className="grid gap-3">
            <Field label="Doanh nghiệp tiếp nhận" htmlFor="assign-co" required>
              <NativeSelect id="assign-co" value={assignCompanyId} onChange={(e) => setAssignCompanyId(e.target.value)}>
                <option value="">Chọn doanh nghiệp đã xác thực</option>
                {state.companies.filter((c) => c.status === 'verified').map((c) => (
                  <option key={c.id} value={c.id}>{c.name}</option>
                ))}
              </NativeSelect>
            </Field>
            <Field label="Vị trí thực tập" htmlFor="assign-pos">
              <Input id="assign-pos" value={assignPosition} onChange={(e) => setAssignPosition(e.target.value)} />
            </Field>
          </div>
          <DialogFooter>
            <Button variant="outline" onClick={() => setAssignCompanyTarget(null)}>Hủy</Button>
            <Button
              disabled={submitting || !assignCompanyId}
              onClick={async () => {
                if (!assignCompanyTarget || !assignCompanyId) return;
                setSubmitting(true);
                try {
                  await assignWaitingCompany(assignCompanyTarget.id, assignCompanyId, assignPosition.trim() || undefined);
                  setAssignCompanyTarget(null);
                } catch {
                  // Error toast handled by store
                } finally {
                  setSubmitting(false);
                }
              }}
            >
              Xác nhận phân công
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </AppPage>
  );
}

/* ------------------------------------------------------------------ */
/* Doanh nghiệp & tin                                                  */
/* ------------------------------------------------------------------ */

export function AdminCompaniesPage() {
  const { state, decideCompany, decidePost, refreshData, notify } = useStore();
  const [search, setSearch] = useState('');
  const [statusFilter, setStatusFilter] = useState('');
  const [preview, setPreview] = useState<JobPost | null>(null);
  const [company, setCompany] = useState<Company | null>(null);
  const [ocrCompany, setOcrCompany] = useState<Company | null>(null);
  const [post, setPost] = useState<JobPost | null>(null);
  const [reason, setReason] = useState('');

  const companyColumns: Column<Company>[] = [
    {
      key: 'name',
      header: 'Doanh nghiệp',
      cell: (c) => (
        <div className="min-w-0">
          <span className="block truncate font-semibold">{c.name}</span>
          <span className="block truncate text-small text-muted-foreground">MST {c.taxCode} · {c.field}</span>
        </div>
      ),
    },
    { key: 'contact', header: 'Liên hệ', cell: (c) => <span className="text-small text-muted-foreground">{c.contactName} · {c.contactEmail}</span> },
    { key: 'status', header: 'Trạng thái', width: 130, cell: (c) => <CompanyStatusBadge status={c.status} /> },
    {
      key: '__actions',
      header: '',
      width: 180,
      cell: (c) => (
        <div className="flex justify-end gap-1.5">
          {c.proofDocumentUrl && (
            <>
              <Button size="xs" variant="ghost" onClick={() => void api.downloadFile(c.proofDocumentUrl!, 'giay-phep-' + c.taxCode)
                .catch(err => notify(err.message, 'destructive'))}>Giấy phép</Button>
              <Button size="xs" variant="outline" onClick={() => setOcrCompany(c)}>OCR</Button>
            </>
          )}
          {['pending', 'rejected'].includes(c.status) && <Button size="xs" onClick={() => void decideCompany(c.id, true).catch(() => undefined)}>Xác thực</Button>}
          {['pending', 'verified'].includes(c.status) && <Button size="xs" variant="outline" onClick={() => { setCompany(c); setReason(''); }}>{c.status === 'verified' ? 'Khóa' : 'Từ chối'}</Button>}
        </div>
      ),
    },
  ];

  const postColumns: Column<JobPost>[] = [
    {
      key: 'title',
      header: 'Tin tuyển dụng',
      cell: (j) => (
        <div className="min-w-0">
          <span className="block truncate font-semibold">{j.title}</span>
          <span className="block truncate text-small text-muted-foreground">{state.companies.find((c) => c.id === j.companyId)?.shortName} · {j.code}</span>
        </div>
      ),
    },
    { key: 'type', header: 'Loại', width: 80, cell: (j) => <TypeBadge type={j.type} /> },
    { key: 'quota', header: 'Chỉ tiêu', width: 80, align: 'center', cell: (j) => <span className="tabular-nums">{j.quota}</span> },
    { key: 'deadline', header: 'Hạn', width: 110, cell: (j) => <span className="text-small tabular-nums">{formatDate(j.deadline)}</span> },
    { key: 'status', header: 'Trạng thái', width: 130, cell: (j) => <PostStatusBadge status={j.status} /> },
    {
      key: '__actions',
      header: '',
      width: 170,
      cell: (j) => (
        <div className="flex justify-end gap-1.5">
          {j.status === 'pending' && (
            <>
              <Button size="xs" variant="ghost" onClick={() => setPreview(j)}>Xem tin</Button>
              <Button size="xs" onClick={() => void decidePost(j.id, true).catch(() => undefined)}>Duyệt</Button>
              <Button size="xs" variant="outline" onClick={() => { setPost(j); setReason(''); }}>Từ chối</Button>
            </>
          )}
          {j.status !== 'pending' && <Button size="xs" variant="ghost" asChild><Link to={`/tin-thuc-tap/${j.id}`}>Xem</Link></Button>}
        </div>
      ),
    },
  ];

  return (
    <AppPage title="Doanh nghiệp & tin tuyển dụng" description={`${state.companies.filter((c) => c.status === 'pending').length} doanh nghiệp · ${state.jobs.filter((j) => j.status === 'pending').length} tin chờ duyệt`} wide>
      <Card>
        <CardHeader className="items-center justify-between">
          <CardTitle>Xác thực doanh nghiệp</CardTitle>
          <Badge variant="warning">{state.companies.filter((c) => c.status === 'pending').length} chờ xác thực</Badge>
        </CardHeader>
        <div className="flex flex-wrap gap-2 p-3">
          <Input className="max-w-sm" value={search} onChange={e => setSearch(e.target.value)} placeholder="Tên doanh nghiệp hoặc mã số thuế" aria-label="Tìm doanh nghiệp" />
          <select className="rounded-md border bg-background px-3 text-small" aria-label="Trạng thái xác thực" value={statusFilter} onChange={e => setStatusFilter(e.target.value)}>
            <option value="">Tất cả trạng thái</option><option value="pending">Chờ xác thực</option>
            <option value="verified">Đã xác thực</option><option value="rejected">Từ chối</option><option value="locked">Đã khóa</option>
          </select>
        </div>
        <DataTable
          label="Doanh nghiệp"
          columns={companyColumns}
          rows={state.companies.filter(c => (!statusFilter || c.status === statusFilter) &&
            (c.name + ' ' + c.taxCode).toLowerCase().includes(search.trim().toLowerCase()))}
          getRowId={(c) => c.id}
          minWidthClass="min-w-[52rem]"
          emptyTitle="Chưa có doanh nghiệp"
        />
      </Card>

      <Card>
        <CardHeader className="items-center justify-between">
          <CardTitle>Duyệt tin tuyển dụng</CardTitle>
          <Badge variant="warning">{state.jobs.filter((j) => j.status === 'pending').length} chờ duyệt</Badge>
        </CardHeader>
        <DataTable
          label="Tin tuyển dụng"
          columns={postColumns}
          rows={state.jobs.filter((j) => j.status === 'pending' || j.status === 'open').sort((a, b) => Number(b.status === 'pending') - Number(a.status === 'pending'))}
          getRowId={(j) => j.id}
          minWidthClass="min-w-[52rem]"
          emptyTitle="Chưa có tin"
        />
      </Card>

      <Dialog open={!!preview} onOpenChange={open => !open && setPreview(null)}>
        <DialogContent>
          <DialogHeader><DialogTitle>{preview?.title}</DialogTitle>
            <DialogDescription>{preview?.field} · {preview?.quota} suất · {preview?.location} · {formatDate(preview?.deadline)}</DialogDescription>
          </DialogHeader>
          <p className="whitespace-pre-wrap">{preview?.description}</p>
          <strong>Yêu cầu ứng viên</strong><p className="whitespace-pre-wrap">{preview?.requirements}</p>
        </DialogContent>
      </Dialog>

      <Dialog open={!!ocrCompany} onOpenChange={(open) => !open && setOcrCompany(null)}>
        <DialogContent className="sm:max-w-2xl">
          <DialogHeader>
            <DialogTitle>Đối chiếu GPKD bằng OCR · {ocrCompany?.name}</DialogTitle>
            <DialogDescription>MST khai báo: {ocrCompany?.taxCode}</DialogDescription>
          </DialogHeader>
          {ocrCompany && (
            <ExtractionComparisonPanel
              entityType="Company"
              entityId={ocrCompany.id}
              canTrigger
              onTrigger={async () => {
                try {
                  await api.extractCompanyProof(ocrCompany.id);
                  notify('Đã kích hoạt job OCR đối chiếu GPKD.', 'info');
                } catch (err) {
                  notify(err instanceof Error ? err.message : 'Không thể kích hoạt job OCR đối chiếu GPKD.', 'destructive');
                }
              }}
            />
          )}
          <DialogFooter>
            <Button variant="outline" onClick={() => setOcrCompany(null)}>Đóng</Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>

      <Dialog open={!!company} onOpenChange={(open) => !open && setCompany(null)}>
        <DialogContent className="sm:max-w-lg">
          <DialogHeader>
            <DialogTitle>{company?.status === 'verified' ? 'Khóa doanh nghiệp và đóng các tin đang tuyển' : 'Từ chối doanh nghiệp'}</DialogTitle>
            <DialogDescription>{company?.name}</DialogDescription>
          </DialogHeader>
          <Field label="Lý do" htmlFor="company-reason" required>
            <Textarea
              id="company-reason"
              className="min-h-24 w-full rounded-md border border-input bg-background px-3 py-2 text-control outline-none focus-visible:border-primary focus-visible:shadow-focus-field"
              value={reason}
              onChange={(e) => setReason(e.target.value)}
            />
          </Field>
          <DialogFooter>
            <Button variant="outline" onClick={() => setCompany(null)}>Hủy</Button>
            <Button variant="destructive" disabled={!reason.trim()} onClick={async () => {
              if (!company) return;
              try {
                if (company.status === 'verified') {
                  await api.lockCompany(company.id, reason.trim());
                  await refreshData();
                } else await decideCompany(company.id, false, reason.trim());
                setCompany(null);
              } catch (err) { notify(err instanceof Error ? err.message : 'Không thể xử lý hồ sơ', 'destructive'); }
            }}>
              <Trash2 /> {company?.status === 'verified' ? 'Khóa' : 'Từ chối'}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>

      <Dialog open={!!post} onOpenChange={(open) => !open && setPost(null)}>
        <DialogContent className="sm:max-w-lg">
          <DialogHeader>
            <DialogTitle>Từ chối tin tuyển dụng</DialogTitle>
            <DialogDescription>{post?.title}</DialogDescription>
          </DialogHeader>
          <Field label="Lý do từ chối" htmlFor="post-reason" required>
            <Textarea
              id="post-reason"
              className="min-h-24 w-full rounded-md border border-input bg-background px-3 py-2 text-control outline-none focus-visible:border-primary focus-visible:shadow-focus-field"
              value={reason}
              onChange={(e) => setReason(e.target.value)}
            />
          </Field>
          <DialogFooter>
            <Button variant="outline" onClick={() => setPost(null)}>Hủy</Button>
            <Button variant="destructive" disabled={!reason.trim()} onClick={() => { if (post) void decidePost(post.id, false, reason.trim()).then(() => setPost(null)).catch(() => undefined); }}>Từ chối tin</Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </AppPage>
  );
}

/* ------------------------------------------------------------------ */
/* Phân công GVHD & GVPB                                               */
/* ------------------------------------------------------------------ */

export function AdminAssignmentPage() {
  const { state, assignLecturer, autoAssignPeriod } = useStore();
  const openPeriod = state.periods.find((p) => p.status === 'open') ?? state.periods[0];
  const [periodFilter, setPeriodFilter] = useState<string>(openPeriod?.id ?? 'all');

  const activePeriodId = periodFilter === 'all' ? undefined : periodFilter;
  const activePeriodObj = state.periods.find((p) => p.id === (activePeriodId ?? openPeriod?.id)) ?? openPeriod;
  const maxReviewStudents = activePeriodObj?.maxReviewStudents ?? 15;

  const eligibleAll = state.internships.filter((i) => ['approved', 'active', 'grading'].includes(i.status));
  const rows = activePeriodId ? eligibleAll.filter((i) => i.periodId === activePeriodId) : eligibleAll;
  const scopedForWorkload = (pid: string) =>
    state.internships.filter((i) => i.periodId === pid && !['rejected', 'cancelled', 'draft'].includes(i.status));

  const targetPeriodForStats = activePeriodId ?? openPeriod?.id;
  const workloadInternships = targetPeriodForStats
    ? scopedForWorkload(targetPeriodForStats)
    : state.internships.filter((i) => !['rejected', 'cancelled', 'draft'].includes(i.status));

  const workload = state.lecturers.map((l) => ({
    lecturer: l,
    limit: Math.min(l.maxStudents, activePeriodObj?.maxStudentsPerLecturer ?? l.maxStudents),
    count: workloadInternships.filter((i) => i.lecturerId === l.id).length,
    reviewCount: workloadInternships.filter((i) => i.reviewerId === l.id).length,
  }));
  const adviseMapByPeriod = (pid: string) => {
    const list = scopedForWorkload(pid);
    return new Map(state.lecturers.map((l) => [l.id, list.filter((i) => i.lecturerId === l.id).length]));
  };
  const reviewMapByPeriod = (pid: string) => {
    const list = scopedForWorkload(pid);
    return new Map(state.lecturers.map((l) => [l.id, list.filter((i) => i.reviewerId === l.id).length]));
  };

  const columns: Column<Internship>[] = [
    {
      key: 'student',
      header: 'Sinh viên',
      cell: (i) => {
        const student = state.students.find((s) => s.id === i.studentId);
        return (
          <div className="min-w-0">
            <span className="block truncate font-semibold">{student?.name}</span>
            <span className="block truncate text-small text-muted-foreground">{student?.code} · {state.periods.find((p) => p.id === i.periodId)?.code}</span>
          </div>
        );
      },
    },
    { key: 'company', header: 'Doanh nghiệp', cell: (i) => <span className="block max-w-56 truncate text-small">{state.companies.find((c) => c.id === i.companyId)?.shortName ?? i.companyName ?? i.mentorName}</span> },
    { key: 'status', header: 'Trạng thái', width: 130, cell: (i) => <InternshipStatusBadge status={i.status} /> },
    {
      key: 'assign',
      header: 'GV hướng dẫn',
      width: 260,
      cell: (i) => {
        const counts = adviseMapByPeriod(i.periodId);
        const periodMax = state.periods.find((p) => p.id === i.periodId)?.maxStudentsPerLecturer;
        return (
          <NativeSelect
            aria-label={`Phân công GVHD cho ${state.students.find((s) => s.id === i.studentId)?.name}`}
            value={i.lecturerId ?? ''}
            onChange={(e) => {
              if (e.target.value) void assignLecturer(i.id, e.target.value, i.reviewerId).catch(() => undefined);
            }}
          >
            <option value="" disabled={!!i.lecturerId}>Chưa phân công</option>
            {state.lecturers
              .filter((l) => l.id !== i.reviewerId)
              .map((l) => {
                const cnt = counts.get(l.id) ?? 0;
                const cap = Math.min(l.maxStudents, periodMax ?? l.maxStudents);
                const full = cnt >= cap && l.id !== i.lecturerId;
                return (
                  <option key={l.id} value={l.id} disabled={full}>
                    {l.name} ({cnt}/{cap} HD){full ? ' · Đủ chỉ tiêu' : ''}
                  </option>
                );
              })}
          </NativeSelect>
        );
      },
    },
    {
      key: 'reviewer',
      header: 'GV phản biện',
      width: 260,
      cell: (i) => {
        const revCounts = reviewMapByPeriod(i.periodId);
        const revMax = state.periods.find((p) => p.id === i.periodId)?.maxReviewStudents ?? maxReviewStudents;
        return (
          <NativeSelect
            aria-label={`Phân công GVPB cho ${state.students.find((s) => s.id === i.studentId)?.name}`}
            value={i.reviewerId ?? ''}
            onChange={(e) => {
              if (e.target.value) void assignLecturer(i.id, undefined, e.target.value).catch(() => undefined);
            }}
          >
            <option value="" disabled={!!i.reviewerId}>Chưa phân công</option>
            {state.lecturers
              .filter((l) => l.id !== i.lecturerId)
              .map((l) => {
                const revCnt = revCounts.get(l.id) ?? 0;
                const atLimit = revCnt >= revMax && l.id !== i.reviewerId;
                return (
                  <option key={l.id} value={l.id} disabled={atLimit}>
                    {l.name} ({revCnt}/{revMax} PB){atLimit ? ' · Đủ chỉ tiêu' : ''}
                  </option>
                );
              })}
          </NativeSelect>
        );
      },
    },
  ];

  const unassignedCount = rows.filter((i) => !i.lecturerId).length;
  const unassignedReviewer = rows.filter((i) => !i.reviewerId).length;
  const autoAssignTargetId = activePeriodId ?? openPeriod?.id;

  return (
    <AppPage
      title="Phân công giảng viên hướng dẫn & phản biện"
      description={`${rows.length} sinh viên đã duyệt · ${unassignedCount} chưa có GVHD · ${unassignedReviewer} chưa có GVPB`}
      wide
      actions={
        <div className="flex flex-wrap items-center gap-2">
          <NativeSelect
            aria-label="Lọc theo đợt thực tập"
            value={periodFilter}
            onChange={(e) => setPeriodFilter(e.target.value)}
          >
            <option value="all">Tất cả đợt ({eligibleAll.length})</option>
            {state.periods.map((p) => (
              <option key={p.id} value={p.id}>
                {p.code} · {p.name}
              </option>
            ))}
          </NativeSelect>
          {autoAssignTargetId && unassignedCount > 0 && (
            <Button size="toolbar" onClick={() => void autoAssignPeriod(autoAssignTargetId).catch(() => undefined)}>
              <RefreshCw /> Tự động phân công GVHD
            </Button>
          )}
        </div>
      }
    >
      <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-3">
        {workload.map(({ lecturer, limit, count, reviewCount }) => (
          <Card key={lecturer.id}>
            <CardContent className="grid gap-1.5 pt-4">
              <div className="flex items-center justify-between gap-2">
                <strong className="text-body font-semibold">{lecturer.name}</strong>
                <Badge variant={count >= limit ? 'warning' : 'secondary'}>{count}/{limit}</Badge>
              </div>
              <span className="text-small text-muted-foreground">{lecturer.department}</span>
              <Progress value={(count / Math.max(1, limit)) * 100} tone={count >= limit ? 'warning' : 'primary'} />
              <span className={`text-small ${reviewCount >= maxReviewStudents ? 'font-medium text-warning' : 'text-muted-foreground'}`}>
                {reviewCount}/{maxReviewStudents} hồ sơ phản biện (BR-26)
              </span>
            </CardContent>
          </Card>
        ))}
      </div>

      <Card>
        <DataTable
          label="Phân công giảng viên"
          columns={columns}
          rows={rows}
          getRowId={(i) => i.id}
          minWidthClass="min-w-[68rem]"
          emptyTitle="Chưa có sinh viên được duyệt"
          emptyDescription="Duyệt đăng ký trước khi phân công giảng viên."
        />
      </Card>
    </AppPage>
  );
}

/* ------------------------------------------------------------------ */
/* Điểm & công bố                                                      */
/* ------------------------------------------------------------------ */

export function AdminGradesPage() {
  const { state, finalizeGrade, publishGrades, publishPeriodGrades, unlockGrade, gradeInternship } = useStore();
  const [periodFilter, setPeriodFilter] = useState('');
  const [onlyMissingCompany, setOnlyMissingCompany] = useState(false);
  const [selected, setSelected] = useState<string[]>([]);
  const [unlock, setUnlock] = useState<Internship | null>(null);
  const [reason, setReason] = useState('');
  const [overrideTarget, setOverrideTarget] = useState<Internship | null>(null);
  const [overrideScore, setOverrideScore] = useState('7.5');
  const [overrideNote, setOverrideNote] = useState('');
  const [publishingPeriod, setPublishingPeriod] = useState(false);

  const allRows = state.internships.filter((i) => ['grading', 'passed', 'failed'].includes(i.status) || i.finalScore !== undefined);
  const missingCompanyRows = allRows.filter((i) => {
    const hasCompanyEval = i.companyScore !== undefined || state.evaluations.some((e) => e.internshipId === i.id && e.evaluatorRole === 'company' && e.locked);
    return i.status === 'grading' && !hasCompanyEval;
  });

  const rows = allRows.filter((i) => {
    if (periodFilter && i.periodId !== periodFilter) return false;
    if (onlyMissingCompany) {
      const hasCompanyEval = i.companyScore !== undefined || state.evaluations.some((e) => e.internshipId === i.id && e.evaluatorRole === 'company' && e.locked);
      return i.status === 'grading' && !hasCompanyEval;
    }
    return true;
  });

  function toggle(id: string) {
    setSelected((s) => (s.includes(id) ? s.filter((x) => x !== id) : [...s, id]));
  }

  const publishable = rows.filter((i) => i.scoreLocked && !i.published);

  const columns: Column<Internship>[] = [
    {
      key: 'select',
      header: <input
        type="checkbox"
        aria-label="Chọn tất cả"
        className="size-4 accent-primary"
        checked={publishable.length > 0 && selected.length === publishable.length}
        onChange={(e) => setSelected(e.target.checked ? publishable.map((i) => i.id) : [])}
      /> as unknown as string,
      width: 44,
      cell: (i) => (
        <input
          type="checkbox"
          aria-label={`Chọn ${state.students.find((s) => s.id === i.studentId)?.name}`}
          className="size-4 accent-primary"
          disabled={i.published || !i.scoreLocked}
          checked={selected.includes(i.id)}
          onChange={() => toggle(i.id)}
        />
      ),
    },
    {
      key: 'student',
      header: 'Sinh viên',
      cell: (i) => {
        const student = state.students.find((s) => s.id === i.studentId);
        return (
          <div className="min-w-0">
            <span className="block truncate font-semibold">{student?.name}</span>
            <span className="block truncate text-small text-muted-foreground">{student?.code} · {state.periods.find((p) => p.id === i.periodId)?.code}</span>
          </div>
        );
      },
    },
    { key: 'company', header: 'Doanh nghiệp', cell: (i) => <span className="block max-w-48 truncate text-small">{state.companies.find((c) => c.id === i.companyId)?.shortName ?? i.companyName ?? '—'}</span> },
    {
      key: 'components',
      header: 'Thành phần điểm (BR-14 / BR-28)',
      width: 260,
      cell: (i) => {
        const evals = state.evaluations.filter((e) => e.internshipId === i.id);
        const period = state.periods.find((p) => p.id === i.periodId);
        const dn = i.companyScore ?? evals.find((e) => e.evaluatorRole === 'company')?.score;
        const qt = i.processScore ?? evals.find((e) => e.evaluatorRole === 'lecturer_process')?.score;
        const bc = i.reportScore ?? evals.find((e) => e.evaluatorRole === 'lecturer')?.score;
        const pb = i.reviewerScore ?? evals.find((e) => e.evaluatorRole === 'reviewer')?.score;
        return (
          <div className="grid gap-0.5 text-small text-muted-foreground">
            <span>
              DN: {formatScore(dn)}
              {period?.type === 'TTCS' ? ` · QT: ${formatScore(qt)}` : ''}
              {' · '}BC: {formatScore(bc)}
              {period?.type === 'TTTN' ? ` · PB: ${formatScore(pb)}` : ''}
            </span>
            {dn === undefined && i.status === 'grading' && (
              <Badge variant="warning" className="w-fit">Thiếu phiếu DN (BR-28)</Badge>
            )}
          </div>
        );
      },
    },
    { key: 'score', header: 'Tổng kết', width: 90, align: 'center', cell: (i) => <ScoreCell score={i.finalScore} /> },
    {
      key: 'published',
      header: 'Trạng thái',
      width: 130,
      cell: (i) =>
        i.published
          ? <Badge variant="success" dot>Đã công bố</Badge>
          : i.scoreLocked
            ? <Badge variant="info" dot>Đã chốt</Badge>
            : <Badge variant="outline">Đang chấm</Badge>,
    },
    {
      key: '__actions',
      header: '',
      width: 210,
      cell: (i) => {
        const missingCompany = i.status === 'grading' && i.companyScore === undefined && !state.evaluations.some((e) => e.internshipId === i.id && e.evaluatorRole === 'company' && e.locked);
        return (
          <div className="flex flex-wrap justify-end gap-1">
            {missingCompany && (
              <Button size="xs" variant="outline" onClick={() => { setOverrideTarget(i); setOverrideScore('7.5'); setOverrideNote(''); }}>
                Nhập thay DN
              </Button>
            )}
            {!i.scoreLocked && i.status === 'grading' && (
              <Button size="xs" variant="secondary" onClick={() => void finalizeGrade(i.id)}>
                Chốt điểm
              </Button>
            )}
            {(i.published || i.scoreLocked) && (
              <Button size="xs" variant="ghost" onClick={() => { setUnlock(i); setReason(''); }}>
                Mở khóa
              </Button>
            )}
          </div>
        );
      },
    },
  ];

  async function handlePublishPeriod() {
    if (!periodFilter) return;
    setPublishingPeriod(true);
    try {
      await publishPeriodGrades(periodFilter);
      setSelected([]);
    } finally {
      setPublishingPeriod(false);
    }
  }

  return (
    <AppPage
      title="Điểm & công bố kết quả"
      description={`${publishable.length} hồ sơ chờ công bố · ${rows.filter((i) => i.published).length} đã công bố · ${missingCompanyRows.length} thiếu phiếu DN`}
      wide
      actions={
        <div className="flex flex-wrap items-center gap-2">
          <NativeSelect className="w-56" aria-label="Lọc theo đợt" value={periodFilter} onChange={(e) => { setPeriodFilter(e.target.value); setSelected([]); }}>
            <option value="">Tất cả các đợt</option>
            {state.periods.map((p) => (
              <option key={p.id} value={p.id}>{p.name}</option>
            ))}
          </NativeSelect>
          {periodFilter && (
            <Button size="toolbar" variant="outline" disabled={publishingPeriod} onClick={() => void handlePublishPeriod()}>
              <CheckCircle2 /> Công bố cả đợt
            </Button>
          )}
          <Button size="toolbar" disabled={selected.length === 0} onClick={() => { void publishGrades(selected); setSelected([]); }}>
            <CheckCircle2 /> Công bố đã chọn {selected.length > 0 ? `(${selected.length})` : ''}
          </Button>
        </div>
      }
    >
      <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
        <Stat label="Chờ công bố" value={publishable.length} unit="hồ sơ" highlight={publishable.length > 0} />
        <Stat label="Đã công bố" value={rows.filter((i) => i.published).length} unit="hồ sơ" />
        <Stat label="Thiếu phiếu DN (BR-28)" value={missingCompanyRows.length} unit="hồ sơ" description="Không tự gán 0; Giáo vụ xử lý" />
        <Stat label="Điểm trung bình" value={rows.filter((i) => i.finalScore !== undefined).length === 0 ? '—' : (rows.reduce((sum, i) => sum + (i.finalScore ?? 0), 0) / rows.filter((i) => i.finalScore !== undefined).length).toFixed(2)} unit="/10" />
      </div>

      <div className="flex flex-wrap items-center gap-2">
        <Button size="sm" variant={!onlyMissingCompany ? 'default' : 'outline'} onClick={() => setOnlyMissingCompany(false)}>
          Tất cả ({allRows.length})
        </Button>
        <Button size="sm" variant={onlyMissingCompany ? 'default' : 'outline'} onClick={() => setOnlyMissingCompany(true)}>
          <AlertTriangle className="size-3.5" /> Thiếu phiếu doanh nghiệp ({missingCompanyRows.length})
        </Button>
      </div>

      <Card>
        <DataTable
          label="Bảng điểm thực tập"
          columns={columns}
          rows={rows}
          getRowId={(i) => i.id}
          minWidthClass="min-w-[68rem]"
          emptyTitle="Chưa có điểm"
          emptyDescription="Điểm xuất hiện sau khi doanh nghiệp và giảng viên nộp phiếu đánh giá."
        />
      </Card>

      <Dialog open={!!unlock} onOpenChange={(open) => !open && setUnlock(null)}>
        <DialogContent className="sm:max-w-lg">
          <DialogHeader>
            <DialogTitle>Mở khóa điểm (BR-15 / BR-19)</DialogTitle>
            <DialogDescription>
              Mở khóa để doanh nghiệp/giảng viên chỉnh sửa phiếu đánh giá. Lý do được ghi vào nhật ký hệ thống; nếu hồ sơ đã cấp chứng nhận Blockchain thì phải thu hồi chứng nhận trước.
            </DialogDescription>
          </DialogHeader>
          <Field label="Lý do mở khóa" htmlFor="unlock-reason" required>
            <Textarea
              id="unlock-reason"
              className="min-h-24 w-full rounded-md border border-input bg-background px-3 py-2 text-control outline-none focus-visible:border-primary focus-visible:shadow-focus-field"
              value={reason}
              onChange={(e) => setReason(e.target.value)}
              placeholder="Ví dụ: doanh nghiệp chấm nhầm điểm tiêu chí / phúc khảo..."
            />
          </Field>
          <DialogFooter>
            <Button variant="outline" onClick={() => setUnlock(null)}>Hủy</Button>
            <Button disabled={!reason.trim()} onClick={() => { if (unlock && reason.trim()) void unlockGrade(unlock.id, reason.trim()); setUnlock(null); }}>Mở khóa</Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>

      <Dialog open={!!overrideTarget} onOpenChange={(open) => !open && setOverrideTarget(null)}>
        <DialogContent className="sm:max-w-lg">
          <DialogHeader>
            <DialogTitle>Nhập điểm thay doanh nghiệp theo quy chế (BR-28)</DialogTitle>
            <DialogDescription>
              Dùng khi doanh nghiệp không nộp phiếu đánh giá sau hạn. Hệ thống ghi vết đầy đủ trong AuditLogs.
            </DialogDescription>
          </DialogHeader>
          <div className="grid gap-3">
            <Field label="Điểm thành phần doanh nghiệp (0 – 10)" htmlFor="override-company-score" required>
              <Input
                id="override-company-score"
                type="number"
                min={0}
                max={10}
                step={0.1}
                value={overrideScore}
                onChange={(e) => setOverrideScore(e.target.value)}
              />
            </Field>
            <Field label="Căn cứ / Lý do nhập thay" htmlFor="override-company-note" required>
              <Textarea
                id="override-company-note"
                className="min-h-20 w-full rounded-md border border-input bg-background px-3 py-2 text-control outline-none focus-visible:border-primary focus-visible:shadow-focus-field"
                value={overrideNote}
                onChange={(e) => setOverrideNote(e.target.value)}
                placeholder="Ví dụ: Nhập theo phiếu giấy có đóng dấu doanh nghiệp nộp về khoa..."
              />
            </Field>
          </div>
          <DialogFooter>
            <Button variant="outline" onClick={() => setOverrideTarget(null)}>Hủy</Button>
            <Button
              disabled={!overrideNote.trim() || Number.isNaN(Number(overrideScore)) || Number(overrideScore) < 0 || Number(overrideScore) > 10}
              onClick={() => {
                if (!overrideTarget) return;
                const val = Number(overrideScore);
                const criteria = criteriaTemplates.companyCriteria([val, val, val, val, val]);
                void gradeInternship(overrideTarget.id, 'company', criteria, overrideNote.trim(), true);
                setOverrideTarget(null);
              }}
            >
              Lưu &amp; khóa điểm thay
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </AppPage>
  );
}

/* ------------------------------------------------------------------ */
/* Chứng nhận blockchain                                               */
/* ------------------------------------------------------------------ */

export function AdminCertificatesPage() {
  const { state, issueCertificate, issueCertificates, issuePeriodCertificates, revokeCertificate, retryCertificate, recordEvaluationHash, notify, refreshData } = useStore();
  const [queueBusy, setQueueBusy] = useState(false);
  const [batchPeriodId, setBatchPeriodId] = useState('');
  const [batchBusy, setBatchBusy] = useState(false);
  const [revoke, setRevoke] = useState<Certificate | null>(null);
  const [reason, setReason] = useState('');
  const [reissueOnRevoke, setReissueOnRevoke] = useState(true);
  const [selected, setSelected] = useState<string[]>([]);

  const [issuers, setIssuers] = useState<Issuer[]>([]);
  const [issuerError, setIssuerError] = useState('');
  const [openGrant, setOpenGrant] = useState(false);
  const [grantForm, setGrantForm] = useState({ walletAddress: '', label: '' });
  const [revokeIssuerTarget, setRevokeIssuerTarget] = useState<Issuer | null>(null);
  const [issuerReason, setIssuerReason] = useState('');
  const [issuerBusy, setIssuerBusy] = useState(false);

  const loadIssuers = useCallback(async () => {
    try {
      setIssuers((await api.issuers()) as Issuer[]);
      setIssuerError('');
    } catch {
      setIssuerError('Không tải được danh sách ví phát hành. Kiểm tra cấu hình Blockchain của backend.');
    }
  }, []);

  useEffect(() => { void loadIssuers(); }, [loadIssuers]);

  async function submitGrant() {
    const walletAddress = grantForm.walletAddress.trim();
    const label = grantForm.label.trim();
    if (!/^0x[0-9a-fA-F]{40}$/.test(walletAddress)) {
      notify('Địa chỉ ví phải có dạng 0x + 40 ký tự hex.', 'destructive');
      return;
    }
    if (!label) {
      notify('Nhập nhãn cho ví để dễ quản lý.', 'destructive');
      return;
    }
    setIssuerBusy(true);
    try {
      await api.grantIssuer({ walletAddress, label });
      notify('Đã cấp quyền phát hành cho ví.');
      setOpenGrant(false);
      setGrantForm({ walletAddress: '', label: '' });
      await loadIssuers();
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Không cấp được quyền phát hành.', 'destructive');
    } finally {
      setIssuerBusy(false);
    }
  }

  async function submitRevokeIssuer() {
    if (!revokeIssuerTarget) return;
    if (!issuerReason.trim()) {
      notify('Nhập lý do thu hồi quyền.', 'destructive');
      return;
    }
    setIssuerBusy(true);
    try {
      await api.revokeIssuer(revokeIssuerTarget.id, { reason: issuerReason.trim() });
      notify('Đã thu hồi quyền phát hành.');
      setRevokeIssuerTarget(null);
      setIssuerReason('');
      await loadIssuers();
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Không thu hồi được quyền.', 'destructive');
    } finally {
      setIssuerBusy(false);
    }
  }

  async function processQueue() {
    setQueueBusy(true);
    try {
      const { confirmed } = await api.processCertificateQueue();
      await refreshData();
      notify(confirmed > 0 ? `Đã ghi ${confirmed} chứng nhận lên blockchain.` : 'Không có bản ghi nào được xác nhận (hàng đợi trống hoặc giao dịch lỗi).', confirmed > 0 ? 'success' : 'info');
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Không xử lý được hàng đợi.', 'destructive');
    } finally {
      setQueueBusy(false);
    }
  }

  async function downloadCert(id: string) {
    try {
      const { blob, fileName } = await api.downloadCertificate(id);
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = fileName;
      a.click();
      URL.revokeObjectURL(url);
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Không tải được file chứng nhận.', 'destructive');
    }
  }

  async function runIssueBatch() {
    const pid = batchPeriodId || state.periods[0]?.id;
    if (!pid) return;
    setBatchBusy(true);
    try {
      await issuePeriodCertificates(pid);
    } finally {
      setBatchBusy(false);
    }
  }

  // BR-17: chỉ hồ sơ Đạt, điểm đã công bố, đã khóa và chưa có chứng nhận hiệu lực.
  const passed = state.internships.filter(
    (i) => i.published && i.scoreLocked !== false && i.status === 'passed' && !state.certificates.some((c) => c.internshipId === i.id && c.status !== 'revoked'),
  );
  const queuedCount = state.certificates.filter((c) => c.status === 'queued').length;
  const pendingIds = passed.map((i) => i.id);
  const pendingSelected = pendingIds.filter((id) => selected.includes(id));
  const activeIssuers = issuers.filter((i) => i.isActive);

  function togglePending(id: string) {
    setSelected((s) => (s.includes(id) ? s.filter((x) => x !== id) : [...s, id]));
  }

  const columns: Column<Certificate>[] = [
    {
      key: 'recordId',
      header: 'Chứng nhận',
      cell: (c) => {
        const student = state.students.find((s) => s.id === c.studentId);
        const internship = state.internships.find((i) => i.id === c.internshipId);
        const periodType = state.periods.find((p) => p.id === internship?.periodId)?.type;
        const name = c.studentName || student?.name || '—';
        const code = c.studentCode || student?.code;
        return (
          <div className="min-w-0">
            <span className="block truncate font-mono text-small font-semibold" title={c.recordId}>{c.recordId || '—'}</span>
            <span className="block truncate text-small text-muted-foreground">
              {name}{code ? ` (${code})` : ''}{periodType ? ` · ${periodType}` : ''}
            </span>
          </div>
        );
      },
    },
    { key: 'issuedAt', header: 'Ngày cấp', width: 110, cell: (c) => <span className="text-small tabular-nums">{formatDate(c.issuedAt)}</span> },
    { key: 'hash', header: 'Mã băm', cell: (c) => <span className="block max-w-48 truncate font-mono text-micro text-muted-foreground" title={c.dataHash}>{c.dataHash || '—'}</span> },
    {
      key: 'tx',
      header: 'Giao dịch',
      cell: (c) =>
        c.txHash && c.chainId === 80002 ? (
          <a
            href={`https://amoy.polygonscan.com/tx/${c.txHash}`}
            target="_blank"
            rel="noreferrer"
            className="block max-w-40 truncate font-mono text-micro text-primary underline-offset-2 hover:underline"
            title={c.txHash}
          >
            {c.txHash}
          </a>
        ) : (
          <div className="min-w-0">
            <span className="block max-w-44 truncate font-mono text-micro text-muted-foreground" title={c.txHash}>{c.txHash || '—'}</span>
            {c.contractAddress && (
              <span className="block max-w-44 truncate font-mono text-micro text-muted-foreground/80" title={c.contractAddress}>
                SC: {c.contractAddress.slice(0, 10)}…{c.contractAddress.slice(-6)}{c.chainId ? ` (${c.chainId})` : ''}
              </span>
            )}
          </div>
        ),
    },
    {
      key: 'status',
      header: 'Trạng thái',
      width: 150,
      cell: (c) => (
        <div className="grid gap-0.5">
          <CertificateStatusBadge status={c.status} />
          {c.status === 'failed' && c.failureReason && (
            <span className="max-w-36 truncate text-micro text-destructive" title={c.failureReason}>
              Lỗi{c.retryCount ? ` (×${c.retryCount})` : ''}: {c.failureReason}
            </span>
          )}
          {c.status === 'revoked' && c.replacedBy && (
            <span className="text-micro text-muted-foreground">Đã thay thế</span>
          )}
        </div>
      ),
    },
    {
      key: '__actions',
      header: '',
      width: 240,
      cell: (c) => (
        <div className="flex justify-end gap-1.5">
          {c.status === 'failed' && <Button size="xs" onClick={() => retryCertificate(c.id)}><RefreshCw /> Gửi lại</Button>}
          {c.status === 'confirmed' && <Button size="xs" variant="outline" onClick={() => { setRevoke(c); setReason(''); }}>Thu hồi</Button>}
          <Button size="xs" variant="ghost" onClick={() => void downloadCert(c.id)} aria-label="Tải file chứng nhận"><Download /></Button>
          {c.recordId && <Button size="xs" variant="ghost" asChild><Link to={`/xac-minh?code=${encodeURIComponent(c.recordId)}`}>Xác minh</Link></Button>}
        </div>
      ),
    },
  ];

  return (
    <AppPage title="Chứng nhận blockchain" description={`${state.certificates.length} bản ghi · ${state.certificates.filter((c) => c.status === 'confirmed').length} đã xác nhận`} wide>
      <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
        <Stat label="Đã xác nhận" value={state.certificates.filter((c) => c.status === 'confirmed').length} unit="bản ghi" />
        <Stat label="Chờ ghi / lỗi" value={state.certificates.filter((c) => ['queued', 'sent', 'failed'].includes(c.status)).length} unit="bản ghi" highlight />
        <Stat label="Đã thu hồi" value={state.certificates.filter((c) => c.status === 'revoked').length} unit="bản ghi" />
        <Stat label="Chờ cấp" value={passed.length} unit="hồ sơ" description="Đã công bố điểm, chưa có chứng nhận" />
      </div>

      <Card>
        <CardHeader className="items-center justify-between">
          <CardTitle>Quyền phát hành chứng nhận</CardTitle>
          <div className="flex items-center gap-2">
            <Badge variant="outline">
              {state.certificates[0]?.chainId === 80002
                ? 'Polygon Amoy (80002)'
                : state.certificates[0]?.chainId === 31337
                  ? 'Hardhat EVM (31337)'
                  : 'EVM Blockchain'}
            </Badge>
            <Button size="sm" variant="outline" onClick={() => setOpenGrant(true)}>
              <Plus /> Cấp quyền ví
            </Button>
          </div>
        </CardHeader>
        <CardContent className="grid gap-2">
          {issuerError && <p className="m-0 text-small text-destructive">{issuerError}</p>}
          {!issuerError && issuers.length === 0 && (
            <EmptyBlock>Chưa có ví nào được cấp quyền phát hành trên hệ thống.</EmptyBlock>
          )}
          <div className="grid gap-2 sm:grid-cols-2 xl:grid-cols-3">
            {issuers.map((issuer) => (
              <div key={issuer.id} className="grid gap-1 rounded-lg border px-3 py-2.5">
                <span className="flex items-center gap-1.5 text-body font-semibold">
                  <Wallet className="size-4 text-primary" /> {issuer.label}
                </span>
                <span className="block break-all font-mono text-micro text-muted-foreground" title={issuer.walletAddress}>{issuer.walletAddress}</span>
                <span className="text-small text-muted-foreground">Cấp ngày {formatDate(issuer.grantedAt)}</span>
                <div className="mt-1 flex items-center justify-between gap-2">
                  <Badge variant={issuer.isActive ? 'success' : 'secondary'} dot>{issuer.isActive ? 'Đang hoạt động' : 'Đã thu hồi'}</Badge>
                  {issuer.isActive && (
                    <Button size="xs" variant="ghost" onClick={() => { setRevokeIssuerTarget(issuer); setIssuerReason(''); }}>
                      <Trash2 /> Thu hồi
                    </Button>
                  )}
                </div>
                {!issuer.isActive && issuer.revokedAt && (
                  <span className="text-small text-muted-foreground">Thu hồi {formatDate(issuer.revokedAt)}{issuer.revokeReason ? ` · ${issuer.revokeReason}` : ''}</span>
                )}
              </div>
            ))}
          </div>
          {activeIssuers.length === 0 && issuers.length > 0 && (
            <p className="m-0 text-small text-muted-foreground">Hiện không có ví hoạt động: worker blockchain sẽ tạm dừng ghi chứng nhận mới cho đến khi cấp quyền.</p>
          )}
        </CardContent>
        <CardContent className="pt-0">
          <p className="m-0 text-small text-muted-foreground">Chỉ ví được cấp quyền mới ghi được chứng nhận lên hợp đồng thông minh. Quyền có thể thu hồi bất cứ lúc nào; bản ghi đã ghi vẫn tồn tại trên chuỗi.</p>
        </CardContent>
      </Card>

      <Card>
        <CardHeader className="items-center justify-between">
          <CardTitle>Bản ghi chứng nhận</CardTitle>
          <div className="flex items-center gap-2">
            <Button size="sm" variant="outline" disabled={queueBusy} onClick={() => void processQueue()}>
              <RefreshCw className={queueBusy ? 'animate-spin' : undefined} /> Xử lý hàng đợi{queuedCount > 0 ? ` (${queuedCount})` : ''}
            </Button>
            <Badge variant="outline">
              {state.certificates[0]?.chainId === 80002
                ? 'Polygon Amoy (80002)'
                : state.certificates[0]?.chainId === 31337
                  ? 'Hardhat EVM (31337)'
                  : 'EVM Blockchain'}
            </Badge>
          </div>
        </CardHeader>
        <DataTable
          label="Chứng nhận thực tập"
          columns={columns}
          rows={state.certificates}
          getRowId={(c) => c.id}
          minWidthClass="min-w-[64rem]"
          emptyTitle="Chưa có chứng nhận"
          emptyDescription="Cấp chứng nhận cho sinh viên đã hoàn thành thực tập."
        />
      </Card>

      <Card>
        <CardHeader className="flex-wrap items-center justify-between gap-2">
          <CardTitle>Cấp chứng nhận cho hồ sơ đã công bố</CardTitle>
          <div className="flex flex-wrap items-center gap-2">
            {state.periods.length > 0 && (
              <>
                <NativeSelect
                  aria-label="Chọn đợt để cấp hàng loạt"
                  value={batchPeriodId || state.periods[0]?.id || ''}
                  onChange={(e) => setBatchPeriodId(e.target.value)}
                  className="h-8 w-56 text-small"
                >
                  {state.periods.map((p) => (
                    <option key={p.id} value={p.id}>{p.name}</option>
                  ))}
                </NativeSelect>
                <Button size="sm" variant="outline" disabled={batchBusy} onClick={() => void runIssueBatch()}>
                  <ShieldCheck /> {batchBusy ? 'Đang cấp…' : 'Cấp cả đợt'}
                </Button>
              </>
            )}
            {passed.length > 0 && (
              <Button
                size="sm"
                disabled={pendingSelected.length === 0}
                onClick={() => { void issueCertificates(pendingSelected); setSelected([]); }}
              >
                <ShieldCheck /> Cấp đã chọn {pendingSelected.length > 0 ? `(${pendingSelected.length})` : ''}
              </Button>
            )}
          </div>
        </CardHeader>
        <CardContent className="grid gap-2">
          {passed.length === 0 && <EmptyBlock>Mọi hồ sơ đã công bố đều có chứng nhận.</EmptyBlock>}
          {passed.length > 0 && (
            <label className="flex w-fit items-center gap-2 text-small text-muted-foreground">
              <Checkbox
                aria-label="Chọn tất cả hồ sơ chờ cấp chứng nhận"
                checked={pendingSelected.length === passed.length ? true : pendingSelected.length > 0 ? 'indeterminate' : false}
                onCheckedChange={(value) => setSelected(value === true ? pendingIds : [])}
              />
              Chọn tất cả ({passed.length})
            </label>
          )}
          {passed.map((internship) => {
            const student = state.students.find((s) => s.id === internship.studentId);
            const period = state.periods.find((p) => p.id === internship.periodId);
            return (
              <div key={internship.id} className="flex flex-wrap items-center gap-2 rounded-lg border px-3 py-2">
                <Checkbox
                  aria-label={`Chọn ${student?.name ?? 'hồ sơ'}`}
                  checked={selected.includes(internship.id)}
                  onCheckedChange={() => togglePending(internship.id)}
                />
                <div className="min-w-0 flex-1">
                  <div className="text-body font-semibold">{student?.name} · {formatScore(internship.finalScore)}</div>
                  <div className="text-small text-muted-foreground">{period?.name} · {state.companies.find((c) => c.id === internship.companyId)?.shortName}</div>
                </div>
                <Button size="sm" variant="outline" onClick={() => issueCertificate(internship.id)}><ShieldCheck /> Cấp chứng nhận</Button>
              </div>
            );
          })}
        </CardContent>
      </Card>

      <Card>
        <CardHeader className="items-center justify-between">
          <CardTitle>Ghi mã băm báo cáo cuối &amp; phiếu đánh giá (BC-04)</CardTitle>
          <Badge variant="outline">SHA-256</Badge>
        </CardHeader>
        <CardContent className="grid gap-2">
          {state.evaluationHashes.length === 0 ? (
            <EmptyBlock>Chưa có bản ghi mã băm báo cáo/phiếu chấm nào được ghi nhận.</EmptyBlock>
          ) : (
            state.evaluationHashes.slice(0, 6).map((h) => (
              <div key={h.id} className="flex flex-wrap items-center justify-between gap-2 rounded-lg border px-3 py-2 text-small">
                <span className="font-semibold">
                  {h.kind === 'report' ? 'Báo cáo cuối' : 'Phiếu đánh giá'}{h.studentName ? ` · ${h.studentName}` : ''}
                </span>
                <span className="font-mono text-micro text-muted-foreground" title={h.sha256}>{h.sha256.slice(0, 22)}…</span>
                <div className="flex items-center gap-2">
                  {h.status && <CertificateStatusBadge status={h.status} />}
                  <span className="text-micro text-muted-foreground">{formatDate(h.recordedAt)}</span>
                </div>
              </div>
            ))
          )}
          {state.internships.filter((i) => i.published).slice(0, 3).map((i) => {
            const st = state.students.find((s) => s.id === i.studentId);
            return (
              <div key={i.id} className="flex flex-wrap items-center justify-between gap-2 rounded-lg border px-3 py-2 text-small">
                <span>{st?.name} · {i.position}</span>
                <div className="flex gap-1.5">
                  <Button size="xs" variant="outline" onClick={() => void recordEvaluationHash(i.id, 'report', 'Báo cáo cuối').catch(() => {})}>Ghi hash Báo cáo</Button>
                  <Button size="xs" variant="outline" onClick={() => void recordEvaluationHash(i.id, 'company_eval', 'Phiếu DN').catch(() => {})}>Ghi hash Phiếu DN</Button>
                </div>
              </div>
            );
          })}
        </CardContent>
      </Card>

      <Dialog open={!!revoke} onOpenChange={(open) => !open && setRevoke(null)}>
        <DialogContent className="sm:max-w-lg">
          <DialogHeader>
            <DialogTitle>Thu hồi chứng nhận</DialogTitle>
            <DialogDescription>{revoke?.recordId} · Lý do được lưu ngoài chuỗi, trạng thái trên chuỗi vẫn giữ nguyên.</DialogDescription>
          </DialogHeader>
          <Field label="Lý do thu hồi" htmlFor="revoke-reason" required>
            <Textarea
              id="revoke-reason"
              className="min-h-24 w-full rounded-md border border-input bg-background px-3 py-2 text-control outline-none focus-visible:border-primary focus-visible:shadow-focus-field"
              value={reason}
              onChange={(e) => setReason(e.target.value)}
            />
          </Field>
          <label className="flex items-center gap-2 text-small">
            <Checkbox checked={reissueOnRevoke} onCheckedChange={(v) => setReissueOnRevoke(Boolean(v))} />
            Thu hồi và tự động xếp hàng cấp lại chứng nhận mới (gắn mã thay thế)
          </label>
          <DialogFooter>
            <Button variant="outline" onClick={() => setRevoke(null)}>Hủy</Button>
            <Button variant="destructive" onClick={() => { if (revoke && reason.trim()) revokeCertificate(revoke.id, reason.trim(), reissueOnRevoke); setRevoke(null); }}>Thu hồi</Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>

      <Dialog open={openGrant} onOpenChange={setOpenGrant}>
        <DialogContent className="sm:max-w-lg">
          <DialogHeader>
            <DialogTitle>Cấp quyền phát hành chứng nhận</DialogTitle>
            <DialogDescription>Ví được cấp quyền có thể ghi chứng nhận lên hợp đồng thông minh. Với cấu hình blockchain thật, ví phải trùng ví ký của backend.</DialogDescription>
          </DialogHeader>
          <div className="grid gap-3">
            <Field label="Địa chỉ ví" htmlFor="issuer-address" required hint="0x + 40 ký tự hex">
              <Input
                id="issuer-address"
                value={grantForm.walletAddress}
                onChange={(e) => setGrantForm((f) => ({ ...f, walletAddress: e.target.value }))}
                placeholder="0x0000000000000000000000000000000000000000"
                className="font-mono"
                spellCheck={false}
              />
            </Field>
            <Field label="Nhãn ví" htmlFor="issuer-label" required>
              <Input
                id="issuer-label"
                value={grantForm.label}
                onChange={(e) => setGrantForm((f) => ({ ...f, label: e.target.value }))}
                placeholder="VD: Phòng Đào tạo"
              />
            </Field>
          </div>
          <DialogFooter>
            <Button variant="outline" onClick={() => setOpenGrant(false)}>Hủy</Button>
            <Button disabled={issuerBusy} onClick={() => void submitGrant()}>
              <ShieldCheck /> {issuerBusy ? 'Đang cấp…' : 'Cấp quyền'}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>

      <Dialog open={!!revokeIssuerTarget} onOpenChange={(open) => !open && setRevokeIssuerTarget(null)}>
        <DialogContent className="sm:max-w-lg">
          <DialogHeader>
            <DialogTitle>Thu hồi quyền phát hành</DialogTitle>
            <DialogDescription>{revokeIssuerTarget?.label} · {revokeIssuerTarget?.walletAddress}</DialogDescription>
          </DialogHeader>
          <Field label="Lý do thu hồi" htmlFor="issuer-reason" required>
            <Textarea
              id="issuer-reason"
              className="min-h-24 w-full rounded-md border border-input bg-background px-3 py-2 text-control outline-none focus-visible:border-primary focus-visible:shadow-focus-field"
              value={issuerReason}
              onChange={(e) => setIssuerReason(e.target.value)}
              placeholder="Ví bị mất khóa, chuyển nhiệm vụ cho đơn vị khác..."
            />
          </Field>
          <DialogFooter>
            <Button variant="outline" onClick={() => setRevokeIssuerTarget(null)}>Hủy</Button>
            <Button variant="destructive" disabled={issuerBusy} onClick={() => void submitRevokeIssuer()}>
              {issuerBusy ? 'Đang thu hồi…' : 'Thu hồi quyền'}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </AppPage>
  );
}

/* ------------------------------------------------------------------ */
/* Thống kê                                                            */
/* ------------------------------------------------------------------ */

export function AdminStatsPage() {
  const { state, notify } = useStore();
  const [periodId, setPeriodId] = useState('');
  const [remoteStats, setRemoteStats] = useState<AdminStatsDto | null>(null);
  const [failedEmails, setFailedEmails] = useState<Array<{ id: string; notificationId: string; email: string; title: string; attemptCount: number; lastAttemptAt: string | null }>>([]);
  const [ocrStats, setOcrStats] = useState<Record<string, unknown> | null>(null);
  const [retryingEmailId, setRetryingEmailId] = useState<string | null>(null);
  const [loadingStats, setLoadingStats] = useState(false);
  const [statsError, setStatsError] = useState('');

  const loadStats = useCallback(async (pid: string) => {
    setLoadingStats(true);
    try {
      const [res, emailsRes, extRes] = await Promise.all([
        api.adminStats(pid || undefined) as Promise<AdminStatsDto>,
        api.failedEmailDeliveries(20).catch((err: unknown) => {
          console.warn('[AdminStatsPage] failedEmailDeliveries error:', err);
          return [];
        }),
        api.extractionStats().catch((err: unknown) => {
          console.warn('[AdminStatsPage] extractionStats error:', err);
          return null;
        }),
      ]);
      setRemoteStats(res);
      setFailedEmails(emailsRes);
      setOcrStats(extRes);
      setStatsError('');
    } catch {
      setRemoteStats(null);
      setStatsError('Không tải được thống kê từ máy chủ. Vui lòng thử lại.');
    } finally {
      setLoadingStats(false);
    }
  }, []);

  useEffect(() => {
    void loadStats(periodId);
  }, [loadStats, periodId]);

  const scopedInternships = useMemo(
    () => (periodId ? state.internships.filter((i) => i.periodId === periodId) : state.internships),
    [state.internships, periodId],
  );

  const byPeriod = state.periods.map((period) => {
    const internships = state.internships.filter((i) => i.periodId === period.id);
    const scored = internships.filter((i) => i.finalScore !== undefined);
    return {
      period,
      total: internships.length,
      passed: internships.filter((i) => i.status === 'passed').length,
      avg: scored.length ? scored.reduce((sum, i) => sum + (i.finalScore ?? 0), 0) / scored.length : undefined,
    };
  });

  const byCompany = state.companies
    .map((company) => ({
      company,
      count: scopedInternships.filter((i) => i.companyId === company.id).length,
      jobs: state.jobs.filter((j) => j.companyId === company.id && (!periodId || j.periodId === periodId)).length,
    }))
    .sort((a, b) => b.count - a.count)
    .slice(0, 8);

  const scores = scopedInternships.filter((i) => i.finalScore !== undefined).map((i) => i.finalScore!);
  const buckets = remoteStats?.scoreDistribution?.length
    ? [
        { label: 'Giỏi / Xuất sắc (8.5–10)', value: remoteStats.scoreDistribution.find((x) => x.key === '8.5-10')?.count ?? 0, tone: 'bg-success' },
        { label: 'Khá (7.0–8.4)', value: remoteStats.scoreDistribution.find((x) => x.key === '7-8.4')?.count ?? 0, tone: 'bg-primary' },
        { label: 'Trung bình (5.0–6.9)', value: remoteStats.scoreDistribution.find((x) => x.key === '5-6.9')?.count ?? 0, tone: 'bg-warning' },
        { label: 'Chưa đạt (<5.0)', value: remoteStats.scoreDistribution.find((x) => x.key === '<5')?.count ?? 0, tone: 'bg-destructive' },
      ]
    : [
        { label: 'Xuất sắc (9–10)', value: scores.filter((s) => s >= 9).length, tone: 'bg-success' },
        { label: 'Giỏi (8–8.9)', value: scores.filter((s) => s >= 8 && s < 9).length, tone: 'bg-primary' },
        { label: 'Khá (6.5–7.9)', value: scores.filter((s) => s >= 6.5 && s < 8).length, tone: 'bg-info' },
        { label: 'Trung bình (5–6.4)', value: scores.filter((s) => s >= 5 && s < 6.5).length, tone: 'bg-warning' },
        { label: 'Chưa đạt (<5)', value: scores.filter((s) => s < 5).length, tone: 'bg-destructive' },
      ];
  const maxBucket = Math.max(1, ...buckets.map((b) => b.value));

  const csvRows = [
    ['Mã SV', 'Họ tên', 'Đợt', 'Doanh nghiệp', 'Điểm', 'Xếp loại', 'Trạng thái'],
    ...scopedInternships.map((i) => {
      const student = state.students.find((s) => s.id === i.studentId);
      return [
        student?.code ?? '',
        student?.name ?? '',
        state.periods.find((p) => p.id === i.periodId)?.code ?? '',
        state.companies.find((c) => c.id === i.companyId)?.shortName ?? i.companyName ?? '',
        i.finalScore ?? '',
        i.finalScore !== undefined ? gradeLabel(i.finalScore) : '',
        i.status,
      ];
    }),
  ];

  return (
    <AppPage
      title="Thống kê & báo cáo"
      description="Số liệu đồng bộ trực tiếp từ GET /api/admin/stats theo đợt thực tập, doanh nghiệp và tiến độ chấm điểm"
      wide
      actions={
        <div className="flex flex-wrap items-center gap-2">
          <NativeSelect className="w-60" aria-label="Lọc thống kê theo đợt" value={periodId} onChange={(e) => setPeriodId(e.target.value)}>
            <option value="">Toàn trường (tất cả đợt)</option>
            {state.periods.map((p) => (
              <option key={p.id} value={p.id}>{p.name}</option>
            ))}
          </NativeSelect>
          <Button size="toolbar" variant="outline" disabled={loadingStats} onClick={() => void loadStats(periodId)}>
            <RefreshCw className={loadingStats ? 'animate-spin' : ''} /> Làm mới
          </Button>
          <CsvButton rows={csvRows} filename="thong-ke-thuc-tap.csv" />
        </div>
      }
    >
      {statsError && <p role="alert" className="text-sm text-destructive">{statsError}</p>}
      <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
        <Stat
          label="SV đăng ký / Có chỗ"
          value={remoteStats ? `${remoteStats.registered}/${remoteStats.students}` : scopedInternships.length}
          unit={remoteStats ? `(${remoteStats.placedRate}%)` : 'hồ sơ'}
          description={remoteStats ? `${remoteStats.placed} SV đã có đơn vị tiếp nhận` : undefined}
        />
        <Stat
          label="Tỷ lệ đạt"
          value={remoteStats ? `${remoteStats.passRate ?? 0}%` : `${scopedInternships.filter((i) => i.status === 'passed').length}`}
          unit={remoteStats ? `${remoteStats.passedCount ?? 0} đạt / ${remoteStats.failedCount ?? 0} trượt` : 'SV đạt'}
          highlight
        />
        <Stat
          label="Tiến độ chấm & công bố"
          value={remoteStats ? `${remoteStats.publishedCount ?? 0}/${remoteStats.finalizedCount ?? 0}` : `${scopedInternships.filter((i) => i.published).length}`}
          unit="công bố / chốt"
          description={remoteStats ? `${remoteStats.missingCompanyEvaluations ?? 0} hồ sơ thiếu phiếu DN` : undefined}
        />
        <Stat
          label="DN xác thực / Tin mở"
          value={remoteStats ? `${remoteStats.verifiedCompanies ?? 0}` : state.companies.filter((c) => c.status === 'verified').length}
          unit={remoteStats ? `DN · ${remoteStats.openJobPosts ?? 0} tin` : 'DN'}
          description={remoteStats ? `Chờ duyệt: ${remoteStats.pendingCompanies} DN · ${remoteStats.pendingJobPosts} tin` : undefined}
        />
      </div>

      <div className="grid gap-3 lg:grid-cols-[minmax(0,1.4fr)_minmax(0,1fr)]">
        <Card>
          <CardHeader><CardTitle>Theo đợt thực tập</CardTitle></CardHeader>
          <CardContent className="grid gap-2">
            {byPeriod.map(({ period, total, passed, avg }) => (
              <div key={period.id} className="grid gap-1 rounded-lg border px-3 py-2">
                <div className="flex flex-wrap items-center gap-2">
                  <TypeBadge type={period.type} />
                  <span className="min-w-0 flex-1 truncate text-body font-semibold">{period.name}</span>
                  <ScoreCell score={avg} />
                </div>
                <div className="flex items-center justify-between text-small text-muted-foreground">
                  <span>{total} hồ sơ · {passed} hoàn thành</span>
                  <PeriodStatusBadge status={period.status} />
                </div>
                <ProgressLine value={total ? (passed / total) * 100 : 0} tone="success" />
              </div>
            ))}
          </CardContent>
        </Card>

        <Card>
          <CardHeader><CardTitle>Phổ điểm</CardTitle></CardHeader>
          <CardContent className="grid gap-2.5">
            {buckets.map((bucket) => (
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
          </CardContent>
        </Card>
      </div>

      <Card>
        <CardHeader><CardTitle>Doanh nghiệp tiếp nhận nhiều nhất</CardTitle></CardHeader>
        <CardContent className="grid gap-2">
          {remoteStats?.topCompanies?.length
            ? remoteStats.topCompanies.map((item) => (
                <div key={item.key} className="flex flex-wrap items-center gap-2 rounded-lg border px-3 py-2">
                  <span className="grid size-8 flex-none place-items-center rounded-md bg-accent text-small font-bold text-primary">
                    {item.key.slice(0, 2).toUpperCase()}
                  </span>
                  <div className="min-w-0 flex-1">
                    <div className="truncate text-body font-semibold">{item.key}</div>
                  </div>
                  <Badge variant="info">{item.count} thực tập sinh</Badge>
                </div>
              ))
            : byCompany.map(({ company, count, jobs }) => (
                <div key={company.id} className="flex flex-wrap items-center gap-2 rounded-lg border px-3 py-2">
                  <span className="grid size-8 flex-none place-items-center rounded-md bg-accent text-small font-bold text-primary">{company.logoText}</span>
                  <div className="min-w-0 flex-1">
                    <div className="truncate text-body font-semibold">{company.name}</div>
                    <div className="text-small text-muted-foreground">{company.field}</div>
                  </div>
                  <Badge variant="outline">{jobs} tin</Badge>
                  <Badge variant="info">{count} thực tập sinh</Badge>
                  <CompanyStatusBadge status={company.status} />
                </div>
              ))}
        </CardContent>
      </Card>

      <div className="grid gap-3 lg:grid-cols-2">
        <Card>
          <CardHeader className="items-center justify-between">
            <CardTitle>Email thông báo gửi thất bại</CardTitle>
            <Badge variant={failedEmails.length > 0 ? 'destructive' : 'success'}>{failedEmails.length}</Badge>
          </CardHeader>
          <CardContent className="grid gap-2">
            {failedEmails.length === 0 ? (
              <p className="m-0 text-body text-muted-foreground">Không có email nào gửi thất bại.</p>
            ) : (
              failedEmails.map((em) => (
                <div key={em.id} className="flex flex-wrap items-center gap-2 rounded-lg border px-3 py-2">
                  <div className="min-w-0 flex-1">
                    <div className="truncate text-body font-semibold">{em.title}</div>
                    <div className="truncate text-small text-muted-foreground">
                      {em.email} · {em.attemptCount} lần thử{em.lastAttemptAt ? ` · ${formatDateTime(em.lastAttemptAt)}` : ''}
                    </div>
                  </div>
                  <Button
                    size="xs"
                    variant="outline"
                    disabled={retryingEmailId === em.id}
                    onClick={() => {
                      setRetryingEmailId(em.id);
                      void api
                        .retryFailedEmailDelivery(em.id)
                        .then(() => {
                          notify('Đã đưa email vào hàng đợi gửi lại.', 'success');
                          return loadStats(periodId);
                        })
                        .catch((err: unknown) => {
                          notify(err instanceof Error ? err.message : 'Không thể gửi lại email.', 'destructive');
                        })
                        .finally(() => setRetryingEmailId(null));
                    }}
                  >
                    {retryingEmailId === em.id ? 'Đang gửi…' : 'Thử lại'}
                  </Button>
                </div>
              ))
            )}
          </CardContent>
        </Card>

        <Card>
          <CardHeader className="items-center justify-between">
            <CardTitle>Thống kê OCR / trích xuất giấy tờ</CardTitle>
            <Badge variant="outline">
              {String(ocrStats?.activeProvider ?? '') === 'modal'
                ? 'Modal GPU'
                : String(ocrStats?.activeProvider ?? '') === 'gemini'
                  ? 'Gemini Vision'
                  : 'OCR'}
            </Badge>
          </CardHeader>
          <CardContent className="grid gap-3">
            {ocrStats ? (
              <>
                <div className="grid grid-cols-2 gap-2 sm:grid-cols-4">
                  <div className="rounded-lg border px-3 py-2">
                    <div className="text-micro text-muted-foreground">Tổng lượt quét</div>
                    <div className="text-body font-semibold tabular-nums">{Number(ocrStats.totalJobs ?? 0)}</div>
                  </div>
                  <div className="rounded-lg border px-3 py-2">
                    <div className="text-micro text-muted-foreground">Đang chờ</div>
                    <div className="text-body font-semibold tabular-nums">{Number(ocrStats.pendingJobs ?? 0)}</div>
                  </div>
                  <div className="rounded-lg border px-3 py-2">
                    <div className="text-micro text-muted-foreground">Thất bại</div>
                    <div className={`text-body font-semibold tabular-nums ${Number(ocrStats.failedJobs ?? 0) > 0 ? 'text-destructive' : ''}`}>
                      {Number(ocrStats.failedJobs ?? 0)}
                    </div>
                  </div>
                  <div className="rounded-lg border px-3 py-2">
                    <div className="text-micro text-muted-foreground">Độ trễ trung bình</div>
                    <div className="text-body font-semibold tabular-nums">
                      {ocrStats.avgLatencyMs != null && Number(ocrStats.avgLatencyMs) > 0
                        ? `${(Number(ocrStats.avgLatencyMs) / 1000).toFixed(1)} giây`
                        : '—'}
                    </div>
                  </div>
                  <div className="rounded-lg border px-3 py-2">
                    <div className="text-micro text-muted-foreground">Trúng bộ nhớ đệm</div>
                    <div className="text-body font-semibold tabular-nums">{Number(ocrStats.cacheHits ?? 0)}</div>
                  </div>
                  <div className="rounded-lg border px-3 py-2">
                    <div className="text-micro text-muted-foreground">Nhà cung cấp</div>
                    <div className="text-body font-semibold">
                      {String(ocrStats.activeProvider ?? '') === 'modal'
                        ? 'Modal GPU (L4/T4)'
                        : String(ocrStats.activeProvider ?? '') === 'gemini'
                          ? 'Gemini Vision'
                          : String(ocrStats.activeProvider ?? 'Đang tắt')}
                    </div>
                  </div>
                  <div className="rounded-lg border px-3 py-2">
                    <div className="text-micro text-muted-foreground">Mô hình</div>
                    <div className="truncate font-mono text-small font-semibold" title={String(ocrStats.activeModelVersion ?? '')}>
                      {String(ocrStats.activeModelVersion ?? '—')}
                    </div>
                  </div>
                  <div className="rounded-lg border px-3 py-2">
                    <div className="text-micro text-muted-foreground">Đồng ý xử lý DL</div>
                    <div className="text-body font-semibold">{ocrStats.consentRequired ? 'Bắt buộc' : 'Không bắt buộc'}</div>
                  </div>
                </div>
                {Array.isArray(ocrStats.byTask) && ocrStats.byTask.length > 0 && (
                  <div className="grid gap-1.5 border-t pt-2.5">
                    {(ocrStats.byTask as Array<Record<string, unknown>>).map((row) => {
                      const task = String(row.taskType ?? '');
                      const label =
                        task === 'BusinessLicense'
                          ? 'Giấy phép kinh doanh (DN)'
                          : task === 'AcceptanceLetter'
                            ? 'Giấy tiếp nhận thực tập (SV)'
                            : task === 'KbOcr'
                              ? 'OCR Kho tri thức'
                              : task;
                      return (
                        <div key={task} className="flex flex-wrap items-center justify-between gap-2 text-small">
                          <span className="font-medium">{label}</span>
                          <span className="text-muted-foreground tabular-nums">
                            {Number(row.total ?? 0)} lượt · {Number(row.needsReview ?? 0)} cần rà soát · {Number(row.failed ?? 0)} lỗi
                          </span>
                        </div>
                      );
                    })}
                  </div>
                )}
              </>
            ) : (
              <p className="m-0 text-body text-muted-foreground">Chưa có dữ liệu thống kê OCR.</p>
            )}
          </CardContent>
        </Card>
      </div>
    </AppPage>
  );
}

/* ------------------------------------------------------------------ */
/* Import tài khoản từ Excel/CSV                                       */
/* ------------------------------------------------------------------ */

type StudentImportRow = {
  studentCode: string;
  fullName: string;
  email: string;
  className: string;
  major: string;
  credits: number;
  hasPassedTtcs: boolean;
};

type LecturerImportRow = {
  lecturerCode: string;
  fullName: string;
  email: string;
  department: string;
  specialization?: string;
  maxStudents?: number;
};

const importColumns = {
  student: {
    header: ['MSSV', 'Họ và tên', 'Email', 'Lớp', 'Ngành', 'Tín chỉ', 'Đã học TTCS'],
    hint: '7 cột: MSSV, Họ và tên, Email, Lớp, Ngành, Tín chỉ, Đã học TTCS (có/không).',
    sample: ['DH52000001', 'Nguyễn Văn A', 'a@dthu.edu.vn', 'DH22CNTT01', 'Công nghệ thông tin', '90', 'có'],
  },
  lecturer: {
    header: ['Mã GV', 'Họ và tên', 'Email', 'Bộ môn / Khoa', 'Chuyên môn', 'Số SV tối đa'],
    hint: '6 cột: Mã GV, Họ và tên, Email, Bộ môn/Khoa, Chuyên môn, Số SV tối đa.',
    sample: ['GV0001', 'Trần Thị B', 'b@dthu.edu.vn', 'Khoa CNTT', 'Hệ thống thông tin', '15'],
  },
} as const;

/** Tách một dòng CSV/TSV, tôn trọng ô có ngoặc kép. */
function splitDelimited(line: string, delimiter: string): string[] {
  const cells: string[] = [];
  let current = '';
  let quoted = false;
  for (let i = 0; i < line.length; i++) {
    const ch = line[i];
    if (quoted) {
      if (ch === '"') {
        if (line[i + 1] === '"') {
          current += '"';
          i++;
        } else {
          quoted = false;
        }
      } else {
        current += ch;
      }
    } else if (ch === '"') {
      quoted = true;
    } else if (ch === delimiter) {
      cells.push(current.trim());
      current = '';
    } else {
      current += ch;
    }
  }
  cells.push(current.trim());
  return cells;
}

function parseImportText(role: 'student' | 'lecturer', text: string) {
  const empty = { students: [] as StudentImportRow[], lecturers: [] as LecturerImportRow[], errors: [] as string[] };
  const lines = text.replace(/^\uFEFF/, '').split(/\r?\n/).map((line) => line.trim()).filter(Boolean);
  if (lines.length === 0) return empty;

  const delimiter = lines[0].includes('\t') ? '\t' : ',';
  const parsed = lines.map((line, index) => ({ cells: splitDelimited(line, delimiter), no: index + 1 }));
  const headerEmail = parsed[0]?.cells[2]?.toLowerCase();
  const hasHeader = headerEmail === 'email' || headerEmail === 'địa chỉ email';
  const data = hasHeader ? parsed.slice(1) : parsed;

  const result = { ...empty, students: [] as StudentImportRow[], lecturers: [] as LecturerImportRow[], errors: [] as string[] };
  for (const { cells, no } of data) {
    if (role === 'student') {
      const [code = '', fullName = '', email = '', className = '', major = '', credits = '', passed = ''] = cells;
      if (!code || !fullName || !email) {
        result.errors.push(`Dòng ${no}: thiếu MSSV, họ tên hoặc email`);
        continue;
      }
      const didPass = /^(có|co|true|1|x|yes|y|rồi|roi)$/i.test(passed);
      if (className === '' || major === '' || !/^\d+$/.test(credits) || !Number.isSafeInteger(Number(credits)) ||
          (passed !== '' && !didPass && !/^(không|khong|chưa|chua|false|0|no|n)$/i.test(passed))) {
        result.errors.push('Dòng ' + no + ': kiểm tra lớp, ngành, số tín chỉ và trạng thái TTCS.');
        continue;
      }
      result.students.push({
        studentCode: code,
        fullName,
        email,
        className,
        major,
        credits: Number(credits),
        hasPassedTtcs: didPass,
      });
    } else {
      const [code = '', fullName = '', email = '', department = '', specialization = '', maxStudents = ''] = cells;
      if (!code || !fullName || !email) {
        result.errors.push(`Dòng ${no}: thiếu mã GV, họ tên hoặc email`);
        continue;
      }
      if (department === '' || (maxStudents && (!/^\d+$/.test(maxStudents) || Number(maxStudents) < 1 || !Number.isSafeInteger(Number(maxStudents))))) {
        result.errors.push('Dòng ' + no + ': kiểm tra khoa và số sinh viên hướng dẫn tối đa.');
        continue;
      }
      result.lecturers.push({
        lecturerCode: code,
        fullName,
        email,
        department,
        specialization: specialization || undefined,
        maxStudents: maxStudents ? Number(maxStudents) : undefined,
      });
    }
  }
  return result;
}

function downloadImportTemplate(role: 'student' | 'lecturer') {
  const cfg = importColumns[role];
  const csv = '\uFEFF' + [cfg.header, cfg.sample]
    .map((row) => row.map((cell) => `"${cell.replace(/"/g, '""')}"`).join(','))
    .join('\r\n');
  const url = URL.createObjectURL(new Blob([csv], { type: 'text/csv;charset=utf-8' }));
  const anchor = document.createElement('a');
  anchor.href = url;
  anchor.download = role === 'student' ? 'mau-import-sinh-vien.csv' : 'mau-import-giang-vien.csv';
  anchor.click();
  URL.revokeObjectURL(url);
}

/* ------------------------------------------------------------------ */
/* Tài khoản                                                           */
/* ------------------------------------------------------------------ */

export function AdminAccountsPage() {
  const { state, session, refreshData, createAccount, notify } = useStore();
  const [openCreate, setOpenCreate] = useState(false);
  const [openImport, setOpenImport] = useState(false);
  const [importRole, setImportRole] = useState<'student' | 'lecturer'>('student');
  const [importText, setImportText] = useState('');
  const [importing, setImporting] = useState(false);
  const [importResult, setImportResult] = useState<{ created: number; skipped: number; failed: number; errors: string[] } | null>(null);
  const [searchQuery, setSearchQuery] = useState('');
  const [roleFilter, setRoleFilter] = useState<'all' | 'student' | 'lecturer' | 'employer' | 'admin'>('all');
  const [visibleCount, setVisibleCount] = useState(25);
  const [statusFilter, setStatusFilter] = useState('all');
  const [changingId, setChangingId] = useState<string>();

  async function changeStatus(id: string, status: 'Active' | 'Locked' | 'Inactive') {
    setChangingId(id);
    try {
      await api.setUserStatus(id, status);
      await refreshData();
      notify('Đã cập nhật trạng thái tài khoản.');
    } catch (error) {
      notify(error instanceof Error ? error.message : 'Không cập nhật được tài khoản.', 'destructive');
    } finally {
      setChangingId(undefined);
    }
  }
  const parsedImportCount = useMemo(() => {
    const parsed = parseImportText(importRole, importText);
    return importRole === 'student' ? parsed.students.length : parsed.lecturers.length;
  }, [importRole, importText]);
  const [accForm, setAccForm] = useState({
    role: 'student' as 'student' | 'lecturer',
    code: '',
    fullName: '',
    email: '',
    departmentOrClass: 'DH22CNTT01',
    majorOrSpec: 'Công nghệ thông tin',
    credits: 0,
  });

  const rows = useMemo(
    () =>
      state.users.map((user) => ({
        ...user,
        detail:
          user.role === 'student'
            ? state.students.find((s) => s.id === user.userId)
            : user.role === 'lecturer'
              ? state.lecturers.find((l) => l.id === user.userId)
              : user.role === 'employer'
                ? state.companies.find(
                    (c) =>
                      c.id === user.userId ||
                      c.contactEmail.toLowerCase() === user.username.toLowerCase(),
                  )
                : undefined,
      })),
    [state.users, state.students, state.lecturers, state.companies],
  );

  const filteredRows = useMemo(() => {
    const q = searchQuery.trim().toLowerCase();
    return rows.filter((row) => {
      if (roleFilter !== 'all' && row.role !== roleFilter) return false;
      if (statusFilter !== 'all' && row.status !== statusFilter) return false;
      if (!q) return true;
      const org =
        row.role === 'student'
          ? (row.detail as { className?: string } | undefined)?.className ?? ''
          : row.role === 'lecturer'
            ? (row.detail as { department?: string } | undefined)?.department ?? ''
            : row.role === 'employer'
              ? (row.detail as { name?: string } | undefined)?.name ?? ''
              : 'Phòng Đào tạo';
      return (
        row.username.toLowerCase().includes(q) ||
        row.email?.toLowerCase().includes(q) ||
        row.name.toLowerCase().includes(q) ||
        org.toLowerCase().includes(q)
      );
    });
  }, [rows, searchQuery, roleFilter, statusFilter]);

  async function submitImport() {
    const parsed = parseImportText(importRole, importText);
    const rowsToSend = importRole === 'student' ? parsed.students : parsed.lecturers;
    if (rowsToSend.length === 0) {
      notify('Chưa có dòng dữ liệu hợp lệ. Dán dữ liệu từ Excel hoặc chọn tệp CSV.', 'destructive');
      setImportResult({ created: 0, skipped: 0, failed: parsed.errors.length, errors: parsed.errors });
      return;
    }
    setImporting(true);
    setImportResult(null);
    try {
      const result = importRole === 'student'
        ? await api.importStudents(parsed.students)
        : await api.importLecturers(parsed.lecturers);
      setImportResult({
        created: result.created,
        skipped: result.skipped,
        failed: parsed.errors.length + result.failed,
        errors: [...parsed.errors, ...(result.errors ?? [])],
      });
      notify(
        `Đã import ${result.created} tài khoản${result.skipped > 0 ? `, bỏ qua ${result.skipped}` : ''}.`,
        result.skipped > 0 || result.failed > 0 || parsed.errors.length > 0 ? 'warning' : 'success',
      );
      await refreshData();
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Import thất bại.', 'destructive');
    } finally {
      setImporting(false);
    }
  }

  async function pickImportFile(file: File | undefined) {
    if (!file) return;
    setImportText(await file.text());
    setImportResult(null);
  }

  return (
    <AppPage title="Tài khoản & vai trò" description="Quản lý tài khoản sinh viên, giảng viên, doanh nghiệp đối tác và phân quyền hệ thống">
      <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
        {(['student', 'lecturer', 'employer', 'admin'] as const).map((role) => (
          <Stat key={role} label={roleLabels[role]} value={rows.filter((r) => r.role === role).length} unit="tài khoản" />
        ))}
      </div>

      <Card>
        <CardHeader className="flex-wrap items-center justify-between gap-3">
          <div className="flex flex-wrap items-center gap-2">
            <CardTitle>Danh sách tài khoản ({filteredRows.length})</CardTitle>
            <Badge variant="outline" className="font-mono text-micro">
              Mật khẩu mặc định NTD: Hr@12345
            </Badge>
          </div>
          <div className="flex flex-wrap gap-2">
            <Button size="sm" variant="outline" onClick={() => { setOpenImport(true); setImportResult(null); }}>
              <Upload /> Import Excel/CSV
            </Button>
            <Button size="sm" variant="outline" onClick={() => setOpenCreate(true)}>
              <Plus /> Tạo tài khoản
            </Button>
          </div>
        </CardHeader>
        <CardContent className="grid gap-3 overflow-x-auto">
          <div className="grid gap-2 sm:grid-cols-[minmax(0,1fr)_11rem_11rem]">
            <div className="relative">
              <Search aria-hidden className="pointer-events-none absolute top-1/2 left-3 size-4 -translate-y-1/2 text-muted-foreground" />
              <Input
                className="pl-9"
                placeholder="Tìm theo email, họ tên, doanh nghiệp hoặc đơn vị..."
                value={searchQuery}
                onChange={(e) => {
                  setSearchQuery(e.target.value);
                  setVisibleCount(25);
                }}
              />
            </div>
            <NativeSelect
              aria-label="Lọc vai trò"
              value={roleFilter}
              onChange={(e) => {
                setRoleFilter(e.target.value as typeof roleFilter);
                setVisibleCount(25);
              }}
            >
              <option value="all">Tất cả vai trò ({rows.length})</option>
              <option value="employer">Doanh nghiệp ({rows.filter((r) => r.role === 'employer').length})</option>
              <option value="lecturer">Giảng viên ({rows.filter((r) => r.role === 'lecturer').length})</option>
              <option value="student">Sinh viên ({rows.filter((r) => r.role === 'student').length})</option>
              <option value="admin">Giáo vụ ({rows.filter((r) => r.role === 'admin').length})</option>
            </NativeSelect>
            <NativeSelect aria-label="Lọc trạng thái" value={statusFilter} onChange={(event) => {
              setStatusFilter(event.target.value);
              setVisibleCount(25);
            }}>
              <option value="all">Tất cả trạng thái</option>
              <option value="Active">Đang hoạt động</option>
              <option value="Locked">Đã khóa</option>
              <option value="Inactive">Ngừng hoạt động</option>
              <option value="PendingVerification">Chờ xác thực</option>
            </NativeSelect>
          </div>
          <Table className="min-w-[46rem]">
            <TableHeader>
              <TableRow>
                <TableHead>Tài khoản</TableHead>
                <TableHead>Họ tên</TableHead>
                <TableHead>Vai trò</TableHead>
                <TableHead>Đơn vị / Lớp</TableHead>
                <TableHead>Trạng thái</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {filteredRows.slice(0, visibleCount).map((row) => (
                <TableRow key={row.userId}>
                                    <TableCell className="text-small">
                    <span className="block font-mono font-semibold">{row.username}</span>
                    {row.email && row.email !== row.username && <span className="text-muted-foreground">{row.email}</span>}
                  </TableCell>
                  <TableCell>{row.name}</TableCell>
                  <TableCell><Badge variant="outline">{roleLabels[row.role]}</Badge></TableCell>
                  <TableCell className="text-small text-muted-foreground">
                    {row.role === 'student'
                      ? (row.detail as { className?: string } | undefined)?.className
                      : row.role === 'lecturer'
                        ? (row.detail as { department?: string } | undefined)?.department
                        : row.role === 'employer'
                          ? ((row.detail as { name?: string } | undefined)?.name ?? 'Đối tác doanh nghiệp')
                          : 'Phòng Đào tạo'}
                  </TableCell>
                                    <TableCell>
                    {row.status === 'PendingVerification' ? <Badge variant="warning">Chờ xác thực</Badge>
                      : row.status && row.userId !== session?.userId ? (
                        <NativeSelect aria-label={'Trạng thái của ' + row.name} value={row.status} disabled={Boolean(changingId)}
                          onChange={(event) => void changeStatus(row.userId, event.target.value as 'Active' | 'Locked' | 'Inactive')}>
                          <option value="Active">Đang hoạt động</option>
                          <option value="Locked">Đã khóa</option>
                          <option value="Inactive">Ngừng hoạt động</option>
                        </NativeSelect>
                      ) : <Badge variant="outline">{row.status === 'Active' ? 'Đang hoạt động' : 'Chưa rõ'}</Badge>}
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
          {filteredRows.length > visibleCount && (
            <div className="flex flex-wrap items-center justify-center gap-2 pt-1">
              <Button size="sm" variant="outline" onClick={() => setVisibleCount((prev) => prev + 25)}>
                Xem thêm tài khoản (còn {filteredRows.length - visibleCount})
              </Button>
              <Button size="sm" variant="ghost" onClick={() => setVisibleCount(filteredRows.length)}>
                Hiện tất cả ({filteredRows.length})
              </Button>
            </div>
          )}
        </CardContent>
      </Card>

      <div className="grid gap-3 lg:grid-cols-2">
        <Card>
          <CardHeader><CardTitle>Ma trận phân quyền</CardTitle></CardHeader>
          <CardContent className="grid gap-2 text-small">
            {[
              ['Sinh viên', 'Đăng ký, ứng tuyển, nhật ký, báo cáo, xem điểm, chứng nhận'],
              ['Giảng viên', 'Duyệt đề cương, nhận xét nhật ký, chấm điểm sinh viên phụ trách'],
              ['Nhà tuyển dụng', 'Đăng tin, xử lý ứng viên, xác nhận nhật ký, đánh giá thực tập sinh'],
              ['Giáo vụ', 'Mở đợt, duyệt hồ sơ, phân công, công bố điểm, cấp chứng nhận'],
            ].map(([role, scope]) => (
              <div key={role} className="grid gap-0.5 rounded-lg border px-3 py-2">
                <strong className="text-body">{role}</strong>
                <span className="text-muted-foreground">{scope}</span>
              </div>
            ))}
          </CardContent>
        </Card>

        <Card>
          <CardHeader><CardTitle>Đồng bộ hệ thống</CardTitle></CardHeader>
          <CardContent className="grid gap-2">
            <p className="m-0 text-body text-muted-foreground">
              Dữ liệu tài khoản và phân quyền được quản lý trực tiếp trên máy chủ Backend API.
            </p>
            <div className="flex flex-wrap gap-2">
              <Button variant="outline" onClick={() => void refreshData()}><RefreshCw /> Đồng bộ dữ liệu</Button>
              <Button variant="ghost" asChild><Link to="/xac-minh">Mở trang xác minh <ArrowRight /></Link></Button>
            </div>
          </CardContent>
        </Card>
      </div>
      <Dialog open={openCreate} onOpenChange={setOpenCreate}>
        <DialogContent className="max-w-lg">
          <DialogHeader>
            <DialogTitle>Tạo tài khoản Sinh viên / Giảng viên</DialogTitle>
            <DialogDescription>Đồng bộ trực tiếp vào cơ sở dữ liệu Backend API.</DialogDescription>
          </DialogHeader>
          <div className="grid gap-3 sm:grid-cols-2">
            <Field label="Vai trò" htmlFor="acc-role">
              <NativeSelect
                id="acc-role"
                value={accForm.role}
                onChange={(e) => setAccForm((f) => ({ ...f, role: e.target.value as 'student' | 'lecturer' }))}
              >
                <option value="student">Sinh viên</option>
                <option value="lecturer">Giảng viên</option>
              </NativeSelect>
            </Field>
            <Field label={accForm.role === 'student' ? 'MSSV' : 'Mã GV'} htmlFor="acc-code" required>
              <Input id="acc-code" value={accForm.code} onChange={(e) => setAccForm((f) => ({ ...f, code: e.target.value }))} placeholder="VD: SV010" />
            </Field>
            <Field label="Họ và tên" htmlFor="acc-name" required>
              <Input id="acc-name" value={accForm.fullName} onChange={(e) => setAccForm((f) => ({ ...f, fullName: e.target.value }))} />
            </Field>
            <Field label="Email DThU" htmlFor="acc-email" required>
              <Input id="acc-email" type="email" value={accForm.email} onChange={(e) => setAccForm((f) => ({ ...f, email: e.target.value }))} />
            </Field>
            <Field label={accForm.role === 'student' ? 'Lớp' : 'Bộ môn / Khoa'} htmlFor="acc-dept">
              <Input id="acc-dept" value={accForm.departmentOrClass} onChange={(e) => setAccForm((f) => ({ ...f, departmentOrClass: e.target.value }))} />
            </Field>
            <Field label={accForm.role === 'student' ? 'Ngành học' : 'Chuyên môn'} htmlFor="acc-spec">
              <Input id="acc-spec" value={accForm.majorOrSpec} onChange={(e) => setAccForm((f) => ({ ...f, majorOrSpec: e.target.value }))} />
            </Field>
            {accForm.role === 'student' && (
              <Field label="Tín chỉ đã tích lũy" htmlFor="acc-credits">
                <Input id="acc-credits" type="number" min={0} value={accForm.credits}
                  onChange={(event) => setAccForm((previous) => ({ ...previous, credits: Number(event.target.value) }))} />
              </Field>
            )}
          </div>
          <DialogFooter>
            <Button variant="outline" onClick={() => setOpenCreate(false)}>Hủy</Button>
            <Button
              onClick={() => {
                if (!accForm.code.trim() || !accForm.fullName.trim() || !accForm.email.trim()) return;
                void createAccount(accForm).then(() => setOpenCreate(false)).catch(() => undefined);
              }}
            >
              <Plus /> Tạo tài khoản
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>

      <Dialog open={openImport} onOpenChange={setOpenImport}>
        <DialogContent className="max-h-[90dvh] overflow-y-auto sm:max-w-2xl">
          <DialogHeader>
            <DialogTitle>Import tài khoản từ Excel/CSV</DialogTitle>
            <DialogDescription>
              Dán trực tiếp vùng dữ liệu đã chọn trong Excel (hoặc chọn tệp CSV). Mật khẩu mặc định là mã sinh viên/giảng viên + <code>@123</code>.
            </DialogDescription>
          </DialogHeader>

          <div className="grid gap-3">
            <div className="grid gap-2 sm:grid-cols-2">
              <Field label="Loại tài khoản" htmlFor="import-role">
                <NativeSelect
                  id="import-role"
                  value={importRole}
                  onChange={(e) => { setImportRole(e.target.value as 'student' | 'lecturer'); setImportResult(null); }}
                >
                  <option value="student">Sinh viên</option>
                  <option value="lecturer">Giảng viên</option>
                </NativeSelect>
              </Field>
              <Field label="Tệp CSV" htmlFor="import-file" hint="Excel: Lưu thành → CSV UTF-8, hoặc copy vùng dữ liệu và dán bên dưới.">
                <Input
                  id="import-file"
                  type="file"
                  accept=".csv,.txt,text/csv,text/plain"
                  onChange={(e) => void pickImportFile(e.target.files?.[0])}
                  className="cursor-pointer file:mr-2 file:rounded file:border-0 file:bg-muted file:px-2 file:py-1 file:text-small"
                />
              </Field>
            </div>

            <p className="m-0 text-small text-muted-foreground">{importColumns[importRole].hint} Dòng đầu có thể là tiêu đề.</p>

            <Field label="Dữ liệu" htmlFor="import-data" required>
              <Textarea
                id="import-data"
                className="min-h-40 w-full rounded-md border border-input bg-background px-3 py-2 font-mono text-small outline-none focus-visible:border-primary focus-visible:shadow-focus-field"
                value={importText}
                onChange={(e) => { setImportText(e.target.value); setImportResult(null); }}
                placeholder={importColumns[importRole].header.join(' | ')}
                spellCheck={false}
              />
            </Field>

            <div className="flex flex-wrap items-center gap-2">
              <Button type="button" size="sm" variant="ghost" onClick={() => downloadImportTemplate(importRole)}>
                <Download /> Tải tệp mẫu
              </Button>
              <span className="text-small text-muted-foreground">
                {parsedImportCount > 0 ? `${parsedImportCount} dòng hợp lệ` : 'Chưa có dữ liệu'}
              </span>
            </div>

            {importResult && (
              <div className="grid gap-1 rounded-lg border px-3 py-2 text-small">
                <span className="font-semibold">Kết quả: tạo mới {importResult.created}, bỏ qua {importResult.skipped}, lỗi {importResult.failed}</span>
                {importResult.errors.length > 0 && (
                  <ul className="m-0 grid max-h-32 gap-1 overflow-y-auto pl-4 text-muted-foreground">
                    {importResult.errors.map((message, index) => <li key={`${message}-${index}`}>{message}</li>)}
                  </ul>
                )}
              </div>
            )}
          </div>

          <DialogFooter>
            <Button variant="outline" onClick={() => setOpenImport(false)}>Đóng</Button>
            <Button disabled={importing || !importText.trim()} onClick={() => void submitImport()}>
              <Upload /> {importing ? 'Đang import…' : 'Import'}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </AppPage>
  );
}
