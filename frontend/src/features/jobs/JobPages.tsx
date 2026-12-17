import { useEffect, useMemo, useState, type ReactNode } from 'react';
import { Link, useNavigate, useParams, useSearchParams } from 'react-router-dom';
import {
  ArrowLeft,
  BadgeCheck,
  BriefcaseBusiness,
  Building2,
  CalendarClock,
  CheckCircle2,
  Clock,
  ExternalLink,
  Mail,
  MapPin,
  Phone,
  Search,
  Send,
  UserRound,
  Wallet,
} from 'lucide-react';
import { AppPage, Field, TypeBadge } from '@/components/shared';
import {} from '@/components/StatusBadge';
import { Button } from '@/components/ui/button';
import { Badge } from '@/components/ui/badge';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { EmptyState } from '@/components/ui/empty-state';
import { Input } from '@/components/ui/input';
import { Textarea } from '@/components/ui/textarea';
import { NativeSelect } from '@/components/ui/native-select';
import { Progress } from '@/components/ui/progress';
import { api } from '@/lib/api';
import { useJobDetail } from './useJobDetail';
import { mapCompany, mapJob } from '@/data/recruitment';
import { useStore } from '@/data/store';
import { daysLeft, formatDate, modeLabels, postStatusLabels, typeLabels } from '@/lib/format';
import type { JobPost } from '@/data/types';

const DTHU_MAJORS = [
  'Công nghệ thông tin',
  'Khoa học máy tính',
  'Kỹ thuật điện, điện tử',
  'Logistics và quản lý chuỗi cung ứng',
  'Công nghệ thực phẩm',
  'Công nghệ sinh học',
  'Khoa học môi trường',
  'Kỹ thuật xây dựng',
  'Quản trị kinh doanh',
  'Kinh doanh quốc tế',
  'Tài chính - Ngân hàng',
  'Kế toán',
  'Quản lý công',
  'Luật',
  'Ngôn ngữ Anh',
  'Ngôn ngữ Trung Quốc',
  'Việt Nam học',
  'Quản lý văn hóa',
  'Công tác xã hội',
  'Tâm lý học giáo dục',
  'Nông học',
  'Công nghệ nông nghiệp',
  'Nuôi trồng thủy sản',
  'Quản lý đất đai',
  'Quản lý tài nguyên và môi trường',
  'Sư phạm Tin học',
  'Sư phạm Toán học',
  'Sư phạm Tiếng Anh',
  'Sư phạm Ngữ văn',
  'Sư phạm Vật lý',
  'Sư phạm Hóa học',
  'Sư phạm Sinh học',
  'Sư phạm Lịch sử',
  'Sư phạm Địa lý',
  'Sư phạm Công nghệ',
  'Sư phạm Khoa học tự nhiên',
  'Giáo dục Tiểu học',
  'Giáo dục Mầm non',
  'Giáo dục Công dân',
  'Giáo dục Thể chất',
];

function CompanyLogo({
  name,
  text,
  logoUrl,
  size = 'md',
}: {
  name?: string;
  text: string;
  logoUrl?: string;
  size?: 'sm' | 'md' | 'lg';
}) {
  const [failedSrc, setFailedSrc] = useState<string | null>(null);
  const sizes = {
    sm: 'size-9 text-small',
    md: 'size-11 text-body',
    lg: 'size-14 text-lead',
  };
  if (logoUrl && failedSrc !== logoUrl) {
    return (
      <span
        title={name}
        className={`grid ${sizes[size]} flex-none place-items-center overflow-hidden rounded-lg border bg-white p-1 shadow-xs`}
      >
        <img
          src={logoUrl}
          alt={name ?? text}
          onError={() => setFailedSrc(logoUrl)}
          className="size-full object-contain"
        />
      </span>
    );
  }
  return (
    <span
      title={name}
      className={`grid ${sizes[size]} flex-none place-items-center rounded-lg border border-primary/15 bg-accent font-bold text-primary`}
    >
      {text}
    </span>
  );
}

function deadlineTone(job: JobPost): 'destructive' | 'warning' | 'success' | 'secondary' {
  const left = daysLeft(job.deadline);
  if (job.status !== 'open') return 'secondary';
  if (left <= 0) return 'destructive';
  if (left <= 7) return 'warning';
  return 'success';
}

function jobCompany(job: JobPost) {
  return mapCompany({ id: job.companyId, name: job.companyName, logoUrl: job.companyLogo });
}

