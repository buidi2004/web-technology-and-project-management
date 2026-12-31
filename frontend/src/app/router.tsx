import { lazy, Suspense, type ReactNode } from 'react';
import { createBrowserRouter } from 'react-router-dom';
import { PublicLayout } from '@/layout/PublicLayout';
import { AppLayout } from '@/layout/AppLayout';
import { ProtectedRoute, RoleRoute } from '@/routes/guards';
import { CompanyReviewPage } from '@/features/public/CompanyReviewPage';
import { LoginPage } from '@/features/public/LoginPage';
import { CompanyRegisterPage, HomePage, VerifyPage } from '@/features/public/PublicPages';
import { GalleryPage } from '@/features/public/PortalShowcasePages';
import { NewsDetailPage, NewsPage } from '@/features/public/NewsPages';
import { JobBoardPage, JobDetailPage } from '@/features/jobs/JobPages';
const DashboardPage = lazy(() =>
  import('@/features/dashboard/DashboardPage').then((m) => ({ default: m.DashboardPage })),
);
const ProfilePage = lazy(() => import('@/features/shared/ProfilePage').then((m) => ({ default: m.ProfilePage })));
const NotificationsPage = lazy(() =>
  import('@/features/shared/NotificationsPage').then((m) => ({ default: m.NotificationsPage })),
);

const InternshipRegisterPage = lazy(() =>
  import('@/features/student/StudentPages').then((m) => ({ default: m.InternshipRegisterPage })),
);
const StudentPeriodsPage = lazy(() =>
  import('@/features/student/StudentPages').then((m) => ({ default: m.StudentPeriodsPage })),
);
const MyApplicationsPage = lazy(() =>
  import('@/features/student/StudentPages').then((m) => ({ default: m.MyApplicationsPage })),
);
const MyCertificatesPage = lazy(() =>
  import('@/features/student/StudentPages').then((m) => ({ default: m.MyCertificatesPage })),
);
const MyResultsPage = lazy(() =>
  import('@/features/student/StudentPages').then((m) => ({ default: m.MyResultsPage })),
);
const ReportsPage = lazy(() =>
  import('@/features/student/StudentPages').then((m) => ({ default: m.ReportsPage })),
);
const WeeklyLogPage = lazy(() =>
  import('@/features/student/StudentPages').then((m) => ({ default: m.WeeklyLogPage })),
);

const LecturerGradingPage = lazy(() =>
  import('@/features/lecturer/LecturerPages').then((m) => ({ default: m.LecturerGradingPage })),
);
const LecturerStudentDetailPage = lazy(() =>
  import('@/features/lecturer/LecturerPages').then((m) => ({ default: m.LecturerStudentDetailPage })),
);
const LecturerStudentsPage = lazy(() =>
  import('@/features/lecturer/LecturerPages').then((m) => ({ default: m.LecturerStudentsPage })),
);
const LogReviewsPage = lazy(() =>
  import('@/features/lecturer/LecturerPages').then((m) => ({ default: m.LogReviewsPage })),
);
const OutlineReviewsPage = lazy(() =>
  import('@/features/lecturer/LecturerPages').then((m) => ({ default: m.OutlineReviewsPage })),
);
const LecturerAppointmentsPage = lazy(() =>
  import('@/features/lecturer/LecturerAppointmentsPage').then((m) => ({ default: m.LecturerAppointmentsPage })),
);

const EmployerCandidatesPage = lazy(() =>
  import('@/features/employer/EmployerPages').then((m) => ({ default: m.EmployerCandidatesPage })),
);
const EmployerEvaluationsPage = lazy(() =>
  import('@/features/employer/EmployerPages').then((m) => ({ default: m.EmployerEvaluationsPage })),
);
const EmployerInternsPage = lazy(() =>
  import('@/features/employer/EmployerPages').then((m) => ({ default: m.EmployerInternsPage })),
);
const EmployerPostFormPage = lazy(() =>
  import('@/features/employer/EmployerPages').then((m) => ({ default: m.EmployerPostFormPage })),
);
const EmployerPostsPage = lazy(() =>
  import('@/features/employer/EmployerPages').then((m) => ({ default: m.EmployerPostsPage })),
);
const EmployerProfilePage = lazy(() =>
  import('@/features/employer/EmployerPages').then((m) => ({ default: m.EmployerProfilePage })),
);
const EmployerInterviewsPage = lazy(() =>
  import('@/features/employer/EmployerExtraPages').then((m) => ({ default: m.EmployerInterviewsPage })),
);
const EmployerStatsPage = lazy(() =>
  import('@/features/employer/EmployerExtraPages').then((m) => ({ default: m.EmployerStatsPage })),
);

