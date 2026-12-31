import type {
  InternshipStatus,
  InternshipType,
  Role,
  VerificationOutcome,
  WeeklyLogStatus,
} from '../api/types';

export const roleLabels: Record<Role, string> = {
  Student: 'Sinh viên',
  Lecturer: 'Giảng viên',
  CompanyMember: 'Doanh nghiệp',
  Admin: 'Giáo vụ Khoa',
};

export const internshipTypeLabels: Record<InternshipType, string> = {
  Ttcs: 'Thực tập công sở (TTCS)',
  Tttn: 'Thực tập tốt nghiệp (TTTN)',
};

export const internshipStatusLabels: Record<InternshipStatus, string> = {
  Draft: 'Bản nháp',
  Pending: 'Chờ duyệt',
  NeedsRevision: 'Cần bổ sung',
  Approved: 'Đã duyệt',
  Active: 'Đang thực tập',
  Grading: 'Đang chấm điểm',
  Passed: 'Đạt thực tập',
  Failed: 'Chưa đạt',
  Rejected: 'Từ chối',
  Cancelled: 'Đã hủy',
};

export const internshipStatusTones: Record<
  InternshipStatus,
  'green' | 'blue' | 'amber' | 'red' | 'gray' | 'purple'
> = {
  Draft: 'gray',
  Pending: 'amber',
  NeedsRevision: 'amber',
  Approved: 'blue',
  Active: 'blue',
  Grading: 'purple',
  Passed: 'green',
  Failed: 'red',
  Rejected: 'red',
  Cancelled: 'gray',
};

export const weeklyLogStatusLabels: Record<WeeklyLogStatus, string> = {
  Submitted: 'Chờ nhận xét',
  Late: 'Nộp trễ',
  Approved: 'Đã duyệt',
  NeedsRevision: 'Cần chỉnh sửa',
};

export const verificationOutcomeLabels: Record<VerificationOutcome, string> = {
  Valid: 'Chứng nhận hợp lệ trên Blockchain',
  Revoked: 'Chứng nhận đã bị thu hồi',
  Mismatch: 'Sai lệch mã băm SHA-256',
  NotFound: 'Không tìm thấy trên chuỗi phát hành',
};

const pad = (value: number) => String(value).padStart(2, '0');

export function formatDate(value: string | null | undefined): string {
  if (!value) return '—';
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return '—';
  return `${pad(date.getDate())}/${pad(date.getMonth() + 1)}/${date.getFullYear()}`;
}

export function formatDateTime(value: string | null | undefined): string {
  if (!value) return '—';
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return '—';

  return `${pad(date.getDate())}/${pad(date.getMonth() + 1)}/${date.getFullYear()} ${pad(
    date.getHours(),
  )}:${pad(date.getMinutes())}`;
}

export function formatScore(score: number | null | undefined): string {
  if (score === null || score === undefined) return 'Chưa công bố';
  return `${score.toFixed(2)} / 10`;
}
