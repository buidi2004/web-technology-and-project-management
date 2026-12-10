import { useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import {
  AlertTriangle,
  ArrowRight,
  CheckCircle2,
  Plus,
  RefreshCw,
  ShieldCheck,
  Trash2,
  Wallet,
} from 'lucide-react';
import { AppPage, CsvButton, EmptyBlock, Field, InfoRow, ProgressLine, ScoreCell, Stat, TypeBadge } from '@/components/shared';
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
import type { Certificate, Company, Internship, JobPost, Period } from '@/data/types';
import { formatDate, formatScore, roleLabels } from '@/lib/format';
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
  minCredits: 70,
  requireTtcs: false,
  minWeeks: 6,
  note: '',
};

export function AdminPeriodsPage() {
  const { state, createPeriod, togglePeriod } = useStore();
  const [open, setOpen] = useState(false);
  const [values, setValues] = useState(emptyPeriod);
  const [errors, setErrors] = useState<Record<string, string>>({});

  function set<K extends keyof typeof emptyPeriod>(key: K, value: (typeof emptyPeriod)[K]) {
    setValues((v) => ({ ...v, [key]: value }));
    setErrors((e) => ({ ...e, [key]: '' }));
  }

  function submit() {
    const next: Record<string, string> = {};
    if (!values.code.trim()) next.code = 'Nhập mã đợt';
    if (!values.name.trim()) next.name = 'Nhập tên đợt';
    if (!values.registerStart) next.registerStart = 'Chọn ngày mở đăng ký';
    if (!values.registerEnd) next.registerEnd = 'Chọn ngày đóng đăng ký';
    if (!values.startDate) next.startDate = 'Chọn ngày bắt đầu';
    if (!values.endDate) next.endDate = 'Chọn ngày kết thúc';
    if (values.registerStart && values.registerEnd && values.registerStart > values.registerEnd) next.registerEnd = 'Ngày đóng phải sau ngày mở';
    if (values.startDate && values.endDate && values.startDate > values.endDate) next.endDate = 'Ngày kết thúc phải sau ngày bắt đầu';
    setErrors(next);
    if (Object.keys(next).length > 0) return;
    createPeriod(values);
    setOpen(false);
    setValues(emptyPeriod);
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
      width: 120,
      cell: (p) => (
        <Button size="xs" variant={p.status === 'open' ? 'outline' : 'default'} onClick={() => togglePeriod(p.id)}>
          {p.status === 'open' ? 'Đóng đợt' : 'Mở đăng ký'}
        </Button>
      ),
    },
  ];

  return (
    <AppPage
      title="Đợt thực tập"
      description={`${state.periods.length} đợt · ${state.periods.filter((p) => p.status === 'open').length} đang mở`}
      actions={<Button size="toolbar" onClick={() => setOpen(true)}><Plus /> Tạo đợt</Button>}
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
        <DialogContent className="sm:max-w-2xl">
          <DialogHeader>
            <DialogTitle>Tạo đợt thực tập</DialogTitle>
            <DialogDescription>Đợt mới được tạo ở trạng thái “Sắp mở”; mở đăng ký khi đã sẵn sàng.</DialogDescription>
          </DialogHeader>
          <div className="grid gap-3 sm:grid-cols-2">
            <Field label="Mã đợt" htmlFor="per-code" required error={errors.code}>
              <Input id="per-code" value={values.code} onChange={(e) => set('code', e.target.value)} placeholder="TTCS-HK2-2627" />
            </Field>
            <Field label="Loại" htmlFor="per-type" required>
              <NativeSelect id="per-type" value={values.type} onChange={(e) => set('type', e.target.value as Period['type'])}>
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
            <Field label="Tín chỉ tối thiểu" htmlFor="per-min" required>
              <Input id="per-min" type="number" min={0} value={values.minCredits} onChange={(e) => set('minCredits', Number(e.target.value))} />
            </Field>
            <Field label="Số tuần tối thiểu" htmlFor="per-weeks" required>
              <Input id="per-weeks" type="number" min={1} value={values.minWeeks} onChange={(e) => set('minWeeks', Number(e.target.value))} />
            </Field>
            <label className="flex items-center gap-2 text-body sm:col-span-2">
              <Checkbox checked={values.requireTtcs} onCheckedChange={(v) => set('requireTtcs', Boolean(v))} />
              Yêu cầu đã hoàn thành Thực tập công sở
            </label>
            <Field label="Ghi chú" htmlFor="per-note" className="sm:col-span-2">
              <Input id="per-note" value={values.note} onChange={(e) => set('note', e.target.value)} />
            </Field>
          </div>
          <DialogFooter>
            <Button variant="outline" onClick={() => setOpen(false)}>Hủy</Button>
            <Button onClick={submit}><Plus /> Tạo đợt</Button>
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
  const { state, decideRegistration, approveInternshipsBatch } = useStore();
  const [selected, setSelected] = useState<Internship | null>(null);
  const [decision, setDecision] = useState<'approved' | 'rejected' | 'revision'>('approved');
  const [lecturerId, setLecturerId] = useState('');
  const [reason, setReason] = useState('');
  const [search, setSearch] = useState('');

  const rows = useMemo(() => {
    const query = search.trim().toLowerCase();
    return state.internships
      .filter((i) => ['pending', 'revision', 'approved'].includes(i.status))
      .filter((i) => {
        if (!query) return true;
        const student = state.students.find((s) => s.id === i.studentId);
        const period = state.periods.find((p) => p.id === i.periodId);
        return [i.id, student?.name, student?.code, i.companyId, i.mentorName, period?.name]
          .some((value) => String(value ?? '').toLowerCase().includes(query));
      })
      .sort((a, b) => (a.status === 'pending' ? -1 : 1) - (b.status === 'pending' ? -1 : 1));
  }, [search, state.internships, state.periods, state.students]);

  function open(internship: Internship, next: 'approved' | 'rejected' | 'revision') {
    setSelected(internship);
    setDecision(next);
    setLecturerId(internship.lecturerId ?? '');
    setReason(next === 'approved' ? '' : internship.note ?? '');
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
            <span className="block truncate text-small text-muted-foreground">{student?.code} · {student?.credits} TC · GPA {student?.gpa.toFixed(2)}</span>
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
          <span className="block truncate text-body">{state.companies.find((c) => c.id === i.companyId)?.shortName ?? i.mentorName}</span>
          <span className="block truncate text-small text-muted-foreground">{i.position}</span>
        </div>
      ),
    },
    { key: 'lecturer', header: 'GVHD', width: 150, cell: (i) => <span className="text-small">{state.lecturers.find((l) => l.id === i.lecturerId)?.name ?? <span className="text-warning">Chưa phân công</span>}</span> },
    { key: 'status', header: 'Trạng thái', width: 120, cell: (i) => <InternshipStatusBadge status={i.status} /> },
    {
      key: '__actions',
      header: '',
      width: 100,
      cell: (i) => <Button size="xs" variant="outline" onClick={() => open(i, 'approved')}>Xử lý</Button>,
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
          <Button size="toolbar" onClick={() => void approveInternshipsBatch(pendingIds)}>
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
                <InfoRow label="Doanh nghiệp" value={state.companies.find((c) => c.id === selected.companyId)?.name ?? selected.mentorName} />
                <InfoRow label="Mentor" value={selected.mentorName} />
                <InfoRow label="Thời gian" value={`${formatDate(selected.startDate)} – ${formatDate(selected.endDate)}`} />
                <InfoRow label="Giấy tiếp nhận" value={selected.acceptanceFileName ?? 'Chưa nộp'} />
                {selected.note && <InfoRow className="sm:col-span-2" label="Ghi chú" value={selected.note} />}
                {selected.rejectReason && <InfoRow className="sm:col-span-2" label="Lý do từ chối" value={<span className="text-destructive">{selected.rejectReason}</span>} />}
              </div>
              <div className="grid gap-3 sm:grid-cols-2">
                <Field label="Quyết định" htmlFor="reg-decision" required>
                  <NativeSelect id="reg-decision" value={decision} onChange={(e) => setDecision(e.target.value as typeof decision)}>
                    <option value="approved">Duyệt hồ sơ</option>
                    <option value="revision">Yêu cầu bổ sung</option>
                    <option value="rejected">Từ chối</option>
                  </NativeSelect>
                </Field>
                <Field label="Giảng viên hướng dẫn" htmlFor="reg-lecturer" hint="Bắt buộc khi duyệt">
                  <NativeSelect id="reg-lecturer" value={lecturerId} onChange={(e) => setLecturerId(e.target.value)}>
                    <option value="">Chưa phân công</option>
                    {state.lecturers.map((l) => (
                      <option key={l.id} value={l.id}>{l.name} · {l.department}</option>
                    ))}
                  </NativeSelect>
                </Field>
                {decision !== 'approved' && (
                  <Field label="Lý do / nội dung cần bổ sung" htmlFor="reg-reason" required className="sm:col-span-2">
                    <Textarea
                      id="reg-reason"
                      className="min-h-20 w-full rounded-md border border-input bg-background px-3 py-2 text-control outline-none focus-visible:border-primary focus-visible:shadow-focus-field"
                      value={reason}
                      onChange={(e) => setReason(e.target.value)}
                    />
                  </Field>
                )}
              </div>
            </div>
          )}
          <DialogFooter>
            <Button variant="outline" onClick={() => setSelected(null)}>Đóng</Button>
            <Button
              onClick={() => {
                if (!selected) return;
                if (decision === 'approved' && !lecturerId) return;
                decideRegistration(selected.id, decision, lecturerId || undefined, reason.trim() || undefined);
                setSelected(null);
              }}
            >
              {decision === 'approved' ? 'Duyệt hồ sơ' : decision === 'revision' ? 'Gửi yêu cầu bổ sung' : 'Từ chối'}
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
  const { state, decideCompany, decidePost } = useStore();
  const [company, setCompany] = useState<Company | null>(null);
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
          {c.status !== 'verified' && <Button size="xs" onClick={() => decideCompany(c.id, true)}>Xác thực</Button>}
          {c.status !== 'rejected' && <Button size="xs" variant="outline" onClick={() => { setCompany(c); setReason(''); }}>Từ chối</Button>}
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
              <Button size="xs" onClick={() => decidePost(j.id, true)}>Duyệt</Button>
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
        <DataTable
          label="Doanh nghiệp"
          columns={companyColumns}
          rows={state.companies}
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
          rows={state.jobs.filter((j) => j.status !== 'draft')}
          getRowId={(j) => j.id}
          minWidthClass="min-w-[52rem]"
          emptyTitle="Chưa có tin"
        />
      </Card>

      <Dialog open={!!company} onOpenChange={(open) => !open && setCompany(null)}>
        <DialogContent className="sm:max-w-lg">
          <DialogHeader>
            <DialogTitle>Từ chối doanh nghiệp</DialogTitle>
            <DialogDescription>{company?.name}</DialogDescription>
          </DialogHeader>
          <Field label="Lý do từ chối" htmlFor="company-reason" required hint="Doanh nghiệp sẽ thấy lý do để bổ sung hồ sơ.">
            <Textarea
              id="company-reason"
              className="min-h-24 w-full rounded-md border border-input bg-background px-3 py-2 text-control outline-none focus-visible:border-primary focus-visible:shadow-focus-field"
              value={reason}
              onChange={(e) => setReason(e.target.value)}
            />
          </Field>
          <DialogFooter>
            <Button variant="outline" onClick={() => setCompany(null)}>Hủy</Button>
            <Button variant="destructive" onClick={() => { if (company && reason.trim()) decideCompany(company.id, false, reason.trim()); setCompany(null); }}>
              <Trash2 /> Từ chối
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
            <Button variant="destructive" onClick={() => { if (post && reason.trim()) decidePost(post.id, false, reason.trim()); setPost(null); }}>Từ chối tin</Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </AppPage>
  );
}