function JobCard({ job, inApp }: { job: JobPost; inApp: boolean }) {
  const { state } = useStore();
  const company = state.companies.find((c) => c.id === job.companyId) ?? jobCompany(job);
  const left = daysLeft(job.deadline);
  const base = inApp ? '/app/tin-thuc-tap' : '/tin-thuc-tap';

  return (
    <Card className="flex min-w-0 flex-col overflow-hidden transition-all hover:-translate-y-0.5 hover:border-primary/35 hover:shadow-md">
      <CardHeader className="gap-2">
        <div className="flex w-full min-w-0 items-start gap-3">
          <CompanyLogo name={company?.name} text={company?.logoText ?? 'DN'} logoUrl={company?.logoUrl} />
          <div className="min-w-0 flex-1">
            <Link to={`${base}/${job.id}`} className="text-title leading-snug font-semibold text-foreground no-underline hover:text-primary">
              {job.title}
            </Link>
            <p className="m-0 mt-1 flex items-center gap-1 text-body text-muted-foreground">
              <span className="truncate">{company?.name}</span>
              {company?.status === 'verified' && <BadgeCheck aria-label="Doanh nghiệp đã xác thực" className="size-4 flex-none text-success" />}
            </p>
          </div>
        </div>
        <div className="flex flex-wrap gap-1.5">
          <TypeBadge type={job.type} />
          <Badge variant="outline">{job.field}</Badge>
          <Badge variant="secondary">{modeLabels[job.mode]}</Badge>
        </div>
      </CardHeader>
      <CardContent className="flex flex-1 flex-col gap-2.5 text-body">
        <div className="flex items-start gap-2 text-muted-foreground">
          <MapPin aria-hidden className="mt-0.5 size-4 flex-none" />
          <span>{job.location}</span>
        </div>
        <div className="flex items-start gap-2 text-muted-foreground">
          <Wallet aria-hidden className="mt-0.5 size-4 flex-none" />
          <span>{job.allowance}</span>
        </div>
        <div className="mt-auto grid gap-1.5 pt-1">
          <div className="flex items-center justify-between text-small">
            <span className="text-muted-foreground">Chỉ tiêu</span>
            <span className="font-medium text-foreground">{job.accepted}/{job.quota} đã nhận</span>
          </div>
          <Progress value={(job.accepted / job.quota) * 100} tone={job.accepted >= job.quota ? 'success' : 'primary'} />
        </div>
      </CardContent>
      <div className="flex flex-wrap items-center justify-between gap-2 border-t px-[18px] py-2.5">
        <Badge variant={deadlineTone(job)} dot>
          {job.status === 'open' ? (left > 0 ? `Còn ${left} ngày` : 'Hết hạn') : postStatusLabels[job.status]}
        </Badge>
        <span className="text-small text-muted-foreground">Hạn nộp {formatDate(job.deadline)}</span>
      </div>
    </Card>
  );
}

