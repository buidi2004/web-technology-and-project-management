import { useEffect, useMemo, useRef, useState, type FormEvent } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { HERO_IMAGES } from '@/assets/hero';
import {
  ArrowRight,
  Blocks,
  BriefcaseBusiness,
  Building2,
  CalendarClock,
  CheckCircle2,
  CircleHelp,
  FileCheck2,
  GraduationCap,
  Landmark,
  Lock,
  ScanLine,
  Search,
  ShieldCheck,
  Sparkles,
  Upload,
  Users,
} from 'lucide-react';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Checkbox } from '@/components/ui/checkbox';
import { Input } from '@/components/ui/input';
import { Textarea } from '@/components/ui/textarea';
import { NativeSelect } from '@/components/ui/native-select';
import { Result } from '@/components/ui/result';
import { Field, InfoRow, TypeBadge } from '@/components/shared';
import { PeriodStatusBadge, CertificateStatusBadge } from '@/components/StatusBadge';
import { HomeShowcaseSections } from '@/features/public/PortalShowcasePages';
import { CompanyLogo, JobCard } from '@/features/jobs/JobPages';
import { useStore } from '@/data/store';
import type { Company } from '@/data/types';
import { formatDate, daysLeft, typeLabels } from '@/lib/format';

const iconBox = 'grid size-10 flex-none place-items-center rounded-lg bg-accent text-primary [&_svg]:size-5';