const AdminAccountsPage = lazy(() =>
  import('@/features/admin/AdminPages').then((m) => ({ default: m.AdminAccountsPage })),
);
const AdminAssignmentPage = lazy(() =>
  import('@/features/admin/AdminPages').then((m) => ({ default: m.AdminAssignmentPage })),
);
const AdminCertificatesPage = lazy(() =>
  import('@/features/admin/AdminPages').then((m) => ({ default: m.AdminCertificatesPage })),
);
const AdminCompaniesPage = lazy(() =>
  import('@/features/admin/AdminPages').then((m) => ({ default: m.AdminCompaniesPage })),
);
const AdminGradesPage = lazy(() =>
  import('@/features/admin/AdminPages').then((m) => ({ default: m.AdminGradesPage })),
);
const AdminPeriodsPage = lazy(() =>
  import('@/features/admin/AdminPages').then((m) => ({ default: m.AdminPeriodsPage })),
);
const AdminRegistrationsPage = lazy(() =>
  import('@/features/admin/AdminPages').then((m) => ({ default: m.AdminRegistrationsPage })),
);
const AdminStatsPage = lazy(() =>
  import('@/features/admin/AdminPages').then((m) => ({ default: m.AdminStatsPage })),
);
const AdminAuditPage = lazy(() =>
  import('@/features/admin/AuditLogPage').then((m) => ({ default: m.AdminAuditPage })),
);
const AdminRequestsPage = lazy(() =>
  import('@/features/admin/AdminRequestsPage').then((m) => ({ default: m.AdminRequestsPage })),
);
const AdminFormsPage = lazy(() =>
  import('@/features/admin/AdminFormsPage').then((m) => ({ default: m.AdminFormsPage })),
);
const AdminPortalPage = lazy(() =>
  import('@/features/admin/AdminPortalPage').then((m) => ({ default: m.AdminPortalPage })),
);
const AdminKnowledgePage = lazy(() =>
  import('@/features/admin/AdminKnowledgePage').then((m) => ({ default: m.AdminKnowledgePage })),
);

const ChangePasswordRoute = lazy(() =>
  import('@/pages/SystemPages').then((m) => ({ default: m.ChangePasswordRoute })),
);
const ForbiddenPage = lazy(() => import('@/pages/SystemPages').then((m) => ({ default: m.ForbiddenPage })));
const ForgotPasswordRoute = lazy(() =>
  import('@/pages/SystemPages').then((m) => ({ default: m.ForgotPasswordRoute })),
);
const LegalRoute = lazy(() => import('@/pages/SystemPages').then((m) => ({ default: m.LegalRoute })));
const MaintenanceRoute = lazy(() =>
  import('@/pages/SystemPages').then((m) => ({ default: m.MaintenanceRoute })),
);
const NotFoundPage = lazy(() => import('@/pages/SystemPages').then((m) => ({ default: m.NotFoundPage })));
const ResetPasswordRoute = lazy(() =>
  import('@/pages/SystemPages').then((m) => ({ default: m.ResetPasswordRoute })),
);
const ServerErrorPage = lazy(() => import('@/pages/SystemPages').then((m) => ({ default: m.ServerErrorPage })));
const SignedOutRoute = lazy(() => import('@/pages/SystemPages').then((m) => ({ default: m.SignedOutRoute })));

const withSuspense = (node: ReactNode) => (
  <Suspense
    fallback={
      <div className="flex min-h-[240px] items-center justify-center p-8 text-sm text-muted-foreground">
        Đang tải trang…
      </div>
    }
  >
    {node}
  </Suspense>
);

