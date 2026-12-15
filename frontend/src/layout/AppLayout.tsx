import { useMemo, useState } from 'react';
import { Link, Outlet, useLocation, useNavigate } from 'react-router-dom';
import {
  Award,
  BarChart3,
  Bell,
  BriefcaseBusiness,
  Building2,
  CalendarRange,
  ClipboardCheck,
  ClipboardList,
  GraduationCap,
  House,
  LayoutDashboard,
  Megaphone,
  ScrollText,
  ShieldCheck,
  UserCheck,
  UserRound,
} from 'lucide-react';
import { AppLayout as KitAppLayout, type AppLayoutGroup } from '@/components/blocks/app-layout';
import { AccountMenuItems, SignOutDialog } from '@/components/blocks/auth';
import { DthuLogo } from '@/components/DthuLogo';
import { useStore } from '@/data/store';
import { roleLabels } from '@/lib/format';
import { useTheme } from '@/lib/theme';
import { ChatbotWidget } from '@/features/chatbot/ChatbotWidget';

function Brand({ wide = false }: { wide?: boolean }) {
  return (
    <Link
      to="/"
      title="Về trang chủ công khai"
      className="flex min-w-0 items-center gap-2.5 no-underline transition-opacity hover:opacity-85"
    >
      <DthuLogo className="size-8" />
      {wide && (
        <span className="min-w-0 leading-tight">
          <strong className="block truncate text-body font-bold text-foreground">Thực tập số</strong>
          <small className="block truncate text-micro text-muted-foreground">ĐH Đồng Tháp</small>
        </span>
      )}
    </Link>
  );
}