export function HomePage() {
  const { state, session } = useStore();
  const [heroIndex, setHeroIndex] = useState(0);

  useEffect(() => {
    const timer = window.setInterval(() => {
      setHeroIndex((i) => (i + 1) % HERO_IMAGES.length);
    }, 6000);
    return () => window.clearInterval(timer);
  }, []);

  const openPeriods = state.periods.filter((p) => p.status === 'open');
  const openJobs = useMemo(
    () =>
      state.jobs
        .filter((j) => j.status === 'open')
        .sort((a, b) => a.deadline.localeCompare(b.deadline))
        .slice(0, 4),
    [state.jobs],
  );
  const verifiedCompaniesList = useMemo(
    () => state.companies.filter((c) => c.status === 'verified'),
    [state.companies],
  );
  const verifiedCompanies = verifiedCompaniesList.length;
  const activeInterns = state.internships.filter((i) => ['active', 'grading'].includes(i.status)).length;

  return (
    <>
      <section className="relative flex min-h-[500px] items-center overflow-hidden border-b border-dthu-gold/40 bg-dthu-navy-dark text-white sm:min-h-[560px] lg:min-h-[620px]">
        {HERO_IMAGES.map((src, idx) => (
          <img
            key={src}
            src={src}
            alt=""
            aria-hidden
            className={`pointer-events-none absolute inset-0 size-full object-cover object-center transition-opacity duration-1000 ${
              idx === heroIndex ? 'opacity-100' : 'opacity-0'
            }`}
          />
        ))}
        <div
          aria-hidden
          className="pointer-events-none absolute inset-0"
          style={{
            background:
              'linear-gradient(90deg, color-mix(in srgb, var(--dthu-navy-dark) 70%, transparent) 0%, color-mix(in srgb, var(--dthu-navy-dark) 40%, transparent) 52%, color-mix(in srgb, var(--dthu-navy) 15%, transparent) 100%), linear-gradient(180deg, color-mix(in srgb, var(--dthu-navy-dark) 58%, transparent) 0%, color-mix(in srgb, var(--dthu-navy-dark) 25%, transparent) 30%, color-mix(in srgb, var(--dthu-navy-dark) 60%, transparent) 100%)',
          }}
        />
        <div className="relative mx-auto w-full max-w-6xl px-4 pt-24 pb-16 lg:pt-28 lg:pb-24">
          <div className="max-w-2xl">
            <Badge className="mb-3 border-dthu-gold/50 bg-dthu-navy-dark/60 text-dthu-gold backdrop-blur-sm">
              <Sparkles className="size-3" /> Học kỳ 1 · 2026–2027 đang mở đăng ký
            </Badge>
            <h1 className="m-0 text-[clamp(1.85rem,3.6vw,2.85rem)] leading-[1.12] font-extrabold tracking-[-0.02em] text-white drop-shadow-sm">
              Kết nối sinh viên với <span className="text-dthu-gold">môi trường làm việc thực tế</span>
            </h1>
            <p className="mt-3 mb-0 max-w-xl text-body leading-relaxed text-white/90 drop-shadow-sm">
              Đăng ký thực tập, theo dõi nhật ký, nhận đánh giá và sở hữu chứng nhận số xác thực bằng blockchain —
              Trường Đại học Đồng Tháp.
            </p>
            <div className="mt-5 flex flex-wrap items-center gap-2.5">
              <Button size="lg" className="bg-dthu-blue text-white hover:bg-dthu-blue-hover" asChild>
                <Link to={session ? '/app/tin-thuc-tap' : '/tin-thuc-tap'}>
                  <Search /> Tìm nơi thực tập
                </Link>
              </Button>
              <Button
                size="lg"
                variant="outline"
                className="border-white/40 bg-dthu-navy-dark/45 text-white backdrop-blur-sm hover:bg-white/20 hover:text-white"
                asChild
              >
                <Link to="/xac-minh">
                  <ShieldCheck /> Xác minh chứng nhận
                </Link>
              </Button>
            </div>
            <div className="mt-6 flex items-center gap-1.5" role="group" aria-label="Ảnh nền Trường Đại học Đồng Tháp">
              {HERO_IMAGES.map((src, idx) => (
                <button
                  key={src}
                  type="button"
                  aria-label={`Xem ảnh ${idx + 1}`}
                  aria-pressed={idx === heroIndex}
                  onClick={() => setHeroIndex(idx)}
                  className={`h-1.5 cursor-pointer rounded-full border-0 transition-all ${
                    idx === heroIndex ? 'w-7 bg-dthu-gold' : 'w-2.5 bg-white/50 hover:bg-white/80'
                  }`}
                />
              ))}
            </div>
          </div>
        </div>
      </section>

      <section className="border-b bg-card">
        <div className="mx-auto w-full max-w-6xl px-4 py-6">
          <dl className="m-0 grid grid-cols-2 gap-3 sm:grid-cols-4">
            {[
              { label: 'Doanh nghiệp', value: verifiedCompanies, unit: 'đối tác' },
              { label: 'Vị trí đang tuyển', value: openJobs.length, unit: 'tin' },
              { label: 'Đang thực tập', value: activeInterns, unit: 'sinh viên' },
              { label: 'Đúng hạn', value: '96%', unit: 'hồ sơ' },
            ].map((item) => (
              <div key={item.label} className="rounded-lg border bg-secondary/40 px-3.5 py-2.5">
                <dt className="text-micro text-muted-foreground">{item.label}</dt>
                <dd className="m-0 mt-0.5 text-lead font-bold text-foreground">
                  {item.value} <span className="text-micro font-medium text-muted-foreground">{item.unit}</span>
                </dd>
              </div>
            ))}
          </dl>
        </div>
      </section>

      <section className="mx-auto w-full max-w-6xl px-4 pt-8 pb-2">
        <div className="mb-4 flex flex-wrap items-center justify-between gap-2">
          <div className="flex items-center gap-2.5">
            <div className={iconBox}><CalendarClock /></div>
            <div>
              <h2 className="m-0 text-title font-bold tracking-tight">Đợt thực tập đang mở</h2>
              <p className="m-0 text-small text-muted-foreground">Đăng ký trước khi hết hạn</p>
            </div>
          </div>
        </div>
        <div className="grid gap-3 md:grid-cols-2">
          {openPeriods.map((period) => {
            const left = daysLeft(period.registerEnd);
            return (
              <Card key={period.id} className="border-primary/15">
                <CardContent className="grid gap-2 pt-4">
                  <div className="flex flex-wrap items-start justify-between gap-2">
                    <div className="flex items-center gap-2">
                      <TypeBadge type={period.type} />
                      <PeriodStatusBadge status={period.status} />
                    </div>
                    <Badge variant={left <= 10 ? 'warning' : 'secondary'}>Còn {left} ngày</Badge>
                  </div>
                  <strong className="text-body font-semibold">{period.name}</strong>
                  <div className="grid gap-1 text-small text-muted-foreground">
                    <span>Đăng ký: {formatDate(period.registerStart)} – {formatDate(period.registerEnd)}</span>
                    <span>Thực tập: {formatDate(period.startDate)} – {formatDate(period.endDate)}</span>
                    <span>Điều kiện: ≥ {period.minCredits} tín chỉ{period.requireTtcs ? ' · đã hoàn thành TTCS' : ''}</span>
                  </div>
                  <Button size="sm" className="mt-1 w-fit" asChild>
                    <Link to={session ? '/app/dang-ky' : '/dang-nhap'}>
                      Đăng ký ngay <ArrowRight />
                    </Link>
                  </Button>
                </CardContent>
              </Card>
            );
          })}
        </div>
      </section>

      <section className="mx-auto w-full max-w-6xl px-4 py-10">
        <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
          {[
            { icon: <Search />, title: 'Tìm nơi thực tập', text: 'Lọc theo ngành, địa điểm, hình thức và ứng tuyển trực tuyến.' },
            { icon: <FileCheck2 />, title: 'Theo dõi tiến độ', text: 'Nhật ký tuần, đề cương, báo cáo và nhận xét tập trung một nơi.' },
            { icon: <GraduationCap />, title: 'Đánh giá minh bạch', text: 'Doanh nghiệp, giảng viên và hội đồng chấm theo rubric công khai.' },
            { icon: <Blocks />, title: 'Chứng nhận số', text: 'Chứng nhận có QR, ghi mã băm lên blockchain để xác minh.' },
          ].map((item) => (
            <Card key={item.title}>
              <CardContent className="grid gap-2 pt-4">
                <span className={iconBox}>{item.icon}</span>
                <h3 className="m-0 mt-1 text-emph font-semibold">{item.title}</h3>
                <p className="m-0 text-body leading-relaxed text-muted-foreground">{item.text}</p>
              </CardContent>
            </Card>
          ))}
        </div>
      </section>

      <HomeShowcaseSections />

      <section className="border-y bg-secondary/40">
        <div className="mx-auto w-full max-w-6xl px-4 py-10">
          <div className="mb-4 flex flex-wrap items-end justify-between gap-2">
            <div>
              <h2 className="m-0 text-title font-bold tracking-tight">Vị trí nổi bật</h2>
              <p className="m-0 mt-1 text-body text-muted-foreground">Tin mới nhất từ doanh nghiệp đã được xác thực.</p>
            </div>
            <Button variant="outline" asChild>
              <Link to="/tin-thuc-tap">Xem tất cả <ArrowRight /></Link>
            </Button>
          </div>
          <div className="grid gap-3 md:grid-cols-2">
            {openJobs.map((job) => (
              <JobCard key={job.id} job={job} inApp={false} />
            ))}
          </div>
        </div>
      </section>

      <section className="mx-auto w-full max-w-6xl px-4 py-10">
        <h2 className="m-0 text-title font-bold tracking-tight">Quy trình thực tập</h2>
        <p className="m-0 mt-1 text-body text-muted-foreground">Bảy giai đoạn được số hóa, từ mở đợt đến công bố kết quả.</p>
        <ol className="mt-5 grid list-none gap-3 p-0 sm:grid-cols-2 lg:grid-cols-4">
          {[
            ['01', 'Đăng ký', 'Chọn đợt, kiểm tra điều kiện tín chỉ và gửi hồ sơ.'],
            ['02', 'Tìm nơi thực tập', 'Ứng tuyển qua hệ thống, tự liên hệ hoặc đề nghị Khoa phân công.'],
            ['03', 'Thực tập & nhật ký', 'Nộp nhật ký hằng tuần, mentor và GVHD nhận xét.'],
            ['04', 'Kết quả & chứng nhận', 'Chấm điểm, công bố và cấp chứng nhận xác thực blockchain.'],
          ].map(([no, title, text]) => (
            <li key={no} className="relative rounded-xl border bg-card p-4">
              <span className="text-display leading-none font-extrabold text-primary/15">{no}</span>
              <h3 className="m-0 mt-1 text-emph font-semibold">{title}</h3>
              <p className="m-0 mt-1 text-body leading-relaxed text-muted-foreground">{text}</p>
            </li>
          ))}
        </ol>
      </section>

      <section className="mx-auto w-full max-w-6xl px-4 pb-12">
        <div className="grid gap-4 rounded-2xl border border-primary/15 bg-[linear-gradient(120deg,var(--accent),var(--card))] p-5 sm:p-7 lg:grid-cols-[1fr_auto] lg:items-center">
          <div className="flex items-start gap-4">
            <span className="grid size-12 flex-none place-items-center rounded-xl bg-primary text-primary-foreground [&_svg]:size-6">
              <ShieldCheck />
            </span>
            <div>
              <h2 className="m-0 text-title font-bold">Chứng nhận thực tập có thể xác minh công khai</h2>
              <p className="m-0 mt-1 max-w-2xl text-body leading-relaxed text-muted-foreground">
                Mỗi chứng nhận có mã định danh và mã băm được ghi lên blockchain. Nhà tuyển dụng quét QR hoặc tải file PDF
                để biết chứng nhận hợp lệ, đã thu hồi hay bị chỉnh sửa.
              </p>
            </div>
          </div>
          <div className="flex flex-wrap gap-2 lg:justify-end">
            <Button asChild><Link to="/xac-minh"><ScanLine /> Xác minh ngay</Link></Button>
            <Button variant="outline" asChild><Link to="/dang-ky-doanh-nghiep">Trở thành đối tác</Link></Button>
          </div>
        </div>
      </section>

      <section className="border-y bg-secondary/40">
        <div className="mx-auto w-full max-w-6xl px-4 py-10">
          <div className="mb-5 flex flex-wrap items-end justify-between gap-2">
            <div>
              <h2 className="m-0 text-title font-bold tracking-tight">Hệ sinh thái cho 4 vai trò</h2>
              <p className="m-0 mt-1 text-body text-muted-foreground">
                Mỗi vai trò có không gian làm việc và quy trình xử lý riêng, đồng bộ dữ liệu thời gian thực.
              </p>
            </div>
            <Button variant="outline" asChild>
              <Link to="/dang-nhap">Đăng nhập hệ thống <ArrowRight /></Link>
            </Button>
          </div>
          <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
            {[
              {
                icon: <GraduationCap />,
                title: 'Sinh viên',
                points: ['Đăng ký TTCS / TTTN trực tuyến', 'Ứng tuyển hoặc đề xuất nơi tự liên hệ', 'Nộp nhật ký tuần, báo cáo & nhận chứng nhận số'],
              },
              {
                icon: <Users />,
                title: 'Giảng viên hướng dẫn',
                points: ['Theo dõi tiến độ nộp nhật ký', 'Duyệt đề cương và góp ý từng tuần', 'Chấm điểm theo rubric công khai'],
              },
              {
                icon: <Building2 />,
                title: 'Doanh nghiệp đối tác',
                points: ['Đăng tin tuyển thực tập sinh miễn phí', 'Phỏng vấn, gửi đề nghị nhận thực tập', 'Xác nhận nhật ký và đánh giá cuối đợt'],
              },
              {
                icon: <ShieldCheck />,
                title: 'Giáo vụ Khoa',
                points: ['Mở đợt, kiểm tra điều kiện tín chỉ', 'Phân công GVHD và duyệt doanh nghiệp', 'Công bố điểm & cấp chứng nhận blockchain'],
              },
            ].map((role) => (
              <Card key={role.title}>
                <CardHeader className="pb-2">
                  <span className={iconBox}>{role.icon}</span>
                  <CardTitle className="mt-2">{role.title}</CardTitle>
                </CardHeader>
                <CardContent>
                  <ul className="m-0 grid list-disc gap-1.5 pl-4 text-small text-muted-foreground">
                    {role.points.map((pt) => (
                      <li key={pt}>{pt}</li>
                    ))}
                  </ul>
                </CardContent>
              </Card>
            ))}
          </div>
        </div>
      </section>

      <section className="mx-auto w-full max-w-6xl px-4 py-10">
        <div className="mb-5 flex flex-wrap items-end justify-between gap-2">
          <div>
            <h2 className="m-0 text-title font-bold tracking-tight">Doanh nghiệp đối tác tiêu biểu</h2>
            <p className="m-0 mt-1 text-body text-muted-foreground">
              Các đơn vị đã được Nhà trường xác thực pháp lý và tiếp nhận sinh viên thực tập.
            </p>
          </div>
          <Button variant="outline" asChild>
            <Link to="/dang-ky-doanh-nghiep">Đăng ký đối tác <ArrowRight /></Link>
          </Button>
        </div>
        <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
          {verifiedCompaniesList.slice(0, 9).map((company) => (
            <Card key={company.id}>
              <CardContent className="flex items-start gap-3 pt-4">
                <CompanyLogo name={company.name} text={company.logoText} logoUrl={company.logoUrl} />
                <div className="min-w-0 flex-1">
                  <div className="flex items-center justify-between gap-2">
                    <strong className="truncate text-body font-semibold text-foreground">{company.shortName}</strong>
                    <Badge variant="success" dot>Đã xác thực</Badge>
                  </div>
                  <p className="m-0 mt-0.5 truncate text-small text-muted-foreground">{company.field}</p>
                  <p className="m-0 mt-1 truncate text-micro text-muted-foreground">{company.address}</p>
                </div>
              </CardContent>
            </Card>
          ))}
        </div>
      </section>

      <section className="border-t bg-secondary/30">
        <div className="mx-auto w-full max-w-6xl px-4 py-10">
          <div className="mb-5 flex flex-wrap items-end justify-between gap-2">
            <div>
              <h2 className="m-0 text-title font-bold tracking-tight">Câu hỏi thường gặp</h2>
              <p className="m-0 mt-1 text-body text-muted-foreground">
                Giải đáp nhanh về điều kiện thực tập, nhật ký và xác minh chứng nhận.
              </p>
            </div>
            <Button variant="ghost" asChild>
              <Link to="/dieu-khoan">Xem quy định chi tiết <ArrowRight /></Link>
            </Button>
          </div>
          <div className="grid gap-3 md:grid-cols-2">
            {[
              {
                q: 'Điều kiện tín chỉ để đăng ký TTCS và TTTN là gì?',
                a: 'Thực tập công sở (TTCS) yêu cầu tối thiểu 70 tín chỉ. Thực tập tốt nghiệp (TTTN) yêu cầu tối thiểu 110 tín chỉ và đã hoàn thành TTCS.',
              },
              {
                q: 'Sinh viên có thể tự liên hệ nơi thực tập không?',
                a: 'Có. Khi đăng ký đợt thực tập, bạn có thể chọn ứng tuyển tin trên hệ thống, nhập thông tin doanh nghiệp tự liên hệ hoặc đề nghị Khoa phân công.',
              },
              {
                q: 'Nộp nhật ký tuần như thế nào để đủ điều kiện nộp báo cáo cuối?',
                a: 'Bạn cần nộp nhật ký đều đặn mỗi tuần và đạt tối thiểu 80% số tuần quy định mới được mở chức năng nộp báo cáo cuối đợt.',
              },
              {
                q: 'Nhà tuyển dụng xác minh chứng nhận thực tập bằng cách nào?',
                a: 'Quét mã QR trên chứng nhận hoặc nhập mã hồ sơ tại trang Xác minh chứng nhận; hệ thống đối chiếu trực tiếp với mã băm trên blockchain.',
              },
            ].map((faq) => (
              <Card key={faq.q}>
                <CardContent className="grid gap-1.5 pt-4">
                  <strong className="flex items-start gap-2 text-body font-semibold text-foreground">
                    <CircleHelp className="mt-0.5 size-4 flex-none text-primary" />
                    {faq.q}
                  </strong>
                  <p className="m-0 pl-6 text-small leading-relaxed text-muted-foreground">{faq.a}</p>
                </CardContent>
              </Card>
            ))}
          </div>
        </div>
      </section>
    </>
  );
}

