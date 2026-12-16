import { useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import {
  ArrowRight,
  Award,
  Blocks,
  Bot,
  BriefcaseBusiness,
  Building2,
  CalendarClock,
  CheckCircle2,
  ChevronDown,
  CircleHelp,
  ClipboardCheck,
  Database,
  FileCheck2,
  GraduationCap,
  MapPin,
  QrCode,
  ScanLine,
  Search,
  ShieldCheck,
  Sparkles,
  Users,
} from 'lucide-react';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Card, CardContent } from '@/components/ui/card';
import { Progress } from '@/components/ui/progress';
import { TypeBadge } from '@/components/shared';
import { PeriodStatusBadge } from '@/components/StatusBadge';
import { HomeShowcaseSections } from '@/features/public/PortalShowcasePages';
import { CompanyLogo, JobCard } from '@/features/jobs/JobPages';
import { useStore } from '@/data/store';
import type { WorkMode } from '@/data/types';
import { daysLeft, formatDate } from '@/lib/format';

type RoleTabId = 'student' | 'lecturer' | 'employer' | 'admin';

const roleTabs: {
  id: RoleTabId;
  label: string;
  badge: string;
  headline: string;
  summary: string;
  ctaLabel: string;
  ctaTo: string;
  icon: typeof GraduationCap;
  highlights: { title: string; desc: string }[];
}[] = [
  {
    id: 'student',
    label: 'Sinh viên',
    badge: 'Hành trình thực tập khép kín',
    headline: 'Chủ động tìm nơi thực tập và sở hữu chứng nhận số bền vững',
    summary:
      'Kiểm tra tự động điều kiện tín chỉ TTCS/TTTN, ứng tuyển doanh nghiệp xác thực, nộp nhật ký hằng tuần và nhận chứng nhận có QR xác thực Blockchain.',
    ctaLabel: 'Vào cổng Sinh viên',
    ctaTo: '/dang-nhap',
    icon: GraduationCap,
    highlights: [
      { title: 'Đăng ký thông minh', desc: 'Tự kiểm tra điều kiện ≥ 70 tín chỉ (TTCS) và ≥ 110 tín chỉ (TTTN).' },
      { title: '3 hình thức linh hoạt', desc: 'Ứng tuyển tin mở, đề xuất doanh nghiệp tự liên hệ hoặc Khoa phân công.' },
      { title: 'Nhật ký & báo cáo chuẩn', desc: 'Theo dõi tỷ lệ chuyên cần ≥ 80% tuần và nhận góp ý trực tiếp từ GVHD.' },
      { title: 'Chứng nhận QR Blockchain', desc: 'Tải file chứng nhận gốc và chia sẻ link xác minh công khai cho NTD.' },
    ],
  },
  {
    id: 'lecturer',
    label: 'Giảng viên',
    badge: 'Giám sát & chấm điểm minh bạch',
    headline: 'Theo sát tiến độ từng tuần, cảnh báo sớm sinh viên chậm tiến độ',
    summary:
      'Tập trung danh sách sinh viên hướng dẫn và phản biện trên một màn hình, tự động cảnh báo thiếu ≥ 2 tuần nhật ký (BR-24) và chấm theo rubric chuẩn.',
    ctaLabel: 'Đăng nhập Giảng viên',
    ctaTo: '/dang-nhap',
    icon: Users,
    highlights: [
      { title: 'Cảnh báo sớm BR-24', desc: 'Nhận diện ngay sinh viên nộp trễ hoặc thiếu từ 2 nhật ký tuần liên tiếp.' },
      { title: 'Duyệt đề cương nhanh', desc: 'Phản hồi trực tuyến, yêu cầu chỉnh sửa và lưu lịch sử phiên bản báo cáo.' },
      { title: 'Rubric chuẩn hóa', desc: 'Chấm hướng dẫn & phản biện minh bạch, tự tính tổng kết theo trọng số.' },
      { title: 'Trợ lý AI hỗ trợ tra cứu', desc: 'Hỏi nhanh danh sách SV đang chậm, hạn chấm và số báo cáo chờ duyệt.' },
    ],
  },
  {
    id: 'employer',
    label: 'Doanh nghiệp',
    badge: 'Tuyển dụng & Mentor trực tuyến',
    headline: 'Tiếp cận sinh viên đúng chuyên ngành, quản lý Offer & Mentor gọn nhẹ',
    summary:
      'Đăng tin miễn phí sau khi xác thực MST, theo dõi chỉ tiêu tuyển, gửi Offer có hạn 72 giờ, mời Mentor xác nhận nhật ký và chấm điểm cuối kỳ.',
    ctaLabel: 'Đăng ký đối tác ngay',
    ctaTo: '/dang-ky-doanh-nghiep',
    icon: Building2,
    highlights: [
      { title: 'Đăng tin tuyển miễn phí', desc: 'Phân loại theo ngành, hình thức làm việc, phụ cấp và chỉ tiêu tiếp nhận.' },
      { title: 'Quy trình Offer 72 giờ', desc: 'Gửi đề nghị nhận thực tập trực tuyến, tự giải phóng suất nếu quá hạn.' },
      { title: 'Phân công Mentor nội bộ', desc: 'Mời kỹ sư/chuyên gia xác nhận nhật ký tuần và chấm năng lực thực tế.' },
      { title: 'Xác minh chứng nhận tức thì', desc: 'Quét QR kiểm tra tính xác thực hồ sơ sinh viên trực tiếp trên Blockchain.' },
    ],
  },
  {
    id: 'admin',
    label: 'Giáo vụ Khoa',
    badge: 'Điều phối toàn học kỳ',
    headline: 'Số hóa trọn vẹn từ mở đợt, phân công đến phát hành chứng nhận chuỗi khối',
    summary:
      'Quản trị toàn bộ đợt thực tập, xác thực doanh nghiệp, phân công GVHD, chốt/khóa điểm (BR-17), cấp hàng loạt chứng nhận Blockchain và quản trị kho tri thức AI.',
    ctaLabel: 'Đăng nhập Giáo vụ',
    ctaTo: '/dang-nhap',
    icon: ShieldCheck,
    highlights: [
      { title: 'Mở đợt & duyệt tập trung', desc: 'Duyệt hồ sơ thực tập, doanh nghiệp, tin tuyển dụng và yêu cầu đổi nơi.' },
      { title: 'Chốt & khóa điểm an toàn', desc: 'Quy tắc BR-19 chặn sửa điểm khi chứng nhận còn hiệu lực, giữ toàn vẹn.' },
      { title: 'Cấp chứng nhận hàng loạt', desc: 'Ghi hash bất đồng bộ qua Polygon Amoy, quản lý ví ISSUER_ROLE & thu hồi.' },
      { title: 'Quản trị kho tri thức RAG', desc: 'Tải lên PDF/DOCX/MD, phân quyền 5 vai trò và đồng bộ Vector DB Qdrant.' },
    ],
  },
];

