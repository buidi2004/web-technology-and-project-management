import { useEffect, useState } from 'react';
import { Link, Navigate, useLocation, useNavigate } from 'react-router-dom';
import { ArrowRight, GraduationCap, KeyRound, ShieldCheck, UserRound, Users } from 'lucide-react';
import { HERO_IMAGES } from '@/assets/hero';
import { DthuLogo } from '@/components/DthuLogo';
import { LoginPage as KitLoginPage } from '@/components/blocks/dashboard';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Popover, PopoverContent, PopoverTrigger } from '@/components/ui/popover';
import { useStore } from '@/data/store';

const seededAccounts = [
  { username: 'sv001', password: 'Sv@12345', label: 'Sinh viên', detail: 'sv001 · Nguyễn Văn An' },
  { username: 'gv001', password: 'Gv@12345', label: 'Giảng viên', detail: 'gv001 · TS. Lương Thái Ngọc' },
  { username: 'hr@fpt-demo.vn', password: 'Hr@12345', label: 'Doanh nghiệp', detail: 'hr@fpt-demo.vn · Phạm Minh Tuấn' },
  { username: 'admin', password: 'Admin@123', label: 'Giáo vụ / Khoa', detail: 'admin · Giáo vụ Phòng Đào tạo' },
];

export function LoginPage() {
  const { session, login, notify } = useStore();
  const navigate = useNavigate();
  const location = useLocation();
  const from = (location.state as { from?: string } | null)?.from ?? '/app';
  const [error, setError] = useState('');
  const [submitting, setSubmitting] = useState(false);
  const [heroIndex, setHeroIndex] = useState(0);

  useEffect(() => {
    const timer = window.setInterval(() => {
      setHeroIndex((i) => (i + 1) % HERO_IMAGES.length);
    }, 6000);
    return () => window.clearInterval(timer);
  }, []);

  if (session) return <Navigate to="/app" replace />;

  async function doLogin(u: string, p: string) {
    setSubmitting(true);
    setError('');
    const result = await login(u, p);
    setSubmitting(false);
    if (!result.ok) {
      setError(result.error);
      return;
    }
    navigate(from, { replace: true });
  }

  return (
    <div className="relative h-full min-h-0">
      <KitLoginPage
        brand={
          <Link to="/" className="flex w-fit items-center gap-3 text-foreground no-underline">
            <DthuLogo className="size-10 rounded-xl" />
            <span className="leading-tight">
              <strong className="block text-emph font-bold">Thực tập số</strong>
              <small className="block text-small text-muted-foreground">Trường Đại học Đồng Tháp</small>
            </span>
          </Link>
        }
        org="Hệ thống quản lý thực tập"
        headline={
          <>
            Một nơi cho toàn bộ <span>hành trình thực tập</span>
          </>
        }
        description="Sinh viên tìm nơi thực tập, giảng viên theo dõi tiến độ, doanh nghiệp tuyển chọn và Giáo vụ vận hành đợt thực tập."
        features={[
          { icon: <UserRound />, title: 'Sinh viên', description: 'Đăng ký, ứng tuyển, nhật ký, báo cáo, chứng nhận số' },
          { icon: <GraduationCap />, title: 'Giảng viên', description: 'Duyệt đề cương, nhận xét nhật ký, chấm điểm' },
          { icon: <Users />, title: 'Doanh nghiệp', description: 'Đăng tin, xử lý ứng viên, đánh giá thực tập sinh' },
          { icon: <ShieldCheck />, title: 'Giáo vụ', description: 'Mở đợt, duyệt hồ sơ, phân công, công bố điểm' },
        ]}
        footer="Chứng nhận xác thực bằng blockchain · đăng nhập một lần cho mọi vai trò"
        backgroundImage={`url(${HERO_IMAGES[heroIndex]})`}
        title="Đăng nhập hệ thống"
        subtitle="Dùng tài khoản được nhà trường hoặc doanh nghiệp cấp."
        submitting={submitting}
        error={error}
        ssoLabel="Đăng nhập bằng SSO Trường"
        ssoIcon={<KeyRound className="size-4" />}
        supportText={<><Link className="mb-2 block font-semibold text-primary" to="/tra-cuu-doanh-nghiep">Tra cứu hồ sơ doanh nghiệp</Link>Chưa có tài khoản doanh nghiệp?</>}
        supportLinkLabel="Đăng ký ngay"
        onSubmit={({ username, password }) => {
          void doLogin(username, password);
        }}
        onSso={() =>
          notify('SSO của Trường chưa được bật trong bản demo. Hãy dùng tài khoản demo ở góc phải.', 'info')
        }
        onForgot={() => navigate('/quen-mat-khau')}
        onSupport={() => navigate('/dang-ky-doanh-nghiep')}
      />

      <div className="fixed right-4 bottom-4 z-20 flex items-center gap-2">
        <Button variant="outline" size="sm" asChild>
          <Link to="/">← Trang công khai</Link>
        </Button>
        <Popover>
          <PopoverTrigger asChild>
            <Button variant="secondary" size="sm" className="shadow-sm">
              Tài khoản demo
              <Badge variant="outline">4 vai trò</Badge>
            </Button>
          </PopoverTrigger>
          <PopoverContent align="end" className="w-80 p-3">
            <div className="mb-2 flex items-center justify-between">
              <strong className="text-body font-semibold">Tài khoản hệ thống</strong>
              <Badge variant="outline">Backend API</Badge>
            </div>
            <div className="grid gap-1.5">
              {seededAccounts.map((account) => (
                <button
                  key={account.username}
                  type="button"
                  onClick={() => {
                    void doLogin(account.username, account.password);
                  }}
                  className="flex w-full cursor-pointer items-center gap-2.5 rounded-lg border bg-card px-2.5 py-2 text-left transition-colors hover:border-primary hover:bg-accent"
                >
                  <span className="grid size-8 flex-none place-items-center rounded-md bg-primary/10 text-small font-bold text-primary">
                    {account.label.slice(0, 2)}
                  </span>
                  <span className="min-w-0 flex-1">
                    <span className="block text-body font-semibold text-foreground">{account.label}</span>
                    <span className="block truncate text-small text-muted-foreground">{account.detail}</span>
                  </span>
                  <ArrowRight className="size-4 text-muted-foreground" />
                </button>
              ))}
            </div>
          </PopoverContent>
        </Popover>
      </div>
    </div>
  );
}