export function VerifyPage() {
  const { state, verify, verifyRemote, verifyFileRemote } = useStore();
  const [params] = useSearchParams();
  const initial = params.get('code') ?? '';
  const [code, setCode] = useState(initial);
  const [simulateMismatch, setSimulateMismatch] = useState(false);
  const [file, setFile] = useState<File | null>(null);
  const [result, setResult] = useState<ReturnType<typeof verify> | null>(null);
  const [scanOpen, setScanOpen] = useState(false);
  const [scanError, setScanError] = useState('');
  const videoRef = useRef<HTMLVideoElement>(null);

  useEffect(() => {
    if (!scanOpen) return;
    let stream: MediaStream | null = null;
    let timer: number | undefined;
    let active = true;

    async function startCamera() {
      try {
        setScanError('');
        stream = await navigator.mediaDevices.getUserMedia({ video: { facingMode: 'environment' } });
        if (!active || !videoRef.current) return;
        videoRef.current.srcObject = stream;
        await videoRef.current.play();

        const Detector = (window as unknown as { BarcodeDetector?: new (opts: { formats: string[] }) => { detect: (el: HTMLVideoElement) => Promise<Array<{ rawValue?: string }>> } }).BarcodeDetector;
        if (!Detector) {
          setScanError('Trình duyệt chưa hỗ trợ quét QR trực tiếp (BarcodeDetector). Bạn có thể quét bằng camera điện thoại để mở link xác minh.');
          return;
        }
        const detector = new Detector({ formats: ['qr_code'] });
        timer = window.setInterval(async () => {
          if (!videoRef.current || !active) return;
          try {
            const codes = await detector.detect(videoRef.current);
            const raw = codes[0]?.rawValue;
            if (raw) {
              const match = raw.match(/code=([^&]+)/i);
              setCode(match ? decodeURIComponent(match[1]) : raw);
              setScanOpen(false);
            }
          } catch {
            // ignore frame decode error
          }
        }, 450);
      } catch {
        setScanError('Không thể truy cập camera. Vui lòng cấp quyền camera hoặc nhập mã chứng nhận thủ công.');
      }
    }

    void startCamera();
    return () => {
      active = false;
      if (timer) window.clearInterval(timer);
      stream?.getTracks().forEach((t) => t.stop());
    };
  }, [scanOpen]);

  const samples = useMemo(() => {
    const confirmed = state.certificates.find((c) => c.status === 'confirmed');
    const revoked = state.certificates.find((c) => c.status === 'revoked');
    return { confirmed, revoked };
  }, [state.certificates]);

  async function run(recordCode = code) {
    if (!recordCode.trim()) {
      setResult(null);
      return;
    }
    try {
      if (simulateMismatch) {
        const res = await verifyRemote(recordCode, '0'.repeat(64));
        setResult(res);
      } else if (file) {
        const res = await verifyFileRemote(recordCode, file);
        setResult(res);
      } else {
        window.alert('Vui lòng chọn đúng tệp chứng nhận để đối chiếu mã băm.');
      }
    } catch {
      setResult(null);
      window.alert('Không thể xác minh chứng nhận từ máy chủ. Vui lòng thử lại.');
    }
  }

  const titles = {
    valid: 'Chứng nhận hợp lệ',
    revoked: 'Chứng nhận đã bị thu hồi',
    mismatch: 'File không khớp bản gốc',
    notfound: 'Không tìm thấy chứng nhận',
  } as const;

  const status = result?.kind === 'valid' ? 'success' : result?.kind === 'notfound' ? 'warning' : 'error';

  return (
    <div className="mx-auto w-full max-w-4xl px-4 py-10">
      <div className="text-center">
        <span className="mx-auto grid size-14 place-items-center rounded-2xl bg-accent text-primary [&_svg]:size-7">
          <ShieldCheck />
        </span>
        <h1 className="m-0 mt-4 text-[clamp(1.6rem,3vw,2.25rem)] font-extrabold tracking-tight">Xác minh chứng nhận thực tập</h1>
        <p className="mx-auto mt-2 mb-0 max-w-2xl text-body leading-relaxed text-muted-foreground">
          Nhập mã chứng nhận trên file PDF hoặc quét mã QR. Hệ thống đối chiếu mã băm với bản ghi trên blockchain
          Polygon Amoy (testnet) do Trường Đại học Đồng Tháp phát hành.
        </p>
      </div>

      <Card className="mt-6">
        <CardContent className="grid gap-3 pt-5">
          <Field label="Mã chứng nhận" htmlFor="verify-code" hint="Ví dụ: TTCS-2025-SV001-7F3A">
            <div className="flex flex-col gap-2 sm:flex-row">
              <Input
                id="verify-code"
                value={code}
                onChange={(e) => { setCode(e.target.value); setResult(null); }}
                placeholder="Nhập mã chứng nhận hoặc dán nội dung từ QR"
                className="font-mono"
              />
              <Button variant="outline" type="button" onClick={() => setScanOpen(true)} className="sm:w-auto">
                <ScanLine /> Quét QR
              </Button>
              <Button onClick={() => run()} className="sm:w-auto">
                <Search /> Xác minh
              </Button>
            </div>
          </Field>
          <div className="grid gap-3 sm:grid-cols-[1fr_auto] sm:items-end">
            <Field label="Tệp chứng nhận" htmlFor="verify-file" hint="Bắt buộc để kiểm tra SHA-256 của file">
              <Input id="verify-file" type="file" accept="application/pdf,application/json" onChange={(e) => setFile(e.target.files?.[0] ?? null)} />
            </Field>
            <span className="text-small text-muted-foreground">{file ? file.name : 'Chưa chọn tệp'}</span>
          </div>
          <div className="flex flex-wrap items-center gap-3">
            <label className="flex cursor-pointer items-center gap-2 text-small text-muted-foreground">
              <input
                type="checkbox"
                className="size-4 accent-primary"
                checked={simulateMismatch}
                onChange={(e) => setSimulateMismatch(e.target.checked)}
              />
              Mô phỏng file đã bị chỉnh sửa (mã băm khác bản gốc)
            </label>
            <span className="text-small text-muted-foreground">·</span>
            <button
              type="button"
              className="cursor-pointer border-0 bg-transparent p-0 text-small font-medium text-primary hover:underline"
              onClick={() => { if (samples.confirmed) { setCode(samples.confirmed.recordId); setSimulateMismatch(false); setResult(verify(samples.confirmed.recordId)); } }}
            >
              Thử chứng nhận hợp lệ
            </button>
            <span className="text-small text-muted-foreground">·</span>
            <button
              type="button"
              className="cursor-pointer border-0 bg-transparent p-0 text-small font-medium text-primary hover:underline"
              onClick={() => { if (samples.revoked) { setCode(samples.revoked.recordId); setSimulateMismatch(false); setResult(verify(samples.revoked.recordId)); } }}
            >
              Thử chứng nhận đã thu hồi
            </button>
          </div>
        </CardContent>
      </Card>

      {result && (
        <Card className="mt-4 overflow-hidden">
          <Result
            status={status}
            title={titles[result.kind]}
            subTitle={
              result.kind === 'valid'
                ? 'Chữ ký số, mã băm và trạng thái trên chuỗi đều khớp với bản gốc.'
                : result.kind === 'revoked'
                  ? 'Bản ghi tồn tại nhưng đã bị Trường thu hồi. Chứng nhận này không còn giá trị.'
                  : result.kind === 'mismatch'
                    ? 'Bản ghi tồn tại nhưng nội dung file không khớp mã băm đã ghi. File có thể đã bị chỉnh sửa.'
                    : 'Không tìm thấy mã chứng nhận này trên chuỗi phát hành chính thức.'
            }
            extra={
              result.kind === 'valid' ? (
                <Badge variant="success" className="text-body"><CheckCircle2 className="size-4" /> Đã xác minh trên blockchain</Badge>
              ) : result.kind === 'revoked' ? (
                <Badge variant="destructive" className="text-body">Đã thu hồi · không sử dụng</Badge>
              ) : undefined
            }
          >
            {result.certificate && (
              <div className="grid gap-2 sm:grid-cols-2">
                <InfoRow label="Mã chứng nhận" value={<span className="font-mono text-small">{result.certificate.recordId}</span>} />
                <InfoRow label="Trạng thái" value={<CertificateStatusBadge status={result.certificate.status} />} />
                <InfoRow label="Sinh viên" value={result.studentName ?? '—'} />
                <InfoRow label="Loại thực tập" value={result.internshipType ? typeLabels[result.internshipType] : '—'} />
                <InfoRow label="Đơn vị tiếp nhận" value={result.companyName ?? '—'} />
                <InfoRow label="Ngày cấp" value={formatDate(result.certificate.issuedAt)} />
                <InfoRow label="Mã băm SHA-256" value={<span className="font-mono text-micro break-all">{result.certificate.dataHash}</span>} />
                <InfoRow label="Giao dịch" value={<span className="font-mono text-micro break-all">{result.certificate.txHash || 'Chưa ghi nhận'}</span>} />
                {result.certificate.reason && <InfoRow className="sm:col-span-2" label="Lý do thu hồi" value={result.certificate.reason} />}
              </div>
            )}
          </Result>
        </Card>
      )}

      {scanOpen && (
        <div role="dialog" aria-label="Quét mã QR chứng nhận" className="fixed inset-0 z-50 grid place-items-center bg-black/60 p-4">
          <div className="w-full max-w-md rounded-2xl border bg-card p-4 shadow-xl">
            <div className="mb-3 flex items-center justify-between">
              <strong className="text-body font-semibold">Quét mã QR bằng Camera</strong>
              <Button size="xs" variant="outline" onClick={() => setScanOpen(false)}>Đóng</Button>
            </div>
            <video ref={videoRef} className="aspect-video w-full rounded-lg bg-black object-cover" muted playsInline />
            {scanError && <p className="mt-2 mb-0 text-small text-warning">{scanError}</p>}
          </div>
        </div>
      )}

      <div className="mt-6 grid gap-3 sm:grid-cols-2">
        <Card>
          <CardHeader><CardTitle>Bốn kết quả có thể gặp</CardTitle></CardHeader>
          <CardContent>
            <dl className="m-0 grid gap-2 text-small">
              {[
                ['Hợp lệ', 'Có bản ghi, mã băm khớp, chưa thu hồi', 'text-success'],
                ['Đã thu hồi', 'Mã băm khớp nhưng đã bị thu hồi', 'text-destructive'],
                ['Không khớp', 'Có bản ghi nhưng file khác bản gốc', 'text-warning'],
                ['Không tìm thấy', 'Không có mã định danh trên chuỗi', 'text-muted-foreground'],
              ].map(([label, text, tone]) => (
                <div key={label} className="grid gap-0.5">
                  <dt className={`font-semibold ${tone}`}>{label}</dt>
                  <dd className="m-0 text-muted-foreground">{text}</dd>
                </div>
              ))}
            </dl>
          </CardContent>
        </Card>
        <Card>
          <CardHeader><CardTitle>Lưu ý khi xác minh</CardTitle></CardHeader>
          <CardContent className="grid gap-2 text-body text-muted-foreground">
            <p className="m-0 flex items-start gap-2"><Lock className="mt-0.5 size-4 flex-none text-primary" /> Chỉ dùng địa chỉ hợp đồng chính thức do Trường công bố.</p>
            <p className="m-0 flex items-start gap-2"><Upload className="mt-0.5 size-4 flex-none text-primary" /> File PDF gốc được băm ngay trên trình duyệt, không tải lên máy chủ.</p>
            <p className="m-0 flex items-start gap-2"><CircleHelp className="mt-0.5 size-4 flex-none text-primary" /> Cần hỗ trợ? Liên hệ Phòng Đào tạo hoặc Khoa quản lý thực tập.</p>
            <Button variant="outline" className="mt-1" asChild>
              <Link to="/dang-nhap">Tôi là sinh viên, xem chứng nhận của tôi <ArrowRight /></Link>
            </Button>
          </CardContent>
        </Card>
      </div>
    </div>
  );
}

