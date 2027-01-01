import { useEffect, useMemo, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { useJobDetail } from '@/features/jobs/useJobDetail';
import { api } from '@/lib/api';
import { ApplicationHistory } from '@/features/jobs/ApplicationHistory';
import {
  ArrowLeft,
  BadgeCheck,
  Building2,
  CheckCircle2,
  ClipboardCheck,
  Copy,
  Download,
  FileText,
  Mail,
  MapPin,
  Phone,
  Plus,
  Save,
  Send,
  Upload,
  Users,
} from 'lucide-react';
import { AppPage, EmptyBlock, Field, InfoRow, ProgressLine, ScoreCell, SectionTitle, TypeBadge } from '@/components/shared';
import { ApplicationStatusBadge, InternshipStatusBadge, LogStatusBadge, PostStatusBadge } from '@/components/StatusBadge';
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
import { criteriaTemplates } from '@/lib/rubric';
import { useRubricTemplate } from '@/lib/use-rubric-template';
import type { Application, Criterion, Internship, JobPost, OfferTerms } from '@/data/types';
import { formatDate, formatScore, totalWeeks } from '@/lib/format';

function useCompany() {
  const { state, session } = useStore();
  const company = state.companies.find((c) => c.id === session?.userId);
  const jobs = state.jobs.filter((j) => j.companyId === company?.id);
  const jobIds = jobs.map((j) => j.id);
  const applications = state.applications.filter((a) => jobIds.includes(a.jobPostId));
  const internships = state.internships.filter((i) => i.companyId === company?.id);
  return { company, jobs, applications, internships };
}

/* ------------------------------------------------------------------ */
/* Tin tuyển dụng                                                      */
/* ------------------------------------------------------------------ */

export function EmployerPostsPage() {
  const { state, submitPost, updatePost, cloneJobPost } = useStore();
  const { jobs, applications } = useCompany();
  const navigate = useNavigate();

  const columns: Column<JobPost>[] = [
    {
      key: 'title',
      header: 'Tin tuyển dụng',
      cell: (job) => (
        <div className="min-w-0">
          <Link to={`/app/tin-tuyen-dung/${job.id}`} className="block truncate font-semibold text-foreground no-underline hover:text-primary">{job.title}</Link>
          <span className="block truncate text-small text-muted-foreground">{job.code} · {state.periods.find((p) => p.id === job.periodId)?.code}</span>
        </div>
      ),
    },
    { key: 'type', header: 'Loại', width: 80, cell: (job) => <TypeBadge type={job.type} /> },
    {
      key: 'quota',
      header: 'Chỉ tiêu',
      width: 130,
      cell: (job) => (
        <div className="grid gap-1">
          <span className="text-small tabular-nums">{job.accepted}/{job.quota} · {applications.filter((a) => a.jobPostId === job.id).length} đơn</span>
          <Progress value={(job.accepted / job.quota) * 100} tone={job.accepted >= job.quota ? 'success' : 'primary'} />
        </div>
      ),
    },
    { key: 'deadline', header: 'Hạn nộp', width: 110, cell: (job) => <span className="text-small tabular-nums">{formatDate(job.deadline)}</span> },
    { key: 'status', header: 'Trạng thái', width: 130, cell: (job) => <PostStatusBadge status={job.status} /> },
    {
      key: '__actions',
      header: '',
      width: 260,
      cell: (job) => (
        <div className="flex justify-end gap-1.5">
          {['draft', 'rejected', 'open'].includes(job.status) && <Button size="xs" variant="outline" onClick={() => navigate(`/app/tin-tuyen-dung/${job.id}`)}>Sửa</Button>}
          <Button size="xs" variant="ghost" onClick={() => void cloneJobPost(job.id).catch(() => undefined)} title="Nhân bản tin cũ"><Copy /> Nhân bản</Button>
          {['draft', 'rejected'].includes(job.status) && <Button size="xs" onClick={() => void submitPost(job.id).catch(() => undefined)}>Gửi duyệt</Button>}
          {['open', 'full'].includes(job.status) && <Button size="xs" variant="ghost" onClick={() => void updatePost(job.id, { status: 'closed' }).catch(() => undefined)}>Đóng</Button>}
        </div>
      ),
    },
  ];

  return (
    <AppPage
      title="Tin tuyển dụng"
      description={`${jobs.filter((j) => j.status === 'open').length} tin đang tuyển · ${applications.length} đơn ứng tuyển`}
      actions={<Button size="toolbar" onClick={() => navigate('/app/tin-tuyen-dung/moi')}><Plus /> Đăng tin mới</Button>}
    >
      <Card>
        <DataTable
          label="Tin tuyển dụng của doanh nghiệp"
          columns={columns}
          rows={jobs}
          getRowId={(j) => j.id}
          minWidthClass="min-w-[56rem]"
          emptyTitle="Chưa có tin tuyển dụng"
          emptyDescription="Đăng tin đầu tiên để tiếp cận sinh viên của Trường."
        />
      </Card>
    </AppPage>
  );
}

const emptyPost = {
  periodId: '',
  title: '',
  field: 'Công nghệ thông tin',
  description: '',
  requirements: '',
  benefits: '',
  quota: 1,
  location: '',
  mode: 'onsite' as JobPost['mode'],
  allowance: '',
  deadline: '',
};

export function EmployerPostFormPage() {
  const { id } = useParams<{ id: string }>();
  const { company } = useCompany();
  const editId = id === 'moi' ? undefined : id;
  const result = useJobDetail(editId);
  if (editId && !result) return <p role="status">Đang tải thông tin tuyển dụng…</p>;
  if (!company) return <AppPage title="Chưa tải được hồ sơ doanh nghiệp"><Button onClick={() => window.location.reload()}>Thử lại</Button></AppPage>;
  const editing = result?.job;
  if (editId && (!editing || editing.companyId !== company.id || !['draft', 'open', 'rejected'].includes(editing.status))) {
    return (
      <AppPage title="Không thể chỉnh sửa tin">
        <Card><EmptyState title={result?.error ?? 'Tin không thuộc doanh nghiệp hoặc không còn được phép chỉnh sửa'}
          action={<Button asChild><Link to="/app/tin-tuyen-dung">Về danh sách</Link></Button>} /></Card>
      </AppPage>
    );
  }
  return <PostEditor key={editId ?? 'new'} editing={editing} />;
}

function PostEditor({ editing }: { editing?: JobPost }) {
  const { state, createPost, updatePost, submitPost } = useStore();
  const { company } = useCompany();
  const navigate = useNavigate();

  const [values, setValues] = useState(() =>
    editing
      ? {
          periodId: editing.periodId,
          title: editing.title,
          field: editing.field,
          description: editing.description,
          requirements: editing.requirements,
          benefits: editing.benefits,
          quota: editing.quota,
          location: editing.location,
          mode: editing.mode,
          allowance: editing.allowance,
          deadline: editing.deadline.slice(0, 10),
        }
      : emptyPost,
  );
  const [errors, setErrors] = useState<Record<string, string>>({});
  const periods = state.periods.filter((p) => p.status === 'open');
  const [saving, setSaving] = useState(false);

  function set<K extends keyof typeof emptyPost>(key: K, value: (typeof emptyPost)[K]) {
    setValues((v) => ({ ...v, [key]: value }));
    setErrors((e) => ({ ...e, [key]: '' }));
  }

  function validate() {
    const next: Record<string, string> = {};
    if (!values.periodId) next.periodId = 'Chọn đợt thực tập';
    if (values.title.trim().length < 8) next.title = 'Tiêu đề cần ít nhất 8 ký tự';
    if (values.description.trim().length < 40) next.description = 'Mô tả cần ít nhất 40 ký tự';
    if (values.requirements.trim().length < 20) next.requirements = 'Nêu yêu cầu ứng viên';
    if (!values.location.trim()) next.location = 'Nhập địa điểm làm việc';
    if (!values.allowance.trim()) next.allowance = 'Nhập mức phụ cấp';
    if (!values.deadline) next.deadline = 'Chọn hạn nộp';
    if (values.quota < 1) next.quota = 'Chỉ tiêu tối thiểu 1';
    setErrors(next);
    return Object.keys(next).length === 0;
  }

  async function save(send: boolean) {
    if (saving) return;
    if (!company) return;
    if (!validate()) return;
    const period = state.periods.find((p) => p.id === values.periodId);
    const payload = {
      ...values,
      deadline: new Date(values.deadline + 'T23:59:59+07:00').toISOString(),
      companyId: company.id,
      type: period?.type ?? 'TTCS',
      title: values.title.trim(),
      description: [values.description.trim(), values.benefits.trim() && 'Quyền lợi\n' + values.benefits.trim()].filter(Boolean).join('\n\n'),
      requirements: values.requirements.trim(),
      location: values.location.trim(),
      allowance: values.allowance.trim(),
    };

    setSaving(true);
    try {
      const jobId = editing ? editing.id : await createPost(payload);
      if (editing) await updatePost(jobId, payload);
      if (send && editing?.status !== 'open') {
        try { await submitPost(jobId); }
        catch { navigate('/app/tin-tuyen-dung/' + jobId); return; }
      }
      navigate('/app/tin-tuyen-dung');
    } catch {
      // runMutation displays the API error. Keep the form open for corrections.
    } finally { setSaving(false); }
  }

  if (!company) return null;

  return (
    <AppPage
      title={editing ? 'Chỉnh sửa tin tuyển dụng' : 'Đăng tin tuyển dụng'}
      description={editing ? `${editing.code} · ${editing.status === 'open' ? 'Đang tuyển' : editing.status === 'pending' ? 'Chờ duyệt' : 'Bản nháp'}` : `Đăng bởi ${company.shortName}`}
      leading={<Button size="icon-sm" variant="ghost" aria-label="Quay lại" asChild><Link to="/app/tin-tuyen-dung"><ArrowLeft /></Link></Button>}
      actions={
        <div className="flex gap-2">
          <Button size="toolbar" disabled={saving} variant="outline" onClick={() => save(false)}><Save /> {editing?.status === 'open' ? 'Lưu và duyệt lại' : 'Lưu nháp'}</Button>
          {editing?.status !== 'open' && <Button disabled={saving} size="toolbar" onClick={() => save(true)}><Send /> Gửi duyệt</Button>}
        </div>
      }
    >
      {editing?.rejectReason && (
        <div className="rounded-lg border border-destructive/30 bg-destructive/5 px-3 py-2.5 text-body text-destructive">
          <strong className="block text-small">Tin bị từ chối</strong>
          {editing.rejectReason}
        </div>
      )}

      <div className="grid gap-3 lg:grid-cols-[minmax(0,1.6fr)_minmax(0,1fr)]">
        <Card>
          <CardHeader><CardTitle>Thông tin tin tuyển dụng</CardTitle></CardHeader>
          <CardContent className="grid gap-3">
            <div className="grid gap-3 sm:grid-cols-2">
              <Field label="Đợt thực tập" htmlFor="post-period" required error={errors.periodId}>
                <NativeSelect id="post-period" value={values.periodId} onChange={(e) => set('periodId', e.target.value)}>
                  <option value="">Chọn đợt</option>
                  {periods.map((p) => <option key={p.id} value={p.id}>{p.type} · {p.name}</option>)}
                </NativeSelect>
              </Field>
              <Field label="Lĩnh vực" htmlFor="post-field" required>
                <NativeSelect id="post-field" value={values.field} onChange={(e) => set('field', e.target.value)}>
                  {Array.from(new Set([values.field, 'Công nghệ thông tin', 'Dữ liệu & AI', 'Marketing & Truyền thông', 'Thiết kế & Sáng tạo', 'Tài chính – Ngân hàng', 'Thương mại & Phân phối', 'Khác'])).map((f) => (
                    <option key={f} value={f}>{f}</option>
                  ))}
                </NativeSelect>
              </Field>
              <Field label="Tiêu đề vị trí" htmlFor="post-title" required error={errors.title} className="sm:col-span-2">
                <Input id="post-title" value={values.title} onChange={(e) => set('title', e.target.value)} placeholder="Thực tập sinh Phát triển Web (ReactJS)" />
              </Field>
              <Field label="Mô tả công việc" htmlFor="post-desc" required error={errors.description} className="sm:col-span-2">
                <Textarea
                  id="post-desc"
                  className="min-h-28 w-full rounded-md border border-input bg-background px-3 py-2 text-control outline-none focus-visible:border-primary focus-visible:shadow-focus-field"
                  value={values.description}
                  onChange={(e) => set('description', e.target.value)}
                  placeholder="Công việc hằng ngày, team phụ trách, sản phẩm tham gia..."
                />
              </Field>
              <Field label="Yêu cầu ứng viên" htmlFor="post-req" required error={errors.requirements} className="sm:col-span-2">
                <Textarea
                  id="post-req"
                  className="min-h-24 w-full rounded-md border border-input bg-background px-3 py-2 text-control outline-none focus-visible:border-primary focus-visible:shadow-focus-field"
                  value={values.requirements}
                  onChange={(e) => set('requirements', e.target.value)}
                  placeholder="Kỹ năng, công cụ, số ngày làm việc tối thiểu..."
                />
              </Field>
              <Field label="Quyền lợi thực tập" htmlFor="post-benefits" className="sm:col-span-2">
                <Textarea
                  id="post-benefits"
                  className="min-h-20 w-full rounded-md border border-input bg-background px-3 py-2 text-control outline-none focus-visible:border-primary focus-visible:shadow-focus-field"
                  value={values.benefits}
                  onChange={(e) => set('benefits', e.target.value)}
                  placeholder="Phụ cấp, mentor, cơ hội chuyển chính thức..."
                />
              </Field>
            </div>
          </CardContent>
        </Card>

        <div className="grid content-start gap-3">
          <Card>
            <CardHeader><CardTitle>Điều kiện & chỉ tiêu</CardTitle></CardHeader>
            <CardContent className="grid gap-3">
              <Field label="Số lượng" htmlFor="post-quota" required error={errors.quota}>
                <Input id="post-quota" type="number" min={1} value={values.quota} onChange={(e) => set('quota', Number(e.target.value))} />
              </Field>
              <Field label="Hạn nộp" htmlFor="post-deadline" required error={errors.deadline}>
                <Input id="post-deadline" type="date" value={values.deadline} onChange={(e) => set('deadline', e.target.value)} />
              </Field>
              <Field label="Địa điểm" htmlFor="post-location" required error={errors.location}>
                <Input id="post-location" value={values.location} onChange={(e) => set('location', e.target.value)} placeholder="Quận 1, TP. Hồ Chí Minh" />
              </Field>
              <Field label="Hình thức" htmlFor="post-mode" required>
                <NativeSelect id="post-mode" value={values.mode} onChange={(e) => set('mode', e.target.value as JobPost['mode'])}>
                  <option value="onsite">Tại văn phòng</option>
                  <option value="hybrid">Hybrid</option>
                  <option value="online">Trực tuyến</option>
                </NativeSelect>
              </Field>
              <Field label="Phụ cấp" htmlFor="post-allowance" required error={errors.allowance}>
                <Input id="post-allowance" value={values.allowance} onChange={(e) => set('allowance', e.target.value)} placeholder="5.000.000đ/tháng" />
              </Field>
            </CardContent>
          </Card>

          <Card>
            <CardHeader><CardTitle>Quy trình duyệt tin</CardTitle></CardHeader>
            <CardContent className="grid gap-2 text-body text-muted-foreground">
              <p className="m-0">1. Doanh nghiệp lưu nháp và gửi Giáo vụ duyệt.</p>
              <p className="m-0">2. Giáo vụ kiểm tra nội dung, chỉ tiêu và tính hợp lệ.</p>
              <p className="m-0">3. Tin được đăng công khai đến sinh viên.</p>
              <p className="m-0 text-small">Tin bị từ chối sẽ hiển thị lý do để bạn chỉnh sửa và gửi lại.</p>
            </CardContent>
          </Card>
        </div>
      </div>
    </AppPage>
  );
}

/* ------------------------------------------------------------------ */
/* Ứng viên                                                            */
/* ------------------------------------------------------------------ */

export function EmployerCandidatesPage() {
  const { state, updateApplicationStatus, notify } = useStore();
  const [at, setAt] = useState('');
  const [location, setLocation] = useState('');
  const [saving, setSaving] = useState(false);
  const [jobFilter, setJobFilter] = useState('');
  const [statusFilter, setStatusFilter] = useState('');
  const [major, setMajor] = useState('');
  const [skill, setSkill] = useState('');
  const { applications, jobs } = useCompany();
  const [selected, setSelected] = useState<Application | null>(null);
  const [status, setStatus] = useState<Application['status']>('review');
  const [note, setNote] = useState('');
  const [mentors, setMentors] = useState<Array<{ userId: string; fullName: string; email: string; memberRole: string; position: string }>>([]);
  const [offerTerms, setOfferTerms] = useState<OfferTerms>({ positionTitle: '', mentorUserId: '', startDate: '', endDate: '' });

  useEffect(() => {
    void api.companyMembers()
      .then((list) => setMentors((list as typeof mentors).filter((member) => member.memberRole.toLowerCase() === 'mentor')))
      .catch((err: unknown) => {
        notify(err instanceof Error ? err.message : 'Không tải được danh sách mentor doanh nghiệp.', 'destructive');
      });
  }, [notify]);

  const matches = applications.filter(app => {
    const student = state.students.find(s => s.id === app.studentId);
    return (!jobFilter || app.jobPostId === jobFilter) && (!statusFilter || app.status === statusFilter)
      && (!major || student?.major.toLowerCase().includes(major.trim().toLowerCase()))
      && (!skill || student?.skills.join(', ').toLowerCase().includes(skill.trim().toLowerCase()));
  });
  const editable = selected && ['sent', 'review', 'interview'].includes(selected.status);
  const columns: Column<Application>[] = [
    {
      key: 'student',
      header: 'Ứng viên',
      cell: (app) => {
        const student = state.students.find((s) => s.id === app.studentId);
        return (
          <div className="min-w-0">
            <span className="block truncate font-semibold">{student?.name}</span>
            <span className="block truncate text-small text-muted-foreground">{student?.code} · {student?.major} · {student?.credits} tín chỉ</span>
          </div>
        );
      },
    },
    {
      key: 'job',
      header: 'Vị trí ứng tuyển',
      cell: (app) => <span className="block max-w-64 truncate text-body">{jobs.find((j) => j.id === app.jobPostId)?.title}</span>,
    },
    { key: 'appliedAt', header: 'Ngày nộp', width: 110, cell: (app) => <span className="text-small tabular-nums">{formatDate(app.appliedAt)}</span> },
    { key: 'status', header: 'Trạng thái', width: 140, cell: (app) => <ApplicationStatusBadge status={app.status} /> },
    {
      key: '__actions',
      header: '',
      width: 100,
      cell: (app) => (
        <Button
          size="xs"
          variant="outline"
          onClick={() => {
            const job = jobs.find((j) => j.id === app.jobPostId);
            const period = job ? state.periods.find((p) => p.id === job.periodId) : undefined;
            setSelected(app);
            setStatus(app.status === 'sent' ? 'review' : app.status === 'review' ? 'interview' : 'offer');
            setAt(''); setLocation(''); setNote('');
            setOfferTerms({
              positionTitle: app.offerPositionTitle ?? job?.title ?? '',
              mentorUserId: app.offerMentorUserId ?? '',
              startDate: app.offerStartDate?.slice(0, 10) ?? period?.startDate?.slice(0, 10) ?? '',
              endDate: app.offerEndDate?.slice(0, 10) ?? period?.endDate?.slice(0, 10) ?? '',
            });
          }}
        >
          Xử lý
        </Button>
      ),
    },
  ];

  const selectedStudent = selected ? state.students.find((s) => s.id === selected.studentId) : undefined;
  const selectedJob = selected ? state.jobs.find((j) => j.id === selected.jobPostId) : undefined;

  return (
    <AppPage title="Ứng viên" description={`${applications.length} đơn · ${applications.filter((a) => a.status === 'sent').length} đơn mới`} wide>
      <Card>
        <div className="grid gap-2 p-3 sm:grid-cols-2 lg:grid-cols-4">
          <NativeSelect aria-label="Vị trí ứng tuyển" value={jobFilter} onChange={e => setJobFilter(e.target.value)}>
            <option value="">Tất cả tin</option>
            {jobs.map(j => <option key={j.id} value={j.id}>{j.title}</option>)}
          </NativeSelect>
          <NativeSelect aria-label="Trạng thái đơn" value={statusFilter} onChange={e => setStatusFilter(e.target.value)}>
            <option value="">Tất cả trạng thái</option>
            {Object.entries({ sent: 'Mới nộp', review: 'Đang xem xét', interview: 'Phỏng vấn', offer: 'Đề nghị nhận', accepted: 'Đã nhận', rejected: 'Từ chối', withdrawn: 'Đã rút', expired: 'Hết hạn' })
              .map(([value, label]) => <option key={value} value={value}>{label}</option>)}
          </NativeSelect>
          <Input aria-label="Ngành học" placeholder="Ngành học" value={major} onChange={e => setMajor(e.target.value)} />
          <Input aria-label="Kỹ năng" placeholder="Kỹ năng" value={skill} onChange={e => setSkill(e.target.value)} />
        </div>
        <DataTable
          label="Đơn ứng tuyển của ứng viên"
          columns={columns}
          rows={matches}
          getRowId={(a) => a.id}
          minWidthClass="min-w-[58rem]"
          emptyTitle="Chưa có ứng viên"
          emptyDescription="Đơn ứng tuyển vào tin của doanh nghiệp sẽ xuất hiện ở đây."
        />
      </Card>

      <Dialog open={!!selected} onOpenChange={(open) => !open && setSelected(null)}>
        <DialogContent className="sm:max-w-2xl">
          <DialogHeader>
            <DialogTitle>{selectedStudent?.name}</DialogTitle>
            <DialogDescription>{selectedJob?.title} · nộp {formatDate(selected?.appliedAt)}</DialogDescription>
          </DialogHeader>
          {selected && selectedStudent && (
            <div className="grid gap-3">
              <div className="grid gap-2 sm:grid-cols-2">
                <InfoRow label="Mã số sinh viên" value={selectedStudent.code} />
                <InfoRow label="Lớp / Ngành" value={`${selectedStudent.className} · ${selectedStudent.major}`} />
                <InfoRow label="Trạng thái" value={<ApplicationStatusBadge status={selected.status} />} />
                <InfoRow label="Tín chỉ" value={`${selectedStudent.credits}`} />
                <InfoRow label="Email" value={selectedStudent.email} icon={<Mail />} />
                <InfoRow label="Điện thoại" value={selectedStudent.phone} icon={<Phone />} />
              </div>
              <div className="grid gap-1.5">
                <SectionTitle title="Kỹ năng" />
                <div className="flex flex-wrap gap-1.5">
                  {selectedStudent.skills.map((s) => <Badge key={s} variant="outline">{s}</Badge>)}
                </div>
              </div>
              <div className="grid gap-1.5">
                <SectionTitle title="Thư giới thiệu" />
                <p className="m-0 rounded-md bg-secondary/60 px-3 py-2 text-body text-muted-foreground">{selected.coverLetter}</p>
              </div>
              <div className="flex items-center gap-2 rounded-md border border-dashed px-3 py-2 text-body">
                <FileText className="size-4 text-primary" />
                <span className="min-w-0 flex-1 truncate">{selected.cvUrl ? 'CV của ' + selectedStudent.code : 'CV đã ngừng chia sẻ'}</span>
                {selected.cvUrl && <Button size="xs" variant="ghost" onClick={() => void api.downloadFile(selected.cvUrl!, 'CV-' + selectedStudent.code)
                  .catch(err => notify(err.message, 'destructive'))}>Tải CV</Button>}
              </div>
              {selected.interviewAt && <InfoRow label="Phỏng vấn" value={new Date(selected.interviewAt).toLocaleString('vi-VN') + ' · ' + selected.interviewLocation} />}
              {selected.note && <InfoRow label="Ghi chú" value={selected.note} />}
              <ApplicationHistory applicationId={selected.id} />
              {editable && <div className="grid gap-3 sm:grid-cols-2">
                <Field label="Chuyển trạng thái" htmlFor="candidate-status" required>
                  <NativeSelect id="candidate-status" value={status} onChange={e => setStatus(e.target.value as Application['status'])}>
                    {selected.status === 'sent' && <option value="review">Đang xem xét</option>}
                    {selected.status === 'review' && <option value="interview">Mời phỏng vấn</option>}
                    {selected.status !== 'sent' && <option value="offer">Đề nghị nhận thực tập</option>}
                    <option value="rejected">Từ chối</option>
                  </NativeSelect>
                </Field>
                {status === 'interview' && <>
                  <Field label="Thời gian phỏng vấn" htmlFor="interview-at" required>
                    <Input id="interview-at" type="datetime-local" value={at} onChange={e => setAt(e.target.value)} />
                  </Field>
                  <Field label="Địa điểm hoặc đường dẫn" htmlFor="interview-location" required>
                    <Input id="interview-location" value={location} onChange={e => setLocation(e.target.value)} />
                  </Field>
                </>}
                {(status === 'interview' || status === 'rejected') &&
                  <Field label={status === 'rejected' ? 'Lý do từ chối' : 'Ghi chú cho sinh viên'} htmlFor="candidate-note" required={status === 'rejected'}>
                    <Input id="candidate-note" value={note} onChange={e => setNote(e.target.value)} />
                  </Field>}
                {status === 'offer' && <>
                  <Field label="Vị trí trong Offer" htmlFor="offer-position" required>
                    <Input id="offer-position" value={offerTerms.positionTitle}
                      onChange={e => setOfferTerms(terms => ({ ...terms, positionTitle: e.target.value }))} />
                  </Field>
                  <Field label="Mentor phụ trách" htmlFor="offer-mentor">
                    <NativeSelect id="offer-mentor" value={offerTerms.mentorUserId ?? ''}
                      onChange={e => setOfferTerms(terms => ({ ...terms, mentorUserId: e.target.value }))}>
                      <option value="">Mặc định (Người đại diện doanh nghiệp)</option>
                      {mentors.map((mentor) => (
                        <option key={mentor.userId} value={mentor.userId}>
                          {mentor.fullName} ({mentor.position || mentor.email})
                        </option>
                      ))}
                    </NativeSelect>
                  </Field>
                  <Field label="Ngày bắt đầu thực tập" htmlFor="offer-start" required>
                    <Input id="offer-start" type="date" value={offerTerms.startDate}
                      onChange={e => setOfferTerms(terms => ({ ...terms, startDate: e.target.value }))} />
                  </Field>
                  <Field label="Ngày kết thúc thực tập" htmlFor="offer-end" required>
                    <Input id="offer-end" type="date" value={offerTerms.endDate}
                      onChange={e => setOfferTerms(terms => ({ ...terms, endDate: e.target.value }))} />
                  </Field>
                </>}
              </div>}
            </div>
          )}
          <DialogFooter>
            <Button variant="outline" onClick={() => setSelected(null)}>Đóng</Button>
            {editable && <Button disabled={saving || (status === 'rejected' && !note.trim()) ||
              (status === 'interview' && (!at || !location.trim())) ||
              (status === 'offer' && (!offerTerms.positionTitle.trim() || !offerTerms.startDate || !offerTerms.endDate))}
              onClick={async () => {
                if (!selected) return;
                setSaving(true);
                try {
                  await updateApplicationStatus(selected.id, status, note.trim() || undefined,
                    status === 'interview' ? new Date(at).toISOString() : undefined, location.trim() || undefined,
                    status === 'offer' ? offerTerms : undefined);
                  setSelected(null);
                } catch { /* Store reports the failure. */ }
                finally { setSaving(false); }
              }}>
              <Save /> Cập nhật
            </Button>}
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </AppPage>
  );
}

/* ------------------------------------------------------------------ */
/* Thực tập sinh                                                       */
/* ------------------------------------------------------------------ */

export function EmployerInternsPage() {
  const { state, confirmMentorLog, assignMentor, notify } = useStore();
  const { internships } = useCompany();
  const [selected, setSelected] = useState<Internship | null>(null);
  const [mentorNotes, setMentorNotes] = useState<Record<string, string>>({});
  const [submittingLogId, setSubmittingLogId] = useState<string | null>(null);
  const [members, setMembers] = useState<Array<{ userId: string; fullName: string; email: string; memberRole: string; position: string }>>([]);

  useEffect(() => {
    void api
      .companyMembers()
      .then((list) => setMembers(list as typeof members))
      .catch((err: unknown) => {
        notify(err instanceof Error ? err.message : 'Không tải được danh sách thành viên doanh nghiệp.', 'destructive');
      });
  }, [notify]);

  const active = internships.filter((i) => !['draft', 'pending', 'rejected', 'cancelled', 'revision'].includes(i.status));

  return (
    <AppPage title="Thực tập sinh" description={`${active.length} thực tập sinh đang tiếp nhận`}>
      {active.length === 0 && (
        <Card><EmptyState title="Chưa có thực tập sinh" description="Sinh viên xác nhận đề nghị nhận thực tập sẽ xuất hiện ở đây." /></Card>
      )}
      <div className="grid gap-3 lg:grid-cols-2">
        {active.map((internship) => {
          const student = state.students.find((s) => s.id === internship.studentId);
          const weeks = totalWeeks(internship.startDate, internship.endDate);
          const logs = state.logs.filter((l) => l.internshipId === internship.id);
          const eligible = logs.filter((l) => ['approved', 'confirmed', 'submitted', 'late'].includes(l.status)).length;
          return (
            <Card key={internship.id}>
              <CardHeader className="items-center gap-2">
                <div className="min-w-0">
                  <CardTitle>{student?.name}</CardTitle>
                  <p className="m-0 text-small text-muted-foreground">{student?.code} · {internship.position}</p>
                </div>
                <InternshipStatusBadge status={internship.status} />
              </CardHeader>
              <CardContent className="grid gap-2.5">
                <ProgressLine
                  value={(eligible / Math.max(1, weeks)) * 100}
                  tone={eligible / Math.max(1, weeks) >= 0.8 ? 'success' : 'warning'}
                  label={<><span>Nhật ký</span><span>{eligible}/{weeks} tuần</span></>}
                />
                <div className="grid gap-1.5 text-small text-muted-foreground">
                  <span>Thời gian: {formatDate(internship.startDate)} – {formatDate(internship.endDate)}</span>
                  <span>Mentor: {internship.mentorName}</span>
                  <span>GVHD: {state.lecturers.find((l) => l.id === internship.lecturerId)?.name ?? 'Chưa phân công'}</span>
                </div>
                {members.length > 0 && !['passed', 'failed', 'cancelled', 'rejected'].includes(internship.status) && (
                  <Field label="Phân công Mentor (NTD-08)" htmlFor={`assign-mentor-${internship.id}`}>
                    <NativeSelect
                      id={`assign-mentor-${internship.id}`}
                      value={members.find((m) => m.email.toLowerCase() === internship.mentorEmail?.toLowerCase())?.userId ?? ''}
                      onChange={(e) => {
                        if (e.target.value) void assignMentor(internship.id, e.target.value).catch(() => undefined);
                      }}
                    >
                      <option value="">
                        {internship.mentorName ? `Hiện tại: ${internship.mentorName}` : 'Chọn thành viên làm Mentor'}
                      </option>
                      {members.map((m) => (
                        <option key={m.userId} value={m.userId}>
                          {m.fullName} ({m.position || m.memberRole})
                        </option>
                      ))}
                    </NativeSelect>
                  </Field>
                )}
                <div className="flex flex-wrap gap-2">
                  <Button size="sm" variant="outline" onClick={() => setSelected(internship)}><ClipboardCheck /> Nhật ký ({logs.filter((l) => !l.mentorConfirmed).length} chờ xác nhận)</Button>
                  <Button size="sm" variant="ghost" asChild><Link to="/app/danh-gia"><FileText /> Đánh giá</Link></Button>
                </div>
              </CardContent>
            </Card>
          );
        })}
      </div>

      <Dialog open={!!selected} onOpenChange={(open) => !open && setSelected(null)}>
        <DialogContent className="sm:max-w-2xl">
          <DialogHeader>
            <DialogTitle>Nhật ký của {selected ? state.students.find((s) => s.id === selected.studentId)?.name : ''}</DialogTitle>
            <DialogDescription>Xác nhận nhật ký để giảng viên hướng dẫn nhận xét.</DialogDescription>
          </DialogHeader>
          <div className="grid max-h-[60vh] gap-2 overflow-y-auto">
            {selected && state.logs.filter((l) => l.internshipId === selected.id).sort((a, b) => b.weekNo - a.weekNo).map((log) => (
              <div key={log.id} className="grid gap-1 rounded-lg border px-3 py-2">
                <div className="flex items-center gap-2">
                  <strong className="text-body">Tuần {log.weekNo}</strong>
                  <LogStatusBadge status={log.status} />
                  {log.mentorConfirmed && <Badge variant="success" className="ml-auto">Đã xác nhận</Badge>}
                </div>
                <p className="m-0 text-small text-muted-foreground">{log.content}</p>
                {log.result && (
                  <p className="m-0 text-micro text-muted-foreground">
                    <strong className="text-foreground">Kết quả: </strong>{log.result}
                  </p>
                )}
                {log.difficulty && (
                  <p className="m-0 text-micro text-muted-foreground">
                    <strong className="text-foreground">Khó khăn: </strong>{log.difficulty}
                  </p>
                )}
                {log.attachmentUrl && (
                  <div className="pt-0.5">
                    <Button
                      type="button"
                      size="xs"
                      variant="outline"
                      onClick={() => void api.downloadFile(log.attachmentUrl!, log.fileName ?? `minh-chung-tuan-${log.weekNo}.pdf`)}
                    >
                      <Download /> Tải minh chứng
                    </Button>
                  </div>
                )}
                {log.mentorConfirmed && log.mentorNote && (
                  <p className="m-0 rounded bg-secondary/50 px-2 py-1 text-micro text-muted-foreground">
                    <strong className="text-foreground">Ghi chú Mentor: </strong>{log.mentorNote}
                  </p>
                )}
                {!log.mentorConfirmed && selected.status !== 'cancelled' && selected.status !== 'rejected' && (
                  <div className="flex flex-wrap items-center gap-2 pt-1">
                    <Input
                      className="h-8 min-w-44 flex-1 text-small"
                      aria-label={`Ghi chú Mentor cho tuần ${log.weekNo}`}
                      placeholder="Ghi chú xác nhận (tùy chọn)..."
                      value={mentorNotes[log.id] ?? ''}
                      onChange={(e) => setMentorNotes((prev) => ({ ...prev, [log.id]: e.target.value }))}
                    />
                    <Button
                      size="xs"
                      disabled={submittingLogId === log.id}
                      onClick={async () => {
                        setSubmittingLogId(log.id);
                        try {
                          await confirmMentorLog(log.id, mentorNotes[log.id]);
                        } catch {
                          // Error toast handled by store
                        } finally {
                          setSubmittingLogId(null);
                        }
                      }}
                    >
                      <CheckCircle2 /> Xác nhận
                    </Button>
                  </div>
                )}
              </div>
            ))}
            {selected && state.logs.filter((l) => l.internshipId === selected.id).length === 0 && <EmptyBlock>Chưa có nhật ký.</EmptyBlock>}
          </div>
          <DialogFooter><Button variant="outline" onClick={() => setSelected(null)}>Đóng</Button></DialogFooter>
        </DialogContent>
      </Dialog>
    </AppPage>
  );
}

/* ------------------------------------------------------------------ */
/* Đánh giá thực tập sinh                                              */
/* ------------------------------------------------------------------ */

const COMPANY_FALLBACK_CRITERIA = criteriaTemplates.companyCriteria([8, 8, 8, 8, 8]);

export function EmployerEvaluationsPage() {
  const { state, gradeInternship, notify } = useStore();
  const { internships } = useCompany();
  const eligible = internships.filter((i) => ['active', 'grading', 'approved', 'passed'].includes(i.status));
  const [selectedId, setSelectedId] = useState('');
  const internship = eligible.find((i) => i.id === selectedId) ?? eligible[0];

  const existing = internship
    ? state.evaluations.find((e) => e.internshipId === internship.id && e.evaluatorRole === 'company')
    : undefined;
  const templateCriteria = useRubricTemplate('Company', COMPANY_FALLBACK_CRITERIA);

  const criteria: Criterion[] = useMemo(
    () => (existing?.criteria.length ? existing.criteria : templateCriteria),
    [existing, templateCriteria],
  );

  const [scores, setScores] = useState<Record<string, number>>({});
  const [comment, setComment] = useState('');
  const [signedFileId, setSignedFileId] = useState<string | null>(null);
  const [signedFileName, setSignedFileName] = useState('');
  const [uploadingSigned, setUploadingSigned] = useState(false);
  const [initializedFor, setInitializedFor] = useState('');

  if (internship && initializedFor !== internship.id) {
    setScores(Object.fromEntries(criteria.map((c) => [c.label, existing?.criteria.find((x) => x.label === c.label)?.score ?? c.score])));
    setComment(existing?.comment ?? '');
    setSignedFileId(null);
    setSignedFileName('');
    setInitializedFor(internship.id);
  }

  const student = internship ? state.students.find((s) => s.id === internship.studentId) : undefined;
  const total = criteria.reduce((sum, c) => sum + ((scores[c.label] ?? 0) * c.weight) / 100, 0);
  const lecturerEval = internship ? state.evaluations.find((e) => e.internshipId === internship.id && e.evaluatorRole === 'lecturer') : undefined;

  async function handleSignedUpload(file: File | undefined) {
    if (!file) return;
    setUploadingSigned(true);
    try {
      const uploaded = await api.upload(file, 'evaluation');
      setSignedFileId(uploaded.id);
      setSignedFileName(uploaded.fileName);
      notify(`Đã tải lên phiếu đánh giá: ${uploaded.fileName}`);
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Không tải lên được phiếu đánh giá.', 'destructive');
    } finally {
      setUploadingSigned(false);
    }
  }

  if (!internship) {
    return (
      <AppPage title="Đánh giá thực tập sinh">
        <Card><EmptyState title="Chưa có thực tập sinh cần đánh giá" description="Thực tập sinh đang thực tập sẽ xuất hiện ở đây." /></Card>
      </AppPage>
    );
  }

  return (
    <AppPage
      title="Đánh giá thực tập sinh"
      description={student ? `${student.name} · ${internship.position}` : ''}
      actions={
        <NativeSelect className="w-72" aria-label="Chọn thực tập sinh" value={internship.id} onChange={(e) => setSelectedId(e.target.value)}>
          {eligible.map((i) => (
            <option key={i.id} value={i.id}>{state.students.find((s) => s.id === i.studentId)?.name} · {i.position}</option>
          ))}
        </NativeSelect>
      }
    >
      <div className="grid gap-3 lg:grid-cols-[minmax(0,1.5fr)_minmax(0,1fr)]">
        <Card>
          <CardHeader className="items-center justify-between">
            <CardTitle>Phiếu đánh giá của doanh nghiệp</CardTitle>
            <Badge variant={existing?.locked ? 'success' : 'warning'}>{existing?.locked ? 'Đã khóa' : 'Chưa nộp'}</Badge>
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
                    disabled={!!existing?.locked}
                    onChange={(e) => setScores((s) => ({ ...s, [criterion.label]: Number(e.target.value) }))}
                    className="h-2 flex-1 accent-primary"
                    aria-label={criterion.label}
                  />
                  <span className="w-12 rounded-md bg-secondary px-2 py-1 text-center text-body font-semibold tabular-nums">{(scores[criterion.label] ?? 0).toFixed(1)}</span>
                </div>
              </div>
            ))}
            <Field label="Nhận xét của mentor" htmlFor="company-comment">
              <Textarea
                id="company-comment"
                className="min-h-24 w-full rounded-md border border-input bg-background px-3 py-2 text-control outline-none focus-visible:border-primary focus-visible:shadow-focus-field"
                value={comment}
                disabled={!!existing?.locked}
                onChange={(e) => setComment(e.target.value)}
                placeholder="Thái độ, kỹ năng, kết quả công việc và đề xuất..."
              />
            </Field>
            <div className="flex flex-wrap items-center justify-between gap-2 rounded-lg bg-secondary/60 px-3 py-2">
              <span className="text-body text-muted-foreground">Điểm có trọng số (BR-27)</span>
              <span className="text-title font-bold tabular-nums text-primary">{total.toFixed(2)}</span>
            </div>
            {!existing?.locked && (
              <div className="flex justify-end gap-2">
                <Button
                  variant="outline"
                  disabled={uploadingSigned}
                  onClick={() => gradeInternship(internship.id, 'company', criteria.map((c) => ({ ...c, score: scores[c.label] ?? c.score })), comment.trim() || 'Đã đánh giá.', false, signedFileId)}
                >
                  Lưu nháp
                </Button>
                <Button
                  disabled={uploadingSigned}
                  onClick={() => gradeInternship(internship.id, 'company', criteria.map((c) => ({ ...c, score: scores[c.label] ?? c.score })), comment.trim() || 'Đã đánh giá.', true, signedFileId)}
                >
                  <CheckCircle2 /> Nộp phiếu
                </Button>
              </div>
            )}
            {existing?.locked && <p className="m-0 text-small text-muted-foreground">Phiếu đã khóa. Liên hệ Giáo vụ nếu cần điều chỉnh.</p>}
          </CardContent>
        </Card>

        <div className="grid content-start gap-3">
          <Card>
            <CardHeader><CardTitle>Thông tin thực tập</CardTitle></CardHeader>
            <CardContent className="grid gap-2">
              <InfoRow label="Sinh viên" value={student?.name ?? '—'} icon={<Users />} />
              <InfoRow label="Trường/Khoa" value={`${student?.major ?? ''} · ${student?.className ?? ''}`} icon={<BadgeCheck />} />
              <InfoRow label="Thời gian" value={`${formatDate(internship.startDate)} – ${formatDate(internship.endDate)}`} />
              <InfoRow label="Đợt" value={state.periods.find((p) => p.id === internship.periodId)?.name ?? '—'} />
              <InfoRow label="Điểm tổng kết" value={formatScore(internship.finalScore)} />
            </CardContent>
          </Card>

          <Card>
            <CardHeader><CardTitle>Phiếu đánh giá có ký tên &amp; đóng dấu</CardTitle></CardHeader>
            <CardContent className="grid gap-2">
              <label htmlFor="stamped-eval" className="flex cursor-pointer items-center justify-between gap-2 rounded-md border border-dashed bg-secondary/50 px-3 py-2 text-small text-muted-foreground hover:border-primary">
                <span className="flex items-center gap-1.5">
                  <Upload className="size-3.5" />
                  {uploadingSigned ? 'Đang tải lên...' : signedFileName || 'Tải phiếu có chữ ký & đóng dấu (PDF/JPG/PNG)'}
                </span>
                <span>Chọn file</span>
                <input
                  id="stamped-eval"
                  type="file"
                  className="sr-only"
                  disabled={!!existing?.locked || uploadingSigned}
                  accept=".pdf,.jpg,.jpeg,.png"
                  onChange={(e) => {
                    void handleSignedUpload(e.target.files?.[0]);
                    e.target.value = '';
                  }}
                />
              </label>
              {existing?.signedFileUrl && (
                <Button
                  type="button"
                  size="xs"
                  variant="outline"
                  className="w-fit"
                  onClick={() => void api.downloadFile(existing.signedFileUrl!, `phieu-danh-gia-${student?.code ?? internship.code}.pdf`)}
                >
                  <Download /> Tải phiếu đã đính kèm
                </Button>
              )}
            </CardContent>
          </Card>

          <Card>
            <CardHeader><CardTitle>Điểm giảng viên</CardTitle></CardHeader>
            <CardContent className="grid gap-2">
              {lecturerEval ? (
                <>
                  <div className="flex items-center justify-between"><span className="text-body text-muted-foreground">Điểm</span><ScoreCell score={lecturerEval.score} /></div>
                  {lecturerEval.criteria.map((c) => (
                    <div key={c.label} className="flex items-center justify-between gap-2 text-small">
                      <span className="truncate text-muted-foreground">{c.label} ({c.weight}%)</span>
                      <span className="font-semibold tabular-nums">{c.score.toFixed(1)}</span>
                    </div>
                  ))}
                  <p className="m-0 mt-1 border-t pt-2 text-small text-muted-foreground">“{lecturerEval.comment}”</p>
                </>
              ) : (
                <EmptyBlock>Giảng viên chưa nộp điểm.</EmptyBlock>
              )}
            </CardContent>
          </Card>
        </div>
      </div>
    </AppPage>
  );
}

