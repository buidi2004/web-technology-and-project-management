import { createBrowserRouter } from 'react-router-dom';
import { PublicLayout } from '@/layout/PublicLayout';
import { AppLayout } from '@/layout/AppLayout';
import { ProtectedRoute, RoleRoute } from '@/routes/guards';
import { LoginPage } from '@/features/public/LoginPage';
import { CompanyRegisterPage, HomePage, VerifyPage } from '@/features/public/PublicPages';
import { GalleryPage } from '@/features/public/PortalShowcasePages';
import { NewsDetailPage, NewsPage } from '@/features/public/NewsPages';
import { JobBoardPage, JobDetailPage } from '@/features/jobs/JobPages';
import { DashboardPage } from '@/features/dashboard/DashboardPage';
import { ProfilePage } from '@/features/shared/ProfilePage';
import { NotificationsPage } from '@/features/shared/NotificationsPage';
import {
  InternshipRegisterPage,
  StudentPeriodsPage,
  MyApplicationsPage,
  MyCertificatesPage,
  MyResultsPage,
  ReportsPage,
  WeeklyLogPage,
} from '@/features/student/StudentPages';
import {
  LecturerGradingPage,
  LecturerStudentDetailPage,
  LecturerStudentsPage,
  LogReviewsPage,
  OutlineReviewsPage,
} from '@/features/lecturer/LecturerPages';
import { LecturerAppointmentsPage } from '@/features/lecturer/LecturerAppointmentsPage';
import {
  EmployerCandidatesPage,
  EmployerEvaluationsPage,
  EmployerInternsPage,
  EmployerPostFormPage,
  EmployerPostsPage,
  EmployerProfilePage,
} from '@/features/employer/EmployerPages';
import { EmployerInterviewsPage, EmployerStatsPage } from '@/features/employer/EmployerExtraPages';
import {
  AdminAccountsPage,
  AdminAssignmentPage,
  AdminCertificatesPage,
  AdminCompaniesPage,
  AdminGradesPage,
  AdminPeriodsPage,
  AdminRegistrationsPage,
  AdminStatsPage,
} from '@/features/admin/AdminPages';
import { AdminAuditPage } from '@/features/admin/AuditLogPage';
import { AdminRequestsPage } from '@/features/admin/AdminRequestsPage';
import { AdminFormsPage } from '@/features/admin/AdminFormsPage';
import { AdminPortalPage } from '@/features/admin/AdminPortalPage';
import { AdminKnowledgePage } from '@/features/admin/AdminKnowledgePage';
import {
  ChangePasswordRoute,
  ForbiddenPage,
  ForgotPasswordRoute,
  LegalRoute,
  MaintenanceRoute,
  NotFoundPage,
  ResetPasswordRoute,
  ServerErrorPage,
  SignedOutRoute,
} from '@/pages/SystemPages';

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
      { path: 'dang-ky-doanh-nghiep', element: <CompanyRegisterPage /> },
    ],
  },
  { path: 'dang-nhap', element: <LoginPage /> },
  { path: 'quen-mat-khau', element: <ForgotPasswordRoute /> },
  { path: 'dat-lai-mat-khau', element: <ResetPasswordRoute /> },
  { path: 'doi-mat-khau', element: <ChangePasswordRoute /> },
  { path: 'da-dang-xuat', element: <SignedOutRoute /> },
  { path: 'bao-tri', element: <MaintenanceRoute /> },
  { path: 'dieu-khoan', element: <LegalRoute /> },
  { path: 'loi/403', element: <ForbiddenPage /> },
  { path: 'loi/500', element: <ServerErrorPage /> },
  {
    element: <ProtectedRoute />,
    children: [
      {
        path: 'app',
        element: <AppLayout />,
        children: [
          { index: true, element: <DashboardPage /> },
          // Sinh viên
          { path: 'tin-thuc-tap', element: <JobBoardPage inApp /> },
          { path: 'tin-thuc-tap/:id', element: <JobDetailPage inApp /> },
          {
            path: 'don-ung-tuyen',
            element: (
              <RoleRoute roles={['student']}>
                <MyApplicationsPage />
              </RoleRoute>
            ),
          },
          {
            path: 'dot-cua-toi',
            element: (
              <RoleRoute roles={['student']}>
                <StudentPeriodsPage />
              </RoleRoute>
            ),
          },
          {
            path: 'dang-ky',
            element: (
              <RoleRoute roles={['student']}>
                <InternshipRegisterPage />
              </RoleRoute>
            ),
          },
          {
            path: 'nhat-ky',
            element: (
              <RoleRoute roles={['student']}>
                <WeeklyLogPage />
              </RoleRoute>
            ),
          },
          {
            path: 'bao-cao',
            element: (
              <RoleRoute roles={['student']}>
                <ReportsPage />
              </RoleRoute>
            ),
          },
          {
            path: 'ket-qua',
            element: (
              <RoleRoute roles={['student']}>
                <MyResultsPage />
              </RoleRoute>
            ),
          },
          {
            path: 'chung-nhan-cua-toi',
            element: (
              <RoleRoute roles={['student']}>
                <MyCertificatesPage />
              </RoleRoute>
            ),
          },
          // Giảng viên
          {
            path: 'sinh-vien',
            element: (
              <RoleRoute roles={['lecturer']}>
                <LecturerStudentsPage />
              </RoleRoute>
            ),
          },
          {
            path: 'sinh-vien/:id',
            element: (
              <RoleRoute roles={['lecturer']}>
                <LecturerStudentDetailPage />
              </RoleRoute>
            ),
          },
          {
            path: 'de-cuong',
            element: (
              <RoleRoute roles={['lecturer']}>
                <OutlineReviewsPage />
              </RoleRoute>
            ),
          },
          {
            path: 'duyet-nhat-ky',
            element: (
              <RoleRoute roles={['lecturer']}>
                <LogReviewsPage />
              </RoleRoute>
            ),
          },
          {
            path: 'lich-hen',
            element: (
              <RoleRoute roles={['lecturer']}>
                <LecturerAppointmentsPage />
              </RoleRoute>
            ),
          },
          {
            path: 'cham-diem',
            element: (
              <RoleRoute roles={['lecturer']}>
                <LecturerGradingPage />
              </RoleRoute>
            ),
          },
          // Doanh nghiệp
          {
            path: 'tin-tuyen-dung',
            element: (
              <RoleRoute roles={['employer']}>
                <EmployerPostsPage />
              </RoleRoute>
            ),
          },
          {
            path: 'tin-tuyen-dung/moi',
            element: (
              <RoleRoute roles={['employer']}>
                <EmployerPostFormPage />
              </RoleRoute>
            ),
          },
          {
            path: 'tin-tuyen-dung/:id',
            element: (
              <RoleRoute roles={['employer']}>
                <EmployerPostFormPage />
              </RoleRoute>
            ),
          },
          {
            path: 'ung-vien',
            element: (
              <RoleRoute roles={['employer']}>
                <EmployerCandidatesPage />
              </RoleRoute>
            ),
          },
          {
            path: 'lich-phong-van',
            element: (
              <RoleRoute roles={['employer']}>
                <EmployerInterviewsPage />
              </RoleRoute>
            ),
          },
          {
            path: 'thong-ke-dn',
            element: (
              <RoleRoute roles={['employer']}>
                <EmployerStatsPage />
              </RoleRoute>
            ),
          },
          {
            path: 'thuc-tap-sinh',
            element: (
              <RoleRoute roles={['employer']}>
                <EmployerInternsPage />
              </RoleRoute>
            ),
          },
          {
            path: 'danh-gia',
            element: (
              <RoleRoute roles={['employer']}>
                <EmployerEvaluationsPage />
              </RoleRoute>
            ),
          },
          {
            path: 'doanh-nghiep',
            element: (
              <RoleRoute roles={['employer']}>
                <EmployerProfilePage />
              </RoleRoute>
            ),
          },
          // Giáo vụ
          {
            path: 'dot-thuc-tap',
            element: (
              <RoleRoute roles={['admin']}>
                <AdminPeriodsPage />
              </RoleRoute>
            ),
          },
          {
            path: 'duyet-dang-ky',
            element: (
              <RoleRoute roles={['admin']}>
                <AdminRegistrationsPage />
              </RoleRoute>
            ),
          },
          {
            path: 'duyet-doanh-nghiep',
            element: (
              <RoleRoute roles={['admin']}>
                <AdminCompaniesPage />
              </RoleRoute>
            ),
          },
          {
            path: 'phan-cong',
            element: (
              <RoleRoute roles={['admin']}>
                <AdminAssignmentPage />
              </RoleRoute>
            ),
          },
          {
            path: 'diem',
            element: (
              <RoleRoute roles={['admin']}>
                <AdminGradesPage />
              </RoleRoute>
            ),
          },
          {
            path: 'chung-nhan',
            element: (
              <RoleRoute roles={['admin']}>
                <AdminCertificatesPage />
              </RoleRoute>
            ),
          },
          {
            path: 'thong-ke',
            element: (
              <RoleRoute roles={['admin']}>
                <AdminStatsPage />
              </RoleRoute>
            ),
          },
          {
            path: 'tri-thuc-chatbot',
            element: (
              <RoleRoute roles={['admin']}>
                <AdminKnowledgePage />
              </RoleRoute>
            ),
          },
          {
            path: 'noi-dung',
            element: (
              <RoleRoute roles={['admin']}>
                <AdminPortalPage />
              </RoleRoute>
            ),
          },
          {
            path: 'yeu-cau',
            element: (
              <RoleRoute roles={['admin']}>
                <AdminRequestsPage />
              </RoleRoute>
            ),
          },
          {
            path: 'nhat-ky-he-thong',
            element: (
              <RoleRoute roles={['admin']}>
                <AdminAuditPage />
              </RoleRoute>
            ),
          },
          {
            path: 'bieu-mau',
            element: (
              <RoleRoute roles={['admin']}>
                <AdminFormsPage />
              </RoleRoute>
            ),
          },
          {
            path: 'tai-khoan',
            element: (
              <RoleRoute roles={['admin']}>
                <AdminAccountsPage />
              </RoleRoute>
            ),
          },
          // Dùng chung
          { path: 'ho-so-ca-nhan', element: <ProfilePage section="info" /> },
          { path: 'bao-mat-tai-khoan', element: <ProfilePage section="security" /> },
          { path: 'thong-bao', element: <NotificationsPage /> },
        ],
      },
    ],
  },
  { path: '*', element: <NotFoundPage /> },
]);