const emptyCompany = {
  name: '',
  taxCode: '',
  address: '',
  field: 'Công nghệ thông tin',
  size: '',
  website: '',
  description: '',
  representative: '',
  contactName: '',
  contactEmail: '',
  contactPhone: '',
};

export function CompanyRegisterPage() {
  const { registerCompany } = useStore();
  const [values, setValues] = useState(emptyCompany);
  const [errors, setErrors] = useState<Record<string, string>>({});
  const [done, setDone] = useState(false);

  function set<K extends keyof typeof emptyCompany>(key: K, value: string) {
    setValues((v) => ({ ...v, [key]: value }));
    setErrors((e) => ({ ...e, [key]: '' }));
  }

  function submit(e: FormEvent) {
    e.preventDefault();
    const next: Record<string, string> = {};
    if (values.name.trim().length < 3) next.name = 'Vui lòng nhập tên doanh nghiệp';
    if (!/^\d{10}(\d{3})?$/.test(values.taxCode.trim())) next.taxCode = 'Mã số thuế gồm 10 hoặc 13 chữ số';
    if (values.address.trim().length < 5) next.address = 'Vui lòng nhập địa chỉ trụ sở';
    if (!values.representative.trim()) next.representative = 'Nhập người đại diện pháp luật';
    if (!values.contactName.trim()) next.contactName = 'Nhập người liên hệ';
    if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(values.contactEmail)) next.contactEmail = 'Email không hợp lệ';
    if (!/^\+?[0-9 .]{9,13}$/.test(values.contactPhone)) next.contactPhone = 'Số điện thoại không hợp lệ';
    setErrors(next);
    if (Object.keys(next).length > 0) return;

    const company: Omit<Company, 'id' | 'status' | 'logoText' | 'shortName'> = {
      ...values,
      size: values.size || 'Chưa cung cấp',
      website: values.website || '',
      description: values.description || 'Doanh nghiệp chưa cập nhật mô tả.',
    };
    registerCompany(company);
    setDone(true);
  }

  if (done) {
    return (
      <div className="mx-auto w-full max-w-2xl px-4 py-14">
        <Card>
          <Result
            status="success"
            title="Đã gửi hồ sơ đăng ký doanh nghiệp"
            subTitle="Giáo vụ Khoa sẽ kiểm tra mã số thuế và giấy tờ trước khi kích hoạt tài khoản. Thông thường trong 1–2 ngày làm việc."
            extra={
              <>
                <Button asChild><Link to="/dang-nhap">Đăng nhập khi được duyệt</Link></Button>
                <Button variant="outline" onClick={() => { setValues(emptyCompany); setDone(false); }}>Đăng ký doanh nghiệp khác</Button>
              </>
            }
          >
            <div className="grid gap-2 text-small sm:grid-cols-2">
              <div><span className="text-muted-foreground">Doanh nghiệp: </span><strong>{values.name}</strong></div>
              <div><span className="text-muted-foreground">Mã số thuế: </span><strong>{values.taxCode}</strong></div>
              <div><span className="text-muted-foreground">Người liên hệ: </span><strong>{values.contactName}</strong></div>
              <div><span className="text-muted-foreground">Email: </span><strong>{values.contactEmail}</strong></div>
            </div>
          </Result>
        </Card>
      </div>
    );
  }

  return (
    <div className="mx-auto grid w-full max-w-6xl gap-6 px-4 py-10 lg:grid-cols-[0.8fr_1.2fr]">
      <aside className="grid content-start gap-4">
        <Badge variant="info"><Building2 className="size-3" /> Dành cho doanh nghiệp</Badge>
        <h1 className="m-0 text-[clamp(1.6rem,3vw,2.2rem)] leading-tight font-extrabold tracking-tight">
          Tuyển thực tập sinh chất lượng từ Đại học Đồng Tháp
        </h1>
        <p className="m-0 text-body leading-relaxed text-muted-foreground">
          Đăng tin miễn phí, tiếp cận sinh viên đã được xác thực thông tin và quản lý toàn bộ quá trình thực tập trên một nền tảng.
        </p>
        <ul className="m-0 grid list-none gap-2.5 p-0">
          {[
            [<Users key="u" />, 'Hồ sơ ứng viên đã xác thực', 'Xem CV, kỹ năng, ngành học và điểm tích lũy.'],
            [<BriefcaseBusiness key="b" />, 'Quản lý tin và chỉ tiêu', 'Tin tự đóng khi đủ chỉ tiêu, nhắc hạn tự động.'],
            [<FileCheck2 key="f" />, 'Đánh giá trên hệ thống', 'Mentor chấm phiếu, xác nhận nhật ký của thực tập sinh.'],
            [<ShieldCheck key="s" />, 'Chứng nhận xác thực', 'Kiểm tra chứng nhận ứng viên bằng blockchain.'],
          ].map(([icon, title, text]) => (
            <li key={String(title)} className="flex items-start gap-3">
              <span className="mt-0.5 grid size-8 flex-none place-items-center rounded-lg bg-accent text-primary [&_svg]:size-4">{icon}</span>
              <div>
                <strong className="block text-body font-semibold">{title}</strong>
                <span className="text-small text-muted-foreground">{text}</span>
              </div>
            </li>
          ))}
        </ul>
        <div className="rounded-lg border bg-secondary px-3.5 py-3 text-small text-muted-foreground">
          Đã có tài khoản? <Link to="/dang-nhap" className="font-semibold text-primary no-underline hover:underline">Đăng nhập tại đây</Link>.
        </div>
      </aside>

      <Card>
        <CardHeader>
          <CardTitle>Đăng ký tài khoản doanh nghiệp</CardTitle>
          <p className="m-0 text-small text-muted-foreground">Thông tin dùng để xác thực pháp lý và hiển thị trên tin tuyển dụng.</p>
        </CardHeader>
        <CardContent>
          <form className="grid gap-3" onSubmit={submit} noValidate>
            <div className="grid gap-3 sm:grid-cols-2">
              <Field label="Tên doanh nghiệp" htmlFor="reg-name" required error={errors.name} className="sm:col-span-2">
                <Input id="reg-name" value={values.name} onChange={(e) => set('name', e.target.value)} placeholder="Công ty TNHH..." />
              </Field>
              <Field label="Mã số thuế" htmlFor="reg-tax" required error={errors.taxCode} hint="10 hoặc 13 chữ số">
                <Input id="reg-tax" value={values.taxCode} onChange={(e) => set('taxCode', e.target.value)} inputMode="numeric" placeholder="0312345678" />
              </Field>
              <Field label="Lĩnh vực" htmlFor="reg-field" required>
                <NativeSelect id="reg-field" value={values.field} onChange={(e) => set('field', e.target.value)}>
                  {['Công nghệ thông tin', 'Dữ liệu & AI', 'Marketing & Truyền thông', 'Thiết kế & Sáng tạo', 'Tài chính – Ngân hàng', 'Thương mại & Phân phối', 'Khác'].map((f) => (
                    <option key={f} value={f}>{f}</option>
                  ))}
                </NativeSelect>
              </Field>
              <Field label="Địa chỉ trụ sở" htmlFor="reg-address" required error={errors.address} className="sm:col-span-2">
                <Input id="reg-address" value={values.address} onChange={(e) => set('address', e.target.value)} placeholder="Số nhà, đường, quận/huyện, tỉnh/thành" />
              </Field>
              <Field label="Quy mô" htmlFor="reg-size">
                <Input id="reg-size" value={values.size} onChange={(e) => set('size', e.target.value)} placeholder="Ví dụ: 50–100 nhân sự" />
              </Field>
              <Field label="Website" htmlFor="reg-website">
                <Input id="reg-website" value={values.website} onChange={(e) => set('website', e.target.value)} placeholder="https://..." />
              </Field>
              <Field label="Người đại diện pháp luật" htmlFor="reg-rep" required error={errors.representative}>
                <Input id="reg-rep" value={values.representative} onChange={(e) => set('representative', e.target.value)} />
              </Field>
              <Field label="Người liên hệ tuyển dụng" htmlFor="reg-contact" required error={errors.contactName}>
                <Input id="reg-contact" value={values.contactName} onChange={(e) => set('contactName', e.target.value)} />
              </Field>
              <Field label="Email liên hệ" htmlFor="reg-email" required error={errors.contactEmail}>
                <Input id="reg-email" type="email" value={values.contactEmail} onChange={(e) => set('contactEmail', e.target.value)} />
              </Field>
              <Field label="Số điện thoại" htmlFor="reg-phone" required error={errors.contactPhone}>
                <Input id="reg-phone" value={values.contactPhone} onChange={(e) => set('contactPhone', e.target.value)} />
              </Field>
              <Field label="Giới thiệu doanh nghiệp" htmlFor="reg-desc" className="sm:col-span-2">
                <Textarea
                  id="reg-desc"
                  className="min-h-24 w-full rounded-md border border-input bg-background px-3 py-2 text-control outline-none focus-visible:border-primary focus-visible:shadow-focus-field"
                  value={values.description}
                  onChange={(e) => set('description', e.target.value)}
                  placeholder="Mô tả ngắn về hoạt động, văn hóa và môi trường thực tập..."
                />
              </Field>
              <Field label="Giấy tờ chứng minh doanh nghiệp" htmlFor="reg-file" hint="PDF/JPG/PNG, tối đa 5 MB (mô phỏng)." className="sm:col-span-2">
                <label htmlFor="reg-file" className="flex cursor-pointer items-center justify-between gap-3 rounded-md border border-dashed bg-secondary/50 px-3 py-3 text-body text-muted-foreground hover:border-primary">
                  <span className="flex items-center gap-2"><Upload className="size-4" /> Chọn giấy phép kinh doanh hoặc giấy giới thiệu</span>
                  <span className="text-small">Tải lên</span>
                  <input id="reg-file" type="file" className="sr-only" accept=".pdf,.jpg,.jpeg,.png" />
                </label>
              </Field>
            </div>
            <label className="flex items-start gap-2 text-small text-muted-foreground">
              <Checkbox required className="mt-0.5" />
              Tôi cam kết thông tin chính xác và đồng ý để Trường xác minh với cơ quan thuế, đăng ký kinh doanh.
            </label>
            <div className="flex justify-end gap-2">
              <Button type="button" variant="outline" asChild><Link to="/">Quay lại</Link></Button>
              <Button type="submit"><Landmark /> Gửi hồ sơ đăng ký</Button>
            </div>
          </form>
        </CardContent>
      </Card>
    </div>
  );
}