export const router = createBrowserRouter([
  {
    element: <PublicLayout />,
    children: [
      { index: true, element: <HomePage /> },
      { path: 'tin-thuc-tap', element: <JobBoardPage inApp={false} /> },
      { path: 'tin-thuc-tap/:id', element: <JobDetailPage inApp={false} /> },
      { path: 'tin-tuc', element: <NewsPage /> },
      { path: 'tin-tuc/:id', element: <NewsDetailPage /> },
      { path: 'thu-vien-anh', element: <GalleryPage /> },
      { path: 'xac-minh', element: <VerifyPage /> },
      // Đường dẫn trong QR/VerifyUrl của backend: /verify?recordId=...
      { path: 'verify', element: <VerifyPage /> },
      { path: 'tra-cuu-doanh-nghiep', element: <CompanyReviewPage /> },
      { path: 'dang-ky-doanh-nghiep', element: <CompanyRegisterPage /> },
    ],
  },
  { path: 'dang-nhap', element: <LoginPage /> },
  { path: 'quen-mat-khau', element: withSuspense(<ForgotPasswordRoute />) },
  { path: 'dat-lai-mat-khau', element: withSuspense(<ResetPasswordRoute />) },
  { path: 'doi-mat-khau', element: withSuspense(<ChangePasswordRoute />) },
  { path: 'da-dang-xuat', element: withSuspense(<SignedOutRoute />) },
  { path: 'bao-tri', element: withSuspense(<MaintenanceRoute />) },
  { path: 'dieu-khoan', element: withSuspense(<LegalRoute />) },
  { path: 'loi/403', element: withSuspense(<ForbiddenPage />) },
  { path: 'loi/500', element: withSuspense(<ServerErrorPage />) },
  {
    element: <ProtectedRoute />,
    children: [
      {
        path: 'app',
        element: <AppLayout />,
        children: [
          { index: true, element: withSuspense(<DashboardPage />) },
          // Sinh viên
          { path: 'tin-thuc-tap', element: <JobBoardPage inApp /> },
          { path: 'tin-thuc-tap/:id', element: <JobDetailPage inApp /> },
          {
            path: 'don-ung-tuyen',
            element: (
              <RoleRoute roles={['student']}>
                {withSuspense(<MyApplicationsPage />)}
              </RoleRoute>
            ),
          },
          {
            path: 'dot-cua-toi',
            element: (
              <RoleRoute roles={['student']}>
                {withSuspense(<StudentPeriodsPage />)}
              </RoleRoute>
            ),
          },
          {
            path: 'dang-ky',
            element: (
              <RoleRoute roles={['student']}>
                {withSuspense(<InternshipRegisterPage />)}
              </RoleRoute>
            ),
          },
          {
            path: 'nhat-ky',
            element: (
              <RoleRoute roles={['student']}>
                {withSuspense(<WeeklyLogPage />)}
              </RoleRoute>
            ),
          },
          {
            path: 'bao-cao',
            element: (
              <RoleRoute roles={['student']}>
                {withSuspense(<ReportsPage />)}
              </RoleRoute>
            ),
          },
          {
            path: 'ket-qua',
            element: (
              <RoleRoute roles={['student']}>
                {withSuspense(<MyResultsPage />)}
              </RoleRoute>
            ),
          },
          {
            path: 'chung-nhan-cua-toi',
            element: (
              <RoleRoute roles={['student']}>
                {withSuspense(<MyCertificatesPage />)}
              </RoleRoute>
            ),
          },
          // Giảng viên
          {
            path: 'sinh-vien',
            element: (
              <RoleRoute roles={['lecturer']}>
                {withSuspense(<LecturerStudentsPage />)}
              </RoleRoute>
            ),
          },
          {
            path: 'sinh-vien/:id',
            element: (
              <RoleRoute roles={['lecturer']}>
                {withSuspense(<LecturerStudentDetailPage />)}
              </RoleRoute>
            ),
          },
          {
            path: 'de-cuong',
            element: (
              <RoleRoute roles={['lecturer']}>
                {withSuspense(<OutlineReviewsPage />)}
              </RoleRoute>
            ),
          },
          {
            path: 'duyet-nhat-ky',
            element: (
              <RoleRoute roles={['lecturer']}>
                {withSuspense(<LogReviewsPage />)}
              </RoleRoute>
            ),
          },
          {
            path: 'lich-hen',
            element: (
              <RoleRoute roles={['lecturer']}>
                {withSuspense(<LecturerAppointmentsPage />)}
              </RoleRoute>
            ),
          },
          {
            path: 'cham-diem',
            element: (
              <RoleRoute roles={['lecturer']}>
                {withSuspense(<LecturerGradingPage />)}
              </RoleRoute>
            ),
          },
          // Doanh nghiệp
          {
            path: 'tin-tuyen-dung',
            element: (
              <RoleRoute roles={['employer']}>
                {withSuspense(<EmployerPostsPage />)}
              </RoleRoute>
            ),
          },
          {
            path: 'tin-tuyen-dung/moi',
            element: (
              <RoleRoute roles={['employer']}>
                {withSuspense(<EmployerPostFormPage />)}
              </RoleRoute>
            ),
          },
          {
            path: 'tin-tuyen-dung/:id',
            element: (
              <RoleRoute roles={['employer']}>
                {withSuspense(<EmployerPostFormPage />)}
              </RoleRoute>
            ),
          },
          {
            path: 'ung-vien',
            element: (
              <RoleRoute roles={['employer']}>
                {withSuspense(<EmployerCandidatesPage />)}
              </RoleRoute>
            ),
          },
          {
            path: 'lich-phong-van',
            element: (
              <RoleRoute roles={['employer']}>
                {withSuspense(<EmployerInterviewsPage />)}
              </RoleRoute>
            ),
          },
          {
            path: 'thong-ke-dn',
            element: (
              <RoleRoute roles={['employer']}>
                {withSuspense(<EmployerStatsPage />)}
              </RoleRoute>
            ),
          },
          {
            path: 'thuc-tap-sinh',
            element: (
              <RoleRoute roles={['employer']}>
                {withSuspense(<EmployerInternsPage />)}
              </RoleRoute>
            ),
          },
          {
            path: 'danh-gia',
            element: (
              <RoleRoute roles={['employer']}>
                {withSuspense(<EmployerEvaluationsPage />)}
              </RoleRoute>
            ),
          },
          {
            path: 'doanh-nghiep',
            element: (
              <RoleRoute roles={['employer']}>
                {withSuspense(<EmployerProfilePage />)}
              </RoleRoute>
            ),
          },
          // Giáo vụ
          {
            path: 'dot-thuc-tap',
            element: (
              <RoleRoute roles={['admin']}>
                {withSuspense(<AdminPeriodsPage />)}
              </RoleRoute>
            ),
          },
          {
            path: 'duyet-dang-ky',
            element: (
              <RoleRoute roles={['admin']}>
                {withSuspense(<AdminRegistrationsPage />)}
              </RoleRoute>
            ),
          },
          {
            path: 'duyet-doanh-nghiep',
            element: (
              <RoleRoute roles={['admin']}>
                {withSuspense(<AdminCompaniesPage />)}
              </RoleRoute>
            ),
          },
          {
            path: 'phan-cong',
            element: (
              <RoleRoute roles={['admin']}>
                {withSuspense(<AdminAssignmentPage />)}
              </RoleRoute>
            ),
          },
          {
            path: 'diem',
            element: (
              <RoleRoute roles={['admin']}>
                {withSuspense(<AdminGradesPage />)}
              </RoleRoute>
            ),
          },
          {
            path: 'chung-nhan',
            element: (
              <RoleRoute roles={['admin']}>
                {withSuspense(<AdminCertificatesPage />)}
              </RoleRoute>
            ),
          },
          {
            path: 'thong-ke',
            element: (
              <RoleRoute roles={['admin']}>
                {withSuspense(<AdminStatsPage />)}
              </RoleRoute>
            ),
          },
          {
            path: 'tri-thuc-chatbot',
            element: (
              <RoleRoute roles={['admin']}>
                {withSuspense(<AdminKnowledgePage />)}
              </RoleRoute>
            ),
          },
          {
            path: 'noi-dung',
            element: (
              <RoleRoute roles={['admin']}>
                {withSuspense(<AdminPortalPage />)}
              </RoleRoute>
            ),
          },
          {
            path: 'yeu-cau',
            element: (
              <RoleRoute roles={['admin']}>
                {withSuspense(<AdminRequestsPage />)}
              </RoleRoute>
            ),
          },
          {
            path: 'nhat-ky-he-thong',
            element: (
              <RoleRoute roles={['admin']}>
                {withSuspense(<AdminAuditPage />)}
              </RoleRoute>
            ),
          },
          {
            path: 'bieu-mau',
            element: (
              <RoleRoute roles={['admin']}>
                {withSuspense(<AdminFormsPage />)}
              </RoleRoute>
            ),
          },
          {
            path: 'tai-khoan',
            element: (
              <RoleRoute roles={['admin']}>
                {withSuspense(<AdminAccountsPage />)}
              </RoleRoute>
            ),
          },
          // Dùng chung
          { path: 'ho-so-ca-nhan', element: withSuspense(<ProfilePage section="info" />) },
          { path: 'bao-mat-tai-khoan', element: withSuspense(<ProfilePage section="security" />) },
          { path: 'thong-bao', element: withSuspense(<NotificationsPage />) },
        ],
      },
    ],
  },
  { path: '*', element: withSuspense(<NotFoundPage />) },
]);