/* ------------------------------------------------------------------ */
/* Hồ sơ doanh nghiệp                                                  */
/* ------------------------------------------------------------------ */

export function EmployerProfilePage() {
  const { state, session, updateCompany, notify } = useStore();
  const [file, setFile] = useState<File>();
  const [saving, setSaving] = useState(false);
  const { company } = useCompany();
  const [values, setValues] = useState(() => ({
    name: company?.name ?? '',
    shortName: company?.shortName ?? '',
    taxCode: company?.taxCode ?? '',
    address: company?.address ?? '',
    field: company?.field ?? '',
    size: company?.size ?? '',
    website: company?.website ?? '',
    description: company?.description ?? '',
    representative: company?.representative ?? '',
    contactName: company?.contactName ?? '',
    contactEmail: company?.contactEmail ?? '',
    contactPhone: company?.contactPhone ?? '',
    logoUrl: company?.logoUrl ?? '',
  }));

  const [members, setMembers] = useState<Array<{ userId: string; fullName: string; email: string; memberRole: string; position: string }>>([]);
  const [inviteOpen, setInviteOpen] = useState(false);
  const [inviteForm, setInviteForm] = useState({ fullName: '', email: '', password: '', memberRole: 'Mentor', position: 'Mentor kỹ thuật' });

  useEffect(() => {
    void api
      .companyMembers()
      .then((list) => setMembers(list as typeof members))
      .catch((err: unknown) => {
        notify(err instanceof Error ? err.message : 'Không tải được danh sách thành viên doanh nghiệp.', 'destructive');
      });
  }, [notify]);

  if (!company) return null;

  async function saveCompany() {
    if (!company || saving) return;
    setSaving(true);
    try {
      const proofDocumentUrl = file ? (await api.upload(file, 'company')).url : company.proofDocumentUrl;
      await updateCompany(company.id, { ...values, proofDocumentUrl });
      setFile(undefined);
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Không thể lưu hồ sơ', 'destructive');
    } finally { setSaving(false); }
  }

  function set(key: keyof typeof values, value: string) {
    setValues((v) => ({ ...v, [key]: value }));
  }

  return (
    <AppPage
      title="Hồ sơ doanh nghiệp"
      description="Thông tin hiển thị với sinh viên và dùng để xác thực với Nhà trường"
      actions={<Button size="toolbar" disabled={saving || company.status === 'locked'} onClick={saveCompany}><Save /> Lưu thay đổi</Button>}
    >
      <div className="grid gap-3 lg:grid-cols-[minmax(0,1.5fr)_minmax(0,1fr)]">
        <Card>
          <CardHeader className="items-center gap-2">
            <span className="grid size-12 flex-none place-items-center rounded-xl border border-primary/15 bg-accent text-lead font-bold text-primary">{company.logoText}</span>
            <div className="min-w-0">
              <CardTitle>{company.name}</CardTitle>
              <p className="m-0 text-small text-muted-foreground">{company.field} · {company.size}</p>
            </div>
            <Badge variant={company.status === 'verified' ? 'success' : company.status === 'pending' ? 'warning' : 'destructive'} dot className="ml-auto">
              {company.status === 'verified' ? 'Đã xác thực' : company.status === 'pending' ? 'Chờ xác thực' : company.status === 'locked' ? 'Đã khóa' : 'Bị từ chối'}
            </Badge>
          </CardHeader>
          <CardContent className="grid gap-3">
            <div className="grid gap-3 sm:grid-cols-2">
              <Field label="Tên doanh nghiệp" htmlFor="co-name" required className="sm:col-span-2">
                <Input readOnly id="co-name" value={values.name} />
              </Field>
              <Field label="Tên ngắn" htmlFor="co-short" required>
                <Input readOnly id="co-short" value={values.shortName} />
              </Field>
              <Field label="Mã số thuế" htmlFor="co-tax" required>
                <Input readOnly id="co-tax" value={values.taxCode} />
              </Field>
              <Field label="Lĩnh vực" htmlFor="co-field" required>
                <Input id="co-field" value={values.field} onChange={(e) => set('field', e.target.value)} />
              </Field>
              <Field label="Quy mô" htmlFor="co-size">
                <Input readOnly id="co-size" value={values.size} />
              </Field>
              <Field label="Đường dẫn logo" htmlFor="co-logo">
                <Input id="co-logo" type="url" value={values.logoUrl} onChange={e => set('logoUrl', e.target.value)} />
              </Field>
              <Field label="Website" htmlFor="co-website">
                <Input id="co-website" value={values.website} onChange={(e) => set('website', e.target.value)} />
              </Field>
              <Field label="Người đại diện" htmlFor="co-rep" required>
                <Input readOnly id="co-rep" value={values.representative} />
              </Field>
              <Field label="Người liên hệ" htmlFor="co-contact" required>
                <Input readOnly id="co-contact" value={values.contactName} />
              </Field>
              <Field label="Email" htmlFor="co-email" required>
                <Input readOnly id="co-email" type="email" value={values.contactEmail} />
              </Field>
              <Field label="Điện thoại" htmlFor="co-phone" required>
                <Input id="co-phone" value={values.contactPhone} onChange={(e) => set('contactPhone', e.target.value)} />
              </Field>
              <Field label="Địa chỉ trụ sở" htmlFor="co-address" required className="sm:col-span-2">
                <Input id="co-address" value={values.address} onChange={(e) => set('address', e.target.value)} />
              </Field>
              <Field label="Giới thiệu doanh nghiệp" htmlFor="co-desc" className="sm:col-span-2">
                <Textarea
                  id="co-desc"
                  className="min-h-28 w-full rounded-md border border-input bg-background px-3 py-2 text-control outline-none focus-visible:border-primary focus-visible:shadow-focus-field"
                  value={values.description}
                  onChange={(e) => set('description', e.target.value)}
                />
              </Field>
            </div>
          </CardContent>
        </Card>

        <div className="grid content-start gap-3">
          <Card>
            <CardHeader><CardTitle>Xem trước hồ sơ</CardTitle></CardHeader>
            <CardContent className="grid gap-2 text-body">
              <p className="m-0 text-muted-foreground">{values.description || 'Chưa có mô tả.'}</p>
              <div className="grid gap-1.5 text-small">
                <span className="flex items-center gap-1.5"><MapPin className="size-3.5 text-muted-foreground" /> {values.address || '—'}</span>
                <span className="flex items-center gap-1.5"><Mail className="size-3.5 text-muted-foreground" /> {values.contactEmail || '—'}</span>
                <span className="flex items-center gap-1.5"><Phone className="size-3.5 text-muted-foreground" /> {values.contactPhone || '—'}</span>
                <span className="flex items-center gap-1.5"><Building2 className="size-3.5 text-muted-foreground" /> MST {values.taxCode || '—'}</span>
              </div>
            </CardContent>
          </Card>

          <Card>
            <CardHeader><CardTitle>Tài liệu xác thực</CardTitle></CardHeader>
            <CardContent className="grid gap-2">
              <label htmlFor="co-file" className="flex cursor-pointer items-center justify-between gap-2 rounded-md border border-dashed bg-secondary/50 px-3 py-2.5 text-small text-muted-foreground hover:border-primary">
                <span className="flex items-center gap-1.5"><Upload className="size-3.5" /> Giấy phép kinh doanh</span>
                <span>{file?.name ?? 'Chọn tệp'}</span>
                <input id="co-file" type="file" className="sr-only" accept=".pdf,.jpg,.jpeg,.png" onChange={e => setFile(e.target.files?.[0])} />
              </label>
              {company.proofDocumentUrl && <Button variant="outline" size="sm" onClick={() => void api.downloadFile(company.proofDocumentUrl!, 'giay-phep-' + company.taxCode)
                .catch(err => notify(err.message, 'destructive'))}>Tải giấy phép hiện tại</Button>}
              <p className="m-0 text-small text-muted-foreground">Chọn PDF, JPG hoặc PNG tối đa 5 MB rồi lưu thay đổi.</p>
              {company.note && <p className="text-small">{company.note}</p>}
            </CardContent>
          </Card>

          <Card>
            <CardHeader><CardTitle>Tổng quan</CardTitle></CardHeader>
            <CardContent className="grid gap-2">
              <div className="flex items-center justify-between text-body"><span className="text-muted-foreground">Tin đang tuyển</span><strong>{state.jobs.filter((j) => j.companyId === company.id && j.status === 'open').length}</strong></div>
              <div className="flex items-center justify-between text-body"><span className="text-muted-foreground">Thực tập sinh</span><strong>{state.internships.filter((i) => i.companyId === company.id).length}</strong></div>
              <div className="flex items-center justify-between text-body"><span className="text-muted-foreground">Ngày tham gia</span><strong>{formatDate('2025-09-01')}</strong></div>
              <div className="flex items-center gap-2 rounded-md bg-accent px-3 py-2 text-small text-primary"><BadgeCheck className="size-4" /> Doanh nghiệp đối tác của Khoa CNTT</div>
            </CardContent>
          </Card>

          <Card>
            <CardHeader className="items-center justify-between">
              <CardTitle>HR &amp; Mentor ({members.length})</CardTitle>
              {session?.memberRole === 'Admin' && company.status === 'verified' && <Button size="xs" variant="outline" onClick={() => setInviteOpen(true)}><Plus /> Mời</Button>}
            </CardHeader>
            <CardContent className="grid gap-2">
              {members.length === 0 ? (
                <p className="m-0 text-small text-muted-foreground">Chưa có danh sách thành viên.</p>
              ) : (
                members.map((m) => (
                  <div key={m.userId} className="flex items-center justify-between gap-2 rounded-lg border px-2.5 py-2 text-small">
                    <div className="min-w-0">
                      <div className="truncate font-semibold">{m.fullName}</div>
                      <div className="truncate text-micro text-muted-foreground">{m.email} · {m.position}</div>
                    </div>
                    <Badge variant="outline">{m.memberRole}</Badge>
                  </div>
                ))
              )}
            </CardContent>
          </Card>
        </div>
      </div>

      <Dialog open={inviteOpen} onOpenChange={setInviteOpen}>
        <DialogContent className="max-w-md">
          <DialogHeader>
            <DialogTitle>Thêm thành viên doanh nghiệp</DialogTitle>
            <DialogDescription>HR quản lý tuyển dụng. Mentor theo dõi thực tập. Quản trị có thêm quyền tạo tài khoản.</DialogDescription>
          </DialogHeader>
          <div className="grid gap-3">
            <Field label="Họ tên" htmlFor="inv-name" required>
              <Input id="inv-name" value={inviteForm.fullName} onChange={(e) => setInviteForm((f) => ({ ...f, fullName: e.target.value }))} />
            </Field>
            <Field label="Email" htmlFor="inv-email" required>
              <Input id="inv-email" type="email" value={inviteForm.email} onChange={(e) => setInviteForm((f) => ({ ...f, email: e.target.value }))} />
            </Field>
            <Field label="Mật khẩu ban đầu" htmlFor="inv-password" required>
              <Input id="inv-password" autoComplete="new-password" type="password" value={inviteForm.password}
                onChange={e => setInviteForm(f => ({ ...f, password: e.target.value }))} />
            </Field>
            <Field label="Vai trò" htmlFor="inv-role">
              <NativeSelect id="inv-role" value={inviteForm.memberRole} onChange={(e) => setInviteForm((f) => ({ ...f, memberRole: e.target.value }))}>
                <option value="Mentor">Mentor hướng dẫn</option>
                <option value="Hr">Nhân sự (HR)</option>
                <option value="Admin">Quản trị doanh nghiệp</option>
              </NativeSelect>
            </Field>
            <Field label="Chức vụ" htmlFor="inv-pos">
              <Input id="inv-pos" value={inviteForm.position} onChange={(e) => setInviteForm((f) => ({ ...f, position: e.target.value }))} />
            </Field>
          </div>
          <DialogFooter>
            <Button variant="outline" onClick={() => setInviteOpen(false)}>Hủy</Button>
            <Button
              onClick={() => {
                if (!inviteForm.fullName.trim() || !inviteForm.email.trim()) return;
                void api.inviteCompanyMember(inviteForm).then(() => api.companyMembers()).then((list) => {
                  setMembers(list as typeof members);
                  setInviteForm(f => ({ ...f, password: '', fullName: '', email: '' }));
                  setInviteOpen(false);
                }).catch(err => notify(err.message, 'destructive'));
              }}
            >
              Tạo tài khoản
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </AppPage>
  );
}
