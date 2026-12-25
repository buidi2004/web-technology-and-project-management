export type Role = 'Student' | 'Lecturer' | 'CompanyMember' | 'Admin';
export type InternshipType = 'Ttcs' | 'Tttn';
export type PeriodStatus = 'Draft' | 'Open' | 'Closed';
export type InternshipStatus =
  | 'Draft'
  | 'Pending'
  | 'NeedsRevision'
  | 'Approved'
  | 'Active'
  | 'Grading'
  | 'Passed'
  | 'Failed'
  | 'Rejected'
  | 'Cancelled';
export type WeeklyLogStatus = 'Submitted' | 'Late' | 'Approved' | 'NeedsRevision';
export type VerificationOutcome = 'Valid' | 'Revoked' | 'Mismatch' | 'NotFound';

export interface StudentInfo {
  studentCode: string;
  className: string;
  major: string;
  credits: number;
  hasPassedTtcs: boolean;
  skills?: string | null;
  bio?: string | null;
  cvUrl?: string | null;
  cvShareConsent: boolean;
}

export interface LecturerInfo {
  lecturerCode: string;
  department: string;
  specialization?: string | null;
  maxStudents: number;
}

export interface CompanyInfo {
  id: string;
  name: string;
  memberRole: string;
  verifyStatus: string;
}

export interface User {
  id: string;
  email: string;
  username: string;
  fullName: string;
  phone?: string | null;
  role: Role;
  status: string;
  student?: StudentInfo | null;
  lecturer?: LecturerInfo | null;
  company?: CompanyInfo | null;
}

export interface AuthResponse {
  accessToken: string;
  expiresAt: string;
  user: User;
}

export interface RegisterCompanyPayload {
  taxCode: string;
  name: string;
  address: string;
  representativeName: string;
  contactEmail: string;
  contactPhone?: string;
  industry?: string;
  proofDocumentUrl: string;
  fullName: string;
  email: string;
  password: string;
  position?: string;
}

export interface PortalNewsDto {
  id: string;
  title: string;
  category: string;
  summary: string;
  content: string;
  imageUrl?: string | null;
  publishedAt: string;
  isPublished: boolean;
  isFeatured: boolean;
  authorName: string;
}

export interface GalleryPhotoDto {
  id: string;
  title: string;
  category: string;
  caption: string;
  imageUrl: string;
  takenAt?: string | null;
  isPublished: boolean;
  sortOrder: number;
}

export interface PublicPortalStatsDto {
  verifiedCompanies: number;
  openJobs: number;
  activeInternships: number;
  completedInternships: number;
  onTrackRatePercent: number;
  kbDocumentCount: number;
}

export interface PublicPortalDto {
  news: PortalNewsDto[];
  gallery: GalleryPhotoDto[];
  stats: PublicPortalStatsDto;
}

export interface PeriodDto {
  id: string;
  name: string;
  type: InternshipType;
  status: PeriodStatus;
  registerStart: string;
  registerEnd: string;
  startDate: string;
  endDate: string;
  reportDeadline: string;
  gradingDeadline: string;
}

export interface InternshipDto {
  id: string;
  periodId: string;
  periodName: string;
  internshipType: InternshipType;
  studentId: string;
  studentCode: string;
  studentName: string;
  studentClass?: string | null;
  studentMajor?: string | null;
  source: string;
  status: InternshipStatus;
  companyId?: string | null;
  companyName: string;
  workAddress: string;
  positionTitle: string;
  lecturerId?: string | null;
  lecturerName?: string | null;
  reviewerId?: string | null;
  reviewerName?: string | null;
  mentorName: string;
  mentorEmail: string;
  startDate: string;
  endDate: string;
  companyScore?: number | null;
  processScore?: number | null;
  reportScore?: number | null;
  reviewerScore?: number | null;
  finalScore?: number | null;
  isScorePublished: boolean;
  isScoreLocked: boolean;
}

export interface PagedResult<T> {
  items: T[];
  total: number;
  page: number;
  pageSize: number;
}

export interface WeeklyLogDto {
  id: string;
  internshipId: string;
  weekNo: number;
  tasksDone: string;
  results: string;
  difficulties?: string | null;
  nextWeekPlan?: string | null;
  attachmentUrl?: string | null;
  submittedAt: string;
  isLate: boolean;
  status: WeeklyLogStatus;
  mentorConfirmed: boolean;
  mentorNote?: string | null;
  lecturerComment?: string | null;
}

export interface MeetingDto {
  id: string;
  internshipId: string;
  scheduledAt: string;
  locationOrLink: string;
  agenda: string;
  minutes?: string | null;
}

export interface NotificationDto {
  id: string;
  title: string;
  message: string;
  type: string;
  referenceId?: string | null;
  isRead: boolean;
  createdAt: string;
}

export interface NotificationListResponse {
  items: NotificationDto[];
  unread: number;
}

export interface FormTemplateDto {
  id: string;
  title: string;
  category: string;
  description?: string | null;
  fileUrl: string;
  createdAt?: string | null;
}

export interface CertificateDto {
  id: string;
  internshipId: string;
  studentId: string;
  studentName: string;
  studentCode: string;
  recordType: string;
  recordId: string;
  dataHash: string;
  txHash?: string | null;
  chainId: number;
  contractAddress: string;
  status: 'Queued' | 'Sent' | 'Confirmed' | 'Failed' | 'Revoked';
  revokeReason?: string | null;
  fileUrl: string;
  verifyUrl: string;
  confirmedAt?: string | null;
  revokedAt?: string | null;
  createdAt: string;
}

export interface VerifyResultDto {
  outcome: VerificationOutcome;
  message: string;
  recordIdHex: string;
  dataHashHex: string;
  txHash?: string | null;
  studentName?: string | null;
  companyName?: string | null;
  periodName?: string | null;
  studentId?: string | null;
  issuedAt?: string | null;
  revokedAt?: string | null;
  revokeReason?: string | null;
  contractAddress: string;
  chainId: number;
}
