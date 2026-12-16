import { useState } from 'react';
import { useNavigate, useSearchParams } from 'react-router-dom';
import { ErrorPage, LegalPage, MaintenancePage } from '@/components/blocks/system';
import { DthuLogo } from '@/components/DthuLogo';
import {
  ChangePasswordPage,
  ForgotPasswordPage,
  ResetPasswordPage,
  SignedOutPage,
} from '@/components/blocks/auth';
import { useStore } from '@/data/store';

const authBrand = {
  org: 'Trường Đại học Đồng Tháp',
  brand: (
    <span className="flex items-center gap-2.5">
      <DthuLogo className="size-9" />
      <span className="leading-tight">
        <strong className="block text-body font-bold text-foreground">Thực tập số</strong>
        <small className="block text-micro text-muted-foreground">Trường Đại học Đồng Tháp</small>
      </span>
    </span>
  ),
};

export function NotFoundPage() {
  const navigate = useNavigate();
  return (
    <div className="grid min-h-full place-items-center bg-background p-4">
      <ErrorPage
        status="404"
        path={window.location.pathname}
        onHome={() => navigate('/')}
        onBack={() => navigate(-1)}
        onSupport={() => navigate('/dang-nhap')}
      />
    </div>
  );
}

export function ForbiddenPage() {
  const navigate = useNavigate();
  return (
    <div className="grid min-h-full place-items-center bg-background p-4">
      <ErrorPage
        status="403"
        path={window.location.pathname}
        onHome={() => navigate('/app')}
        onBack={() => navigate(-1)}
        onRequestAccess={() => navigate('/dang-nhap')}
      />
    </div>
  );
}

export function ServerErrorPage() {
  const navigate = useNavigate();
  return (
    <div className="grid min-h-full place-items-center bg-background p-4">
      <ErrorPage
        status="500"
        errorId="TT-500-DEMO"
        onHome={() => navigate('/')}
        onRetry={() => window.location.reload()}
      />
    </div>
  );
}

export function SignedOutRoute() {
  const navigate = useNavigate();
  const { session } = useStore();

  return (
    <SignedOutPage
      {...authBrand}
      reason="signed-out"
      headline="Hệ thống quản lý thực tập"
      description="Đăng nhập lại để tiếp tục theo dõi hồ sơ, nhật ký và kết quả thực tập."
      returnTo={session ? '/app' : undefined}
      onLogin={() => navigate('/dang-nhap')}
      onHome={() => navigate('/')}
    />
  );
}

export function ForgotPasswordRoute() {
  const navigate = useNavigate();

  return (
    <ForgotPasswordPage
      {...authBrand}
      headline="Khôi phục mật khẩu"
      description="Nhập tài khoản hoặc email đã đăng ký. Hệ thống sẽ gửi liên kết đặt lại mật khẩu."
      onSubmit={() => undefined}
      onBack={() => navigate('/dang-nhap')}
      onSupport={() => navigate('/dang-nhap')}
    />
  );
}

export function ResetPasswordRoute() {
  const navigate = useNavigate();
  const [params] = useSearchParams();
  const [done, setDone] = useState(false);
  const token = params.get('token');
  const tokenState = token === 'expired' ? 'expired' : token === 'invalid' ? 'invalid' : 'valid';

  return (
    <ResetPasswordPage
      {...authBrand}
      headline="Đặt lại mật khẩu"
      description="Chọn mật khẩu mới đáp ứng đầy đủ quy tắc bảo mật."
      tokenState={tokenState}
      done={done}
      onSubmit={() => setDone(true)}
      onLogin={() => navigate('/dang-nhap')}
      onRequestNewLink={() => navigate('/quen-mat-khau')}
    />
  );
}

export function ChangePasswordRoute() {
  const navigate = useNavigate();
  const { session, logout, notify } = useStore();

  return (
    <ChangePasswordPage
      {...authBrand}
      headline="Bảo mật tài khoản"
      description="Cập nhật mật khẩu trước khi tiếp tục sử dụng hệ thống."
      username={session?.username}
      onSubmit={() => {
        notify('Đã cập nhật mật khẩu (demo).', 'success');
        navigate('/app', { replace: true });
      }}
      onSignOut={() => {
        logout();
        navigate('/da-dang-xuat', { replace: true });
      }}
    />
  );
}

export function MaintenanceRoute() {
  const navigate = useNavigate();
  return (
    <MaintenancePage
      phone="(0277) 3 882 225"
      email="thuctap@dthu.edu.vn"
      onRetry={() => navigate('/')}
    />
  );
}

export function LegalRoute() {
  const navigate = useNavigate();
  return (
    <div className="min-h-screen w-full bg-[var(--boxed-canvas)]">
      <div className="mx-auto min-h-screen w-full max-w-[1180px] 2xl:max-w-[1260px] border-x border-[#b7d3ea]/80 bg-background shadow-[0_0_32px_rgba(0,70,134,0.10)] dark:border-border">
        <LegalPage
          title="Quy định & Điều khoản sử dụng"
          effective="Áp dụng từ Học kỳ 1 · 2026–2027"
          version="1.0"
          intro="Quy định chung về đăng ký, theo dõi nhật ký, đánh giá kết quả thực tập và xác thực chứng nhận số tại Trường Đại học Đồng Tháp."
          brand={authBrand.brand}
          onBack={() => navigate(-1)}
          className="min-h-screen w-full bg-background text-foreground"
          sections={[
            {
              id: 'dieu-kien',
              title: '1. Điều kiện đăng ký thực tập',
              body: (
                <p>
                  Sinh viên đăng ký Thực tập công sở (TTCS) cần tích lũy tối thiểu 70 tín chỉ; Thực tập tốt nghiệp (TTTN)
                  cần tối thiểu 110 tín chỉ và đã hoàn thành TTCS theo quy chế đào tạo hiện hành.
                </p>
              ),
            },
            {
              id: 'nhat-ky',
              title: '2. Nhật ký tuần và báo cáo',
              body: (
                <p>
                  Sinh viên phải nộp nhật ký thực tập hằng tuần đúng hạn. Báo cáo cuối kỳ chỉ mở khi sinh viên đạt tối thiểu
                  80% số tuần nhật ký hợp lệ và có xác nhận của mentor doanh nghiệp cùng giảng viên hướng dẫn.
                </p>
              ),
            },
            {
              id: 'chung-nhan',
              title: '3. Chứng nhận số & Blockchain',
              body: (
                <p>
                  Mỗi chứng nhận thực tập hoàn thành được cấp mã định danh duy nhất và ghi nhận mã băm lên mạng Polygon Amoy
                  để nhà tuyển dụng có thể tra cứu, xác minh công khai tính toàn vẹn.
                </p>
              ),
            },
          ]}
        />
      </div>
    </div>
  );
}
