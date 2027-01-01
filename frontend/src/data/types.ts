export type Role = 'student' | 'lecturer' | 'employer' | 'admin';
export type InternshipType = 'TTCS' | 'TTTN';
export type CompanyStatus = 'locked' | 'pending' | 'verified' | 'rejected';
export type PeriodStatus = 'upcoming' | 'open' | 'closed';
export type PostStatus = 'draft' | 'pending' | 'open' | 'full' | 'expired' | 'closed' | 'rejected';
export type WorkMode = 'onsite' | 'hybrid' | 'online';
export type ApplicationStatus =
  | 'sent'
  | 'review'
  | 'interview'
  | 'offer'
  | 'accepted'
  | 'rejected'
  | 'withdrawn'
  | 'expired';
export type InternshipStatus =
  | 'draft'
  | 'waiting_assignment'
  | 'pending'
  | 'revision'
  | 'approved'
  | 'active'
  | 'grading'
  | 'passed'
  | 'failed'
  | 'rejected'
  | 'cancelled';
export type LogStatus = 'submitted' | 'late' | 'approved' | 'revision' | 'confirmed';
export type ReportStatus = 'pending' | 'approved' | 'revision' | 'locked';
export type CertificateStatus = 'queued' | 'sent' | 'confirmed' | 'failed' | 'revoked';
export type EvaluatorRole = 'company' | 'lecturer_process' | 'lecturer' | 'reviewer';

export interface Student {
  id: string;
  code: string;
  name: string;
  email: string;
  phone: string;
  className: string;
  major: string;
  credits: number;
  gpa: number;
  skills: string[];
  cvName?: string;
  cvUrl?: string;
  cvShareConsent?: boolean;
  address?: string;
  passedTtcs: boolean;
  summary?: string;
}

export interface Lecturer {
  id: string;
  code: string;
  name: string;
  email: string;
  department: string;
  specialization?: string;
  avatarUrl?: string;
  maxStudents: number;
}

export interface Company {
  id: string;
  name: string;
  shortName: string;
  taxCode: string;
  address: string;
  field: string;
  size: string;
  website: string;
  description: string;
  representative: string;
  contactName: string;
  contactEmail: string;
  contactPhone: string;
  status: CompanyStatus;
  proofDocumentUrl?: string;
  logoText: string;
  logoUrl?: string;
  note?: string;
}

export interface Period {
  id: string;
  code: string;
  name: string;
  type: InternshipType;
  registerStart: string;
  registerEnd: string;
  startDate: string;
  endDate: string;
  reportDeadline?: string;
  gradingDeadline?: string;
  backendConfig?: Record<string, unknown>;
  minCredits: number;
  requireTtcs: boolean;
  minWeeks: number;
  maxWeeks?: number;
  minLogPercent?: number;
  maxStudentsPerLecturer?: number;
  maxReviewStudents?: number;
  maxApplicationsPerStudent?: number;
  offerExpiryDays?: number;
  changeCompanyWindowWeeks?: number;
  evaluationOpenBeforeEndDays?: number;
  passScore?: number;
  weights?: {
    company: number;
    process: number;
    report: number;
    reviewer: number;
  };
  status: PeriodStatus;
  note?: string;
}

export interface JobPost {
  companyName?: string;
  companyLogo?: string;
  id: string;
  code: string;
  companyId: string;
  periodId: string;
  title: string;
  type: InternshipType;
  field: string;
  description: string;
  requirements: string;
  benefits: string;
  quota: number;
  accepted: number;
  location: string;
  mode: WorkMode;
  allowance: string;
  deadline: string;
  status: PostStatus;
  createdAt: string;
  rejectReason?: string;
}

export interface Application {
  id: string;
  jobPostId: string;
  studentId: string;
  cvName: string;
  cvUrl?: string;
  jobTitle?: string;
  companyName?: string;
  coverLetter: string;
  status: ApplicationStatus;
  appliedAt: string;
  updatedAt: string;
  offerExpiresAt?: string;
  interviewAt?: string;
  interviewLocation?: string;
  interviewNote?: string;
  rejectionReason?: string;
  studentName?: string;
  studentCode?: string;
  major?: string;
  credits?: number;
  skills?: string[];
  note?: string;
  offerPositionTitle?: string;
  offerMentorUserId?: string;
  offerMentorName?: string;
  offerStartDate?: string;
  offerEndDate?: string;
}