/* ------------------------------------------------------------------ */
/* Phân công GVHD                                                      */
/* ------------------------------------------------------------------ */

export function AdminAssignmentPage() {
  const { state, assignLecturer, autoAssignPeriod } = useStore();
  const rows = state.internships.filter((i) => ['approved', 'active', 'grading'].includes(i.status));

  const workload = state.lecturers.map((l) => ({
    lecturer: l,
    count: state.internships.filter((i) => i.lecturerId === l.id && !['rejected', 'cancelled', 'draft'].includes(i.status)).length,
  }));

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
    { key: 'company', header: 'Doanh nghiệp', cell: (i) => <span className="block max-w-56 truncate text-small">{state.companies.find((c) => c.id === i.companyId)?.shortName ?? i.mentorName}</span> },
    { key: 'status', header: 'Trạng thái', width: 130, cell: (i) => <InternshipStatusBadge status={i.status} /> },
    {
      key: 'assign',
      header: 'Giảng viên hướng dẫn',
      width: 260,
      cell: (i) => (
        <NativeSelect
          aria-label={`Phân công GVHD cho ${state.students.find((s) => s.id === i.studentId)?.name}`}
          value={i.lecturerId ?? ''}
          onChange={(e) => assignLecturer(i.id, e.target.value)}
        >
          <option value="">Chưa phân công</option>
          {state.lecturers.map((l) => <option key={l.id} value={l.id}>{l.name}</option>)}
        </NativeSelect>
      ),
    },
  ];

  const openPeriod = state.periods.find((p) => p.status === 'open');
  const unassignedCount = rows.filter((i) => !i.lecturerId).length;

  return (
    <AppPage
      title="Phân công giảng viên hướng dẫn"
      description={`${rows.length} sinh viên đã duyệt · ${unassignedCount} chưa phân công`}
      wide
      actions={
        openPeriod && unassignedCount > 0 ? (
          <Button size="toolbar" onClick={() => void autoAssignPeriod(openPeriod.id)}>
            <RefreshCw /> Tự động phân công GVHD
          </Button>
        ) : undefined
      }
    >
      <div className="grid gap-3 sm:grid-cols-3">
        {workload.map(({ lecturer, count }) => (
          <Card key={lecturer.id}>
            <CardContent className="grid gap-1.5 pt-4">
              <div className="flex items-center justify-between gap-2">
                <strong className="text-body font-semibold">{lecturer.name}</strong>
                <Badge variant={count >= lecturer.maxStudents ? 'warning' : 'secondary'}>{count}/{lecturer.maxStudents}</Badge>
              </div>
              <span className="text-small text-muted-foreground">{lecturer.department}</span>
              <Progress value={(count / lecturer.maxStudents) * 100} tone={count >= lecturer.maxStudents ? 'warning' : 'primary'} />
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
          minWidthClass="min-w-[52rem]"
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
  const { state, publishGrades, unlockGrade } = useStore();
  const [selected, setSelected] = useState<string[]>([]);
  const [unlock, setUnlock] = useState<Internship | null>(null);
  const [reason, setReason] = useState('');

  const rows = state.internships.filter((i) => ['grading', 'passed', 'failed'].includes(i.status) || i.finalScore !== undefined);

  function toggle(id: string) {
    setSelected((s) => (s.includes(id) ? s.filter((x) => x !== id) : [...s, id]));
  }

  const publishable = rows.filter((i) => i.finalScore !== undefined && !i.published);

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
          disabled={i.published || i.finalScore === undefined}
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
    { key: 'company', header: 'Doanh nghiệp', cell: (i) => <span className="block max-w-52 truncate text-small">{state.companies.find((c) => c.id === i.companyId)?.shortName ?? '—'}</span> },
    {
      key: 'components',
      header: 'Thành phần điểm',
      width: 220,
      cell: (i) => {
        const evals = state.evaluations.filter((e) => e.internshipId === i.id);
        return (
          <div className="grid gap-0.5 text-small text-muted-foreground">
            <span>DN: {formatScore(evals.find((e) => e.evaluatorRole === 'company')?.score)} · GV: {formatScore(evals.find((e) => e.evaluatorRole === 'lecturer')?.score)}</span>
            {evals.some((e) => e.evaluatorRole === 'reviewer') && <span>PB: {formatScore(evals.find((e) => e.evaluatorRole === 'reviewer')?.score)}</span>}
          </div>
        );
      },
    },
    { key: 'score', header: 'Tổng kết', width: 90, align: 'center', cell: (i) => <ScoreCell score={i.finalScore} /> },
    {
      key: 'published',
      header: 'Công bố',
      width: 110,
      cell: (i) => (i.published ? <Badge variant="success" dot>Đã công bố</Badge> : <Badge variant="outline">Chưa</Badge>),
    },
    {
      key: '__actions',
      header: '',
      width: 100,
      cell: (i) => (i.published ? <Button size="xs" variant="ghost" onClick={() => { setUnlock(i); setReason(''); }}>Mở khóa</Button> : null),
    },
  ];

  return (
    <AppPage
      title="Điểm & công bố kết quả"
      description={`${publishable.length} hồ sơ chờ công bố · ${rows.filter((i) => i.published).length} đã công bố`}
      wide
      actions={
        <Button size="toolbar" disabled={selected.length === 0} onClick={() => { publishGrades(selected); setSelected([]); }}>
          <CheckCircle2 /> Công bố {selected.length > 0 ? `(${selected.length})` : ''}
        </Button>
      }
    >
      <div className="grid gap-3 sm:grid-cols-3">
        <Stat label="Chờ công bố" value={publishable.length} unit="hồ sơ" highlight={publishable.length > 0} />
        <Stat label="Đã công bố" value={rows.filter((i) => i.published).length} unit="hồ sơ" />
        <Stat label="Điểm trung bình" value={rows.filter((i) => i.finalScore !== undefined).length === 0 ? '—' : (rows.reduce((sum, i) => sum + (i.finalScore ?? 0), 0) / rows.filter((i) => i.finalScore !== undefined).length).toFixed(2)} unit="/10" />
      </div>

      <Card>
        <DataTable
          label="Bảng điểm thực tập"
          columns={columns}
          rows={rows}
          getRowId={(i) => i.id}
          minWidthClass="min-w-[62rem]"
          emptyTitle="Chưa có điểm"
          emptyDescription="Điểm xuất hiện sau khi doanh nghiệp và giảng viên nộp phiếu đánh giá."
        />
      </Card>

      <Dialog open={!!unlock} onOpenChange={(open) => !open && setUnlock(null)}>
        <DialogContent className="sm:max-w-lg">
          <DialogHeader>
            <DialogTitle>Mở khóa điểm</DialogTitle>
            <DialogDescription>
              Mở khóa để doanh nghiệp/giảng viên chỉnh sửa phiếu đánh giá. Lý do được ghi vào nhật ký hệ thống.
            </DialogDescription>
          </DialogHeader>
          <Field label="Lý do mở khóa" htmlFor="unlock-reason" required>
            <Textarea
              id="unlock-reason"
              className="min-h-24 w-full rounded-md border border-input bg-background px-3 py-2 text-control outline-none focus-visible:border-primary focus-visible:shadow-focus-field"
              value={reason}
              onChange={(e) => setReason(e.target.value)}
              placeholder="Ví dụ: doanh nghiệp chấm nhầm điểm tiêu chí..."
            />
          </Field>
          <DialogFooter>
            <Button variant="outline" onClick={() => setUnlock(null)}>Hủy</Button>
            <Button onClick={() => { if (unlock && reason.trim()) unlockGrade(unlock.id, reason.trim()); setUnlock(null); }}>Mở khóa</Button>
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
  const { state, issueCertificate, revokeCertificate, retryCertificate } = useStore();
  const [revoke, setRevoke] = useState<Certificate | null>(null);
  const [reason, setReason] = useState('');

  const passed = state.internships.filter((i) => i.published && !state.certificates.some((c) => c.internshipId === i.id && c.status !== 'revoked'));

  const columns: Column<Certificate>[] = [
    {
      key: 'recordId',
      header: 'Chứng nhận',
      cell: (c) => {
        const student = state.students.find((s) => s.id === c.studentId);
        const internship = state.internships.find((i) => i.id === c.internshipId);
        return (
          <div className="min-w-0">
            <span className="block truncate font-mono text-small font-semibold">{c.recordId}</span>
            <span className="block truncate text-small text-muted-foreground">{student?.name} · {state.periods.find((p) => p.id === internship?.periodId)?.type}</span>
          </div>
        );
      },
    },
    { key: 'issuedAt', header: 'Ngày cấp', width: 110, cell: (c) => <span className="text-small tabular-nums">{formatDate(c.issuedAt)}</span> },
    { key: 'hash', header: 'Mã băm', cell: (c) => <span className="block max-w-48 truncate font-mono text-micro text-muted-foreground">{c.dataHash}</span> },
    { key: 'tx', header: 'Giao dịch', cell: (c) => <span className="block max-w-40 truncate font-mono text-micro text-muted-foreground">{c.txHash || '—'}</span> },
    { key: 'status', header: 'Trạng thái', width: 120, cell: (c) => <CertificateStatusBadge status={c.status} /> },
    {
      key: '__actions',
      header: '',
      width: 200,
      cell: (c) => (
        <div className="flex justify-end gap-1.5">
          {(c.status === 'failed' || c.status === 'queued') && <Button size="xs" onClick={() => retryCertificate(c.id)}><RefreshCw /> Gửi lại</Button>}
          {c.status === 'confirmed' && <Button size="xs" variant="outline" onClick={() => { setRevoke(c); setReason(''); }}>Thu hồi</Button>}
          <Button size="xs" variant="ghost" asChild><Link to={`/xac-minh?code=${encodeURIComponent(c.recordId)}`}>Xác minh</Link></Button>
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
          <Badge variant="outline">Polygon Amoy (testnet)</Badge>
        </CardHeader>
        <CardContent className="grid gap-2 sm:grid-cols-3">
          {[
            { name: 'Phòng Đào tạo', address: '0x9A2F…B41C', scope: 'Toàn trường', count: state.certificates.filter((c) => c.status === 'confirmed').length },
            { name: 'Khoa Công nghệ thông tin', address: '0x7F4C…8D20', scope: 'Chứng nhận TTTN', count: state.certificates.filter((c) => c.status === 'confirmed' && state.periods.find((p) => p.id === state.internships.find((i) => i.id === c.internshipId)?.periodId)?.type === 'TTTN').length },
            { name: 'Phòng Công tác Sinh viên', address: '0x3C1D…72E9', scope: 'Chứng nhận TTCS', count: state.certificates.filter((c) => c.status === 'confirmed' && state.periods.find((p) => p.id === state.internships.find((i) => i.id === c.internshipId)?.periodId)?.type === 'TTCS').length },
          ].map((wallet) => (
            <div key={wallet.address} className="grid gap-1 rounded-lg border px-3 py-2.5">
              <span className="flex items-center gap-1.5 text-body font-semibold"><Wallet className="size-4 text-primary" /> {wallet.name}</span>
              <span className="font-mono text-small text-muted-foreground">{wallet.address}</span>
              <span className="text-small text-muted-foreground">{wallet.scope}</span>
              <div className="mt-1 flex items-center justify-between gap-2">
                <Badge variant={wallet.count > 0 ? 'success' : 'secondary'} dot>{wallet.count > 0 ? 'Đang hoạt động' : 'Chưa phát hành'}</Badge>
                <span className="text-small tabular-nums text-muted-foreground">{wallet.count} bản ghi</span>
              </div>
            </div>
          ))}
        </CardContent>
        <CardContent className="pt-0">
          <p className="m-0 text-small text-muted-foreground">Chỉ ví được cấp quyền mới ghi được chứng nhận lên hợp đồng thông minh. Quyền có thể thu hồi bất cứ lúc nào; bản ghi đã ghi vẫn tồn tại trên chuỗi.</p>
        </CardContent>
      </Card>

      <Card>
        <CardHeader className="items-center justify-between">
          <CardTitle>Bản ghi chứng nhận</CardTitle>
          <Badge variant="outline">Polygon Amoy (testnet)</Badge>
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
        <CardHeader><CardTitle>Cấp chứng nhận cho hồ sơ đã công bố</CardTitle></CardHeader>
        <CardContent className="grid gap-2">
          {passed.length === 0 && <EmptyBlock>Mọi hồ sơ đã công bố đều có chứng nhận.</EmptyBlock>}
          {passed.map((internship) => {
            const student = state.students.find((s) => s.id === internship.studentId);
            const period = state.periods.find((p) => p.id === internship.periodId);
            return (
              <div key={internship.id} className="flex flex-wrap items-center gap-2 rounded-lg border px-3 py-2">
                <div className="min-w-0 flex-1">
                  <div className="text-body font-semibold">{student?.name} · {formatScore(internship.finalScore)}</div>
                  <div className="text-small text-muted-foreground">{period?.name} · {state.companies.find((c) => c.id === internship.companyId)?.shortName}</div>
                </div>
                <Button size="sm" onClick={() => issueCertificate(internship.id)}><ShieldCheck /> Cấp chứng nhận</Button>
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
          <DialogFooter>
            <Button variant="outline" onClick={() => setRevoke(null)}>Hủy</Button>
            <Button variant="destructive" onClick={() => { if (revoke && reason.trim()) revokeCertificate(revoke.id, reason.trim()); setRevoke(null); }}>Thu hồi</Button>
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
  const { state } = useStore();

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
      count: state.internships.filter((i) => i.companyId === company.id).length,
      jobs: state.jobs.filter((j) => j.companyId === company.id).length,
    }))
    .sort((a, b) => b.count - a.count)
    .slice(0, 8);

  const scores = state.internships.filter((i) => i.finalScore !== undefined).map((i) => i.finalScore!);
  const buckets = [
    { label: 'Xuất sắc (9–10)', value: scores.filter((s) => s >= 9).length, tone: 'bg-success' },
    { label: 'Giỏi (8–8.9)', value: scores.filter((s) => s >= 8 && s < 9).length, tone: 'bg-primary' },
    { label: 'Khá (6.5–7.9)', value: scores.filter((s) => s >= 6.5 && s < 8).length, tone: 'bg-info' },
    { label: 'Trung bình (5–6.4)', value: scores.filter((s) => s >= 5 && s < 6.5).length, tone: 'bg-warning' },
    { label: 'Chưa đạt (<5)', value: scores.filter((s) => s < 5).length, tone: 'bg-destructive' },
  ];
  const maxBucket = Math.max(1, ...buckets.map((b) => b.value));

  const csvRows = [
    ['Mã SV', 'Họ tên', 'Đợt', 'Doanh nghiệp', 'Điểm', 'Xếp loại', 'Trạng thái'],
    ...state.internships.map((i) => {
      const student = state.students.find((s) => s.id === i.studentId);
      return [
        student?.code ?? '',
        student?.name ?? '',
        state.periods.find((p) => p.id === i.periodId)?.code ?? '',
        state.companies.find((c) => c.id === i.companyId)?.shortName ?? '',
        i.finalScore ?? '',
        i.finalScore !== undefined ? gradeLabel(i.finalScore) : '',
        i.status,
      ];
    }),
  ];

  return (
    <AppPage
      title="Thống kê & báo cáo"
      description="Tổng hợp theo đợt, doanh nghiệp và phổ điểm"
      wide
      actions={<CsvButton rows={csvRows} filename="thong-ke-thuc-tap.csv" />}
    >
      <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
        <Stat label="Tổng hồ sơ" value={state.internships.length} unit="hồ sơ" />
        <Stat label="Đang thực tập" value={state.internships.filter((i) => i.status === 'active').length} unit="SV" />
        <Stat label="Đã hoàn thành" value={state.internships.filter((i) => i.status === 'passed').length} unit="SV" />
        <Stat label="Điểm trung bình" value={scores.length ? (scores.reduce((a, b) => a + b, 0) / scores.length).toFixed(2) : '—'} unit="/10" />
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
          {byCompany.map(({ company, count, jobs }) => (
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
    </AppPage>
  );
}

/* ------------------------------------------------------------------ */
/* Tài khoản                                                           */
/* ------------------------------------------------------------------ */

export function AdminAccountsPage() {
  const { state, refreshData, createAccount } = useStore();
  const [openCreate, setOpenCreate] = useState(false);
  const [accForm, setAccForm] = useState({
    role: 'student' as 'student' | 'lecturer',
    code: '',
    fullName: '',
    email: '',
    departmentOrClass: 'DH22CNTT01',
    majorOrSpec: 'Công nghệ thông tin',
    credits: 90,
  });

  const rows = state.users.map((user) => ({
    ...user,
    detail:
      user.role === 'student'
        ? state.students.find((s) => s.id === user.userId)
        : user.role === 'lecturer'
          ? state.lecturers.find((l) => l.id === user.userId)
          : user.role === 'employer'
            ? state.companies.find((c) => c.id === user.userId)
            : undefined,
  }));

  return (
    <AppPage title="Tài khoản & vai trò" description="Tài khoản demo của hệ thống, phân quyền theo vai trò">
      <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
        {(['student', 'lecturer', 'employer', 'admin'] as const).map((role) => (
          <Stat key={role} label={roleLabels[role]} value={rows.filter((r) => r.role === role).length} unit="tài khoản" />
        ))}
      </div>

      <Card>
        <CardHeader className="items-center justify-between">
          <CardTitle>Danh sách tài khoản</CardTitle>
          <Button size="sm" variant="outline" onClick={() => setOpenCreate(true)}>
            <Plus /> Tạo tài khoản
          </Button>
        </CardHeader>
        <CardContent className="overflow-x-auto">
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
              {rows.map((row) => (
                <TableRow key={row.username}>
                  <TableCell className="font-mono text-small font-semibold">{row.username}</TableCell>
                  <TableCell>{row.name}</TableCell>
                  <TableCell><Badge variant="outline">{roleLabels[row.role]}</Badge></TableCell>
                  <TableCell className="text-small text-muted-foreground">
                    {row.role === 'student'
                      ? (row.detail as { className?: string } | undefined)?.className
                      : row.role === 'lecturer'
                        ? (row.detail as { department?: string } | undefined)?.department
                        : row.role === 'employer'
                          ? (row.detail as { name?: string } | undefined)?.name
                          : 'Phòng Đào tạo'}
                  </TableCell>
                  <TableCell><Badge variant="success" dot>Đang hoạt động</Badge></TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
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
          </div>
          <DialogFooter>
            <Button variant="outline" onClick={() => setOpenCreate(false)}>Hủy</Button>
            <Button
              onClick={() => {
                if (!accForm.code.trim() || !accForm.fullName.trim() || !accForm.email.trim()) return;
                void createAccount(accForm).then(() => setOpenCreate(false));
              }}
            >
              <Plus /> Tạo tài khoản
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </AppPage>
  );
}