const workModeFilters: { id: 'all' | WorkMode; label: string }[] = [
  { id: 'all', label: 'Tất cả' },
  { id: 'onsite', label: 'Tại văn phòng' },
  { id: 'hybrid', label: 'Hybrid' },
  { id: 'online', label: 'Trực tuyến' },
];

const faqItems = [
  {
    q: 'Điều kiện tín chỉ để đăng ký TTCS và TTTN là gì?',
    a: 'Thực tập công sở (TTCS) yêu cầu sinh viên tích lũy tối thiểu 70 tín chỉ. Thực tập tốt nghiệp (TTTN) yêu cầu tối thiểu 110 tín chỉ và đã hoàn thành đạt học phần TTCS trước khi đăng ký đợt.',
  },
  {
    q: 'Sinh viên có thể tự liên hệ nơi thực tập không?',
    a: 'Có. Khi đăng ký đợt thực tập, sinh viên có thể chọn ứng tuyển tin đang mở trên hệ thống, nhập thông tin doanh nghiệp tự liên hệ kèm giấy tiếp nhận, hoặc gửi đề nghị để Khoa phân công đơn vị phù hợp.',
  },
  {
    q: 'Nộp nhật ký tuần như thế nào để đủ điều kiện nộp báo cáo cuối?',
    a: 'Sinh viên cần cập nhật nhật ký đều đặn từng tuần theo mốc quy định và đạt tỷ lệ tối thiểu 80% số tuần thực tập (có xác nhận của Mentor/GVHD) mới được mở chức năng nộp báo cáo cuối đợt.',
  },
  {
    q: 'Nhà tuyển dụng xác minh chứng nhận thực tập bằng cách nào?',
    a: 'Quét mã QR in trên chứng nhận hoặc tải tệp chứng nhận gốc tại trang Xác minh chứng nhận (/xac-minh). Hệ thống băm SHA-256 và đối chiếu trực tiếp với bản ghi trên blockchain Polygon Amoy để trả về trạng thái Hợp lệ, Đã thu hồi hoặc Không khớp.',
  },
  {
    q: 'Thời hạn sinh viên phản hồi Offer từ doanh nghiệp là bao lâu?',
    a: 'Khi doanh nghiệp gửi đề nghị nhận thực tập (Offer), sinh viên có tối đa 72 giờ để xác nhận hoặc từ chối trên hệ thống. Nếu quá hạn, Offer tự hết hiệu lực và suất tuyển dụng được mở lại cho ứng viên khác.',
  },
];

function periodProgress(startIso: string, endIso: string): number {
  const start = new Date(startIso).getTime();
  const end = new Date(endIso).getTime();
  const now = Date.now();
  if (!Number.isFinite(start) || !Number.isFinite(end) || end <= start) return 50;
  return Math.max(8, Math.min(100, Math.round(((now - start) / (end - start)) * 100)));
}

function openRagChatbot() {
  const trigger = document.querySelector<HTMLButtonElement>('button[aria-label="Mở trợ lý ảo RAG"]');
  trigger?.click();
}

