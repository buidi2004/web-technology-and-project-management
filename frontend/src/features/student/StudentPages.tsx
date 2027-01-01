import { ApplicationHistory } from '@/features/jobs/ApplicationHistory';
import { useEffect, useMemo, useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import {
  AlertTriangle,
  BadgeCheck,
  CalendarClock,
  CheckCircle2,
  ClipboardCheck,
  Download,
  ExternalLink,
  FileText,
  Loader2,
  Printer,
  ScanSearch,
  Send,
  ShieldCheck,
  Star,
  Upload,
} from 'lucide-react';
import { AppPage, EmptyBlock, Field, InfoRow, ProgressLine, ScoreCell, Stat, TypeBadge } from '@/components/shared';
import { ApplicationStatusBadge, CertificateStatusBadge, InternshipStatusBadge, LogStatusBadge, PeriodStatusBadge, ReportStatusBadge } from '@/components/StatusBadge';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { DataTable, type Column } from '@/components/blocks/shell';
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { EmptyState } from '@/components/ui/empty-state';
import { Checkbox } from '@/components/ui/checkbox';
import { Input } from '@/components/ui/input';
import { Textarea } from '@/components/ui/textarea';
import { NativeSelect } from '@/components/ui/native-select';
import { useStore, type RegisterInternshipInput } from '@/data/store';
import type { Application, Internship, Report, WeeklyLog } from '@/data/types';
import { daysLeft, formatDate, formatDateTime, formatScore, totalWeeks } from '@/lib/format';
import { QRCodeSVG } from 'qrcode.react';
import { api } from '@/lib/api';

export function useMyInternship() {
  const { state, session } = useStore();
  const student = state.students.find((s) => s.id === session?.userId);
  const internships = state.internships.filter((i) => i.studentId === student?.id);
  const current =
    internships.find((i) => ['active', 'grading', 'approved'].includes(i.status)) ??
    internships.find((i) => i.status === 'pending') ??
    internships.find((i) => i.status === 'revision') ??
    internships.find((i) => i.status === 'passed');
  return { state, student, internships, current };
}

export function gradeLabel(score: number, passScore = 5): string {
  if (score < passScore) return 'Chưa đạt';
  if (score >= 9) return 'Xuất sắc';
  if (score >= 8) return 'Giỏi';
  if (score >= 6.5) return 'Khá';
  return 'Trung bình';
}

/* ------------------------------------------------------------------ */
/* Đơn ứng tuyển                                                       */
/* ------------------------------------------------------------------ */

export function MyApplicationsPage() {
  const { state, session, withdrawApplication, respondOffer } = useStore();
  const [history, setHistory] = useState<Application | null>(null);
  const [confirmWithdraw, setConfirmWithdraw] = useState<Application | null>(null);
  const [offer, setOffer] = useState<Application | null>(null);
  const [declining, setDeclining] = useState(false);
  const [reason, setReason] = useState('');
  const [processing, setProcessing] = useState(false);
  const [now, setNow] = useState(Date.now);
  useEffect(() => {
    const timer = window.setInterval(() => setNow(Date.now()), 1000);
    return () => window.clearInterval(timer);
  }, []);

  function openOffer(app: Application, decline = false) {
    setReason(''); setDeclining(decline); setOffer(app);
  }

  async function respond() {
    if (!offer || processing) return;
    setProcessing(true);
    try {
      await respondOffer(offer.id, !declining, declining ? reason.trim() : undefined);
      setOffer(null);
    } catch { /* Store displays the server response. */ }
    finally { setProcessing(false); }
  }
  const student = state.students.find((s) => s.id === session?.userId);

  const applications = useMemo(
    () =>
      state.applications
        .filter((a) => a.studentId === student?.id)
        .map(a => a.status === 'offer' && a.offerExpiresAt && Date.parse(a.offerExpiresAt) < now
          ? { ...a, status: 'expired' as const } : a)
        .sort((a, b) => b.appliedAt.localeCompare(a.appliedAt)),
    [state.applications, student?.id, now],
  );
  const offers = applications.filter((a) => a.status === 'offer');

  const columns: Column<Application>[] = [
    {
      key: 'job',
      header: 'Vị trí',
      cell: (app) => {
        const job = state.jobs.find((j) => j.id === app.jobPostId);
        return (
          <div className="min-w-0">
            {job ? <Link to={`/app/tin-thuc-tap/${job.id}`} className="block truncate font-semibold text-foreground no-underline hover:text-primary">
              {job.title}
            </Link> : <strong>{app.jobTitle}</strong>}
            <span className="block truncate text-small text-muted-foreground">{app.companyName}</span>
            {app.status === 'interview' && app.interviewAt &&
              <span className="block text-small">{new Date(app.interviewAt).toLocaleString('vi-VN')} · {app.interviewLocation}</span>}
            {app.note && <span className="block text-small text-muted-foreground">{app.note}</span>}
          </div>
        );
      },
    },
    { key: 'appliedAt', header: 'Ngày nộp', width: 120, cell: (app) => <span className="tabular-nums">{formatDate(app.appliedAt)}</span> },
    { key: 'cv', header: 'CV', width: 200, cell: (app) => <span className="block max-w-44 truncate text-small text-muted-foreground">{app.cvName}</span> },
    { key: 'status', header: 'Trạng thái', width: 140, cell: (app) => <ApplicationStatusBadge status={app.status} /> },
    { key: 'updatedAt', header: 'Cập nhật', width: 110, cell: (app) => <span className="text-small text-muted-foreground tabular-nums">{formatDate(app.updatedAt)}</span> },
    {
      key: '__actions',
      header: '',
      width: 168,
      cell: (app) => (
        <div className="flex justify-end gap-1.5">
          <Button size="xs" variant="outline" onClick={() => setHistory(app)}>Lịch sử</Button>
          {app.status === 'offer' && (
            <Button size="xs" onClick={() => openOffer(app)}>Phản hồi</Button>
          )}
          {['sent', 'review', 'interview'].includes(app.status) && (
            <Button size="xs" variant="outline" onClick={() => setConfirmWithdraw(app)}>Rút</Button>
          )}
          {app.status === 'accepted' && <Badge variant="success" dot>Đã nhận</Badge>}
        </div>
      ),
    },
  ];

  return (
    <AppPage
      title="Đơn ứng tuyển"
      description={`${applications.length} đơn · ${offers.length} đề nghị chờ phản hồi`}
      actions={<Button size="toolbar" asChild><Link to="/app/tin-thuc-tap">Tìm tin mới</Link></Button>}
    >
      {offers.length > 0 && (
        <div className="grid gap-2 rounded-xl border border-warning/40 bg-warning/5 p-3">
          <div className="flex items-center gap-2 text-body font-semibold text-warning">
            <AlertTriangle className="size-4" /> Bạn có {offers.length} đề nghị nhận thực tập cần phản hồi trong 3 ngày
          </div>
          {offers.map((app) => {
            const job = state.jobs.find((j) => j.id === app.jobPostId);
            const company = job ? state.companies.find((c) => c.id === job.companyId) : undefined;
            const seconds = Math.max(0, Math.floor((Date.parse(app.offerExpiresAt!) - now) / 1000));
            const hoursLeft = Math.floor(seconds / 3600);
            const remaining = [hoursLeft, Math.floor(seconds / 60) % 60, seconds % 60].map(v => String(v).padStart(2, '0')).join(':');
            return (
              <div key={app.id} className="flex flex-wrap items-center gap-2 rounded-lg border bg-card px-3 py-2">
                <div className="min-w-0 flex-1">
                  <div className="flex items-center gap-2 text-body font-semibold">
                    <span>{job?.title ?? app.jobTitle}</span>
                    <Badge variant={hoursLeft <= 24 ? 'destructive' : 'warning'}>Còn {remaining}</Badge>
                  </div>
                  <div className="text-small text-muted-foreground">
                    {company?.name ?? app.companyName}
                    {app.offerMentorName ? ` · Mentor: ${app.offerMentorName}` : ''}
                    {app.offerStartDate && app.offerEndDate ? ` · ${formatDate(app.offerStartDate)} – ${formatDate(app.offerEndDate)}` : ''}
                    {!app.offerMentorName && !app.offerStartDate ? ` · ${app.note ?? 'Hạn phản hồi 72 giờ'}` : ''}
                  </div>
                </div>
                <Button size="sm" variant="outline" onClick={() => openOffer(app, true)}>Từ chối</Button>
                <Button size="sm" onClick={() => openOffer(app)}>Chấp nhận</Button>
              </div>
            );
          })}
        </div>
      )}

      <Card>
        <DataTable
          label="Danh sách đơn ứng tuyển"
          columns={columns}
          rows={applications}
          getRowId={(a) => a.id}
          minWidthClass="min-w-[52rem]"
          emptyTitle="Chưa có đơn ứng tuyển"
          emptyDescription="Tìm vị trí phù hợp trong mục Tin thực tập và gửi đơn đầu tiên."
        />
      </Card>

      <Dialog open={history !== null} onOpenChange={open => { if (!open) setHistory(null); }}>
        <DialogContent className="sm:max-w-lg">
          <DialogHeader>
            <DialogTitle>Lịch sử ứng tuyển</DialogTitle>
            <DialogDescription>{history?.jobTitle} · {history?.companyName}</DialogDescription>
          </DialogHeader>
          {history && <ApplicationHistory applicationId={history.id} />}
        </DialogContent>
      </Dialog>

      <Dialog open={!!confirmWithdraw} onOpenChange={(open) => !open && setConfirmWithdraw(null)}>
        <DialogContent className="sm:max-w-md">
          <DialogHeader>
            <DialogTitle>Rút đơn ứng tuyển?</DialogTitle>
            <DialogDescription>
              Đơn sẽ chuyển sang trạng thái “Đã rút” và doanh nghiệp không thể tải CV từ đơn này. Bạn có thể ứng tuyển lại nếu tin còn mở.
            </DialogDescription>
          </DialogHeader>
          <DialogFooter>
            <Button variant="outline" onClick={() => setConfirmWithdraw(null)}>Giữ đơn</Button>
            <Button
              variant="destructive"
              onClick={() => {
                if (confirmWithdraw) void withdrawApplication(confirmWithdraw.id).catch(() => undefined);
                setConfirmWithdraw(null);
              }}
            >
              Rút đơn
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>

      <Dialog open={!!offer} onOpenChange={(open) => !open && setOffer(null)}>
        <DialogContent className="sm:max-w-lg">
          <DialogHeader>
            <DialogTitle>{declining ? 'Từ chối đề nghị thực tập' : 'Xác nhận đề nghị nhận thực tập'}</DialogTitle>
            <DialogDescription>
              {declining ? 'Lý do sẽ được gửi đến doanh nghiệp.' : 'Khi chấp nhận, hệ thống tạo đăng ký thực tập chờ Giáo vụ duyệt và tự động rút các đơn khác đang xử lý.'}
            </DialogDescription>
          </DialogHeader>
          {offer && (
            <div className="grid gap-2 text-body">
              <InfoRow label="Vị trí" value={offer.offerPositionTitle ?? offer.jobTitle ?? '—'} />
              <InfoRow label="Doanh nghiệp" value={offer.companyName ?? '—'} />
              {offer.offerMentorName && <InfoRow label="Mentor phụ trách" value={offer.offerMentorName} />}
              {offer.offerStartDate && offer.offerEndDate && (
                <InfoRow label="Thời gian thực tập" value={`${formatDate(offer.offerStartDate)} – ${formatDate(offer.offerEndDate)}`} />
              )}
              <InfoRow label="Phản hồi trước" value={new Date(offer.offerExpiresAt!).toLocaleString('vi-VN')} />
              {declining && <Textarea aria-label="Lý do từ chối" value={reason} onChange={e => setReason(e.target.value)} placeholder="Lý do từ chối" />}
            </div>
          )}
          <DialogFooter>
            <Button variant="outline" onClick={() => setDeclining(!declining)}>{declining ? 'Quay lại' : 'Từ chối'}</Button>
            <Button disabled={processing || (declining && !reason.trim()) || (!!offer?.offerExpiresAt && Date.parse(offer.offerExpiresAt) < now)}
              onClick={respond}>{declining ? 'Xác nhận từ chối' : 'Chấp nhận đề nghị'}</Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </AppPage>
  );
}

/* ------------------------------------------------------------------ */
/* Đăng ký thực tập                                                    */
/* ------------------------------------------------------------------ */

const emptyRegister = {
  periodId: '',
  mode: 'self' as 'self' | 'company' | 'faculty',
  companyId: '',
  newCompanyName: '',
  newCompanyTax: '',
  newCompanyAddress: '',
  newCompanyContact: '',
  newCompanyEmail: '',
  position: '',
  mentorName: '',
  mentorEmail: '',
  mentorPhone: '',
  acceptanceFile: undefined as File | undefined,
  acceptanceFileName: '',
  note: '',
};

export function InternshipRegisterPage() {
  const { state, session, notify, registerInternship } = useStore();
  const [searchParams] = useSearchParams();
  const student = state.students.find((s) => s.id === session?.userId);
  const openPeriods = state.periods.filter((p) => p.status === 'open');
  const myInternships = state.internships.filter((i) => i.studentId === student?.id);
  const [values, setValues] = useState(() => ({ ...emptyRegister, periodId: searchParams.get('dot') ?? '' }));
  const [ocrConsent, setOcrConsent] = useState(false);
  const [ocrBusy, setOcrBusy] = useState(false);
  const [ocrSummary, setOcrSummary] = useState<string>('');
  const [ocrWarnings, setOcrWarnings] = useState<string[]>([]);
  const [errors, setErrors] = useState<Record<string, string>>({});
  const [draftId, setDraftId] = useState<string | undefined>(undefined);

  const period = state.periods.find((p) => p.id === values.periodId);
  const eligible = period && student ? student.credits >= period.minCredits && (!period.requireTtcs || student.passedTtcs) : false;
  const verifiedCompanies = state.companies.filter((c) => c.status === 'verified');
  const editable = myInternships.find((i) => i.periodId === values.periodId && (i.status === 'draft' || i.status === 'revision'));

  // Nạp lại bản nháp/hồ sơ cần bổ sung khi chọn đợt để sinh viên sửa tiếp.
  const editableId = editable?.id;
  const editableSource = editable?.source;
  const editableCompanyId = editable?.companyId;
  const editableCompanyName = editable?.companyName;
  const editableCompanyTaxCode = editable?.companyTaxCode;
  const editableWorkAddress = editable?.workAddress;
  const editablePosition = editable?.position;
  const editableMentorName = editable?.mentorName;
  const editableMentorEmail = editable?.mentorEmail;
  const editableMentorPhone = editable?.mentorPhone;

  useEffect(() => {
    if (!editableId) {
      setDraftId(undefined);
      return;
    }
    setDraftId(editableId);
    setValues((v) => ({
      ...v,
      mode: editableSource === 'assigned' ? 'faculty' : editableCompanyId ? 'company' : 'self',
      companyId: editableCompanyId ?? '',
      newCompanyName: editableCompanyName ?? '',
      newCompanyTax: editableCompanyTaxCode ?? '',
      newCompanyAddress: editableWorkAddress ?? '',
      position: editablePosition ?? '',
      mentorName: editableMentorName ?? '',
      mentorEmail: editableMentorEmail ?? '',
      mentorPhone: editableMentorPhone ?? '',
    }));
  }, [
    editableId,
    editableSource,
    editableCompanyId,
    editableCompanyName,
    editableCompanyTaxCode,
    editableWorkAddress,
    editablePosition,
    editableMentorName,
    editableMentorEmail,
    editableMentorPhone,
  ]);

  function set<K extends keyof typeof emptyRegister>(key: K, value: (typeof emptyRegister)[K]) {
    setValues((v) => ({ ...v, [key]: value }));
    setErrors((e) => ({ ...e, [key]: '' }));
  }

  async function scanAcceptanceWithAi() {
    if (!values.acceptanceFile) {
      notify('Vui lòng chọn tệp giấy tiếp nhận trước khi quét.', 'warning');
      return;
    }
    if (!ocrConsent) {
      notify('Vui lòng tích đồng ý xử lý AI/OCR (hoặc bạn có thể tự nhập tay bình thường).', 'warning');
      return;
    }
    setOcrBusy(true);
    setOcrSummary('Đang tải tệp & khởi tạo tác vụ OCR...');
    setOcrWarnings([]);
    try {
      const uploaded = await api.upload(values.acceptanceFile, 'acceptance');
      let job = await api.createExtraction({
        fileId: uploaded.id,
        taskType: 'AcceptanceLetter',
        consentGranted: true,
        entityType: draftId ? 'Internship' : undefined,
        entityId: draftId,
      });

      let tries = 0;
      while ((job.status === 'Pending' || job.status === 'Processing') && tries < 24) {
        setOcrSummary(tries >= 2 ? 'Đang khởi động GPU AI / đọc giấy tiếp nhận...' : 'Đang quét giấy tiếp nhận...');
        await new Promise((r) => window.setTimeout(r, 2500));
        job = await api.getExtraction(job.id);
        tries += 1;
      }

      if (job.status === 'Failed') {
        setOcrSummary('Dịch vụ OCR tạm bận — vui lòng nhập tay bình thường.');
        notify(job.error ?? 'OCR không thành công, bạn có thể tiếp tục nhập tay.', 'warning');
        return;
      }

      if (job.aiJson) {
        const ai = JSON.parse(job.aiJson) as Record<string, string | null | undefined>;
        setValues((v) => ({
          ...v,
          newCompanyName: ai.companyName || v.newCompanyName,
          newCompanyTax: ai.companyTaxCode || v.newCompanyTax,
          newCompanyAddress: ai.workAddress || v.newCompanyAddress,
          position: ai.positionTitle || v.position,
          mentorName: ai.mentorName || ai.signerName || v.mentorName,
          mentorEmail: ai.mentorEmail || v.mentorEmail,
          mentorPhone: ai.mentorPhone || v.mentorPhone,
        }));
      }
      setOcrWarnings(job.flags.filter((f) => f.severity !== 'green').map((f) => f.message));
      setOcrSummary(`Đã điền nháp (${job.modelVersion ?? 'AI'}${job.cacheHit ? ' · cache' : ''}). Vui lòng kiểm tra lại trước khi gửi.`);
      notify('Đã bóc tách nháp từ giấy tiếp nhận. Vui lòng rà soát lại trước khi nộp!', 'success');
    } catch (err) {
      setOcrSummary('Không thể quét tự động — vui lòng nhập tay.');
      notify(err instanceof Error ? err.message : 'Không thể chạy OCR lúc này.', 'destructive');
    } finally {
      setOcrBusy(false);
    }
  }

  function validate(submit: boolean) {
    const next: Record<string, string> = {};
    if (!values.periodId) next.periodId = 'Chọn đợt thực tập';
    if (values.mode === 'faculty') {
      setErrors(next);
      return Object.keys(next).length === 0;
    }
    if (values.mode === 'company' && !values.companyId) next.companyId = 'Chọn doanh nghiệp';
    if (values.mode === 'self') {
      if (submit || values.newCompanyName.trim()) {
        if (!values.newCompanyName.trim()) next.newCompanyName = 'Nhập tên doanh nghiệp';
      }
      if (submit || values.newCompanyTax.trim()) {
        if (!/^\d{10}(\d{3})?$/.test(values.newCompanyTax.trim())) next.newCompanyTax = 'MST gồm 10 hoặc 13 chữ số';
      }
      if (submit && !values.newCompanyAddress.trim()) next.newCompanyAddress = 'Nhập địa chỉ doanh nghiệp';
    }
    if (submit) {
      if (!values.position.trim()) next.position = 'Nhập vị trí thực tập';
      if (!values.mentorName.trim()) next.mentorName = 'Nhập tên mentor tại doanh nghiệp';
      if (!values.mentorPhone.trim()) next.mentorPhone = 'Nhập số điện thoại mentor';
    }
    if ((submit || values.mentorEmail.trim()) && !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(values.mentorEmail)) {
      next.mentorEmail = 'Email mentor không hợp lệ';
    } else if (student?.email && values.mentorEmail.trim().toLowerCase() === student.email.trim().toLowerCase()) {
      next.mentorEmail = 'Email mentor phải khác email sinh viên';
    }
    if (submit && !values.acceptanceFile && !editable?.acceptanceLetterUrl) {
      next.acceptanceFileName = 'Cần tải lên giấy tiếp nhận của doanh nghiệp';
    }
    setErrors(next);
    return Object.keys(next).length === 0;
  }

  function buildInput(submit: boolean): RegisterInternshipInput {
    return {
      internshipId: draftId,
      periodId: values.periodId,
      companyId: values.mode === 'company' ? values.companyId || undefined : undefined,
      newCompany:
        values.mode === 'self'
          ? {
              name: values.newCompanyName.trim(),
              taxCode: values.newCompanyTax.trim(),
              address: values.newCompanyAddress.trim(),
              contactName: values.newCompanyContact.trim() || values.mentorName.trim(),
              contactEmail: values.newCompanyEmail.trim() || values.mentorEmail.trim(),
            }
          : undefined,
      position: values.position.trim(),
      mentorName: values.mentorName.trim(),
      mentorEmail: values.mentorEmail.trim(),
      mentorPhone: values.mentorPhone.trim(),
      startDate: period?.startDate ?? '',
      endDate: period?.endDate ?? '',
      source: values.mode === 'faculty' ? 'faculty' : 'self',
      submit,
      acceptanceFile: values.acceptanceFile,
      acceptanceFileName: values.acceptanceFileName || undefined,
      note: values.note.trim() || undefined,
    };
  }

  async function save(submit: boolean) {
    if (!validate(submit) || !period || !student) return;
    if (submit && !eligible) {
      setErrors({ periodId: 'Bạn chưa đủ điều kiện của đợt này.' });
      return;
    }
    try {
      const id = await registerInternship(buildInput(submit));
      if (id) setDraftId(id);
      if (submit) setValues({ ...emptyRegister, periodId: period.id });
    } catch {
      // Thông báo lỗi đã được store hiển thị.
    }
  }

  return (
    <AppPage
      title="Đăng ký thực tập"
      description="Chọn đợt phù hợp, khai báo nơi tiếp nhận và gửi hồ sơ cho Giáo vụ"
    >
      <div className="grid gap-3 lg:grid-cols-[minmax(0,1.4fr)_minmax(0,1fr)]">
        <Card>
          <CardHeader><CardTitle>Hồ sơ đăng ký</CardTitle></CardHeader>
          <CardContent className="grid gap-3">
            <Field label="Đợt thực tập" htmlFor="reg-period" required error={errors.periodId}>
              <NativeSelect id="reg-period" value={values.periodId} onChange={(e) => set('periodId', e.target.value)}>
                <option value="">Chọn đợt đang mở</option>
                {openPeriods.map((p) => (
                  <option key={p.id} value={p.id}>{p.type} · {p.name}</option>
                ))}
              </NativeSelect>
            </Field>

            {period && student && (
              <div className={`grid gap-1.5 rounded-lg border px-3 py-2.5 text-small ${eligible ? 'border-success/30 bg-success/5 text-success' : 'border-warning/40 bg-warning/5 text-warning'}`}>
                <span className="flex items-center gap-1.5 font-semibold">
                  {eligible ? <CheckCircle2 className="size-4" /> : <AlertTriangle className="size-4" />}
                  {eligible ? 'Bạn đủ điều kiện đăng ký đợt này' : 'Bạn chưa đủ điều kiện đăng ký'}
                </span>
                <span className="text-muted-foreground">
                  Yêu cầu: ≥ {period.minCredits} tín chỉ (bạn có {student.credits}){period.requireTtcs ? ` · đã hoàn thành TTCS (${student.passedTtcs ? 'đạt' : 'chưa đạt'})` : ''}.
                </span>
              </div>
            )}

            <Field label="Hình thức tiếp nhận" htmlFor="reg-mode" required>
              <div className="grid gap-2 sm:grid-cols-3">
                {([
                  ['company', 'Doanh nghiệp đã có trên hệ thống'],
                  ['self', 'Doanh nghiệp tự liên hệ'],
                  ['faculty', 'Đề nghị Khoa phân công'],
                ] as const).map(([value, label]) => (
                  <label key={value} className={`flex cursor-pointer items-start gap-2 rounded-lg border px-3 py-2.5 text-body ${values.mode === value ? 'border-primary bg-accent' : 'bg-card'}`}>
                    <input
                      type="radio"
                      name="reg-mode"
                      className="mt-0.5 accent-primary"
                      checked={values.mode === value}
                      onChange={() => set('mode', value)}
                    />
                    <span>{label}</span>
                  </label>
                ))}
              </div>
            </Field>

            {values.mode === 'company' ? (
              <Field label="Doanh nghiệp" htmlFor="reg-company" required error={errors.companyId}>
                <NativeSelect id="reg-company" value={values.companyId} onChange={(e) => set('companyId', e.target.value)}>
                  <option value="">Chọn doanh nghiệp đã xác thực</option>
                  {verifiedCompanies.map((c) => (
                    <option key={c.id} value={c.id}>{c.name}</option>
                  ))}
                </NativeSelect>
              </Field>
            ) : values.mode === 'self' ? (
              <div className="grid gap-3 sm:grid-cols-2">
                <Field label="Tên doanh nghiệp" htmlFor="reg-new-name" required error={errors.newCompanyName} className="sm:col-span-2">
                  <Input id="reg-new-name" value={values.newCompanyName} onChange={(e) => set('newCompanyName', e.target.value)} placeholder="Công ty TNHH..." />
                </Field>
                <Field label="Mã số thuế" htmlFor="reg-new-tax" required error={errors.newCompanyTax}>
                  <Input id="reg-new-tax" value={values.newCompanyTax} onChange={(e) => set('newCompanyTax', e.target.value)} inputMode="numeric" />
                </Field>
                <Field label="Địa chỉ" htmlFor="reg-new-address" required error={errors.newCompanyAddress}>
                  <Input id="reg-new-address" value={values.newCompanyAddress} onChange={(e) => set('newCompanyAddress', e.target.value)} />
                </Field>
                <Field label="Người liên hệ" htmlFor="reg-new-contact">
                  <Input id="reg-new-contact" value={values.newCompanyContact} onChange={(e) => set('newCompanyContact', e.target.value)} />
                </Field>
                <Field label="Email liên hệ" htmlFor="reg-new-email">
                  <Input id="reg-new-email" type="email" value={values.newCompanyEmail} onChange={(e) => set('newCompanyEmail', e.target.value)} />
                </Field>
              </div>
            ) : (
              <div className="rounded-lg border border-info/30 bg-info/5 px-3 py-2.5 text-small text-muted-foreground">
                Khoa sẽ phân công doanh nghiệp và giảng viên hướng dẫn sau khi Giáo vụ duyệt đề nghị. Bạn chỉ cần chọn đợt và gửi.
              </div>
            )}

            {values.mode !== 'faculty' && (
              <div className="grid gap-3 sm:grid-cols-2">
                <Field label="Vị trí thực tập" htmlFor="reg-position" required error={errors.position} className="sm:col-span-2">
                <Input id="reg-position" value={values.position} onChange={(e) => set('position', e.target.value)} placeholder="Ví dụ: Thực tập sinh Phát triển Web" />
              </Field>
              <Field label="Mentor tại doanh nghiệp" htmlFor="reg-mentor" required error={errors.mentorName}>
                <Input id="reg-mentor" value={values.mentorName} onChange={(e) => set('mentorName', e.target.value)} />
              </Field>
              <Field label="Email mentor" htmlFor="reg-mentor-email" required error={errors.mentorEmail}>
                <Input id="reg-mentor-email" type="email" value={values.mentorEmail} onChange={(e) => set('mentorEmail', e.target.value)} />
              </Field>
              <Field label="Điện thoại mentor" htmlFor="reg-mentor-phone" required error={errors.mentorPhone}>
                <Input id="reg-mentor-phone" value={values.mentorPhone} onChange={(e) => set('mentorPhone', e.target.value)} />
              </Field>
              <Field
                label="Giấy tiếp nhận"
                htmlFor="reg-accept"
                required
                error={errors.acceptanceFileName}
                hint="PDF, JPG hoặc PNG, tối đa 5 MB"
              >
                <label htmlFor="reg-accept" className="flex cursor-pointer items-center justify-between gap-2 rounded-md border border-dashed bg-secondary/50 px-3 py-2 text-small text-muted-foreground hover:border-primary">
                  <span className="flex min-w-0 items-center gap-1.5">
                    <Upload className="size-3.5 flex-none" />
                    <span className="truncate">
                      {values.acceptanceFileName || (editable?.acceptanceLetterUrl ? 'Đã có giấy tiếp nhận (chọn tệp mới để thay thế)' : 'Chưa chọn file')}
                    </span>
                  </span>
                  <span>Chọn</span>
                  <input
                    id="reg-accept"
                    type="file"
                    className="sr-only"
                    accept=".pdf,.jpg,.jpeg,.png"
                    onChange={(e) => {
                      const file = e.target.files?.[0];
                      if (file) {
                        setValues((v) => ({ ...v, acceptanceFile: file, acceptanceFileName: file.name }));
                        setErrors((e) => ({ ...e, acceptanceFileName: '' }));
                      }
                    }}
                  />
                </label>
                {editable?.acceptanceLetterUrl && !values.acceptanceFileName && (
                  <button
                    type="button"
                    onClick={() => void api.downloadFile(editable.acceptanceLetterUrl!, editable.acceptanceFileName ?? 'giay-tiep-nhan.pdf')}
                    className="mt-1 inline-block cursor-pointer text-left text-micro text-primary hover:underline"
                  >
                    Tải giấy tiếp nhận đã tải lên trước đó
                  </button>
                )}
                {values.mode === 'self' && (
                  <div className="mt-2 grid gap-2 rounded-md border bg-secondary/30 p-2.5">
                    <label className="flex cursor-pointer items-start gap-2 text-micro text-muted-foreground">
                      <Checkbox checked={ocrConsent} onCheckedChange={(c) => setOcrConsent(c === true)} />
                      <span>Tôi đồng ý gửi giấy tiếp nhận để AI/OCR đọc điền nháp (không bắt buộc; hệ thống không lưu ảnh trên cloud GPU).</span>
                    </label>
                    <div className="flex flex-wrap items-center gap-2">
                      <Button type="button" size="xs" variant="outline" disabled={!values.acceptanceFile || !ocrConsent || ocrBusy} onClick={() => void scanAcceptanceWithAi()}>
                        {ocrBusy ? <Loader2 className="animate-spin" /> : <ScanSearch />}
                        Quét & điền nháp (AI)
                      </Button>
                      {ocrSummary && <span className="text-micro text-muted-foreground">{ocrSummary}</span>}
                    </div>
                    {ocrWarnings.length > 0 && (
                      <ul className="list-disc pl-4 text-micro text-warning">
                        {ocrWarnings.map((w, i) => <li key={i}>{w}</li>)}
                      </ul>
                    )}
                  </div>
                )}
              </Field>
              <Field label="Ghi chú" htmlFor="reg-note" className="sm:col-span-2">
                <Textarea
                  id="reg-note"
                  className="min-h-20 w-full rounded-md border border-input bg-background px-3 py-2 text-control outline-none focus-visible:border-primary focus-visible:shadow-focus-field"
                  value={values.note}
                  onChange={(e) => set('note', e.target.value)}
                  placeholder="Thông tin thêm cho Giáo vụ (nếu có)"
                />
              </Field>
            </div>
            )}

            <div className="flex flex-wrap justify-end gap-2">
              <Button variant="ghost" onClick={() => { setValues(emptyRegister); setDraftId(undefined); }}>Xóa form</Button>
              <Button variant="outline" onClick={() => void save(false)}>
                <FileText /> Lưu nháp
              </Button>
              <Button onClick={() => void save(true)}>
                <Send /> {draftId ? 'Gửi lại đăng ký' : 'Gửi đăng ký'}
              </Button>
            </div>
          </CardContent>
        </Card>

        <div className="grid content-start gap-3">
          <Card>
            <CardHeader><CardTitle>Đợt đang mở</CardTitle></CardHeader>
            <CardContent className="grid gap-2">
              {openPeriods.map((p) => (
                <div key={p.id} className="grid gap-1 rounded-lg border px-3 py-2">
                  <div className="flex items-center justify-between gap-2">
                    <TypeBadge type={p.type} />
                    <Badge variant={daysLeft(p.registerEnd) <= 10 ? 'warning' : 'secondary'}>Còn {daysLeft(p.registerEnd)} ngày</Badge>
                  </div>
                  <span className="text-body font-semibold">{p.name}</span>
                  <span className="text-small text-muted-foreground">Hạn đăng ký {formatDate(p.registerEnd)} · ≥ {p.minCredits} TC</span>
                </div>
              ))}
            </CardContent>
          </Card>

          <Card>
            <CardHeader><CardTitle>Đăng ký của tôi</CardTitle></CardHeader>
            <CardContent className="grid gap-2">
              {myInternships.length === 0 && <p className="m-0 text-body text-muted-foreground">Chưa có đăng ký nào.</p>}
              {myInternships.map((i) => {
                const p = state.periods.find((x) => x.id === i.periodId);
                const c = state.companies.find((x) => x.id === i.companyId);
                const lecturer = state.lecturers.find((x) => x.id === i.lecturerId);
                const reviewer = state.lecturers.find((x) => x.id === i.reviewerId);
                const editableRow = i.status === 'draft' || i.status === 'revision';
                return (
                  <div key={i.id} className="grid gap-1 rounded-lg border px-3 py-2">
                    <div className="flex items-center justify-between gap-2">
                      <span className="text-small font-semibold">{p?.code}</span>
                      <InternshipStatusBadge status={i.status} />
                    </div>
                    <span className="text-body font-medium">{i.position || (i.source === 'assigned' ? 'Đề nghị Khoa phân công' : 'Chưa đặt tên vị trí')}</span>
                    <span className="text-small text-muted-foreground">{c?.shortName ?? i.companyName ?? i.mentorName ?? 'Chưa có doanh nghiệp'} · {formatDate(i.startDate)} – {formatDate(i.endDate)}</span>
                    {(lecturer || reviewer) && (
                      <span className="text-small text-muted-foreground">
                        {lecturer ? `GVHD: ${lecturer.name}` : 'Chưa có GVHD'}
                        {reviewer ? ` · GVPB: ${reviewer.name}` : ''}
                      </span>
                    )}
                    {i.status === 'draft' && <span className="text-small text-warning">Bản nháp — chưa gửi Giáo vụ.</span>}
                    {i.status === 'revision' && <span className="text-small text-warning">Cần bổ sung theo yêu cầu của Giáo vụ.</span>}
                    {i.rejectReason && (
                      <span className={`text-small ${i.status === 'rejected' ? 'text-destructive' : 'text-warning'}`}>
                        Phản hồi Giáo vụ: {i.rejectReason}
                      </span>
                    )}
                    {i.note && <span className="text-small text-warning">{i.note}</span>}
                    {editableRow && (
                      <Button
                        size="xs"
                        variant="outline"
                        className="mt-1 w-fit"
                        onClick={() => {
                          setValues((v) => ({ ...v, periodId: i.periodId }));
                          window.scrollTo({ top: 0, behavior: 'smooth' });
                        }}
                      >
                        <FileText /> Sửa tiếp
                      </Button>
                    )}
                  </div>
                );
              })}
            </CardContent>
          </Card>
        </div>
      </div>
    </AppPage>
  );
}

/* ------------------------------------------------------------------ */
/* Nhật ký tuần                                                        */
/* ------------------------------------------------------------------ */

const emptyLog = { content: '', result: '', difficulty: '', plan: '', fileName: '', file: undefined as File | undefined };

export function WeeklyLogPage() {
  const { state, current, student } = useMyInternship();
  const { submitLog } = useStore();
  const [open, setOpen] = useState(false);
  const [weekNo, setWeekNo] = useState(1);
  const [values, setValues] = useState(emptyLog);
  const [error, setError] = useState('');

  const weeks = current ? totalWeeks(current.startDate, current.endDate) : 0;
  const logs = useMemo(
    () => (current ? state.logs.filter((l) => l.internshipId === current.id).sort((a, b) => a.weekNo - b.weekNo) : []),
    [state.logs, current],
  );
  const approved = logs.filter((l) => ['approved', 'confirmed', 'submitted', 'late'].includes(l.status)).length;

  function openWeek(week: number, existing?: WeeklyLog) {
    setWeekNo(week);
    setValues(
      existing
        ? {
            content: existing.content,
            result: existing.result,
            difficulty: existing.difficulty,
            plan: existing.plan,
            fileName: existing.fileName ?? '',
            file: undefined,
          }
        : emptyLog,
    );
    setError('');
    setOpen(true);
  }

  async function save() {
    if (!current) return;
    if (locked) {
      setError('Nhật ký đã được duyệt nên không thể chỉnh sửa. Liên hệ giảng viên nếu cần bổ sung.');
      return;
    }
    if (values.content.trim().length < 20) {
      setError('Mô tả công việc cần ít nhất 20 ký tự.');
      return;
    }
    if (!values.result.trim()) {
      setError('Vui lòng nêu kết quả đạt được trong tuần.');
      return;
    }
    try {
      await submitLog({
        internshipId: current.id,
        weekNo,
        content: values.content.trim(),
        result: values.result.trim(),
        difficulty: values.difficulty.trim() || 'Không có khó khăn đáng kể.',
        plan: values.plan.trim() || 'Tiếp tục theo kế hoạch.',
        file: values.file,
        fileName: values.fileName || undefined,
      });
      setOpen(false);
      setValues(emptyLog);
    } catch {
      // Thông báo lỗi đã được store hiển thị; giữ nguyên nội dung để sinh viên chỉnh lại.
    }
  }

  if (!current) {
    return (
      <AppPage title="Nhật ký tuần" description="Ghi lại công việc hằng tuần trong thời gian thực tập">
        <Card>
          <EmptyState
            title="Chưa có kỳ thực tập đang diễn ra"
            description="Nhật ký mở sau khi đăng ký thực tập được duyệt."
            action={<Button asChild><Link to="/app/dang-ky">Đăng ký thực tập</Link></Button>}
          />
        </Card>
      </AppPage>
    );
  }

  const company = state.companies.find((c) => c.id === current.companyId);
  const companyLabel = company?.shortName ?? current.companyName ?? '';
  const lecturer = state.lecturers.find((l) => l.id === current.lecturerId);
  const openLog = logs.find((l) => l.weekNo === weekNo);
  const locked = openLog ? ['approved', 'confirmed'].includes(openLog.status) : false;
  const nextWeekNo = Array.from({ length: weeks }, (_, idx) => idx + 1).find((w) => !logs.some((l) => l.weekNo === w)) ?? weeks;

  return (
    <AppPage
      title="Nhật ký tuần"
      description={`${companyLabel ? `${companyLabel} · ` : ''}Tuần ${logs.length}/${weeks} · GVHD ${lecturer?.name ?? 'chưa phân công'}`}
      actions={
        <Button size="toolbar" disabled={current.status !== 'active'} onClick={() => openWeek(nextWeekNo, logs.find((l) => l.weekNo === nextWeekNo))}>
          <ClipboardCheck /> Nộp nhật ký
        </Button>
      }
    >
      <div className="grid gap-3 sm:grid-cols-3">
        <Stat label="Tuần đã nộp" value={logs.length} unit={`/${weeks}`} description={`${approved} tuần hợp lệ`} />
        <Stat label="Chờ nhận xét" value={logs.filter((l) => ['submitted', 'late'].includes(l.status)).length} unit="tuần" />
        <Stat label="Cần bổ sung" value={logs.filter((l) => l.status === 'revision').length} unit="tuần" highlight={logs.some((l) => l.status === 'revision')} />
      </div>

      <Card>
        <CardHeader className="items-center justify-between">
          <CardTitle>Tiến độ nộp nhật ký</CardTitle>
          <span className="text-small text-muted-foreground">{Math.round((approved / Math.max(1, weeks)) * 100)}% hoàn thành</span>
        </CardHeader>
        <CardContent className="grid gap-2">
          <ProgressLine value={(approved / Math.max(1, weeks)) * 100} tone={approved / Math.max(1, weeks) >= 0.8 ? 'success' : 'warning'} />
          <div className="grid gap-1.5 sm:grid-cols-2 lg:grid-cols-3">
            {Array.from({ length: weeks }, (_, index) => index + 1).map((week) => {
              const log = logs.find((l) => l.weekNo === week);
              return (
                <button
                  key={week}
                  type="button"
                  onClick={() => openWeek(week, log)}
                  className="flex cursor-pointer items-center gap-2 rounded-lg border bg-card px-3 py-2 text-left hover:border-primary/40 hover:bg-accent"
                >
                  <span className={`grid size-7 flex-none place-items-center rounded-md text-small font-bold ${log?.status === 'approved' ? 'bg-success/10 text-success' : log?.status === 'revision' ? 'bg-destructive/10 text-destructive' : log ? 'bg-warning/10 text-warning' : 'bg-secondary text-muted-foreground'}`}>
                    {week}
                  </span>
                  <span className="min-w-0 flex-1">
                    <span className="block text-body font-semibold">Tuần {week}</span>
                    <span className="block truncate text-small text-muted-foreground">{log ? formatDate(log.submittedAt) : 'Chưa nộp'}</span>
                  </span>
                  {log ? <LogStatusBadge status={log.status} /> : <span className="text-micro text-muted-foreground">Nộp</span>}
                </button>
              );
            })}
          </div>
        </CardContent>
      </Card>

      <div className="grid gap-2">
        {logs.slice().reverse().map((log) => (
          <Card key={log.id}>
            <CardHeader className="items-center gap-2">
              <CardTitle>Tuần {log.weekNo}</CardTitle>
              <LogStatusBadge status={log.status} />
              <span className="text-small text-muted-foreground">Nộp {formatDateTime(log.submittedAt)}</span>
              <div className="ml-auto flex items-center gap-1.5">
                {log.mentorConfirmed && <Badge variant="success">Mentor xác nhận</Badge>}
                {['submitted', 'late', 'revision'].includes(log.status) && (
                  <Button size="xs" variant="outline" onClick={() => openWeek(log.weekNo, log)}>Sửa</Button>
                )}
              </div>
            </CardHeader>
            <CardContent className="grid gap-2.5 text-body">
              <div>
                <div className="text-micro font-semibold tracking-wide text-muted-foreground uppercase">Công việc</div>
                <p className="m-0 mt-0.5 whitespace-pre-line">{log.content}</p>
              </div>
              <div className="grid gap-2 sm:grid-cols-2">
                <div><div className="text-micro font-semibold tracking-wide text-muted-foreground uppercase">Kết quả</div><p className="m-0 mt-0.5 text-muted-foreground">{log.result}</p></div>
                <div><div className="text-micro font-semibold tracking-wide text-muted-foreground uppercase">Khó khăn</div><p className="m-0 mt-0.5 text-muted-foreground">{log.difficulty}</p></div>
                <div className="sm:col-span-2"><div className="text-micro font-semibold tracking-wide text-muted-foreground uppercase">Kế hoạch tuần sau</div><p className="m-0 mt-0.5 text-muted-foreground">{log.plan}</p></div>
              </div>
              {(log.attachmentUrl || log.fileName) && (
                log.attachmentUrl ? (
                  <button
                    type="button"
                    onClick={() => void api.downloadFile(log.attachmentUrl!, log.fileName ?? `minh-chung-tuan-${log.weekNo}`)}
                    className="flex w-fit cursor-pointer items-center gap-1.5 text-small text-primary hover:underline"
                  >
                    <FileText className="size-3.5" /> {log.fileName ?? 'Tải tệp minh chứng'}
                  </button>
                ) : (
                  <span className="flex items-center gap-1.5 text-small text-primary"><FileText className="size-3.5" /> {log.fileName}</span>
                )
              )}
              {log.mentorConfirmed && log.mentorNote && (
                <div className="rounded-lg bg-secondary/60 px-3 py-2 text-small text-muted-foreground">
                  <strong className="block text-micro text-foreground uppercase">Ghi chú của Mentor</strong>
                  {log.mentorNote}
                </div>
              )}
              {log.lecturerComment && (
                <div className={`rounded-lg px-3 py-2 text-small ${log.status === 'revision' ? 'bg-destructive/10 text-destructive' : 'bg-accent text-primary'}`}>
                  <strong className="block text-micro uppercase">Nhận xét của GVHD</strong>
                  {log.lecturerComment}
                </div>
              )}
            </CardContent>
          </Card>
        ))}
        {logs.length === 0 && (
          <EmptyBlock>Chưa có nhật ký nào. Bấm “Nộp nhật ký” để bắt đầu tuần 1.</EmptyBlock>
        )}
      </div>

      <Dialog open={open} onOpenChange={setOpen}>
        <DialogContent className="sm:max-w-2xl">
          <DialogHeader>
            <DialogTitle>Nhật ký tuần {weekNo}</DialogTitle>
            <DialogDescription>{student?.name} · {current.position}{companyLabel ? ` · ${companyLabel}` : ''}</DialogDescription>
          </DialogHeader>
          {locked && (
            <p className="m-0 flex items-start gap-2 rounded-lg border border-success/30 bg-success/5 px-3 py-2 text-small text-success">
              <CheckCircle2 className="mt-0.5 size-4 flex-none" />
              Nhật ký đã được giảng viên duyệt nên chỉ xem, không sửa được.
            </p>
          )}
          <div className="grid gap-3">
            <Field label="Công việc đã thực hiện" htmlFor="log-content" required hint={`${values.content.length}/2000 ký tự`}>
              <Textarea
                id="log-content"
                className="min-h-24 w-full rounded-md border border-input bg-background px-3 py-2 text-control outline-none focus-visible:border-primary focus-visible:shadow-focus-field"
                maxLength={2000}
                disabled={locked}
                value={values.content}
                onChange={(e) => { setValues((v) => ({ ...v, content: e.target.value })); setError(''); }}
                placeholder="Mô tả các task đã làm, công cụ sử dụng, phối hợp với ai..."
              />
            </Field>
            <div className="grid gap-3 sm:grid-cols-2">
              <Field label="Kết quả đạt được" htmlFor="log-result" required>
                <Textarea
                  id="log-result"
                  className="min-h-20 w-full rounded-md border border-input bg-background px-3 py-2 text-control outline-none focus-visible:border-primary focus-visible:shadow-focus-field"
                  value={values.result}
                  disabled={locked}
                  onChange={(e) => setValues((v) => ({ ...v, result: e.target.value }))}
                  placeholder="Sản phẩm, số liệu, phản hồi từ mentor..."
                />
              </Field>
              <Field label="Khó khăn" htmlFor="log-difficulty">
                <Textarea
                  id="log-difficulty"
                  className="min-h-20 w-full rounded-md border border-input bg-background px-3 py-2 text-control outline-none focus-visible:border-primary focus-visible:shadow-focus-field"
                  value={values.difficulty}
                  disabled={locked}
                  onChange={(e) => setValues((v) => ({ ...v, difficulty: e.target.value }))}
                  placeholder="Vấn đề chưa giải quyết, cần hỗ trợ..."
                />
              </Field>
              <Field label="Kế hoạch tuần sau" htmlFor="log-plan" className="sm:col-span-2">
                <Input id="log-plan" value={values.plan} disabled={locked} onChange={(e) => setValues((v) => ({ ...v, plan: e.target.value }))} placeholder="Dự kiến công việc và mục tiêu" />
              </Field>
              <Field label="Minh chứng" htmlFor="log-file" hint="Ảnh chụp hoặc tệp báo cáo tuần (PDF, DOCX, JPG, PNG ≤ 5 MB)" className="sm:col-span-2">
                {locked ? (
                  <p className="m-0 rounded-md border bg-secondary/40 px-3 py-2 text-small text-muted-foreground">
                    {values.fileName || 'Không có tệp đính kèm'}
                  </p>
                ) : (
                  <label htmlFor="log-file" className="flex cursor-pointer items-center justify-between gap-2 rounded-md border border-dashed bg-secondary/50 px-3 py-2 text-small text-muted-foreground hover:border-primary">
                    <span className="flex min-w-0 items-center gap-1.5"><Upload className="size-3.5 flex-none" /><span className="truncate">{values.fileName || 'Chưa chọn file'}</span></span>
                    <span>Chọn</span>
                    <input
                      id="log-file"
                      type="file"
                      accept=".pdf,.docx,.jpg,.jpeg,.png"
                      disabled={locked}
                      className="sr-only"
                      onChange={(e) => {
                        const file = e.target.files?.[0];
                        if (file) setValues((v) => ({ ...v, file, fileName: file.name }));
                      }}
                    />
                  </label>
                )}
              </Field>
            </div>
            {error && <p role="alert" className="m-0 text-small text-destructive">{error}</p>}
          </div>
          <DialogFooter>
            <Button variant="outline" onClick={() => setOpen(false)}>{locked ? 'Đóng' : 'Hủy'}</Button>
            {!locked && <Button onClick={() => void save()}><Send /> Gửi nhật ký</Button>}
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </AppPage>
  );
}

/* ------------------------------------------------------------------ */
/* Báo cáo & đề cương                                                  */
/* ------------------------------------------------------------------ */

function ReportSection({
  title,
  description,
  items,
  type,
  locked,
  onOpenSubmit,
}: {
  title: string;
  description: string;
  items: Report[];
  type: 'outline' | 'final';
  locked?: boolean;
  onOpenSubmit: (type: 'outline' | 'final') => void;
}) {
  const latest = items[0];
  const canUploadNew =
    !locked &&
    latest?.status !== 'pending' &&
    latest?.status !== 'locked' &&
    !(type === 'outline' && latest?.status === 'approved');
  return (
    <Card>
      <CardHeader className="items-center justify-between">
        <div>
          <CardTitle>{title}</CardTitle>
          <p className="m-0 text-small text-muted-foreground">{description}</p>
        </div>
        {latest && <ReportStatusBadge status={latest.status} />}
      </CardHeader>
      <CardContent className="grid gap-3">
        {latest ? (
          <div className="grid gap-2 rounded-lg border px-3 py-2.5">
            <div className="flex flex-wrap items-center gap-2">
              <FileText className="size-4 text-primary" />
              <span className="text-body font-semibold">{latest.fileName}</span>
              <Badge variant="outline">v{latest.version}</Badge>
              <span className="ml-auto text-small text-muted-foreground">{formatDate(latest.submittedAt)}</span>
            </div>
            {latest.comment && (
              <p className={`m-0 rounded-md px-2.5 py-2 text-small ${latest.status === 'revision' ? 'bg-destructive/10 text-destructive' : 'bg-secondary text-muted-foreground'}`}>
                <strong>Nhận xét: </strong>{latest.comment}
              </p>
            )}
            <div className="flex flex-wrap gap-2">
              {latest.fileUrl ? (
                <Button size="sm" variant="outline" onClick={() => void api.downloadFile(latest.fileUrl!, latest.fileName)}>
                  <Download /> Tải file
                </Button>
              ) : (
                <Button size="sm" variant="outline" disabled><Download /> Tải file</Button>
              )}
              {canUploadNew && (
                <Button size="sm" onClick={() => onOpenSubmit(type)}>
                  <Upload /> Nộp bản mới
                </Button>
              )}
              {latest.status === 'pending' && <span className="self-center text-small text-muted-foreground">Đang chờ giảng viên duyệt…</span>}
            </div>
          </div>
        ) : (
          <div className="grid gap-2">
            <EmptyBlock>Chưa nộp {type === 'outline' ? 'đề cương' : 'báo cáo'}.</EmptyBlock>
            <div>
              <Button size="sm" disabled={locked} onClick={() => onOpenSubmit(type)}>
                <Upload /> {type === 'outline' ? 'Nộp đề cương' : 'Nộp báo cáo cuối kỳ'}
              </Button>
            </div>
          </div>
        )}

        {items.length > 0 && (
          <div className="grid gap-1.5">
            <span className="text-micro font-semibold tracking-wide text-muted-foreground uppercase">Lịch sử phiên bản</span>
            {items.map((report) => (
              <div key={report.id} className="flex flex-wrap items-center gap-2 rounded-md bg-secondary/60 px-2.5 py-1.5 text-small">
                <span className="font-semibold">v{report.version}</span>
                {report.fileUrl ? (
                  <button
                    type="button"
                    onClick={() => void api.downloadFile(report.fileUrl!, report.fileName)}
                    className="cursor-pointer truncate text-left text-primary hover:underline"
                  >
                    {report.fileName}
                  </button>
                ) : (
                  <span className="truncate text-muted-foreground">{report.fileName}</span>
                )}
                <span className="ml-auto text-muted-foreground">{formatDate(report.submittedAt)}</span>
                <ReportStatusBadge status={report.status} />
              </div>
            ))}
          </div>
        )}
      </CardContent>
    </Card>
  );
}

export function ReportsPage() {
  const { state, current } = useMyInternship();
  const { submitReport } = useStore();
  const [dialog, setDialog] = useState<{ type: 'outline' | 'final' } | null>(null);
  const [file, setFile] = useState<File | null>(null);
  const [error, setError] = useState('');

  const period = current ? state.periods.find((p) => p.id === current.periodId) : undefined;
  const reports = current ? state.reports.filter((r) => r.internshipId === current.id) : [];
  const outline = reports.filter((r) => r.type === 'outline').sort((a, b) => b.version - a.version);
  const finals = reports.filter((r) => r.type === 'final').sort((a, b) => b.version - a.version);
  const logs = current ? state.logs.filter((l) => l.internshipId === current.id) : [];
  const weeks = current ? totalWeeks(current.startDate, current.endDate) : 0;
  const eligibleLogs = logs.filter((l) => ['approved', 'confirmed', 'submitted', 'late'].includes(l.status)).length;
  const minLogPercent = period?.minLogPercent ?? 80;
  const hasEnoughLogs = weeks > 0 && eligibleLogs * 100 >= weeks * minLogPercent;
  const requireProposal = period?.type === 'TTTN';
  const proposalApproved = outline.some((r) => r.status === 'approved' || r.status === 'locked');
  const canSubmitFinal = hasEnoughLogs && (!requireProposal || proposalApproved);

  if (!current) {
    return (
      <AppPage title="Báo cáo & đề cương">
        <Card>
          <EmptyState title="Chưa có kỳ thực tập" description="Đề cương và báo cáo mở khi bạn có kỳ thực tập được duyệt." action={<Button asChild><Link to="/app/dang-ky">Đăng ký thực tập</Link></Button>} />
        </Card>
      </AppPage>
    );
  }

  async function submit() {
    if (!current || !dialog) return;
    if (!file) {
      setError('Vui lòng chọn tệp báo cáo.');
      return;
    }
    try {
      await submitReport(current.id, dialog.type, file);
      setDialog(null);
      setFile(null);
      setError('');
    } catch {
      // Thông báo lỗi đã được store hiển thị.
    }
  }

  const openSubmit = (type: 'outline' | 'final') => {
    setDialog({ type });
    setFile(null);
    setError('');
  };

  const finalDescription = canSubmitFinal
    ? `Đã đủ điều kiện nộp (${eligibleLogs}/${weeks} nhật ký${requireProposal ? ', đề cương đã duyệt' : ''}).`
    : !hasEnoughLogs
      ? `Cần tối thiểu ${minLogPercent}% nhật ký hợp lệ (${eligibleLogs}/${weeks}).`
      : 'Cần GVHD duyệt đề cương trước khi nộp báo cáo cuối (BR-12).';

  return (
    <AppPage title="Báo cáo & đề cương" description={`${current.position} · ${state.companies.find((c) => c.id === current.companyId)?.shortName ?? current.companyName ?? ''}`}>
      <div className="grid gap-3 lg:grid-cols-2">
        <ReportSection
          title="Đề cương thực tập"
          description={requireProposal ? 'Bắt buộc đối với TTTN, được GVHD duyệt trước khi nộp báo cáo cuối.' : 'Nộp cho GVHD góp ý nếu đợt có yêu cầu.'}
          items={outline}
          type="outline"
          onOpenSubmit={openSubmit}
        />
        <ReportSection
          title="Báo cáo cuối kỳ"
          description={finalDescription}
          items={finals}
          type="final"
          locked={!canSubmitFinal}
          onOpenSubmit={openSubmit}
        />
      </div>

      <div className="grid gap-3 sm:grid-cols-3">
        <InfoRow label="Thời gian thực tập" value={`${formatDate(current.startDate)} – ${formatDate(current.endDate)}`} icon={<CalendarClock />} />
        <InfoRow label="Giảng viên hướng dẫn" value={state.lecturers.find((l) => l.id === current.lecturerId)?.name ?? 'Chưa phân công'} icon={<BadgeCheck />} />
        <InfoRow label="Nhật ký hợp lệ" value={`${eligibleLogs}/${weeks} tuần`} icon={<ClipboardCheck />} />
      </div>

      <Dialog open={!!dialog} onOpenChange={(open) => !open && setDialog(null)}>
        <DialogContent className="sm:max-w-lg">
          <DialogHeader>
            <DialogTitle>{dialog?.type === 'outline' ? 'Nộp đề cương' : 'Nộp báo cáo cuối kỳ'}</DialogTitle>
            <DialogDescription>Chọn tệp PDF hoặc DOCX (tối đa 20 MB). Phiên bản mới được đánh số và thay thế bản trước khi chấm điểm.</DialogDescription>
          </DialogHeader>
          <Field label="Tệp PDF / DOCX (tối đa 20 MB)" htmlFor="report-file" required error={error}>
            <label htmlFor="report-file" className="flex cursor-pointer items-center justify-between gap-3 rounded-md border border-dashed bg-secondary/50 px-3 py-3 text-body text-muted-foreground hover:border-primary">
              <span className="flex min-w-0 items-center gap-2"><Upload className="size-4 flex-none" /><span className="truncate">{file?.name || 'Chọn tệp PDF / DOCX'}</span></span>
              <span className="text-small">Tải lên</span>
              <input
                id="report-file"
                type="file"
                accept=".pdf,.docx"
                className="sr-only"
                onChange={(e) => {
                  const file = e.target.files?.[0];
                  if (file) { setFile(file); setError(''); }
                }}
              />
            </label>
          </Field>
          <DialogFooter>
            <Button variant="outline" onClick={() => setDialog(null)}>Hủy</Button>
            <Button onClick={() => void submit()}><Send /> Nộp</Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </AppPage>
  );
}

/* ------------------------------------------------------------------ */
/* Kết quả thực tập                                                    */
/* ------------------------------------------------------------------ */

export function MyResultsPage() {
  const { internships } = useMyInternship();

  // BR-16: Chỉ hiển thị điểm chi tiết khi Giáo vụ đã công bố (published === true).
  const rows = internships
    .filter((i) => i.published || ['grading', 'passed', 'failed'].includes(i.status))
    .sort((a, b) => (b.endDate ?? '').localeCompare(a.endDate ?? ''));

  return (
    <AppPage title="Kết quả thực tập" description="Điểm thành phần, điểm tổng kết và phiếu đánh giá sau khi công bố (BR-16)">
      {rows.length === 0 && (
        <Card>
          <EmptyState title="Chưa có kết quả" description="Điểm chỉ được hiển thị sau khi doanh nghiệp, giảng viên hoàn tất đánh giá và Giáo vụ công bố." />
        </Card>
      )}

      {rows.map((internship) => (
        <ResultCard key={internship.id} internship={internship} />
      ))}
    </AppPage>
  );
}

function ResultCard({ internship }: { internship: Internship }) {
  const { state } = useStore();
  const period = state.periods.find((p) => p.id === internship.periodId);
  const company = state.companies.find((c) => c.id === internship.companyId);
  const isPublished = Boolean(internship.published);
  const evaluations = isPublished ? state.evaluations.filter((e) => e.internshipId === internship.id) : [];
  const score = isPublished ? internship.finalScore : undefined;

  return (
    <Card>
      <CardHeader className="items-center gap-2">
        <div className="min-w-0">
          <CardTitle>{internship.position}</CardTitle>
          <p className="m-0 text-small text-muted-foreground">{company?.name ?? internship.companyName} · {period?.name}</p>
        </div>
        <div className="ml-auto flex items-center gap-2">
          {period && <TypeBadge type={period.type} />}
          <InternshipStatusBadge status={internship.status} />
        </div>
      </CardHeader>
      <CardContent className="grid gap-3">
        {!isPublished ? (
          <EmptyBlock>Hồ sơ đang trong quá trình chấm/chốt điểm. Điểm thành phần và điểm tổng kết sẽ hiển thị sau khi Giáo vụ công bố (BR-16).</EmptyBlock>
        ) : (
          <div className="grid gap-3 sm:grid-cols-[11rem_minmax(0,1fr)] sm:items-start">
            <div className="rounded-xl border bg-secondary/50 px-4 py-3 text-center">
              <div className="text-micro font-semibold tracking-wide text-muted-foreground uppercase">Điểm tổng kết</div>
              <div className={`text-display leading-none font-bold tabular-nums ${internship.status === 'passed' ? 'text-success' : 'text-destructive'}`}>
                {formatScore(score)}
              </div>
              <div className="mt-1.5 flex justify-center">
                <Badge variant={internship.status === 'passed' ? 'success' : 'destructive'}>
                  {internship.status === 'passed' ? 'Đạt' : 'Không đạt'}
                </Badge>
              </div>
              {score !== undefined && <div className="mt-1 text-small text-muted-foreground">{gradeLabel(score)}</div>}
            </div>
            <div className="grid gap-2">
              <div className="grid gap-2 sm:grid-cols-4">
                <div className="rounded-lg border px-2.5 py-2 text-center">
                  <div className="text-micro text-muted-foreground">Doanh nghiệp</div>
                  <div className="text-body font-bold tabular-nums">{formatScore(internship.companyScore)}</div>
                </div>
                {period?.type === 'TTCS' && (
                  <div className="rounded-lg border px-2.5 py-2 text-center">
                    <div className="text-micro text-muted-foreground">Quá trình GVHD</div>
                    <div className="text-body font-bold tabular-nums">{formatScore(internship.processScore)}</div>
                  </div>
                )}
                <div className="rounded-lg border px-2.5 py-2 text-center">
                  <div className="text-micro text-muted-foreground">Báo cáo GVHD</div>
                  <div className="text-body font-bold tabular-nums">{formatScore(internship.reportScore)}</div>
                </div>
                {period?.type === 'TTTN' && (
                  <div className="rounded-lg border px-2.5 py-2 text-center">
                    <div className="text-micro text-muted-foreground">Phản biện GVPB</div>
                    <div className="text-body font-bold tabular-nums">{formatScore(internship.reviewerScore)}</div>
                  </div>
                )}
              </div>
              {evaluations.map((evaluation) => (
                <div key={evaluation.id} className="rounded-lg border px-3 py-2">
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
                  <div className="mt-1 grid gap-1 sm:grid-cols-2">
                    {evaluation.criteria.map((criterion) => (
                      <div key={criterion.label} className="flex items-center justify-between gap-2 text-small">
                        <span className="truncate text-muted-foreground">{criterion.label} <span className="text-micro">({criterion.weight}%)</span></span>
                        <span className="font-semibold tabular-nums">{criterion.score.toFixed(1)}</span>
                      </div>
                    ))}
                  </div>
                  {evaluation.comment && <p className="m-0 mt-1.5 text-small text-muted-foreground">“{evaluation.comment}”</p>}
                </div>
              ))}
              {evaluations.length === 0 && <EmptyBlock>Chưa có phiếu đánh giá chi tiết.</EmptyBlock>}
            </div>
          </div>
        )}
        <div className="flex flex-wrap items-center justify-between gap-2 text-small text-muted-foreground">
          <span>{formatDate(internship.startDate)} – {formatDate(internship.endDate)} · {internship.mentorName || 'Mentor chưa cập nhật'}</span>
          <div className="flex gap-2">
            {isPublished && internship.status === 'passed' && (
              <Button size="sm" variant="outline" asChild><Link to="/app/chung-nhan-cua-toi"><ShieldCheck /> Chứng nhận</Link></Button>
            )}
          </div>
        </div>
        <InternshipFeedback internship={internship} />
      </CardContent>
    </Card>
  );
}

/* ------------------------------------------------------------------ */
/* Đánh giá doanh nghiệp & yêu cầu đổi/hủy                             */
/* ------------------------------------------------------------------ */

function InternshipFeedback({ internship }: { internship: Internship }) {
  const { state, requestCancellation, reviewCompany } = useStore();
  const company = state.companies.find((c) => c.id === internship.companyId);
  const canReview = internship.published || ['grading', 'passed', 'failed'].includes(internship.status);
  const canRequest = ['approved', 'active'].includes(internship.status);
  const request = internship.cancelRequest;

  const [rating, setRating] = useState(internship.companyReview?.rating ?? 0);
  const [comment, setComment] = useState(internship.companyReview?.comment ?? '');
  const [openCancel, setOpenCancel] = useState(false);
  const [kind, setKind] = useState<'cancel' | 'change'>('change');
  const [reason, setReason] = useState('');
  const [newCompanyName, setNewCompanyName] = useState('');
  const [newCompanyTaxCode, setNewCompanyTaxCode] = useState('');
  const [newAddress, setNewAddress] = useState('');
  const [error, setError] = useState('');
  const [submittingFeedback, setSubmittingFeedback] = useState(false);
  const [submittingCancel, setSubmittingCancel] = useState(false);

  if (!canReview && !canRequest) return null;

  return (
    <>
      <div className="grid gap-3 border-t pt-3 sm:grid-cols-2">
        {canReview && company && (
          <div className="grid gap-2 rounded-lg border px-3 py-2.5">
            <strong className="text-body font-semibold">Đánh giá doanh nghiệp</strong>
            {internship.companyReview ? (
              <div className="grid gap-1">
                <span className="flex items-center gap-1 text-warning">
                  {Array.from({ length: 5 }).map((_, i) => (
                    <Star key={i} className={i < internship.companyReview!.rating ? 'size-4 fill-current' : 'size-4 text-muted-foreground/40'} />
                  ))}
                  <span className="ml-1 text-small font-semibold text-foreground">{internship.companyReview.rating}/5</span>
                </span>
                {internship.companyReview.comment && <p className="m-0 text-small text-muted-foreground">{internship.companyReview.comment}</p>}
                <span className="text-micro text-muted-foreground">Gửi ngày {formatDate(internship.companyReview.submittedAt)}</span>
              </div>
            ) : (
              <div className="grid gap-2">
                <span className="flex items-center gap-0.5" role="group" aria-label="Chọn số sao">
                  {Array.from({ length: 5 }).map((_, i) => (
                    <button
                      key={i}
                      type="button"
                      className="rounded p-0.5"
                      aria-label={`${i + 1} sao`}
                      onClick={() => setRating(i + 1)}
                    >
                      <Star className={i < rating ? 'size-5 fill-current text-warning' : 'size-5 text-muted-foreground/40'} />
                    </button>
                  ))}
                </span>
                <Textarea
                  className="min-h-16 w-full rounded-md border border-input bg-background px-3 py-2 text-control outline-none focus-visible:border-primary focus-visible:shadow-focus-field"
                  placeholder="Chia sẻ trải nghiệm của bạn về môi trường, mentor và công việc..."
                  value={comment}
                  onChange={(e) => setComment(e.target.value)}
                />
                <Button
                  size="sm"
                  variant="outline"
                  disabled={rating === 0 || submittingFeedback}
                  onClick={async () => {
                    setSubmittingFeedback(true);
                    try {
                      await reviewCompany(internship.id, rating, comment.trim());
                    } catch {
                      // Error toast handled by store
                    } finally {
                      setSubmittingFeedback(false);
                    }
                  }}
                >
                  <Send /> Gửi đánh giá
                </Button>
              </div>
            )}
          </div>
        )}

        {canRequest && (
          <div className="grid gap-2 rounded-lg border px-3 py-2.5">
            <strong className="text-body font-semibold">Yêu cầu đổi / hủy nơi thực tập</strong>
            {request ? (
              <div className="grid gap-1">
                <Badge
                  variant={
                    request.status === 'pending'
                      ? 'warning'
                      : request.status === 'lecturer_approved'
                        ? 'secondary'
                        : request.status === 'approved'
                          ? 'success'
                          : 'destructive'
                  }
                  className="w-fit"
                >
                  {request.status === 'pending'
                    ? 'Đang chờ GVHD duyệt'
                    : request.status === 'lecturer_approved'
                      ? 'GVHD đã duyệt · chờ Giáo vụ'
                      : request.status === 'approved'
                        ? 'Đã được duyệt'
                        : 'Bị từ chối'}
                </Badge>
                <p className="m-0 text-small text-muted-foreground">
                  {request.kind === 'cancel' ? 'Hủy thực tập' : 'Đổi nơi thực tập'} · {formatDate(request.requestedAt)}
                </p>
                <p className="m-0 text-small text-muted-foreground">{request.reason}</p>
                {request.newCompanyName && (
                  <p className="m-0 text-small text-muted-foreground">
                    Đơn vị mới: {request.newCompanyName}
                    {request.newCompanyTaxCode ? ` · MST ${request.newCompanyTaxCode}` : ''}
                    {request.newAddress ? ` · ${request.newAddress}` : ''}
                  </p>
                )}
                {request.response && <p className="m-0 text-small text-muted-foreground">Phản hồi: {request.response}</p>}
                {request.status === 'rejected' && (
                  <Button size="sm" variant="outline" className="mt-1 w-fit" onClick={() => { setOpenCancel(true); setError(''); }}>
                    <AlertTriangle /> Gửi yêu cầu mới
                  </Button>
                )}
              </div>
            ) : (
              <>
                <p className="m-0 text-small text-muted-foreground">Nếu doanh nghiệp ngừng tiếp nhận hoặc bạn cần chuyển nơi thực tập, hãy gửi yêu cầu kèm lý do.</p>
                <Button size="sm" variant="outline" onClick={() => { setOpenCancel(true); setError(''); }}>
                  <AlertTriangle /> Gửi yêu cầu
                </Button>
              </>
            )}
          </div>
        )}
      </div>

      <Dialog open={openCancel} onOpenChange={setOpenCancel}>
        <DialogContent className="sm:max-w-lg">
          <DialogHeader>
            <DialogTitle>Yêu cầu đổi / hủy nơi thực tập</DialogTitle>
            <DialogDescription>{company?.name ?? internship.companyName ?? 'Đơn vị thực tập'} · {internship.position}</DialogDescription>
          </DialogHeader>
          <div className="grid gap-3">
            <Field label="Loại yêu cầu" htmlFor="cancel-kind" required>
              <NativeSelect id="cancel-kind" value={kind} onChange={(e) => { setKind(e.target.value as 'cancel' | 'change'); setError(''); }}>
                <option value="change">Đổi nơi thực tập</option>
                <option value="cancel">Hủy thực tập</option>
              </NativeSelect>
            </Field>
            <Field label="Lý do" htmlFor="cancel-reason" required hint={`${reason.length}/500 ký tự`}>
              <Textarea
                id="cancel-reason"
                className="min-h-20 w-full rounded-md border border-input bg-background px-3 py-2 text-control outline-none focus-visible:border-primary focus-visible:shadow-focus-field"
                maxLength={500}
                value={reason}
                onChange={(e) => { setReason(e.target.value); setError(''); }}
                placeholder="Ví dụ: Doanh nghiệp ngừng tiếp nhận thực tập sinh từ tháng 1."
              />
            </Field>
            {kind === 'change' && (
              <>
                <Field label="Tên doanh nghiệp mới" htmlFor="cancel-new-company" required>
                  <Input
                    id="cancel-new-company"
                    value={newCompanyName}
                    onChange={(e) => { setNewCompanyName(e.target.value); setError(''); }}
                    placeholder="Ví dụ: Công ty TNHH Phần mềm ABC"
                  />
                </Field>
                <div className="grid gap-3 sm:grid-cols-2">
                  <Field label="Mã số thuế mới" htmlFor="cancel-new-tax" hint="10 hoặc 13 chữ số">
                    <Input
                      id="cancel-new-tax"
                      value={newCompanyTaxCode}
                      onChange={(e) => setNewCompanyTaxCode(e.target.value)}
                      placeholder="0312345678"
                    />
                  </Field>
                  <Field label="Địa chỉ thực tập mới" htmlFor="cancel-new-address">
                    <Input
                      id="cancel-new-address"
                      value={newAddress}
                      onChange={(e) => setNewAddress(e.target.value)}
                      placeholder="TP. Cao Lãnh, Đồng Tháp"
                    />
                  </Field>
                </div>
              </>
            )}
            {error && <p className="m-0 text-small text-destructive">{error}</p>}
          </div>
          <DialogFooter>
            <Button variant="outline" onClick={() => setOpenCancel(false)}>Hủy</Button>
            <Button
              disabled={submittingCancel}
              onClick={async () => {
                if (reason.trim().length < 10) { setError('Vui lòng nhập lý do ít nhất 10 ký tự.'); return; }
                if (kind === 'change' && !newCompanyName.trim()) {
                  setError('Vui lòng nhập tên doanh nghiệp mới khi xin đổi nơi thực tập.');
                  return;
                }
                if (kind === 'change' && newCompanyTaxCode.trim() && !/^\d{10}(\d{3})?$/.test(newCompanyTaxCode.trim())) {
                  setError('Mã số thuế mới phải gồm 10 hoặc 13 chữ số.');
                  return;
                }
                setSubmittingCancel(true);
                try {
                  await requestCancellation(
                    internship.id,
                    kind,
                    reason.trim(),
                    kind === 'change' ? { name: newCompanyName, taxCode: newCompanyTaxCode, address: newAddress } : undefined,
                  );
                  setOpenCancel(false);
                  setReason('');
                  setNewCompanyName('');
                  setNewCompanyTaxCode('');
                  setNewAddress('');
                } catch (err) {
                  setError(err instanceof Error ? err.message : 'Không gửi được yêu cầu.');
                } finally {
                  setSubmittingCancel(false);
                }
              }}
            >
              <Send /> Gửi yêu cầu
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </>
  );
}

/* ------------------------------------------------------------------ */
/* Đợt thực tập                                                        */
/* ------------------------------------------------------------------ */

export function StudentPeriodsPage() {
  const { state, session } = useStore();
  const student = state.students.find((s) => s.id === session?.userId);
  const periods = [...state.periods].sort((a, b) => b.registerStart.localeCompare(a.registerStart));
  const openIds = periods.filter((period) => period.status === 'open').map((period) => period.id).join(',');
  const [checks, setChecks] = useState<Record<string, { eligible: boolean; reasons: string[] } | 'error'>>({});
  const [retry, setRetry] = useState(0);

  useEffect(() => {
    const controller = new AbortController();
    setChecks({});
    for (const id of openIds.split(',').filter(Boolean)) {
      void api.periodEligibility(id, controller.signal)
        .then((result) => {
          if (!controller.signal.aborted) setChecks((previous) => ({ ...previous, [id]: result }));
        })
        .catch(() => {
          if (!controller.signal.aborted) setChecks((previous) => ({ ...previous, [id]: 'error' }));
        });
    }
    return () => controller.abort();
  }, [openIds, retry, student?.id, student?.credits, student?.passedTtcs]);

  return (
    <AppPage title="Đợt thực tập" description="Điều kiện, thời gian đăng ký và các mốc thực tập của từng đợt">
      {periods.map((period) => {
        const mine = state.internships.find((i) => i.studentId === student?.id && i.periodId === period.id
          && i.status !== 'cancelled' && i.status !== 'rejected');
        const check = checks[period.id];
        const eligible = typeof check === 'object' && check.eligible;
        const registrationOpen = period.status === 'open' && Date.now() >= Date.parse(period.registerStart)
          && Date.now() <= Date.parse(period.registerEnd);
        const remaining = daysLeft(period.registerEnd);
        const canRegister = registrationOpen && eligible && !mine;
        return (
          <Card key={period.id}>
            <CardHeader className="items-center gap-2">
              <div className="min-w-0">
                <CardTitle>{period.name}</CardTitle>
                <p className="m-0 text-small text-muted-foreground">{period.code} · {period.type === 'TTCS' ? 'Thực tập công sở' : 'Thực tập tốt nghiệp'}</p>
              </div>
              <div className="ml-auto flex flex-wrap items-center gap-1.5">
                {period.status === 'open' && remaining >= 0 && <Badge variant={remaining <= 7 ? 'warning' : 'outline'}>Còn {remaining} ngày đăng ký</Badge>}
                <TypeBadge type={period.type} />
                <PeriodStatusBadge status={period.status} />
              </div>
            </CardHeader>
            <CardContent className="grid gap-3">
              <div className="grid gap-2 sm:grid-cols-2 lg:grid-cols-4">
                <InfoRow label="Thời gian đăng ký" value={`${formatDate(period.registerStart)} – ${formatDate(period.registerEnd)}`} icon={<CalendarClock />} />
                <InfoRow label="Thời gian thực tập" value={`${formatDate(period.startDate)} – ${formatDate(period.endDate)}`} icon={<CalendarClock />} />
                <InfoRow label="Điều kiện tín chỉ" value={`≥ ${period.minCredits} TC${period.requireTtcs ? ' · đã hoàn thành TTCS' : ''}`} />
                <InfoRow label="Thời lượng tối thiểu" value={`${period.minWeeks} tuần`} />
              </div>
              {period.note && <p className="m-0 rounded-lg bg-secondary/60 px-3 py-2 text-small text-muted-foreground">{period.note}</p>}
              <div className={`flex flex-wrap items-center justify-between gap-2 rounded-lg border px-3 py-2.5 text-small ${eligible ? 'border-success/30 bg-success/5' : 'border-warning/40 bg-warning/5'}`}>
                <span className={`flex items-center gap-1.5 font-semibold ${eligible ? 'text-success' : 'text-warning'}`}>
                  {eligible ? <CheckCircle2 className="size-4" /> : <AlertTriangle className="size-4" />}
                  {period.status !== 'open' ? 'Đợt hiện không nhận đăng ký'
                    : check === 'error' ? 'Chưa kiểm tra được điều kiện'
                    : !check ? 'Đang kiểm tra điều kiện…'
                    : eligible ? 'Bạn đủ điều kiện tham gia đợt này' : 'Bạn chưa đủ điều kiện tham gia đợt này'}
                </span>
                <div className="flex flex-wrap items-center gap-2">
                  {check === 'error' && period.status === 'open' && (
                    <Button size="sm" variant="outline" onClick={() => setRetry((value) => value + 1)}>Thử lại</Button>
                  )}
                  {mine && <InternshipStatusBadge status={mine.status} />}
                  {mine ? (
                    <Button size="sm" variant="outline" asChild><Link to="/app/dang-ky">Xem đăng ký</Link></Button>
                  ) : canRegister ? (
                    <Button size="sm" asChild><Link to={`/app/dang-ky?dot=${period.id}`}>Đăng ký ngay</Link></Button>
                  ) : (
                    <Button size="sm" variant="outline" disabled>{registrationOpen ? 'Chưa thể đăng ký' : 'Ngoài thời gian đăng ký'}</Button>
                  )}
                </div>
              </div>
              {period.status === 'open' && typeof check === 'object' && check.reasons.length > 0 && (
                <ul className="m-0 list-disc space-y-1 pl-5 text-small text-muted-foreground">
                  {check.reasons.map((reason) => <li key={reason}>{reason}</li>)}
                </ul>
              )}
            </CardContent>
          </Card>
        );
      })}
      <p className="m-0 flex items-center gap-1.5 text-micro text-muted-foreground">
        <CalendarClock className="size-3.5" />
        Mốc thời gian do Giáo vụ cấu hình. Liên hệ Khoa nếu hồ sơ của bạn cần xử lý ngoại lệ.
      </p>
    </AppPage>
  );
}

/* ------------------------------------------------------------------ */
/* Chứng nhận của tôi                                                  */
/* ------------------------------------------------------------------ */

export function MyCertificatesPage() {
  const { state, notify } = useStore();
  const { student } = useMyInternship();
  const [certReady, setCertReady] = useState(state.certificates.length > 0);

  useEffect(() => {
    let alive = true;
    api
      .certificates()
      .catch(() => undefined)
      .finally(() => {
        if (alive) setCertReady(true);
      });
    return () => {
      alive = false;
    };
  }, []);

  // BR-18: file chứng nhận chứa thông tin cá nhân, chỉ SHA-256 của file nằm trên chuỗi. SV tải file gốc để gửi bên xác minh.
  async function downloadCertificate(id: string) {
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

  async function copyVerifyLink(url: string) {
    try {
      await navigator.clipboard.writeText(url);
      notify('Đã sao chép link xác minh.');
    } catch {
      notify(url, 'info');
    }
  }
  const certificates = state.certificates
    .filter((c) => c.studentId === student?.id)
    .sort((a, b) => b.issuedAt.localeCompare(a.issuedAt));

  return (
    <AppPage title="Chứng nhận số" description="Chứng nhận thực tập có mã xác thực và mã băm ghi trên blockchain">
      {!certReady && certificates.length === 0 && (
        <Card>
          <CardContent className="grid gap-3 py-8">
            <div className="h-5 w-48 animate-pulse rounded bg-muted" />
            <div className="grid gap-2 sm:grid-cols-2">
              <div className="h-4 animate-pulse rounded bg-muted" />
              <div className="h-4 animate-pulse rounded bg-muted" />
              <div className="h-4 animate-pulse rounded bg-muted" />
              <div className="h-4 animate-pulse rounded bg-muted" />
            </div>
          </CardContent>
        </Card>
      )}
      {certReady && certificates.length === 0 && (
        <Card>
          <EmptyState title="Chưa có chứng nhận" description="Chứng nhận được cấp sau khi điểm thực tập được công bố." />
        </Card>
      )}

      {certificates.map((cert) => {
        const internship = state.internships.find((i) => i.id === cert.internshipId);
        const company = state.companies.find((c) => c.id === internship?.companyId);
        const period = state.periods.find((p) => p.id === internship?.periodId);
        const verifyUrl = `${window.location.origin}/xac-minh?code=${encodeURIComponent(cert.recordId)}`;
        return (
          <Card key={cert.id}>
            <CardHeader className="items-center gap-2">
              <CardTitle>{period?.type === 'TTCS' ? 'Chứng nhận Thực tập công sở' : 'Chứng nhận Thực tập tốt nghiệp'}</CardTitle>
              <CertificateStatusBadge status={cert.status} />
              <span className="ml-auto text-small text-muted-foreground">Cấp ngày {formatDate(cert.issuedAt)}</span>
            </CardHeader>
            <CardContent className="grid gap-4 lg:grid-cols-[minmax(0,1fr)_11rem] lg:items-start">
              <div className="grid gap-2 sm:grid-cols-2">
                <InfoRow label="Sinh viên" value={cert.studentName ?? student?.name ?? '—'} />
                <InfoRow label="Mã số sinh viên" value={cert.studentCode ?? student?.code ?? '—'} />
                <InfoRow label="Đơn vị tiếp nhận" value={company?.name ?? internship?.companyName ?? '—'} />
                <InfoRow label="Thời gian" value={internship ? `${formatDate(internship.startDate)} – ${formatDate(internship.endDate)}` : '—'} />
                <InfoRow label="Mã chứng nhận" value={<span className="font-mono text-small break-all">{cert.recordId}</span>} />
                <InfoRow label="Điểm tổng kết" value={formatScore(internship?.finalScore)} />
                <InfoRow className="sm:col-span-2" label="Mã băm dữ liệu (SHA-256)" value={<span className="font-mono text-micro break-all">{cert.dataHash}</span>} />
                <InfoRow
                  className="sm:col-span-2"
                  label="Giao dịch blockchain"
                  value={
                    cert.txHash && cert.chainId === 80002 ? (
                      <a
                        href={`https://amoy.polygonscan.com/tx/${cert.txHash}`}
                        target="_blank"
                        rel="noreferrer"
                        className="font-mono text-micro break-all text-primary underline-offset-2 hover:underline"
                      >
                        {cert.txHash}
                      </a>
                    ) : (
                      <span className="font-mono text-micro break-all">{cert.txHash || 'Chưa ghi nhận'}</span>
                    )
                  }
                />
                {cert.contractAddress && (
                  <InfoRow
                    className="sm:col-span-2"
                    label="Hợp đồng thông minh"
                    value={
                      <span className="font-mono text-micro break-all">
                        {cert.contractAddress}
                        {cert.chainId ? ` (${cert.chainId === 31337 ? 'Hardhat EVM' : cert.chainId === 80002 ? 'Polygon Amoy' : 'EVM'} · ChainId ${cert.chainId})` : ''}
                      </span>
                    }
                  />
                )}
                {cert.reason && (
                  <InfoRow
                    className="sm:col-span-2"
                    label="Lý do thu hồi"
                    value={
                      <span className="text-destructive">
                        {cert.reason}
                        {cert.replacedBy ? ' (Đã cấp chứng nhận thay thế)' : ''}
                      </span>
                    }
                  />
                )}
              </div>

              <div className="grid justify-items-center gap-2">
                <div className="rounded-xl border bg-white p-2.5">
                  <QRCodeSVG value={verifyUrl} size={120} level="M" />
                </div>
                <span className="text-center text-micro text-muted-foreground">Quét mã để xác minh công khai</span>
                <Button size="sm" className="w-full" onClick={() => void downloadCertificate(cert.id)}>
                  <Download /> Tải file chứng nhận
                </Button>
                <Button size="sm" variant="outline" className="w-full" onClick={() => void copyVerifyLink(verifyUrl)}>
                  <ExternalLink /> Sao chép link chia sẻ
                </Button>
                <Button size="sm" variant="outline" className="w-full" onClick={() => window.print()}>
                  <Printer /> In chứng nhận
                </Button>
                <Button size="sm" variant="ghost" className="w-full" asChild>
                  <Link to={`/xac-minh?code=${encodeURIComponent(cert.recordId)}`}>
                    <ExternalLink /> Trang xác minh
                  </Link>
                </Button>
              </div>
            </CardContent>
          </Card>
        );
      })}
    </AppPage>
  );
}
