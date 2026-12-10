export type Role = 'student' | 'lecturer' | 'employer' | 'admin';
export type InternshipType = 'TTCS' | 'TTTN';
export type CompanyStatus = 'pending' | 'verified' | 'rejected';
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
export type EvaluatorRole = 'company' | 'lecturer' | 'reviewer';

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
  minCredits: number;
  requireTtcs: boolean;
  minWeeks: number;
  status: PeriodStatus;
  note?: string;
}

export interface JobPost {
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
  coverLetter: string;
  status: ApplicationStatus;
  appliedAt: string;
  updatedAt: string;
  note?: string;
}

export interface Internship {
  id: string;
  code: string;
  studentId: string;
  periodId: string;
  companyId?: string;
  jobPostId?: string;
  lecturerId?: string;
  reviewerId?: string;
  mentorName: string;
  mentorEmail: string;
  mentorPhone: string;
  position: string;
  startDate: string;
  endDate: string;
  source: 'application' | 'self' | 'assigned';
  status: InternshipStatus;
  finalScore?: number;
  published?: boolean;
  acceptanceFileName?: string;
  note?: string;
  rejectReason?: string;
  cancelRequest?: {
    kind: 'cancel' | 'change';
    reason: string;
    requestedAt: string;
    status: 'pending' | 'approved' | 'rejected';
    response?: string;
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
  submittedAt: string;
  mentorConfirmed: boolean;
  lecturerComment?: string;
  status: LogStatus;
}

export interface Report {
  id: string;
  internshipId: string;
  type: 'outline' | 'final';
  fileName: string;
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
  locked: boolean;
  submittedAt: string;
}

export interface Certificate {
  id: string;
  recordId: string;
  internshipId: string;
  studentId: string;
  issuedAt: string;
  dataHash: string;
  txHash: string;
  status: CertificateStatus;
  replacedBy?: string;
  replaces?: string;
  reason?: string;
}

export interface Notification {
  id: string;
  userId: string;
  title: string;
  body: string;
  time: string;
  read: boolean;
  tone?: 'info' | 'success' | 'warning' | 'destructive';
}

export interface AppUser {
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

export interface AppState {
  students: Student[];
  lecturers: Lecturer[];
  companies: Company[];
  periods: Period[];
  jobs: JobPost[];
  applications: Application[];
  internships: Internship[];
  logs: WeeklyLog[];
  reports: Report[];
  evaluations: Evaluation[];
  certificates: Certificate[];
  notifications: Notification[];
  users: AppUser[];
  news: PortalNews[];
  gallery: GalleryPhoto[];
}

export interface Session {
  username: string;
  role: Role;
  userId: string;
  name: string;
}

export interface VerifyResult {
  kind: 'valid' | 'revoked' | 'mismatch' | 'notfound';
  certificate?: Certificate;
  studentName?: string;
  companyName?: string;
  internshipType?: InternshipType;
}