export interface OfferTerms {
  positionTitle: string;
  mentorUserId?: string;
  startDate: string;
  endDate: string;
}

export interface Internship {
  id: string;
  code: string;
  studentId: string;
  periodId: string;
  periodName?: string;
  type?: InternshipType;
  companyId?: string;
  companyName?: string;
  companyTaxCode?: string;
  workAddress?: string;
  acceptanceLetterUrl?: string;
  jobPostId?: string;
  lecturerId?: string;
  lecturerName?: string;
  reviewerId?: string;
  reviewerName?: string;
  studentClassName?: string;
  totalWeeks?: number;
  createdAt?: string;
  reviewNote?: string;
  mentorName: string;
  mentorEmail: string;
  mentorPhone: string;
  position: string;
  startDate: string;
  endDate: string;
  source: 'application' | 'self' | 'assigned';
  status: InternshipStatus;
  companyScore?: number;
  processScore?: number;
  reportScore?: number;
  reviewerScore?: number;
  finalScore?: number;
  published?: boolean;
  scoreLocked?: boolean;
  exceptionReason?: string;
  cancellationReason?: string;
  acceptanceFileName?: string;
  note?: string;
  rejectReason?: string;
  cancelRequest?: {
    id?: string;
    kind: 'cancel' | 'change';
    reason: string;
    requestedAt: string;
    status: 'pending' | 'lecturer_approved' | 'approved' | 'rejected';
    response?: string;
    lecturerNote?: string;
    adminNote?: string;
    newCompanyName?: string;
    newCompanyTaxCode?: string;
    newAddress?: string;
  };
  companyReview?: {
    rating: number;
    comment: string;
    submittedAt: string;
  };
}

export interface WeeklyLog {
  id: string;
  internshipId: string;
  weekNo: number;
  content: string;
  result: string;
  difficulty: string;
  plan: string;
  fileName?: string;
  attachmentUrl?: string;
  submittedAt: string;
  mentorConfirmed: boolean;
  mentorNote?: string;
  lecturerComment?: string;
  status: LogStatus;
  deadline?: string;
  isLate?: boolean;
}

export interface Report {
  id: string;
  internshipId: string;
  type: 'outline' | 'final';
  fileName: string;
  fileUrl?: string;
  fileSizeBytes?: number;
  fileSha256?: string;
  isLocked?: boolean;
  version: number;
  submittedAt: string;
  status: ReportStatus;
  comment?: string;
}

export interface Criterion {
  label: string;
  weight: number;
  score: number;
}

export interface Evaluation {
  id: string;
  internshipId: string;
  evaluatorRole: EvaluatorRole;
  criteria: Criterion[];
  score: number;
  comment: string;
  signedFileUrl?: string;
  isDraft?: boolean;
  locked: boolean;
  submittedAt: string;
}

export interface Issuer {
  id: string;
  walletAddress: string;
  label: string;
  isActive: boolean;
  grantedAt: string;
  revokedAt?: string;
  revokeReason?: string;
}

export interface Certificate {
  id: string;
  recordId: string;
  internshipId: string;
  studentId: string;
  studentName?: string;
  studentCode?: string;
  recordType?: 'Certificate' | 'FinalReportHash' | 'EvaluationHash';
  issuedAt: string;
  dataHash: string;
  txHash: string;
  chainId?: number;
  contractAddress?: string;
  status: CertificateStatus;
  failureReason?: string;
  retryCount?: number;
  replacedBy?: string;
  replaces?: string;
  reason?: string;
  fileUrl?: string;
  revokedAt?: string;
  verifyUrl?: string;
}

export interface Notification {
  id: string;
  userId: string;
  title: string;
  body: string;
  type?: string;
  referenceId?: string;
  time: string;
  read: boolean;
  tone?: 'info' | 'success' | 'warning' | 'destructive';
}