export function JobBoardPage({ inApp }: { inApp: boolean }) {
  const { state, session } = useStore();
  const [params, setParams] = useSearchParams();
  const q = params.get('q') ?? '';
  const type = params.get('type') ?? '';
  const mode = params.get('mode') ?? '';
  const field = params.get('major') ?? '';
  const periodId = params.get('periodId') ?? '';
  const sort = params.get('sort') ?? 'deadline';
  const pageSize = 24;
  const requestedPage = Number(params.get('page'));
  const page = Number.isInteger(requestedPage) && requestedPage > 0 && requestedPage <= Math.floor(2_147_483_647 / pageSize) ? requestedPage : 1;
  const [majors, setMajors] = useState<string[]>([]);
  const [retry, setRetry] = useState(0);
  const [result, setResult] = useState<{ key: string; jobs: JobPost[]; total: number; error?: string }>();

  function filter(key: string, value: string) {
    const next = new URLSearchParams(params);
    if (value) next.set(key, value);
    else next.delete(key);
    if (key !== 'page') next.delete('page');
    setParams(next, { replace: key !== 'page', preventScrollReset: true });
    if (key === 'page') window.scrollTo(0, 0);
  }

  const fields = useMemo(
    () => Array.from(new Set([...DTHU_MAJORS, ...majors])).sort((a, b) => a.localeCompare(b, 'vi')),
    [majors],
  );
  useEffect(() => {
    const controller = new AbortController();
    api.jobMajors(controller.signal).then(setMajors).catch(() => { /* Giữ danh sách ngành của trường. */ });
    return () => controller.abort();
  }, [retry]);

  const query = new URLSearchParams({ page: String(page), pageSize: String(pageSize), sort });
  if (q.trim()) query.set('q', q.trim());
  if (type === 'TTCS' || type === 'TTTN') query.set('type', type === 'TTCS' ? 'Ttcs' : 'Tttn');
  if (field) query.set('major', field);
  if (periodId) query.set('periodId', periodId);
  if (mode) query.set('workMode', mode === 'online' ? 'Remote' : mode === 'hybrid' ? 'Hybrid' : 'Onsite');
  const key = query.toString();
  useEffect(() => {
    const controller = new AbortController();
    const { signal } = controller;
    const timer = window.setTimeout(async () => {
      try {
        const data = await api.jobs(new URLSearchParams(key), signal);
        if (signal.aborted) return;
        const last = Math.max(1, Math.ceil(data.total / pageSize));
        if (page > last) {
          setParams(prev => { prev.set('page', String(last)); return prev; }, { replace: true });
          return;
        }
        setResult({ key, jobs: (data.items as Record<string, unknown>[]).map(mapJob), total: data.total });
      } catch {
        if (!signal.aborted) setResult({ key, jobs: [], total: 0, error: 'Chưa tải được danh sách tin thực tập.' });
      }
    }, 200);
    return () => { clearTimeout(timer); controller.abort(); };
  }, [key, page, retry, setParams]);

  const loading = result?.key !== key;
  const jobs = loading ? [] : result.jobs;
  const total = loading ? 0 : result.total;
  const pages = Math.ceil(total / pageSize);
  const body = (
    <>
      <div className="rounded-xl border bg-[linear-gradient(120deg,var(--accent),var(--card)_65%)] px-4 py-5 sm:px-6">
        <div className="flex flex-wrap items-end justify-between gap-3">
          <div>
            <h2 className="m-0 text-title font-bold tracking-tight text-foreground">Tìm nơi thực tập phù hợp</h2>
            <p className="m-0 mt-1 text-body text-muted-foreground">
              Tin từ các doanh nghiệp đã được Khoa xác thực.
            </p>
          </div>
          {!session && (
            <Button asChild size="sm">
              <Link to="/dang-nhap">Đăng nhập để ứng tuyển</Link>
            </Button>
          )}
        </div>
        <div className="mt-4 grid gap-2 md:grid-cols-[minmax(0,1fr)_repeat(4,minmax(0,10rem))]">
          <div className="relative">
            <Search aria-hidden className="pointer-events-none absolute top-1/2 left-3 size-4 -translate-y-1/2 text-muted-foreground" />
            <Input
              className="pl-9"
              placeholder="Tìm theo vị trí, doanh nghiệp, ngành..."
              value={q}
              onChange={(e) => {
                filter('q', e.target.value);
              }}
              aria-label="Tìm tin thực tập"
            />
          </div>
          <NativeSelect
            aria-label="Loại thực tập"
            value={type}
            onChange={(e) => {
              filter('type', e.target.value);
            }}
          >
            <option value="">Tất cả loại</option>
            <option value="TTCS">Thực tập công sở</option>
            <option value="TTTN">Thực tập tốt nghiệp</option>
          </NativeSelect>
          <NativeSelect
            aria-label="Ngành"
            value={field}
            onChange={(e) => {
              filter('major', e.target.value);
            }}
          >
            <option value="">Tất cả ngành</option>
            {fields.map((f) => (
              <option key={f} value={f}>{f}</option>
            ))}
          </NativeSelect>
          <NativeSelect aria-label="Đợt thực tập" value={periodId} onChange={e => { filter('periodId', e.target.value); }}>
            <option value="">Tất cả đợt</option>
            {state.periods.filter(p => p.status === 'open').map(p => <option key={p.id} value={p.id}>{p.name}</option>)}
          </NativeSelect>
          <NativeSelect
            aria-label="Hình thức"
            value={mode}
            onChange={(e) => {
              filter('mode', e.target.value);
            }}
          >
            <option value="">Mọi hình thức</option>
            <option value="onsite">Tại văn phòng</option>
            <option value="hybrid">Hybrid</option>
            <option value="online">Trực tuyến</option>
          </NativeSelect>
        </div>
      </div>

      <div className="flex flex-wrap items-center justify-between gap-2">
        <p className="m-0 text-body text-muted-foreground">
          {loading ? 'Đang tìm tin…' : result.error ? 'Tìm kiếm gián đoạn' : total > 0
            ? `Hiển thị ${(page - 1) * pageSize + 1}–${(page - 1) * pageSize + jobs.length} trong ${total} tin đang tuyển`
            : '0 tin đang tuyển'}
        </p>
        <NativeSelect
          className="w-48"
          aria-label="Sắp xếp"
          value={sort}
          onChange={(e) => {
            filter('sort', e.target.value);
          }}
        >
          <option value="deadline">Hạn nộp gần nhất</option>
          <option value="quota">Còn nhiều chỉ tiêu</option>
          <option value="title">Tên vị trí A–Z</option>
        </NativeSelect>
      </div>

      {loading ? <div role="status" className="py-8 text-center text-muted-foreground">Đang tải danh sách…</div>
        : result.error ? <Card><EmptyState title={result.error} action={<Button onClick={() => { setResult(undefined); setRetry(n => n + 1); }}>Thử lại</Button>} /></Card>
        : jobs.length === 0 ? (
        <Card>
          <EmptyState
            title="Không tìm thấy tin phù hợp"
            description="Thử bỏ bớt bộ lọc hoặc tìm với từ khóa khác."
            action={
              <Button
                variant="outline"
                onClick={() => setParams({}, { replace: true })}
              >
                Xóa bộ lọc
              </Button>
            }
          />
        </Card>
      ) : (
        <>
          <section aria-label="Danh sách tin thực tập" className="grid gap-3 md:grid-cols-2">
            {jobs.map((job) => (
              <JobCard key={job.id} job={job} inApp={inApp} />
            ))}
          </section>

          {pages > 1 && (
            <nav aria-label="Phân trang tin thực tập" className="flex flex-wrap items-center justify-center gap-3 py-2">
              <Button variant="outline" disabled={page === 1} onClick={() => filter('page', String(page - 1))}>Trang trước</Button>
              <span className="text-body" aria-live="polite">Trang {page} / {pages}</span>
              <Button variant="outline" disabled={page === pages} onClick={() => filter('page', String(page + 1))}>Trang sau</Button>
            </nav>
          )}
        </>
      )}
    </>
  );

  if (inApp) {
    return <AppPage title="Tin thực tập" description="Vị trí đang tuyển từ doanh nghiệp đối tác">{body}</AppPage>;
  }

  return (
    <div className="mx-auto w-full max-w-6xl px-4 py-6">
      <div className="grid gap-3">{body}</div>
    </div>
  );
}