function buildNav(role: string | undefined): AppLayoutGroup[] {
  if (role === 'student') {
    return [
      {
        id: 'tong-quan',
        label: 'Tổng quan',
        icon: <LayoutDashboard />,
        items: [{ label: 'Tổng quan', to: '/app' }],
      },
      {
        id: 'tim-noi-thuc-tap',
        label: 'Tìm nơi thực tập',
        icon: <BriefcaseBusiness />,
        section: 'Đăng ký thực tập',
        items: [
          { label: 'Tin thực tập', to: '/app/tin-thuc-tap' },
          { label: 'Đơn ứng tuyển', to: '/app/don-ung-tuyen' },
          { label: 'Đợt thực tập', to: '/app/dot-cua-toi' },
          { label: 'Đăng ký thực tập', to: '/app/dang-ky' },
        ],
      },
      {
        id: 'qua-trinh',
        label: 'Quá trình thực tập',
        icon: <ClipboardCheck />,
        section: 'Trong đợt',
        items: [
          { label: 'Nhật ký tuần', to: '/app/nhat-ky' },
          { label: 'Báo cáo & đề cương', to: '/app/bao-cao' },
          { label: 'Kết quả thực tập', to: '/app/ket-qua' },
          { label: 'Chứng nhận số', to: '/app/chung-nhan-cua-toi' },
        ],
      },
      {
        id: 'ca-nhan',
        label: 'Cá nhân',
        icon: <UserRound />,
        section: 'Tài khoản',
        items: [
          { label: 'Hồ sơ & CV', to: '/app/ho-so-ca-nhan' },
          { label: 'Thông báo', to: '/app/thong-bao' },
        ],
      },
    ];
  }

  if (role === 'lecturer') {
    return [
      {
        id: 'gv-tong-quan',
        label: 'Tổng quan',
        icon: <LayoutDashboard />,
        items: [{ label: 'Tổng quan', to: '/app' }],
      },
      {
        id: 'gv-huong-dan',
        label: 'Hướng dẫn',
        icon: <GraduationCap />,
        section: 'Giảng viên',
        items: [
          { label: 'Sinh viên hướng dẫn', to: '/app/sinh-vien' },
          { label: 'Duyệt đề cương', to: '/app/de-cuong' },
          { label: 'Nhật ký chờ xem', to: '/app/duyet-nhat-ky' },
          { label: 'Lịch hẹn & biên bản', to: '/app/lich-hen' },
          { label: 'Chấm điểm', to: '/app/cham-diem' },
        ],
      },
      {
        id: 'gv-ca-nhan',
        label: 'Cá nhân',
        icon: <UserRound />,
        section: 'Tài khoản',
        items: [
          { label: 'Thông tin cá nhân', to: '/app/ho-so-ca-nhan' },
          { label: 'Thông báo', to: '/app/thong-bao' },
        ],
      },
    ];
  }

  if (role === 'employer') {
    return [
      {
        id: 'ntd-tong-quan',
        label: 'Tổng quan',
        icon: <LayoutDashboard />,
        items: [{ label: 'Tổng quan', to: '/app' }],
      },
      {
        id: 'ntd-tuyen-dung',
        label: 'Tuyển dụng',
        icon: <Megaphone />,
        section: 'Doanh nghiệp',
        items: [
          { label: 'Tin tuyển dụng', to: '/app/tin-tuyen-dung' },
          { label: 'Ứng viên', to: '/app/ung-vien' },
          { label: 'Lịch phỏng vấn', to: '/app/lich-phong-van' },
          { label: 'Thực tập sinh', to: '/app/thuc-tap-sinh' },
          { label: 'Đánh giá thực tập sinh', to: '/app/danh-gia' },
          { label: 'Thống kê tuyển dụng', to: '/app/thong-ke-dn' },
        ],
      },
      {
        id: 'ntd-ho-so',
        label: 'Hồ sơ doanh nghiệp',
        icon: <Building2 />,
        section: 'Tài khoản',
        items: [
          { label: 'Hồ sơ doanh nghiệp', to: '/app/doanh-nghiep' },
          { label: 'Thông báo', to: '/app/thong-bao' },
        ],
      },
    ];
  }

  return [
    {
      id: 'admin-tong-quan',
      label: 'Tổng quan',
      icon: <LayoutDashboard />,
      items: [{ label: 'Tổng quan', to: '/app' }],
    },
    {
      id: 'admin-dieu-hanh',
      label: 'Điều hành đợt',
      icon: <CalendarRange />,
      section: 'Giáo vụ',
      items: [
        { label: 'Đợt thực tập', to: '/app/dot-thuc-tap' },
        { label: 'Duyệt đăng ký', to: '/app/duyet-dang-ky' },
        { label: 'Yêu cầu đổi / hủy', to: '/app/yeu-cau' },
        { label: 'Doanh nghiệp & tin', to: '/app/duyet-doanh-nghiep' },
        { label: 'Phân công GVHD', to: '/app/phan-cong' },
      ],
    },
    {
      id: 'admin-ket-qua',
      label: 'Kết quả & chứng nhận',
      icon: <Award />,
      section: 'Chất lượng',
      items: [
        { label: 'Điểm & công bố', to: '/app/diem' },
        { label: 'Chứng nhận blockchain', to: '/app/chung-nhan' },
      ],
    },
    {
      id: 'admin-he-thong',
      label: 'Báo cáo & hệ thống',
      icon: <BarChart3 />,
      section: 'Quản trị',
      items: [
        { label: 'Thống kê', to: '/app/thong-ke' },
        { label: 'Tri thức Chatbot (RAG)', to: '/app/tri-thuc-chatbot' },
        { label: 'Tin tức & Hình ảnh', to: '/app/noi-dung' },
        { label: 'Biểu mẫu', to: '/app/bieu-mau' },
        { label: 'Nhật ký hệ thống', to: '/app/nhat-ky-he-thong' },
        { label: 'Tài khoản & vai trò', to: '/app/tai-khoan' },
        { label: 'Thông báo', to: '/app/thong-bao' },
        { label: 'Thông tin cá nhân', to: '/app/ho-so-ca-nhan' },
      ],
    },
  ];
}

