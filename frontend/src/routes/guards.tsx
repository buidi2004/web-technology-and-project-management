import type { ReactNode } from 'react';
import { Navigate, Outlet, useLocation } from 'react-router-dom';
import { Loader2 } from 'lucide-react';
import { useStore } from '@/data/store';
import type { Role } from '@/data/types';
import { ErrorPage } from '@/components/blocks/system';

export function ProtectedRoute() {
  const { session, authReady } = useStore();
  const location = useLocation();

  if (!authReady) return <CheckingScreen />;
  if (!session) {
    return <Navigate to="/dang-nhap" replace state={{ from: location.pathname }} />;
  }

  return <Outlet />;
}

export function RoleRoute({ roles, children }: { roles: Role[]; children: ReactNode }) {
  const { session, authReady } = useStore();
  const location = useLocation();

  if (!authReady) return <CheckingScreen />;
  if (!session) return <Navigate to="/dang-nhap" replace state={{ from: location.pathname }} />;
  const recruitment = /^\/app\/(tin-tuyen-dung|ung-vien|lich-phong-van|thong-ke-dn)(\/|$)/.test(location.pathname);
  const restricted = session.role === 'employer' && recruitment &&
    (session.memberRole === 'Mentor' || session.verifyStatus !== 'Verified');
  if (!roles.includes(session.role) || restricted) {
    return (
      <ErrorPage
        status="403"
        path={location.pathname}
        onHome={() => (window.location.href = '/app')}
        onBack={() => history.back()}
      />
    );
  }

  return <>{children}</>;
}

export function CheckingScreen() {
  return (
    <div className="grid h-full place-items-center bg-background text-body text-muted-foreground" role="status">
      <span className="flex items-center gap-2">
        <Loader2 aria-hidden className="size-4 animate-spin text-primary" />
        Đang kiểm tra đăng nhập...
      </span>
    </div>
  );
}