function renderJobText(text: string) {
  const blocks = text
    .replace(/\r\n/g, '\n')
    .split(/\n/)
    .map((l) => l.trim())
    .filter(Boolean);
  if (blocks.length === 0) return null;

  const elements: ReactNode[] = [];
  let bulletBuffer: string[] = [];

  const flushBullets = (keyPrefix: number) => {
    if (bulletBuffer.length === 0) return;
    elements.push(
      <ul key={`ul-${keyPrefix}`} className="m-0 grid list-disc gap-1.5 pl-5 text-body leading-relaxed text-foreground/90">
        {bulletBuffer.map((item, i) => (
          <li key={i}>{item}</li>
        ))}
      </ul>,
    );
    bulletBuffer = [];
  };

  blocks.forEach((line, idx) => {
    if (/^[-•*]\s+/.test(line)) {
      bulletBuffer.push(line.replace(/^[-•*]\s+/, ''));
    } else {
      flushBullets(idx);
      elements.push(
        <p key={`p-${idx}`} className="m-0 text-body leading-relaxed text-foreground/90">
          {line}
        </p>,
      );
    }
  });
  flushBullets(blocks.length);

  return <div className="grid gap-2">{elements}</div>;
}

export function JobDetailPage({ inApp }: { inApp: boolean }) {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const { state, session, applyToJob } = useStore();
  const [openApply, setOpenApply] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [coverLetter, setCoverLetter] = useState('');
  const [cvUrl, setCvUrl] = useState('');
  const [error, setError] = useState('');

  const detail = useJobDetail(id);
  const job = detail?.job;
  const company = job ? state.companies.find((c) => c.id === job.companyId) ?? jobCompany(job) : undefined;
  const period = job ? state.periods.find((p) => p.id === job.periodId) : undefined;
  const student = session?.role === 'student' ? state.students.find((s) => s.id === session.userId) : null;
  const myApplication = student ? state.applications.find((a) => a.jobPostId === id && a.studentId === student.id && a.status !== 'withdrawn') : undefined;
  const [related, setRelated] = useState<{ companyId: string; jobs: JobPost[]; total: number }>();
  const companyId = job?.companyId;
  useEffect(() => {
    if (!companyId) return;
    const controller = new AbortController();
    api.jobs(new URLSearchParams({ companyId, pageSize: '5' }), controller.signal).then(data => {
      if (!controller.signal.aborted) setRelated({ companyId, jobs: (data.items as Record<string, unknown>[]).map(mapJob), total: data.total });
    }).catch(() => { /* Chi tiết vẫn dùng được khi danh sách gợi ý bị gián đoạn. */ });
    return () => controller.abort();
  }, [companyId]);
  const suggestions = related?.companyId === companyId ? related : undefined;
  const otherCompanyJobs = suggestions?.jobs.filter(j => j.id !== id).slice(0, 4) ?? [];

  if (id && !detail) return <p role="status" className="p-6 text-center">Đang tải tin thực tập…</p>;
  if (!job || job.status !== 'open' || !company) {
    return (
      <AppPage title="Không tìm thấy tin" head={inApp} leading={inApp ? <BackButton inApp /> : undefined}>
        <Card>
          <EmptyState
            title="Tin tuyển dụng không tồn tại"
            description={detail?.error ?? "Tin có thể đã bị gỡ hoặc đường dẫn không đúng."}
            action={<Button onClick={() => navigate(inApp ? '/app/tin-thuc-tap' : '/tin-thuc-tap')}>Về danh sách tin</Button>}
          />
        </Card>
      </AppPage>
    );
  }

  const left = daysLeft(job.deadline);
  const canApply = job.status === 'open' && job.accepted < job.quota;

  async function submitApply() {
    if (submitting) return;
    if (!student) {
      navigate('/dang-nhap', { state: { from: `/app/tin-thuc-tap/${job?.id}` } });
      return;
    }
    if (!student.cvShareConsent) {
      setError('Vui lòng đồng ý chia sẻ CV trong Hồ sơ cá nhân trước khi ứng tuyển.');
      return;
    }
    if (!cvUrl || cvUrl !== student.cvUrl) {
      setError('Vui lòng chọn CV để gửi kèm.');
      return;
    }
    if (coverLetter.trim().length < 40) {
      setError('Thư giới thiệu cần ít nhất 40 ký tự để doanh nghiệp hiểu bạn hơn.');
      return;
    }
    setSubmitting(true);
    try {
      await applyToJob(job!.id, coverLetter.trim(), cvUrl);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Không thể gửi đơn.');
      return;
    } finally {
      setSubmitting(false);
    }
    setOpenApply(false);
    setCoverLetter('');
    setError('');
  }

  const base = inApp ? '/app/tin-thuc-tap' : '/tin-thuc-tap';
  const benefitItems = job.benefits
    ? job.benefits.split('\n').map((s) => s.replace(/^[-•*]\s+/, '').trim()).filter(Boolean)
    : [
        `Phụ cấp thực tập: ${job.allowance || 'Thỏa thuận theo năng lực'}.`,
        `Hình thức làm việc linh hoạt: ${modeLabels[job.mode]} tại ${job.location}.`,
        `Được mentor doanh nghiệp tại ${company.name} và giảng viên ĐH Đồng Tháp trực tiếp hướng dẫn chuyên môn.`,
        'Được đánh giá minh bạch theo Rubric và cấp Chứng nhận hoàn thành thực tập xác thực Blockchain.',
      ];

  const content = (
    <div className="grid gap-3 lg:grid-cols-[minmax(0,1fr)_21rem]">
      <div className="grid gap-3">
        <Card>
          <CardHeader className="items-start gap-3">
            <CompanyLogo name={company.name} text={company.logoText} logoUrl={company.logoUrl} size="lg" />
            <div className="min-w-0 flex-1">
              <div className="flex flex-wrap gap-1.5">
                <TypeBadge type={job.type} />
                <Badge variant="outline">{job.field}</Badge>
                <Badge variant="secondary">{modeLabels[job.mode]}</Badge>
                <Badge variant={job.status === 'open' ? 'success' : 'secondary'} dot>{postStatusLabels[job.status]}</Badge>
              </div>
              <CardTitle className="mt-2 text-title">{job.title}</CardTitle>
              <Link to={base} className="mt-1 flex flex-wrap items-center gap-1.5 text-body text-muted-foreground no-underline hover:text-primary">
                <Building2 className="size-4" />
                <span className="font-medium text-foreground">{company.name}</span>
                {company.status === 'verified' && <Badge variant="success">Đã xác thực pháp lý</Badge>}
              </Link>
            </div>
          </CardHeader>
          <CardContent className="grid gap-2 sm:grid-cols-2 lg:grid-cols-4">
            <Meta icon={<MapPin />} label="Địa điểm" value={job.location} />
            <Meta icon={<Wallet />} label="Phụ cấp" value={job.allowance || 'Thỏa thuận'} />
            <Meta icon={<Clock />} label="Hình thức" value={modeLabels[job.mode]} />
            <Meta icon={<CalendarClock />} label="Hạn nộp" value={formatDate(job.deadline)} />
          </CardContent>
        </Card>

        <Card>
          <CardHeader><CardTitle>Chi tiết vị trí thực tập</CardTitle></CardHeader>
          <CardContent className="grid gap-5 text-body leading-relaxed text-foreground">
            <div>
              <h4 className="m-0 mb-2 text-emph font-semibold">Mô tả công việc</h4>
              {renderJobText(job.description)}
            </div>
            <div>
              <h4 className="m-0 mb-2 text-emph font-semibold">Yêu cầu ứng viên</h4>
              {renderJobText(job.requirements)}
            </div>
            <div>
              <h4 className="m-0 mb-2 text-emph font-semibold">Quyền lợi &amp; chế độ thực tập</h4>
              <ul className="m-0 grid list-disc gap-1.5 pl-5 text-body leading-relaxed text-muted-foreground">
                {benefitItems.map((b) => (
                  <li key={b}>{b}</li>
                ))}
              </ul>
            </div>
            {period && (
              <div className="rounded-lg bg-secondary px-3 py-2.5 text-small text-muted-foreground">
                Thuộc đợt <strong className="text-foreground">{period.name}</strong> · {typeLabels[period.type]} ·{' '}
                {formatDate(period.startDate)} – {formatDate(period.endDate)}
              </div>
            )}
          </CardContent>
        </Card>

        <Card>
          <CardHeader className="flex-row items-center justify-between gap-2">
            <div className="flex items-center gap-3">
              <CompanyLogo name={company.name} text={company.logoText} logoUrl={company.logoUrl} size="md" />
              <div>
                <CardTitle className="flex flex-wrap items-center gap-1.5">
                  <span>Thông tin nhà tuyển dụng</span>
                  {company.status === 'verified' && <BadgeCheck aria-label="Đã xác thực" className="size-4 text-success" />}
                </CardTitle>
                <p className="m-0 mt-0.5 text-small text-muted-foreground">{company.name}</p>
              </div>
            </div>
            {suggestions && <Badge variant="secondary">{suggestions.total} vị trí đang mở</Badge>}
          </CardHeader>
          <CardContent className="grid gap-3 text-body">
            <p className="m-0 leading-relaxed text-muted-foreground">{company.description}</p>
            <dl className="m-0 grid gap-2 rounded-xl border bg-secondary/35 p-3.5 text-small sm:grid-cols-2">
              <div>
                <dt className="inline text-muted-foreground">Lĩnh vực hoạt động: </dt>
                <dd className="inline font-semibold text-foreground">{company.field}</dd>
              </div>
              <div>
                <dt className="inline text-muted-foreground">Mã số thuế / Định danh: </dt>
                <dd className="inline font-mono font-semibold text-foreground">{company.taxCode}</dd>
              </div>
              <div>
                <dt className="inline text-muted-foreground">Người phụ trách: </dt>
                <dd className="inline font-semibold text-foreground">{company.representative || company.contactName}</dd>
              </div>
              <div>
                <dt className="inline text-muted-foreground">Quy mô / Loại hình: </dt>
                <dd className="inline font-semibold text-foreground">{company.size || 'Doanh nghiệp đối tác'}</dd>
              </div>
              <div className="sm:col-span-2">
                <dt className="inline text-muted-foreground">Địa chỉ trụ sở: </dt>
                <dd className="inline font-medium text-foreground">{company.address}</dd>
              </div>
              {company.website && (
                <div className="sm:col-span-2">
                  <dt className="inline text-muted-foreground">Trang web doanh nghiệp: </dt>
                  <dd className="inline">
                    <a
                      href={company.website}
                      target="_blank"
                      rel="noopener noreferrer"
                      className="inline-flex items-center gap-1 font-medium text-primary underline decoration-primary/40 underline-offset-2 hover:decoration-primary"
                    >
                      <span>{company.website}</span>
                      <ExternalLink className="size-3" />
                    </a>
                  </dd>
                </div>
              )}
            </dl>
            {otherCompanyJobs.length > 0 && (
              <div className="grid gap-1.5 pt-1">
                <div className="text-micro font-semibold tracking-wide text-muted-foreground uppercase">
                  Vị trí khác tại {company.shortName}
                </div>
                <div className="grid gap-1.5 sm:grid-cols-2">
                  {otherCompanyJobs.map((oj) => (
                    <Link
                      key={oj.id}
                      to={`${base}/${oj.id}`}
                      className="flex flex-col gap-0.5 rounded-lg border bg-card px-3 py-2 text-small text-foreground no-underline transition-colors hover:border-primary/40 hover:bg-secondary/40"
                    >
                      <span className="line-clamp-1 font-semibold text-foreground">{oj.title}</span>
                      <span className="text-micro text-muted-foreground">{oj.field} · {oj.allowance}</span>
                    </Link>
                  ))}
                </div>
              </div>
            )}
          </CardContent>
        </Card>
      </div>

      <div className="grid content-start gap-3">
        <Card>
          <CardHeader><CardTitle>Ứng tuyển vị trí</CardTitle></CardHeader>
          <CardContent className="grid gap-3">
            <div className="grid gap-1.5">
              <div className="flex items-center justify-between text-small">
                <span className="text-muted-foreground">Chỉ tiêu tuyển</span>
                <span className="font-semibold">{job.accepted}/{job.quota} đã nhận</span>
              </div>
              <Progress value={(job.accepted / job.quota) * 100} tone={job.accepted >= job.quota ? 'success' : 'primary'} />
            </div>
            <div className="flex items-center gap-1.5 text-small">
              <BriefcaseBusiness className="size-4 text-primary" />
              <span>Ngành: <strong>{job.field}</strong></span>
            </div>
            <div className="flex items-center gap-1.5 text-small">
              <Clock className="size-4 text-muted-foreground" />
              {canApply ? (
                left > 0 ? <span>Còn <strong>{left} ngày</strong> để ứng tuyển</span> : <span className="text-destructive">Đã hết hạn ứng tuyển</span>
              ) : (
                <span className="text-muted-foreground">Tin đã đóng tuyển</span>
              )}
            </div>

            {myApplication ? (
              <div className="grid gap-2 rounded-lg bg-accent px-3 py-2.5 text-small">
                <span className="flex items-center gap-1.5 font-semibold text-primary">
                  <CheckCircle2 className="size-4" /> Bạn đã ứng tuyển vị trí này
                </span>
                <span className="text-muted-foreground">Theo dõi trạng thái trong mục Đơn ứng tuyển.</span>
                <Button size="sm" variant="outline" asChild>
                  <Link to="/app/don-ung-tuyen">Xem đơn ứng tuyển</Link>
                </Button>
              </div>
            ) : session && session.role !== 'student' ? (
              <p className="text-small text-muted-foreground">Chỉ sinh viên có thể ứng tuyển.</p>
            ) : student && (!student.cvUrl || !student.cvShareConsent) ? (
              <Button variant="outline" asChild><Link to="/app/ho-so-ca-nhan">Cập nhật CV và đồng ý chia sẻ</Link></Button>
            ) : canApply ? (
              <Button onClick={() => (student ? (setCvUrl(student.cvUrl ?? ''), setOpenApply(true)) : navigate('/dang-nhap', { state: { from: inApp ? `/app/tin-thuc-tap/${job.id}` : `/tin-thuc-tap/${job.id}` } }))}>
                <Send /> {student ? 'Ứng tuyển ngay' : 'Đăng nhập để ứng tuyển'}
              </Button>
            ) : (
              <Button disabled>Tin đã đóng</Button>
            )}
            <p className="m-0 text-micro text-muted-foreground">
              Hồ sơ của bạn chỉ được chia sẻ với doanh nghiệp khi bạn bấm ứng tuyển.
            </p>
          </CardContent>
        </Card>

        <Card>
          <CardHeader><CardTitle>Liên hệ nhà tuyển dụng</CardTitle></CardHeader>
          <CardContent className="grid gap-2 text-small">
            <div className="flex items-start gap-2">
              <UserRound className="mt-0.5 size-4 flex-none text-primary" />
              <div>
                <div className="font-semibold text-foreground">{company.contactName || 'Bộ phận Tuyển dụng Nhân sự'}</div>
                <div className="text-micro text-muted-foreground">Phụ trách tuyển dụng · {company.shortName}</div>
              </div>
            </div>
            {company.contactEmail && (
              <div className="flex items-center gap-2">
                <Mail className="size-4 flex-none text-primary" />
                <a href={`mailto:${company.contactEmail}`} className="truncate font-medium text-primary no-underline hover:underline">
                  {company.contactEmail}
                </a>
              </div>
            )}
            {company.contactPhone && (
              <div className="flex items-center gap-2">
                <Phone className="size-4 flex-none text-primary" />
                <a href={`tel:${company.contactPhone}`} className="font-medium text-foreground no-underline hover:text-primary">
                  {company.contactPhone}
                </a>
              </div>
            )}
            <div className="flex items-start gap-2 border-t pt-2 text-muted-foreground">
              <MapPin className="mt-0.5 size-4 flex-none text-primary" />
              <span>{company.address}</span>
            </div>
          </CardContent>
        </Card>
      </div>

      <Dialog open={openApply} onOpenChange={setOpenApply}>
        <DialogContent className="sm:max-w-[36rem]">
          <DialogHeader>
            <DialogTitle>Ứng tuyển: {job.title}</DialogTitle>
            <DialogDescription>CV và thư giới thiệu sẽ được gửi tới {company.shortName}.</DialogDescription>
          </DialogHeader>
          <div className="grid gap-3 py-1">
            <Field label="Chọn CV" htmlFor="apply-cv" required hint={student?.cvUrl ? 'CV hiện tại trong hồ sơ của bạn.' : 'Bạn chưa tải CV. Hãy cập nhật hồ sơ trước.'}>
              <NativeSelect id="apply-cv" value={cvUrl} onChange={(e) => setCvUrl(e.target.value)}>
                <option value="">Chọn CV</option>
                {student?.cvUrl && <option value={student.cvUrl}>CV trong hồ sơ cá nhân</option>}
              </NativeSelect>
            </Field>
            <Field label="Thư giới thiệu" htmlFor="apply-cover" required hint={`${coverLetter.length}/1200 ký tự · tối thiểu 40 ký tự`}>
              <Textarea
                id="apply-cover"
                className="min-h-32 w-full rounded-md border border-input bg-background px-3 py-2 text-control text-foreground outline-none placeholder:text-subtle-foreground focus-visible:border-primary focus-visible:shadow-focus-field"
                maxLength={1200}
                value={coverLetter}
                onChange={(e) => { setCoverLetter(e.target.value); setError(''); }}
                placeholder="Giới thiệu ngắn về động lực, kỹ năng và thời gian bạn có thể tham gia..."
              />
            </Field>
            {error && <p role="alert" className="m-0 text-small text-destructive">{error}</p>}
            <p className="m-0 flex items-start gap-1.5 rounded-md bg-secondary px-3 py-2 text-small text-muted-foreground">
              <CheckCircle2 className="mt-0.5 size-3.5 flex-none text-success" />
              Mỗi sinh viên chỉ có tối đa 5 đơn đang xử lý. Sau khi xác nhận một đề nghị, các đơn khác sẽ tự động rút.
            </p>
          </div>
          <DialogFooter>
            <Button variant="outline" onClick={() => setOpenApply(false)}>Hủy</Button>
            <Button onClick={submitApply} disabled={submitting}><Send /> Gửi đơn ứng tuyển</Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </div>
  );

  if (inApp) {
    return (
      <AppPage
        title="Chi tiết tin thực tập"
        leading={
          <Button size="icon-sm" variant="ghost" aria-label="Quay lại" onClick={() => navigate('/app/tin-thuc-tap')}>
            <ArrowLeft />
          </Button>
        }
      >
        {content}
      </AppPage>
    );
  }

  return (
    <div className="mx-auto w-full max-w-6xl px-4 py-6">
      <div className="mb-3">
        <Button size="sm" variant="ghost" asChild>
          <Link to="/tin-thuc-tap"><ArrowLeft /> Tất cả tin thực tập</Link>
        </Button>
      </div>
      {content}
    </div>
  );
}

function Meta({ icon, label, value }: { icon: ReactNode; label: string; value: string }) {
  return (
    <div className="flex items-start gap-2 rounded-lg bg-secondary px-3 py-2">
      <span aria-hidden className="mt-0.5 text-muted-foreground [&_svg]:size-4">{icon}</span>
      <div className="min-w-0">
        <div className="text-micro font-semibold tracking-wide text-muted-foreground uppercase">{label}</div>
        <div className="mt-0.5 text-body font-medium text-foreground">{value}</div>
      </div>
    </div>
  );
}

function BackButton({ inApp }: { inApp: boolean }) {
  const navigate = useNavigate();
  return (
    <Button size="icon-sm" variant="ghost" aria-label="Quay lại" onClick={() => navigate(inApp ? '/app/tin-thuc-tap' : '/tin-thuc-tap')}>
      <ArrowLeft />
    </Button>
  );
}

export { CompanyLogo, deadlineTone, JobCard };