export function HomeMiddleSections() {
  const { state, session } = useStore();
  const [activeRole, setActiveRole] = useState<RoleTabId>('student');
  const [jobMode, setJobMode] = useState<'all' | WorkMode>('all');
  const [openFaq, setOpenFaq] = useState<number>(0);

  const openPeriods = useMemo(() => state.periods.filter((p) => p.status === 'open'), [state.periods]);
  const allOpenJobs = useMemo(
    () => state.jobs.filter((j) => j.status === 'open').sort((a, b) => a.deadline.localeCompare(b.deadline)),
    [state.jobs],
  );
  const filteredJobs = useMemo(() => {
    const list = jobMode === 'all' ? allOpenJobs : allOpenJobs.filter((j) => j.mode === jobMode);
    return list.slice(0, 6);
  }, [allOpenJobs, jobMode]);

  const verifiedCompaniesList = useMemo(
    () => state.companies.filter((c) => c.status === 'verified'),
    [state.companies],
  );
  const activeInterns = useMemo(
    () => state.internships.filter((i) => ['active', 'grading'].includes(i.status)).length,
    [state.internships],
  );

  const currentRole = roleTabs.find((r) => r.id === activeRole) ?? roleTabs[0];
  const CurrentRoleIcon = currentRole.icon;

  return (
    <div className="mx-auto w-full max-w-[1180px] 2xl:max-w-[1260px] overflow-x-clip border-x border-[#b7d3ea]/80 bg-background shadow-[0_0_32px_rgba(0,70,134,0.10)] dark:border-border">
      {/* 1. Dải chỉ số học vụ đồng bộ nhận diện Đại học Đồng Tháp + Điều hướng nhanh */}
      <section className="border-b bg-card">
        <div className="mx-auto w-full max-w-6xl px-4 py-6">
          <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
            {[
              { label: 'Doanh nghiệp xác thực', value: state.portalStats?.verifiedCompanies ?? verifiedCompaniesList.length, unit: 'đối tác', icon: Building2 },
              { label: 'Vị trí đang tuyển', value: state.portalStats?.openJobs ?? allOpenJobs.length, unit: 'tin mở', icon: BriefcaseBusiness },
              { label: 'Đang thực tập', value: state.portalStats?.activeInternships ?? activeInterns, unit: 'sinh viên', icon: GraduationCap },
              { label: 'Hồ sơ đúng tiến độ', value: `${state.portalStats?.onTrackRatePercent ?? 100}%`, unit: 'toàn khóa', icon: Award },
            ].map((item) => {
              const Icon = item.icon;
              return (
                <div
                  key={item.label}
                  className="group flex items-center gap-3.5 rounded-xl border bg-background px-4 py-3.5 transition-all hover:border-primary/35 hover:shadow-xs"
                >
                  <span className="grid size-10 flex-none place-items-center rounded-lg bg-accent text-primary transition-colors group-hover:bg-primary group-hover:text-primary-foreground">
                    <Icon className="size-5" />
                  </span>
                  <div className="min-w-0">
                    <div className="truncate text-micro font-medium text-muted-foreground">{item.label}</div>
                    <div className="mt-0.5 flex items-baseline gap-1.5">
                      <span className="text-heading leading-none font-bold tabular-nums text-foreground">
                        {item.value}
                      </span>
                      <span className="text-micro font-medium text-muted-foreground">{item.unit}</span>
                    </div>
                  </div>
                </div>
              );
            })}
          </div>

          <div className="mt-4 flex flex-wrap items-center justify-center gap-2 border-t border-border/60 pt-3.5 text-micro">
            <span className="font-semibold text-muted-foreground">Mục chính:</span>
            {[
              ['#dot-mo', 'Đợt đang mở'],
              ['#cong-nghe', 'Chứng nhận số & Trợ lý AI'],
              ['#vai-tro', 'Hệ sinh thái 4 vai trò'],
              ['#vi-tri', 'Vị trí thực tập'],
              ['#quy-trinh', 'Quy trình 4 giai đoạn'],
              ['#faq', 'Câu hỏi thường gặp'],
            ].map(([href, label]) => (
              <a
                key={href}
                href={href}
                className="rounded-full border bg-secondary/50 px-3 py-1 font-medium text-muted-foreground no-underline transition-colors hover:border-primary/35 hover:bg-accent hover:text-primary"
              >
                {label}
              </a>
            ))}
          </div>
        </div>
      </section>

      {/* 2. Bố cục So le (5/7): Đợt thực tập đang mở bên trái + Bento 4 trụ cột học thuật bên phải */}
      <section id="dot-mo" className="py-14 lg:py-16">
        <div className="mx-auto grid w-full max-w-6xl items-start gap-8 px-4 lg:grid-cols-12">
          {/* Cột trái (5 cột): Đợt thực tập đang mở */}
          <div className="grid min-w-0 gap-4 lg:col-span-5">
            <div>
              <span className="inline-flex items-center gap-1.5 text-micro font-semibold tracking-wider text-primary uppercase">
                <CalendarClock className="size-3.5" /> Lịch mở đăng ký học kỳ
              </span>
              <h2 className="m-0 mt-1 text-heading leading-tight font-bold tracking-tight text-foreground">
                Đợt thực tập đang mở
              </h2>
              <p className="m-0 mt-1.5 text-body leading-relaxed text-muted-foreground">
                Kiểm tra mốc thời gian và điều kiện tín chỉ để nộp hồ sơ trước hạn đóng cổng.
              </p>
            </div>

            <div className="grid gap-3.5">
              {openPeriods.length === 0 ? (
                <Card className="border-dashed">
                  <CardContent className="py-6 text-center text-body text-muted-foreground">
                    Hiện chưa có đợt thực tập nào mở đăng ký. Vui lòng theo dõi thông báo từ Khoa.
                  </CardContent>
                </Card>
              ) : (
                openPeriods.map((period) => {
                  const left = daysLeft(period.registerEnd);
                  const pct = periodProgress(period.registerStart, period.registerEnd);
                  return (
                    <Card
                      key={period.id}
                      className="overflow-hidden border-border bg-card transition-all hover:border-primary/40 hover:shadow-sm"
                    >
                      <div className="h-1 w-full bg-dthu-navy" />
                      <CardContent className="grid gap-3 pt-4">
                        <div className="flex flex-wrap items-center justify-between gap-2">
                          <div className="flex items-center gap-1.5">
                            <TypeBadge type={period.type} />
                            <PeriodStatusBadge status={period.status} />
                          </div>
                          <Badge variant={left <= 10 ? 'warning' : 'secondary'} dot>
                            Còn {Math.max(0, left)} ngày
                          </Badge>
                        </div>

                        <strong className="text-emph leading-snug font-bold text-foreground">{period.name}</strong>

                        <div className="grid gap-1.5 rounded-lg border border-border/70 bg-secondary/45 p-3 text-small text-muted-foreground">
                          <div className="flex items-center justify-between gap-2">
                            <span>Thời gian đăng ký</span>
                            <span className="font-semibold text-foreground">
                              {formatDate(period.registerStart)} – {formatDate(period.registerEnd)}
                            </span>
                          </div>
                          <div className="flex items-center justify-between gap-2">
                            <span>Thời gian thực tập</span>
                            <span className="font-semibold text-foreground">
                              {formatDate(period.startDate)} – {formatDate(period.endDate)}
                            </span>
                          </div>
                          <div className="flex items-center justify-between gap-2">
                            <span>Điều kiện tối thiểu</span>
                            <span className="font-semibold text-primary">
                              ≥ {period.minCredits} tín chỉ{period.requireTtcs ? ' · Đạt TTCS' : ''}
                            </span>
                          </div>
                          <div className="mt-1">
                            <Progress value={pct} className="h-1.5" />
                          </div>
                        </div>

                        <div className="flex items-center justify-between gap-2 pt-0.5">
                          <span className="text-micro text-muted-foreground">Kiểm tra tín chỉ tự động</span>
                          <Button size="sm" asChild>
                            <Link to={session ? '/app/dang-ky' : '/dang-nhap'}>
                              Đăng ký ngay <ArrowRight />
                            </Link>
                          </Button>
                        </div>
                      </CardContent>
                    </Card>
                  );
                })
              )}
            </div>
          </div>

          {/* Cột phải (7 cột): Bento Grid 2×2 So le — Đồng bộ tông Navy/Xanh học thuật */}
          <div className="grid min-w-0 gap-4 lg:col-span-7">
            <div className="lg:pt-1">
              <span className="text-micro font-semibold tracking-wider text-primary uppercase">
                Nền tảng Thực tập số · Đại học Đồng Tháp
              </span>
              <h2 className="m-0 mt-1 text-heading leading-tight font-bold tracking-tight text-foreground">
                Chuẩn hóa toàn bộ quy trình thực tập trên một hệ thống thống nhất
              </h2>
            </div>

            <div className="grid gap-3.5 sm:grid-cols-2">
              {[
                {
                  no: '01',
                  icon: Search,
                  title: 'Tìm nơi thực tập chuẩn xác',
                  text: 'Lọc tin tuyển dụng theo chuyên ngành, phụ cấp, hình thức làm việc và ứng tuyển trực tuyến với doanh nghiệp đã xác thực MST.',
                },
                {
                  no: '02',
                  icon: FileCheck2,
                  title: 'Nhật ký & tiến độ theo tuần',
                  text: 'Nộp nhật ký tuần, đề cương và báo cáo tập trung; Mentor doanh nghiệp và GVHD góp ý trực tiếp, cảnh báo sớm khi trễ hạn.',
                },
                {
                  no: '03',
                  icon: ClipboardCheck,
                  title: 'Đánh giá minh bạch theo Rubric',
                  text: 'Điểm Doanh nghiệp, Giảng viên hướng dẫn và Phản biện chấm theo rubric công khai, tự động chốt và khóa điểm an toàn.',
                },
                {
                  no: '04',
                  icon: Blocks,
                  title: 'Chứng nhận Blockchain & Trợ lý AI',
                  text: 'Cấp chứng nhận có mã QR xác thực trên Polygon Amoy kết hợp Trợ lý ảo RAG tra cứu quy chế và hồ sơ tức thì 24/7.',
                },
              ].map((item, idx) => {
                const Icon = item.icon;
                return (
                  <Card
                    key={item.no}
                    className={`group relative overflow-hidden border bg-card transition-all hover:-translate-y-0.5 hover:border-primary/40 hover:shadow-sm ${
                      idx % 2 === 1 ? 'sm:translate-y-3' : ''
                    }`}
                  >
                    <CardContent className="grid gap-2.5 pt-5">
                      <div className="flex items-center justify-between">
                        <span className="grid size-10 place-items-center rounded-lg bg-accent text-primary transition-colors group-hover:bg-primary group-hover:text-primary-foreground">
                          <Icon className="size-5" />
                        </span>
                        <span className="font-mono text-title font-bold text-primary/20">{item.no}</span>
                      </div>
                      <h3 className="m-0 mt-1 text-emph font-bold text-foreground">{item.title}</h3>
                      <p className="m-0 text-body leading-relaxed text-muted-foreground">{item.text}</p>
                    </CardContent>
                  </Card>
                );
              })}
            </div>
          </div>
        </div>
      </section>

      {/* 3. Dải Navy Học Thuật (So le Đảo Chiều 2 Hàng): Blockchain & Trợ lý AI RAG */}
      <section
        id="cong-nghe"
        className="relative overflow-hidden border-y border-dthu-gold/30 bg-dthu-navy-dark py-16 text-white lg:py-20"
      >
        <div
          aria-hidden
          className="pointer-events-none absolute inset-0 opacity-10"
          style={{
            backgroundImage: 'radial-gradient(rgba(255,255,255,0.35) 1px, transparent 1px)',
            backgroundSize: '28px 28px',
          }}
        />

        <div className="relative mx-auto grid w-full max-w-6xl gap-14 px-4 lg:gap-18">
          {/* Hàng A: Nội dung Trái — Thẻ Chứng nhận Blockchain Phải */}
          <div className="grid items-center gap-8 lg:grid-cols-12">
            <div className="grid min-w-0 gap-4 lg:col-span-6">
              <span className="inline-flex w-fit items-center gap-1.5 rounded-full border border-dthu-gold/40 bg-white/5 px-3 py-1 text-micro font-semibold text-dthu-gold">
                <ShieldCheck className="size-3.5" /> Chứng thực học vụ · Polygon Amoy Testnet
              </span>
              <h2 className="m-0 text-[clamp(1.35rem,2.4vw,1.9rem)] leading-tight font-bold tracking-tight text-white">
                Chứng nhận thực tập số minh bạch, xác minh công khai qua mã QR
              </h2>
              <p className="m-0 text-body leading-relaxed text-white/80">
                Mỗi chứng nhận hoàn thành thực tập được gán mã định danh ngẫu nhiên và băm SHA-256 ghi lên hợp đồng
                thông minh <span className="rounded bg-white/10 px-1.5 py-0.5 font-mono text-dthu-gold">InternshipRegistry</span>.
                Không lưu thông tin cá nhân (PII) trên chuỗi nhưng bảo toàn tính nguyên vẹn tuyệt đối.
              </p>
              <ul className="m-0 grid list-none gap-2 p-0 text-body text-white/85">
                {[
                  'Quét mã QR hoặc tải tệp gốc để kiểm tra Hợp lệ / Đã thu hồi / Không khớp',
                  'Phát hiện tức thì ngay cả khi tệp chứng nhận bị chỉnh sửa 1 ký tự',
                  'Hỗ trợ thu hồi và liên kết bản cấp lại khi có phúc khảo điểm (BR-19)',
                ].map((pt) => (
                  <li key={pt} className="flex items-start gap-2.5">
                    <CheckCircle2 className="mt-0.5 size-4 flex-none text-dthu-gold" />
                    <span>{pt}</span>
                  </li>
                ))}
              </ul>
              <div className="flex flex-wrap gap-2.5 pt-1">
                <Button className="bg-white font-semibold text-dthu-navy-dark hover:bg-white/90" asChild>
                  <Link to="/xac-minh">
                    <ScanLine /> Xác minh chứng nhận ngay
                  </Link>
                </Button>
                <Button
                  variant="outline"
                  className="border-white/30 bg-transparent text-white hover:bg-white/10 hover:text-white"
                  asChild
                >
                  <Link to="/dang-ky-doanh-nghiep">
                    Dành cho Nhà tuyển dụng <ArrowRight />
                  </Link>
                </Button>
              </div>
            </div>

            <div className="min-w-0 lg:col-span-6">
              <div className="rounded-2xl border border-white/15 bg-white/[0.06] p-6 shadow-lg backdrop-blur-xs">
                <div className="flex items-start justify-between gap-3 border-b border-white/15 pb-4">
                  <div className="min-w-0">
                    <span className="inline-flex items-center gap-1.5 rounded-full border border-dthu-gold/40 bg-dthu-gold/10 px-2.5 py-0.5 text-micro font-semibold text-dthu-gold">
                      <ShieldCheck className="size-3" /> ON-CHAIN VERIFIED
                    </span>
                    <div className="mt-2 text-emph font-bold text-white">Chứng nhận Hoàn thành Thực tập</div>
                    <div className="text-micro text-white/70">Trường Đại học Đồng Tháp · ChainId 80002</div>
                  </div>
                  <div className="grid size-14 flex-none place-items-center rounded-xl border border-white/20 bg-white text-dthu-navy-dark">
                    <QrCode className="size-9" />
                  </div>
                </div>

                <div className="mt-4 grid gap-2.5 rounded-xl border border-white/10 bg-black/25 p-3.5 font-mono text-micro">
                  <div className="flex items-center justify-between gap-2">
                    <span className="text-white/60">CONTRACT</span>
                    <span className="truncate text-dthu-gold">0xE0454e41…78180ef1</span>
                  </div>
                  <div className="flex items-center justify-between gap-2">
                    <span className="text-white/60">SHA-256 HASH</span>
                    <span className="truncate text-white/90">6c5ecb5155f5d69b…27230e36</span>
                  </div>
                  <div className="flex items-center justify-between gap-2">
                    <span className="text-white/60">BẢO MẬT PII</span>
                    <span className="text-white/90">Không lưu PII trên chuỗi (BR-18)</span>
                  </div>
                </div>

                <div className="mt-4 flex flex-wrap items-center gap-2 text-micro text-white/80">
                  <span className="rounded-full border border-white/20 bg-white/10 px-2.5 py-0.5">Hợp lệ (Valid)</span>
                  <span className="rounded-full border border-white/20 bg-white/10 px-2.5 py-0.5">Đã thu hồi (Revoked)</span>
                  <span className="rounded-full border border-white/20 bg-white/10 px-2.5 py-0.5">Không khớp (Mismatch)</span>
                </div>
              </div>
            </div>
          </div>

          {/* Hàng B (SO LE ĐẢO CHIỀU): Thẻ AI RAG Trái — Nội dung Phải */}
          <div className="grid items-center gap-8 border-t border-white/10 pt-12 lg:grid-cols-12 lg:pt-14">
            <div className="order-2 min-w-0 lg:order-1 lg:col-span-6">
              <div className="overflow-hidden rounded-2xl border border-white/15 bg-card text-foreground shadow-lg">
                <div className="flex items-center justify-between gap-2 border-b bg-dthu-navy px-4 py-3 text-white">
                  <div className="flex items-center gap-2.5">
                    <span className="grid size-8 place-items-center rounded-lg bg-white/15">
                      <Bot className="size-4" />
                    </span>
                    <div>
                      <div className="text-small font-semibold">Trợ lý ảo RAG · Đại học Đồng Tháp</div>
                      <div className="text-micro text-white/75">Gemini AI · Hybrid RAG (Qdrant + BM25)</div>
                    </div>
                  </div>
                  <span className="rounded-full border border-white/20 bg-white/10 px-2 py-0.5 font-mono text-micro text-white/90">
                    24/7
                  </span>
                </div>

                <div className="grid gap-3 p-4">
                  <div className="ml-auto max-w-[85%] rounded-2xl rounded-tr-sm bg-primary px-3.5 py-2.5 text-small text-primary-foreground">
                    Điều kiện đăng ký TTTN và hạn phản hồi Offer là bao nhiêu?
                  </div>
                  <div className="mr-auto grid max-w-[94%] gap-2 rounded-2xl rounded-tl-sm border bg-secondary/50 px-3.5 py-3 text-small text-foreground">
                    <p className="m-0 leading-relaxed">
                      • <strong>TTTN</strong> yêu cầu tối thiểu <strong>110 tín chỉ</strong> và đã đạt học phần TTCS{' '}
                      <span className="font-semibold text-primary">[1]</span>.
                      <br />• Sinh viên cần xác nhận hoặc từ chối <strong>Offer trong 72 giờ</strong> kể từ lúc doanh
                      nghiệp gửi đề nghị <span className="font-semibold text-primary">[2]</span>.
                    </p>
                    <div className="flex flex-wrap gap-1.5 pt-1">
                      <Badge variant="outline" className="bg-background text-micro">
                        [1] Quy chế Khoa CNTT
                      </Badge>
                      <Badge variant="outline" className="bg-background text-micro">
                        [2] Quy trình Offer 72h
                      </Badge>
                    </div>
                  </div>
                  <div className="flex flex-wrap items-center justify-between gap-2 border-t pt-2.5 text-micro text-muted-foreground">
                    <span className="inline-flex items-center gap-1.5">
                      <Database className="size-3.5 text-primary" /> {state.portalStats?.kbDocumentCount ?? 36} tài liệu chính thức · Qdrant HNSW
                    </span>
                    <span className="font-mono font-medium text-primary">Trích dẫn chuẩn 100%</span>
                  </div>
                </div>
              </div>
            </div>

            <div className="order-1 grid min-w-0 gap-4 lg:order-2 lg:col-span-6">
              <span className="inline-flex w-fit items-center gap-1.5 rounded-full border border-white/25 bg-white/5 px-3 py-1 text-micro font-semibold text-white/90">
                <Sparkles className="size-3.5 text-dthu-gold" /> Trợ lý học vụ AI · Gemini + Qdrant Hybrid RAG
              </span>
              <h2 className="m-0 text-[clamp(1.35rem,2.4vw,1.9rem)] leading-tight font-bold tracking-tight text-white">
                Tra cứu quy chế, biểu mẫu &amp; hồ sơ thực tập kèm trích dẫn nguồn
              </h2>
              <p className="m-0 text-body leading-relaxed text-white/80">
                Kết hợp tìm kiếm ngữ nghĩa Vector DB Qdrant, Okapi BM25 và dữ liệu nghiệp vụ thời gian thực. Trợ lý hiểu
                hội thoại nhiều lượt, không suy diễn ngoài văn bản chính thức và tuân thủ chặt phân quyền từng vai trò.
              </p>
              <div className="flex flex-wrap gap-1.5">
                {['Khách công khai', 'Sinh viên', 'Giảng viên', 'Nhà tuyển dụng', 'Giáo vụ Khoa'].map((r) => (
                  <span
                    key={r}
                    className="rounded-full border border-white/20 bg-white/[0.06] px-3 py-1 text-micro font-medium text-white/85"
                  >
                    {r}
                  </span>
                ))}
              </div>
              <div className="pt-1">
                <Button className="bg-white font-semibold text-dthu-navy-dark hover:bg-white/90" onClick={openRagChatbot}>
                  <Bot /> Mở Trợ lý ảo hỏi thử ngay <ArrowRight />
                </Button>
              </div>
            </div>
          </div>
        </div>
      </section>

      {/* 4. Hệ sinh thái 4 vai trò (Interactive Tabs + Split 5/7 chuẩn mực học thuật) */}
      <section id="vai-tro" className="mx-auto w-full max-w-6xl px-4 py-14 lg:py-16">
        <div className="mb-6 flex flex-wrap items-end justify-between gap-4">
          <div>
            <span className="text-micro font-semibold tracking-wider text-primary uppercase">Phân quyền rõ ràng</span>
            <h2 className="m-0 mt-1 text-heading font-bold tracking-tight text-foreground">
              Hệ sinh thái kết nối 4 vai trò đào tạo
            </h2>
            <p className="m-0 mt-1 text-body text-muted-foreground">
              Chọn vai trò để xem không gian làm việc và quy trình nghiệp vụ chuyên biệt.
            </p>
          </div>
          <div
            className="flex flex-wrap gap-1 rounded-xl border bg-secondary/60 p-1"
            role="tablist"
            aria-label="Chọn vai trò hệ thống"
          >
            {roleTabs.map((tab) => {
              const Icon = tab.icon;
              const active = tab.id === activeRole;
              return (
                <button
                  key={tab.id}
                  type="button"
                  role="tab"
                  aria-selected={active}
                  onClick={() => setActiveRole(tab.id)}
                  className={`inline-flex cursor-pointer items-center gap-1.5 rounded-lg border-0 px-3.5 py-2 text-small font-semibold transition-colors ${
                    active
                      ? 'bg-dthu-navy text-white shadow-2xs'
                      : 'bg-transparent text-muted-foreground hover:bg-background hover:text-foreground'
                  }`}
                >
                  <Icon className="size-4" />
                  <span>{tab.label}</span>
                </button>
              );
            })}
          </div>
        </div>

        <div className="grid gap-4 lg:grid-cols-12">
          {/* Cột trái 5: Thẻ tiêu điểm Navy trang trọng đồng nhất */}
          <div className="flex min-w-0 flex-col justify-between gap-5 rounded-2xl border border-dthu-gold/25 bg-dthu-navy-dark p-6 text-white lg:col-span-5">
            <div className="grid gap-3">
              <div className="flex items-center gap-3">
                <span className="grid size-11 place-items-center rounded-xl border border-white/20 bg-white/10 text-white">
                  <CurrentRoleIcon className="size-5" />
                </span>
                <div>
                  <span className="text-micro font-semibold text-dthu-gold">{currentRole.badge}</span>
                  <div className="text-emph font-bold text-white">{currentRole.label}</div>
                </div>
              </div>
              <h3 className="m-0 mt-1 text-title leading-snug font-bold text-white">{currentRole.headline}</h3>
              <p className="m-0 text-body leading-relaxed text-white/80">{currentRole.summary}</p>
            </div>
            <div>
              <Button className="bg-white font-semibold text-dthu-navy-dark hover:bg-white/90" asChild>
                <Link to={currentRole.ctaTo}>
                  {currentRole.ctaLabel} <ArrowRight />
                </Link>
              </Button>
            </div>
          </div>

          {/* Cột phải 7: 4 ô năng lực tinh gọn đồng tông */}
          <div className="grid min-w-0 gap-3 sm:grid-cols-2 lg:col-span-7">
            {currentRole.highlights.map((hl, i) => (
              <Card
                key={hl.title}
                className="group border bg-card transition-all hover:border-primary/40 hover:shadow-xs"
              >
                <CardContent className="grid gap-2 pt-5">
                  <div className="flex items-center justify-between">
                    <span className="grid size-7 place-items-center rounded-md bg-accent font-mono text-micro font-bold text-primary">
                      0{i + 1}
                    </span>
                    <CheckCircle2 className="size-4 text-primary/40 transition-colors group-hover:text-primary" />
                  </div>
                  <h4 className="m-0 text-body font-bold text-foreground">{hl.title}</h4>
                  <p className="m-0 text-small leading-relaxed text-muted-foreground">{hl.desc}</p>
                </CardContent>
              </Card>
            ))}
          </div>
        </div>
      </section>

      {/* 5. Vị trí thực tập nổi bật + Bộ lọc nhanh hình thức làm việc */}
      <section id="vi-tri" className="border-y bg-secondary/45 py-14">
        <div className="mx-auto w-full max-w-6xl px-4">
          <div className="mb-5 flex flex-wrap items-end justify-between gap-3">
            <div>
              <span className="text-micro font-semibold tracking-wider text-primary uppercase">Cơ hội thực tập</span>
              <h2 className="m-0 mt-1 text-heading font-bold tracking-tight text-foreground">
                Vị trí thực tập nổi bật
              </h2>
              <p className="m-0 mt-1 text-body text-muted-foreground">
                Tin tuyển dụng mới nhất từ doanh nghiệp đã được Nhà trường xác thực pháp lý.
              </p>
            </div>
            <div className="flex flex-wrap items-center gap-2">
              <div className="flex flex-wrap gap-1 rounded-xl border bg-card p-1">
                {workModeFilters.map((f) => (
                  <button
                    key={f.id}
                    type="button"
                    onClick={() => setJobMode(f.id)}
                    className={`cursor-pointer rounded-lg border-0 px-3 py-1.5 text-micro font-semibold transition-colors ${
                      jobMode === f.id
                        ? 'bg-dthu-navy text-white'
                        : 'bg-transparent text-muted-foreground hover:text-foreground'
                    }`}
                  >
                    {f.label}
                  </button>
                ))}
              </div>
              <Button variant="outline" size="sm" asChild>
                <Link to="/tin-thuc-tap">
                  Xem tất cả ({allOpenJobs.length}) <ArrowRight />
                </Link>
              </Button>
            </div>
          </div>

          {filteredJobs.length === 0 ? (
            <Card className="border-dashed">
              <CardContent className="flex flex-col items-center gap-2 py-8 text-center">
                <p className="m-0 text-body text-muted-foreground">
                  Chưa có tin tuyển dụng phù hợp bộ lọc này. Hãy xem toàn bộ danh sách vị trí đang mở.
                </p>
                <Button size="sm" variant="outline" onClick={() => setJobMode('all')}>
                  Hiển thị tất cả vị trí
                </Button>
              </CardContent>
            </Card>
          ) : (
            <div className="grid gap-3.5 md:grid-cols-2">
              {filteredJobs.map((job) => (
                <div key={job.id} className="min-w-0">
                  <JobCard job={job} inApp={false} />
                </div>
              ))}
            </div>
          )}
        </div>
      </section>

      {/* 6. Tin tức biên tập (7/5), Thư viện ảnh Bento Mosaic & Đội ngũ Giảng viên */}
      <HomeShowcaseSections />

      {/* 7. Quy trình thực tập 4 giai đoạn (Bố cục So le nối tuyến đồng bộ) */}
      <section id="quy-trinh" className="border-y bg-secondary/40 py-14 lg:py-16">
        <div className="mx-auto w-full max-w-6xl px-4">
          <div className="mb-8 max-w-2xl">
            <span className="text-micro font-semibold tracking-wider text-primary uppercase">Lộ trình học phần</span>
            <h2 className="m-0 mt-1 text-heading font-bold tracking-tight text-foreground">
              Quy trình thực tập số hóa trong 4 giai đoạn
            </h2>
            <p className="m-0 mt-1 text-body text-muted-foreground">
              Mọi mốc thời gian, biểu mẫu và trạng thái phê duyệt đều minh bạch và đồng bộ tự động.
            </p>
          </div>

          <div className="relative">
            <div
              aria-hidden
              className="pointer-events-none absolute top-11 right-12 left-12 hidden h-px bg-primary/25 lg:block"
            />
            <ol className="m-0 grid list-none gap-4 p-0 sm:grid-cols-2 lg:grid-cols-4">
              {[
                {
                  no: '01',
                  icon: CalendarClock,
                  title: 'Đăng ký & kiểm tra tín chỉ',
                  text: 'Chọn đợt TTCS/TTTN, hệ thống tự đối chiếu tín chỉ tích lũy và mở hồ sơ trực tuyến.',
                },
                {
                  no: '02',
                  icon: BriefcaseBusiness,
                  title: 'Tìm nơi thực tập & nhận Offer',
                  text: 'Ứng tuyển tin mở, tự liên hệ doanh nghiệp hoặc nhận phân công từ Khoa.',
                },
                {
                  no: '03',
                  icon: FileCheck2,
                  title: 'Thực tập & nộp nhật ký tuần',
                  text: 'Cập nhật công việc mỗi tuần (≥ 80%), Mentor xác nhận và GVHD góp ý đề cương/báo cáo.',
                },
                {
                  no: '04',
                  icon: ShieldCheck,
                  title: 'Chấm điểm & cấp chứng nhận số',
                  text: 'Chấm rubric, công bố – khóa điểm và cấp chứng nhận có QR xác thực trên Blockchain.',
                },
              ].map((step, idx) => {
                const Icon = step.icon;
                return (
                  <li
                    key={step.no}
                    className={`relative overflow-hidden rounded-2xl border bg-card p-5 transition-all hover:-translate-y-0.5 hover:border-primary/40 hover:shadow-sm ${
                      idx % 2 === 1 ? 'lg:mt-7' : ''
                    }`}
                  >
                    <div className="absolute inset-x-0 top-0 h-0.5 bg-primary/40" />
                    <div className="flex items-center justify-between pt-0.5">
                      <span className="grid size-10 place-items-center rounded-xl bg-dthu-navy text-white">
                        <Icon className="size-5" />
                      </span>
                      <span className="font-mono text-heading leading-none font-bold text-primary/20">
                        {step.no}
                      </span>
                    </div>
                    <h3 className="m-0 mt-4 text-emph font-bold text-foreground">{step.title}</h3>
                    <p className="m-0 mt-1.5 text-small leading-relaxed text-muted-foreground">{step.text}</p>
                  </li>
                );
              })}
            </ol>
          </div>
        </div>
      </section>

      {/* 8. Doanh nghiệp đối tác tiêu biểu + Thẻ hợp tác trang trọng */}
      <section className="mx-auto w-full max-w-6xl px-4 py-14">
        <div className="mb-6 flex flex-wrap items-end justify-between gap-3">
          <div>
            <span className="text-micro font-semibold tracking-wider text-primary uppercase">Mạng lưới hợp tác</span>
            <h2 className="m-0 mt-1 text-heading font-bold tracking-tight text-foreground">
              Doanh nghiệp đối tác tiêu biểu
            </h2>
            <p className="m-0 mt-1 text-body text-muted-foreground">
              {verifiedCompaniesList.length} đơn vị đã được Nhà trường xác thực pháp lý và đồng hành đào tạo thực tế.
            </p>
          </div>
          <Button variant="outline" asChild>
            <Link to="/dang-ky-doanh-nghiep">
              Đăng ký trở thành đối tác <ArrowRight />
            </Link>
          </Button>
        </div>

        <div className="grid gap-3.5 sm:grid-cols-2 lg:grid-cols-3">
          {verifiedCompaniesList.slice(0, 8).map((company) => (
            <Card
              key={company.id}
              className="group min-w-0 border bg-card transition-all hover:border-primary/40 hover:shadow-xs"
            >
              <CardContent className="flex items-start gap-3.5 pt-4">
                <CompanyLogo name={company.name} text={company.logoText} logoUrl={company.logoUrl} />
                <div className="min-w-0 flex-1">
                  <div className="flex items-center justify-between gap-2">
                    <strong className="truncate text-body font-bold text-foreground group-hover:text-primary">
                      {company.shortName}
                    </strong>
                    <Badge variant="success" dot>
                      Xác thực
                    </Badge>
                  </div>
                  <p className="m-0 mt-0.5 truncate text-small text-muted-foreground">{company.field}</p>
                  <p className="m-0 mt-1 flex items-center gap-1 truncate text-micro text-muted-foreground">
                    <MapPin className="size-3 flex-none" />
                    <span className="truncate">{company.address}</span>
                  </p>
                </div>
              </CardContent>
            </Card>
          ))}

          <div className="flex min-w-0 flex-col justify-between gap-3 rounded-xl border border-dthu-gold/30 bg-dthu-navy-dark p-5 text-white">
            <div>
              <span className="inline-block rounded-full border border-dthu-gold/40 bg-white/5 px-2.5 py-0.5 text-micro font-semibold text-dthu-gold">
                Hợp tác đào tạo
              </span>
              <strong className="mt-2 block text-emph font-bold text-white">
                Doanh nghiệp muốn tiếp nhận sinh viên?
              </strong>
              <p className="m-0 mt-1 text-small leading-relaxed text-white/80">
                Đăng ký tài khoản đối tác miễn phí, xác thực MST và kết nối trực tiếp với sinh viên Trường ĐH Đồng Tháp.
              </p>
            </div>
            <Button size="sm" className="w-fit bg-white font-semibold text-dthu-navy-dark hover:bg-white/90" asChild>
              <Link to="/dang-ky-doanh-nghiep">
                Đăng ký đối tác <ArrowRight />
              </Link>
            </Button>
          </div>
        </div>
      </section>

      {/* 9. Bố cục So le (4/8): Câu hỏi thường gặp dạng Accordion tương tác */}
      <section id="faq" className="border-t bg-secondary/35 py-14">
        <div className="mx-auto w-full max-w-6xl px-4">
          <div className="grid items-start gap-8 lg:grid-cols-12">
            <div className="grid min-w-0 gap-4 lg:sticky lg:top-20 lg:col-span-4">
              <div>
                <span className="text-micro font-semibold tracking-wider text-primary uppercase">Giải đáp học vụ</span>
                <h2 className="m-0 mt-1 text-heading font-bold tracking-tight text-foreground">
                  Câu hỏi thường gặp
                </h2>
                <p className="m-0 mt-1.5 text-body leading-relaxed text-muted-foreground">
                  Thông tin trọng tâm về điều kiện thực tập, nhật ký tuần, Offer 72 giờ và xác minh chứng nhận số.
                </p>
              </div>

              <Card className="overflow-hidden border bg-card">
                <div className="h-0.5 w-full bg-dthu-navy" />
                <CardContent className="grid gap-3 pt-4">
                  <div className="flex items-center gap-2 text-body font-bold text-foreground">
                    <span className="grid size-8 place-items-center rounded-lg bg-accent text-primary">
                      <Bot className="size-4" />
                    </span>
                    Cần giải đáp chi tiết hơn?
                  </div>
                  <p className="m-0 text-small leading-relaxed text-muted-foreground">
                    Hỏi trực tiếp Trợ lý ảo RAG để tra cứu quy chế, biểu mẫu hoặc kiểm tra hồ sơ theo tài khoản của bạn.
                  </p>
                  <div className="flex flex-wrap gap-2">
                    <Button size="sm" onClick={openRagChatbot}>
                      Hỏi Trợ lý ảo
                    </Button>
                    <Button size="sm" variant="outline" asChild>
                      <Link to="/dieu-khoan">Xem quy định</Link>
                    </Button>
                  </div>
                </CardContent>
              </Card>
            </div>

            <div className="grid min-w-0 gap-2.5 lg:col-span-8">
              {faqItems.map((faq, idx) => {
                const expanded = openFaq === idx;
                return (
                  <div
                    key={faq.q}
                    className={`overflow-hidden rounded-xl border bg-card transition-colors ${
                      expanded ? 'border-primary/40 shadow-2xs' : 'hover:border-primary/25'
                    }`}
                  >
                    <button
                      type="button"
                      aria-expanded={expanded}
                      onClick={() => setOpenFaq(expanded ? -1 : idx)}
                      className={`flex w-full cursor-pointer items-center justify-between gap-3 border-0 px-5 py-4 text-left transition-colors ${
                        expanded ? 'bg-accent/35' : 'bg-transparent'
                      }`}
                    >
                      <span className="flex items-center gap-3 text-body font-semibold text-foreground">
                        <span
                          className={`grid size-7 flex-none place-items-center rounded-md font-mono text-micro font-bold transition-colors ${
                            expanded
                              ? 'bg-dthu-navy text-white'
                              : 'bg-secondary text-muted-foreground'
                          }`}
                        >
                          0{idx + 1}
                        </span>
                        <span>{faq.q}</span>
                      </span>
                      <ChevronDown
                        className={`size-4 flex-none text-muted-foreground transition-transform duration-200 ${
                          expanded ? 'rotate-180 text-primary' : ''
                        }`}
                      />
                    </button>
                    {expanded && (
                      <div className="flex items-start gap-2.5 border-t bg-card px-5 py-4 text-small leading-relaxed text-muted-foreground">
                        <CircleHelp className="mt-0.5 size-4 flex-none text-primary/70" />
                        <span>{faq.a}</span>
                      </div>
                    )}
                  </div>
                );
              })}
            </div>
          </div>
        </div>
      </section>
    </div>
  );
}