export function AppLayout() {
  const { session, state, logout } = useStore();
  const navigate = useNavigate();
  const location = useLocation();
  const { dark, toggle } = useTheme();
  const [confirmSignOut, setConfirmSignOut] = useState(false);

  const nav = useMemo(() => buildNav(session?.role), [session?.role]);
  const unreadCount = useMemo(
    () => state.notifications.filter((n) => n.userId === session?.userId && !n.read).length,
    [state.notifications, session?.userId],
  );

  const displayName = useMemo(() => {
    if (!session) return '';
    if (session.role === 'student') {
      return state.students.find((s) => s.id === session.userId)?.name ?? session.name;
    }
    if (session.role === 'lecturer') {
      return state.lecturers.find((l) => l.id === session.userId)?.name ?? session.name;
    }
    if (session.role === 'employer') {
      const company = state.companies.find((c) => c.id === session.userId);
      return company ? `${session.name} · ${company.shortName}` : session.name;
    }
    return session.name;
  }, [session, state.students, state.lecturers, state.companies]);

  const username = useMemo(() => {
    if (!session) return '';
    if (session.role === 'student') {
      return state.students.find((s) => s.id === session.userId)?.code ?? session.username;
    }
    if (session.role === 'lecturer') {
      return state.lecturers.find((l) => l.id === session.userId)?.code ?? session.username;
    }
    if (session.role === 'employer') {
      return state.companies.find((c) => c.id === session.userId)?.shortName ?? session.username;
    }
    return session.username;
  }, [session, state.students, state.lecturers, state.companies]);

  function signOut() {
    logout();
    setConfirmSignOut(false);
    navigate('/da-dang-xuat', { replace: true });
  }

  const homeIcon = <House />;

  return (
    <>
      <KitAppLayout
        nav={nav}
        route={location.pathname}
        onNavigate={(to) => navigate(to)}
        homeRoute="/app"
        homeIcon={homeIcon}
        brand={<Brand />}
        brandWide={<Brand wide />}
        defaultMenuExpanded
        searchPlaceholder="Tìm sinh viên, tin tuyển dụng..."
        user={{ name: displayName, username, initials: displayName.split(/\s+/).slice(-2).map((p) => p[0]).join('').toUpperCase() }}
        userMenu={
          <AccountMenuItems
            name={`${displayName} · ${session ? roleLabels[session.role] : ''}`}
            onProfile={() => navigate('/app/ho-so-ca-nhan')}
            onSecurity={() => navigate('/app/bao-mat-tai-khoan')}
            dark={dark}
            onToggleTheme={toggle}
            onSignOut={() => setConfirmSignOut(true)}
          />
        }
        shortcuts={[
          { to: '/', label: 'Trang chủ', icon: <House /> },
          { to: '/app', label: 'Tổng quan', icon: <LayoutDashboard /> },
          { to: '/app/thong-bao', label: 'Thông báo', icon: <Bell />, badge: unreadCount || undefined },
          ...(session?.role === 'student'
            ? [{ to: '/app/nhat-ky', label: 'Nhật ký tuần', icon: <ScrollText /> }]
            : session?.role === 'lecturer'
              ? [{ to: '/app/duyet-nhat-ky', label: 'Nhật ký chờ xem', icon: <ClipboardList /> }]
              : session?.role === 'employer'
                ? [{ to: '/app/ung-vien', label: 'Ứng viên', icon: <UserCheck /> }]
                : [
                    { to: '/app/duyet-dang-ky', label: 'Duyệt đăng ký', icon: <ClipboardCheck /> },
                    { to: '/app/chung-nhan', label: 'Chứng nhận', icon: <ShieldCheck /> },
                  ]),
        ]}
        routeTitle={(to) => {
          if (to.startsWith('/app/tin-thuc-tap/')) return 'Chi tiết tin thực tập';
          if (to.startsWith('/app/sinh-vien/')) return 'Chi tiết sinh viên';
          if (to === '/app/tin-tuyen-dung/moi') return 'Đăng tin tuyển dụng';
          if (to === '/app/ho-so-ca-nhan') return 'Thông tin cá nhân';
          if (to === '/app/bao-mat-tai-khoan') return 'Bảo mật tài khoản';
          if (to === '/app/thong-bao') return 'Thông báo';
          if (to === '/app/noi-dung') return 'Tin tức & Hình ảnh';
          if (to === '/app/nhat-ky-he-thong') return 'Nhật ký hệ thống';
          if (to === '/app/bieu-mau') return 'Biểu mẫu';
          if (to === '/app/yeu-cau') return 'Yêu cầu đổi / hủy';
          if (to === '/app/tri-thuc-chatbot') return 'Tri thức Chatbot (RAG)';
          if (to === '/app/lich-hen') return 'Lịch hẹn & biên bản';
          if (to === '/app/lich-phong-van') return 'Lịch phỏng vấn';
          if (to === '/app/thong-ke-dn') return 'Thống kê tuyển dụng';
          if (to === '/app/dot-cua-toi') return 'Đợt thực tập';
          return undefined;
        }}
      >
        <Outlet />
      </KitAppLayout>

      <SignOutDialog open={confirmSignOut} onOpenChange={setConfirmSignOut} onConfirm={signOut} />
      <ChatbotWidget />
    </>
  );
}
