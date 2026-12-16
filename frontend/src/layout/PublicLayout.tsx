import { Link, NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom';
import { ArrowRight, LogIn, Menu, X } from 'lucide-react';
import { useEffect, useRef, useState } from 'react';
import { FacultyFooter } from '@/components/blocks/faculty';
import { DthuLogo } from '@/components/DthuLogo';
import { cn } from '@/lib/utils';
import { useStore } from '@/data/store';
import { Button } from '@/components/ui/button';
import { initials } from '@/lib/format';
import { ChatbotWidget } from '@/features/chatbot/ChatbotWidget';

function Brand({ light = false }: { light?: boolean }) {
  return (
    <Link to="/" className="flex shrink-0 items-center gap-2.5 no-underline">
      <DthuLogo className="size-10" />
      <span className="leading-tight whitespace-nowrap">
        <strong className={cn('block text-emph font-bold', light ? 'text-white' : 'text-foreground')}>
          Thực tập số
        </strong>
        <small className={cn('block text-micro', light ? 'text-white/70' : 'text-muted-foreground')}>
          Trường ĐH Đồng Tháp
        </small>
      </span>
    </Link>
  );
}

const BOXED_FRAME =
  'mx-auto w-full max-w-[1180px] 2xl:max-w-[1260px] border-x border-[#b7d3ea]/80 bg-background shadow-[0_0_32px_rgba(0,70,134,0.10)] dark:border-border';

const links = [
  { to: '/', label: 'Trang chủ', end: true },
  { to: '/tin-thuc-tap', label: 'Tin thực tập' },
  { to: '/tin-tuc', label: 'Tin tức' },
  { to: '/thu-vien-anh', label: 'Thư viện ảnh' },
  { to: '/xac-minh', label: 'Xác minh' },
  { to: '/dang-ky-doanh-nghiep', label: 'Doanh nghiệp' },
];

export function PublicLayout() {
  const { session } = useStore();
  const navigate = useNavigate();
  const location = useLocation();
  const [open, setOpen] = useState(false);
  const [scrolled, setScrolled] = useState(false);
  const [hiddenPath, setHiddenPath] = useState<string | null>(null);
  const lastScrollYRef = useRef(0);

  const isHome = location.pathname === '/';
  const isHeroTransparent = isHome && !scrolled && !open;
  const isHidden = hiddenPath === location.pathname && !open;

  useEffect(() => {
    lastScrollYRef.current = window.scrollY;
    const rafId = window.requestAnimationFrame(() => {
      setScrolled(window.scrollY > 40);
    });
    function onScroll() {
      const y = window.scrollY;
      setScrolled(y > 40);
      const delta = y - lastScrollYRef.current;
      if (y <= 64) {
        setHiddenPath(null);
      } else if (delta > 8 && y > 96) {
        setHiddenPath(location.pathname);
      } else if (delta < -6) {
        setHiddenPath(null);
      }
      if (Math.abs(delta) >= 4 || y <= 64) {
        lastScrollYRef.current = y;
      }
    }
    window.addEventListener('scroll', onScroll, { passive: true });
    return () => {
      window.cancelAnimationFrame(rafId);
      window.removeEventListener('scroll', onScroll);
    };
  }, [location.pathname]);

  const headerInner = (
    <>
      <div className={cn('mx-auto flex h-16 w-full items-center gap-3 px-4', isHeroTransparent ? 'max-w-7xl' : 'sm:px-6')}>
        <Brand light={isHeroTransparent} />
        <nav aria-label="Điều hướng chính" className="ml-3 hidden items-center gap-1 lg:flex">
          {links.map((link) => (
            <NavLink
              key={link.to}
              to={link.to}
              end={link.end}
              className={({ isActive }) =>
                cn(
                  'shrink-0 rounded-md px-2.5 py-1.5 text-body font-medium whitespace-nowrap no-underline transition-colors',
                  isHeroTransparent
                    ? isActive
                      ? 'bg-white/20 text-white'
                      : 'text-white/85 hover:bg-white/15 hover:text-white'
                    : isActive
                      ? 'bg-accent text-primary'
                      : 'text-muted-foreground hover:bg-secondary hover:text-foreground',
                )
              }
            >
              {link.label}
            </NavLink>
          ))}
        </nav>
        <div className="ml-auto hidden shrink-0 items-center gap-2 lg:flex">
          {session ? (
            <Button size="sm" asChild>
              <Link to="/app">
                {initials(session.name)} · Vào hệ thống
                <ArrowRight />
              </Link>
            </Button>
          ) : (
            <>
              <Button
                variant="ghost"
                size="sm"
                className={isHeroTransparent ? 'text-white hover:bg-white/15 hover:text-white' : undefined}
                asChild
              >
                <Link to="/dang-nhap">
                  <LogIn />
                  Đăng nhập
                </Link>
              </Button>
              <Button
                size="sm"
                className={isHeroTransparent ? 'bg-dthu-gold text-dthu-navy-dark hover:bg-dthu-gold/90 font-semibold' : undefined}
                asChild
              >
                <Link to="/dang-ky-doanh-nghiep">Đăng ký doanh nghiệp</Link>
              </Button>
            </>
          )}
        </div>
        <Button
          variant="ghost"
          size="icon-sm"
          className={cn('ml-auto lg:hidden', isHeroTransparent && 'text-white hover:bg-white/15 hover:text-white')}
          aria-label={open ? 'Đóng menu' : 'Mở menu'}
          aria-expanded={open}
          onClick={() => setOpen((v) => !v)}
        >
          {open ? <X /> : <Menu />}
        </Button>
      </div>
      {open && (
        <div className="border-t bg-card px-4 py-3 lg:hidden">
          <nav aria-label="Điều hướng di động" className="grid gap-1">
            {links.map((link) => (
              <NavLink
                key={link.to}
                to={link.to}
                end={link.end}
                onClick={() => setOpen(false)}
                className={({ isActive }) =>
                  cn(
                    'rounded-md px-3 py-2 text-body font-medium no-underline',
                    isActive ? 'bg-accent text-primary' : 'text-foreground hover:bg-secondary',
                  )
                }
              >
                {link.label}
              </NavLink>
            ))}
            {session ? (
              <Button className="mt-2" asChild>
                <Link to="/app" onClick={() => setOpen(false)}>
                  Vào hệ thống
                </Link>
              </Button>
            ) : (
              <Button className="mt-2" asChild>
                <Link to="/dang-nhap" onClick={() => setOpen(false)}>
                  Đăng nhập
                </Link>
              </Button>
            )}
          </nav>
        </div>
      )}
    </>
  );

  const headerEl = isHome ? (
    <header
      onFocus={() => setHiddenPath(null)}
      className={cn(
        'fixed inset-x-0 top-0 z-30 transition-[transform,opacity,background-color] duration-300 ease-out will-change-transform',
        isHeroTransparent ? 'border-0 bg-transparent text-white' : 'pointer-events-none',
        isHidden ? '-translate-y-full opacity-0 pointer-events-none' : 'translate-y-0 opacity-100',
      )}
    >
      {isHeroTransparent ? (
        headerInner
      ) : (
        <div
          className={cn(
            'mx-auto w-full max-w-[1180px] 2xl:max-w-[1260px] border-x border-b border-[#b7d3ea]/80 bg-card/95 text-foreground shadow-xs backdrop-blur dark:border-border',
            !isHidden && 'pointer-events-auto',
          )}
        >
          {headerInner}
        </div>
      )}
    </header>
  ) : (
    <header
      onFocus={() => setHiddenPath(null)}
      className={cn(
        'sticky top-0 z-30 border-b bg-card/95 text-foreground shadow-xs backdrop-blur transition-[transform,opacity,background-color] duration-300 ease-out will-change-transform',
        isHidden ? '-translate-y-full opacity-0 pointer-events-none' : 'translate-y-0 opacity-100',
      )}
    >
      {headerInner}
    </header>
  );

  const mainEl = (
    <main className="flex-1">
      <Outlet />
    </main>
  );

  const footerEl = (
    <FacultyFooter
      brandTitle="Thực tập số · ĐH Đồng Tháp"
      brandDescription="Hệ thống quản lý thực tập sinh viên Trường Đại học Đồng Tháp — kết nối sinh viên, giảng viên, doanh nghiệp và chứng nhận số xác thực blockchain."
      aboutTitle="Dành cho sinh viên"
      aboutLinks={[
        { label: 'Tìm nơi thực tập', href: '/tin-thuc-tap' },
        { label: 'Đăng ký thực tập', href: '/dang-nhap' },
        { label: 'Xác minh chứng nhận', href: '/xac-minh', isBold: true },
      ]}
      coursesTitle="Dành cho doanh nghiệp"
      courses={[
        { label: 'Đăng ký tài khoản doanh nghiệp', href: '/dang-ky-doanh-nghiep' },
        { label: 'Quản lý tin tuyển dụng', href: '/dang-nhap' },
        { label: 'Xác minh chứng nhận ứng viên', href: '/xac-minh' },
      ]}
      contactTitle="Liên hệ hỗ trợ"
      addressLine1="Phòng Đào tạo · Khoa Công nghệ thông tin"
      addressLine2="783 Phạm Hữu Lầu, P.6, TP. Cao Lãnh"
      addressLine3="Tỉnh Đồng Tháp"
      phone="(0277) 3 882 225"
      phoneTel="+842773882225"
      email="thuctap@dthu.edu.vn"
      consultationText="Đăng ký đối tác doanh nghiệp"
      consultationHref="/dang-ky-doanh-nghiep"
      sitemapHref="/tin-thuc-tap"
      contactHref="/xac-minh"
      onNavigate={(href) => {
        if (href.startsWith('/')) navigate(href);
      }}
    />
  );

  return (
    <div className="flex min-h-full flex-col bg-[var(--boxed-canvas)]">
      {isHome ? (
        <>
          {headerEl}
          {mainEl}
          <div className="mx-auto w-full max-w-[1180px] 2xl:max-w-[1260px] border-x border-[#b7d3ea]/80 shadow-[0_0_32px_rgba(0,70,134,0.10)] dark:border-border">
            {footerEl}
          </div>
        </>
      ) : (
        <div className={cn(BOXED_FRAME, 'flex min-h-screen flex-col')}>
          {headerEl}
          {mainEl}
          {footerEl}
        </div>
      )}
      <ChatbotWidget />
    </div>
  );
}
