import type {
  ApplicationStatus,
  CertificateStatus,
  CompanyStatus,
  InternshipStatus,
  InternshipType,
  LogStatus,
  PeriodStatus,
  PostStatus,
  ReportStatus,
  Role,
  WorkMode,
} from '@/data/types';

export function formatDate(value: string | null | undefined): string {
  if (!value) return '—';
  const d = new Date(value);
  if (Number.isNaN(d.getTime())) return '—';
  return d.toLocaleDateString('vi-VN', { day: '2-digit', month: '2-digit', year: 'numeric' });
}

export function formatShortDate(value: string | null | undefined): string {
  if (!value) return '—';
  const d = new Date(value);
  if (Number.isNaN(d.getTime())) return '—';
  return d.toLocaleDateString('vi-VN', { day: '2-digit', month: '2-digit' });
}

export function formatDateTime(value: string | null | undefined): string {
  if (!value) return '—';
  const d = new Date(value);
  if (Number.isNaN(d.getTime())) return '—';
  return d.toLocaleString('vi-VN', {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
  });
}

export function daysLeft(value: string, now = new Date()): number {
  const target = new Date(value).getTime();
  if (Number.isNaN(target)) return 0;
  return Math.ceil((target - now.getTime()) / 86_400_000);
}

export function totalWeeks(startDate: string, endDate: string): number {
  const days = Math.max(0, (new Date(endDate).getTime() - new Date(startDate).getTime()) / 86_400_000);
  return Math.max(1, Math.ceil(days / 7));
}

export function initials(name: string | undefined): string {
  return (name ?? '?')
    .split(/\s+/)
    .filter(Boolean)
    .slice(-2)
    .map((part) => part[0])
    .join('')
    .toUpperCase();
}

export const roleLabels: Record<Role, string> = {
  student: 'Sinh viên',
  lecturer: 'Giảng viên',
  employer: 'Nhà tuyển dụng',
  admin: 'Giáo vụ / Khoa',
};

export const typeLabels: Record<InternshipType, string> = {
  TTCS: 'Thực tập công sở',
  TTTN: 'Thực tập tốt nghiệp',
};

export const typeShortLabels: Record<InternshipType, string> = {
  TTCS: 'TTCS',
  TTTN: 'TTTN',
};

export const modeLabels: Record<WorkMode, string> = {
  onsite: 'Tại văn phòng',
  hybrid: 'Hybrid',
  online: 'Trực tuyến',
};

export const periodStatusLabels: Record<PeriodStatus, string> = {
  upcoming: 'Sắp mở',
  open: 'Đang mở đăng ký',
  closed: 'Đã đóng',
};

export const postStatusLabels: Record<PostStatus, string> = {
  draft: 'Nháp',
  pending: 'Chờ duyệt',
  open: 'Đang tuyển',
  full: 'Đủ chỉ tiêu',
  expired: 'Hết hạn',
  closed: 'Đã đóng',
  rejected: 'Bị từ chối',
};

export const applicationStatusLabels: Record<ApplicationStatus, string> = {
  sent: 'Đã nộp',
  review: 'Đang xem xét',
  interview: 'Phỏng vấn',
  offer: 'Đề nghị nhận',
  accepted: 'SV xác nhận',
  rejected: 'Bị từ chối',
  withdrawn: 'Đã rút',
  expired: 'Hết hạn',
};

export const internshipStatusLabels: Record<InternshipStatus, string> = {
  draft: 'Nháp',
  waiting_assignment: 'Chờ phân công nơi TT',
  pending: 'Chờ duyệt',
  revision: 'Cần bổ sung',
  approved: 'Đã duyệt',
  active: 'Đang thực tập',
  grading: 'Chờ đánh giá',
  passed: 'Hoàn thành',
  failed: 'Không đạt',
  rejected: 'Từ chối',
  cancelled: 'Đã hủy',
};

export const logStatusLabels: Record<LogStatus, string> = {
  submitted: 'Chờ nhận xét',
  late: 'Nộp trễ',
  approved: 'Đạt',
  revision: 'Cần bổ sung',
  confirmed: 'Đã xác nhận',
};

export const reportStatusLabels: Record<ReportStatus, string> = {
  pending: 'Chờ duyệt',
  approved: 'Đã duyệt',
  revision: 'Yêu cầu sửa',
  locked: 'Đã khóa',
};

export const certificateStatusLabels: Record<CertificateStatus, string> = {
  queued: 'Chờ ghi',
  sent: 'Đã gửi',
  confirmed: 'Đã xác nhận',
  failed: 'Lỗi',
  revoked: 'Đã thu hồi',
};

export const companyStatusLabels: Record<CompanyStatus, string> = {
  pending: 'Chờ xác thực',
  verified: 'Đã xác thực',
  locked: 'Đã khóa',
  rejected: 'Bị từ chối',
};

export const evaluationRoleLabels = {
  company: 'Doanh nghiệp',
  lecturer: 'Giảng viên hướng dẫn',
  reviewer: 'Giảng viên phản biện',
} as const;

export function formatScore(score: number | undefined): string {
  return score === undefined || score === null ? '—' : score.toFixed(1);
}

export function fileSizeLabel(name: string): string {
  return name.replace(/\.(pdf|docx?|jpe?g|png)$/i, '').replaceAll('_', ' ');
}