export type AccountStatus = 'Active' | 'Locked' | 'Inactive' | 'PendingVerification';

export interface AdminStatsDto {
  students: number;
  registered: number;
  placed: number;
  placedRate: number;
  byStatus: Array<{ key: string; count: number }>;
  topCompanies: Array<{ key: string; count: number }>;
  scoreDistribution: Array<{ key: string; count: number }>;
  pendingCompanies: number;
  pendingJobPosts: number;
  pendingInternships: number;
  verifiedCompanies?: number;
  openJobPosts?: number;
  passedCount?: number;
  failedCount?: number;
  passRate?: number;
  finalizedCount?: number;
  publishedCount?: number;
  missingCompanyEvaluations?: number;
}

export interface AppUser {
  email?: string;
  status?: AccountStatus;
  username: string;
  password: string;
  role: Role;
  userId: string;
  name: string;
}

export interface PortalNews {
  id: string;
  title: string;
  category: 'Tin tức' | 'Thông báo' | 'Sự kiện' | 'Hội thảo';
  summary: string;
  content: string;
  imageUrl?: string;
  publishedAt: string;
  isPublished: boolean;
  isFeatured: boolean;
  authorName: string;
}

export interface GalleryPhoto {
  id: string;
  title: string;
  category: 'Sinh viên thực tập' | 'Hoạt động khoa' | 'Khuôn viên DThU' | 'Hội thảo & Doanh nghiệp';
  caption: string;
  imageUrl: string;
  takenAt?: string;
  isPublished: boolean;
  sortOrder: number;
}

export type KbVisibilityRole = 'public' | Role;

export interface KbDocument {
  id: string;
  title: string;
  category: 'Quy chế' | 'Hướng dẫn' | 'Biểu mẫu' | 'FAQ';
  visibilityRoles: KbVisibilityRole[];
  fileName: string;
  summary: string;
  content: string;
  isActive: boolean;
  updatedBy: string;
  updatedAt: string;
  fileUrl?: string;
  chunkCount?: number;
  embeddingModel?: string;
  indexedAt?: string;
}

export interface Appointment {
  id: string;
  internshipId: string;
  lecturerId: string;
  studentId: string;
  scheduledAt: string;
  locationOrLink: string;
  agenda: string;
  minutes?: string;
  status: 'scheduled' | 'completed' | 'cancelled';
}

export interface EvaluationHashRecord {
  id: string;
  internshipId: string;
  studentName?: string;
  kind: 'report' | 'company_eval' | 'lecturer_eval' | 'reviewer_eval';
  sha256: string;
  txHash: string;
  status?: CertificateStatus;
  recordedAt: string;
}

export interface LaggingStudentItem {
  internshipId: string;
  studentName: string;
  studentCode: string;
  missingLogs: number;
}

export interface PortalStats {
  verifiedCompanies: number;
  openJobs: number;
  activeInternships: number;
  completedInternships: number;
  onTrackRatePercent: number;
  kbDocumentCount: number;
}

export interface AppState {
  students: Student[];
  lecturers: Lecturer[];
  companies: Company[];
  periods: Period[];
  jobs: JobPost[];
  applications: Application[];
  internships: Internship[];
  laggingStudents: LaggingStudentItem[];
  logs: WeeklyLog[];
  reports: Report[];
  evaluations: Evaluation[];
  certificates: Certificate[];
  issuers: Issuer[];
  kbDocuments: KbDocument[];
  appointments: Appointment[];
  evaluationHashes: EvaluationHashRecord[];
  notifications: Notification[];
  users: AppUser[];
  news: PortalNews[];
  gallery: GalleryPhoto[];
  portalStats?: PortalStats;
}

export interface Session {
  memberRole?: string;
  verifyStatus?: string;
  username: string;
  role: Role;
  userId: string;
  name: string;
}

export interface VerifyResult {
  kind: 'valid' | 'revoked' | 'mismatch' | 'notfound';
  message?: string;
  certificate?: Certificate;
  studentName?: string;
  companyName?: string;
  periodName?: string;
  internshipType?: InternshipType;
  contractAddress?: string;
  chainId?: number;
}
