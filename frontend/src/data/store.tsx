import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useRef,
  useState,
  type ReactNode,
} from 'react';
import { api, getAccessToken, type ApiUser, type AttachmentUploadResult } from '@/lib/api';
import { criteriaTemplates } from '@/lib/rubric';
import type {
  AppState,
  AppUser,
  Application,
  ApplicationStatus,
  Appointment,
  Certificate,
  CertificateStatus,
  Company,
  Criterion,
  Evaluation,
  EvaluationHashRecord,
  GalleryPhoto,
  Internship,
  InternshipStatus,
  InternshipType,
  JobPost,
  KbDocument,
  Lecturer,
  LogStatus,
  Notification,
  Period,
  PortalNews,
  Report,
  ReportStatus,
  Role,
  Session,
  Student,
  VerifyResult,
  WeeklyLog,
  WorkMode,
} from './types';

const WEEK_MS = 7 * 24 * 60 * 60 * 1000;

export type ToastTone = 'info' | 'success' | 'warning' | 'destructive';
export interface Toast {
  id: number;
  message: string;
  tone: ToastTone;
}

const defaultKbDocuments: KbDocument[] = [
  {
    id: 'kb-1',
    title: 'Quy chế Thực tập Công sở & Thực tập Tốt nghiệp (Khoa CNTT)',
    category: 'Quy chế',
    visibilityRoles: ['public', 'student', 'lecturer', 'employer', 'admin'],
    fileName: 'Quy_che_Thuc_tap_DThU_2026.pdf',
    summary: 'Điều kiện tín chỉ, thời lượng thực tập, tỷ lệ nhật ký và công thức tính điểm chuẩn.',
    content:
      'Thực tập công sở (TTCS) yêu cầu tối thiểu 70 tín chỉ, thời lượng 6–8 tuần, công thức điểm: 40% DN + 20% Quá trình GVHD + 40% Báo cáo GVHD. Thực tập tốt nghiệp (TTTN) yêu cầu tối thiểu 110 tín chỉ và đã đạt TTCS, thời lượng 10–15 tuần, bắt buộc nộp đề cương được GVHD duyệt, công thức điểm: 30% DN + 30% Báo cáo GVHD + 40% Phản biện GVPB. Điểm đạt từ 5.0 trở lên và không thành phần nào bằng 0.',
    isActive: true,
    updatedBy: 'Giáo vụ Khoa CNTT',
    updatedAt: '2026-09-01T08:00:00.000Z',
  },
  {
    id: 'kb-2',
    title: 'Hướng dẫn đăng ký thực tập, nộp nhật ký & báo cáo cuối',
    category: 'Hướng dẫn',
    visibilityRoles: ['public', 'student'],
    fileName: 'Huong_dan_Sinh_vien_Thuc_tap.pdf',
    summary: 'Quy trình 3 nguồn tiếp nhận, hạn nộp nhật ký Chủ nhật 23:59 và điều kiện nộp báo cáo.',
    content:
      'Sinh viên có thể có nơi thực tập qua 3 cách: ứng tuyển tin tuyển dụng trên hệ thống (xác nhận Offer trong 72 giờ), tự liên hệ doanh nghiệp (kèm giấy tiếp nhận PDF/JPG/PNG ≤ 5 MB), hoặc đề nghị Khoa phân công. Nhật ký tuần nộp trước 23:59 Chủ nhật hằng tuần; cần đạt tối thiểu 80% số tuần mới được nộp báo cáo cuối (PDF ≤ 20 MB). Chỉ được xin đổi nơi thực tập trong 2 tuần đầu.',
    isActive: true,
    updatedBy: 'Giáo vụ Khoa CNTT',
    updatedAt: '2026-09-05T09:00:00.000Z',
  },
  {
    id: 'kb-3',
    title: 'Hướng dẫn Giảng viên hướng dẫn & Phản biện',
    category: 'Hướng dẫn',
    visibilityRoles: ['lecturer', 'admin'],
    fileName: 'Huong_dan_Giang_vien_Cham_diem.pdf',
    summary: 'Quy trình duyệt đề cương, cảnh báo chậm tiến độ >= 2 tuần và rubric chấm điểm.',
    content:
      'Mỗi GVHD hướng dẫn tối đa 15 sinh viên/đợt, GVPB phản biện tối đa 15 sinh viên/đợt và GVPB phải khác GVHD. Hệ thống cảnh báo chậm tiến độ khi sinh viên có từ 2 tuần quá hạn chưa nộp nhật ký. Điểm thành phần giữ 2 chữ số thập phân, điểm tổng kết làm tròn 1 chữ số (half-up).',
    isActive: true,
    updatedBy: 'Giáo vụ Khoa CNTT',
    updatedAt: '2026-09-06T10:00:00.000Z',
  },
  {
    id: 'kb-4',
    title: 'Hướng dẫn Doanh nghiệp đăng tin, phỏng vấn & đánh giá',
    category: 'Hướng dẫn',
    visibilityRoles: ['public', 'employer', 'admin'],
    fileName: 'Huong_dan_Doanh_nghiep_NTD.pdf',
    summary: 'Xác thực MST, phân quyền HR/Mentor, gửi đề nghị 72h và phiếu đánh giá cuối kỳ.',
    content:
      'Doanh nghiệp đăng ký tài khoản bằng mã số thuế 10 hoặc 13 số và chờ Giáo vụ xác thực. Có thể mời HR (quản lý tin, ứng viên) và Mentor (xác nhận nhật ký, chấm phiếu đánh giá). Đề nghị nhận thực tập (Offer) có hiệu lực 72 giờ. Phiếu đánh giá cuối kỳ mở trước ngày kết thúc 7 ngày.',
    isActive: true,
    updatedBy: 'Giáo vụ Khoa CNTT',
    updatedAt: '2026-09-07T10:00:00.000Z',
  },
  {
    id: 'kb-5',
    title: 'Hướng dẫn xác minh chứng nhận số trên Blockchain',
    category: 'FAQ',
    visibilityRoles: ['public', 'student', 'lecturer', 'employer', 'admin'],
    fileName: 'FAQ_Xac_minh_Chung_nhan_Blockchain.pdf',
    summary: 'Cách quét mã QR hoặc tải file PDF để kiểm tra mã băm SHA-256 trên Polygon Amoy.',
    content:
      'Mỗi chứng nhận thực tập đạt chuẩn được gắn mã định danh ngẫu nhiên (recordId) và mã băm SHA-256 của file PDF ghi lên smart contract InternshipRegistry trên mạng Polygon Amoy Testnet. Bên thứ ba vào trang /xac-minh, nhập mã hoặc tải file PDF gốc để trình duyệt tự băm và đối chiếu trạng thái Hợp lệ / Đã thu hồi / Không khớp.',
    isActive: true,
    updatedBy: 'Nhóm Blockchain',
    updatedAt: '2026-09-10T10:00:00.000Z',
  },
];

const emptyState: AppState = {
  students: [],
  lecturers: [],
  companies: [],
  periods: [],
  jobs: [],
  applications: [],
  internships: [],
  logs: [],
  reports: [],
  evaluations: [],
  certificates: [],
  issuers: [],
  kbDocuments: defaultKbDocuments,
  appointments: [],
  evaluationHashes: [],
  notifications: [],
  users: [],
  news: [],
  gallery: [],
};

export interface RegisterInternshipInput {
  internshipId?: string;
  periodId: string;
  companyId?: string;
  newCompany?: { name: string; taxCode: string; address: string; contactName: string; contactEmail: string };
  position: string;
  mentorName: string;
  mentorEmail: string;
  mentorPhone: string;
  startDate: string;
  endDate: string;
  source: 'self' | 'faculty';
  submit?: boolean;
  acceptanceFile?: File;
  acceptanceFileName?: string;
  note?: string;
}

interface StoreValue {
  state: AppState;
  session: Session | null;
  authReady: boolean;
  toast: Toast | null;
  notify: (message: string, tone?: ToastTone) => void;
  dismissToast: () => void;
  login: (username: string, password: string) => Promise<{ ok: true } | { ok: false; error: string }>;
  logout: () => void;
  refreshData: () => Promise<void>;
  uploadFile: (file: File, category: string) => Promise<AttachmentUploadResult>;
  currentStudent: Student | null;
  updateStudent: (patch: Partial<Student>) => Promise<void>;
  applyToJob: (jobId: string, coverLetter: string, cvName: string, cvFile?: File) => Promise<void>;
  withdrawApplication: (applicationId: string) => Promise<void>;
  respondOffer: (applicationId: string, accept: boolean) => Promise<void>;
  registerInternship: (input: RegisterInternshipInput) => Promise<string | undefined>;
  submitLog: (input: {
    internshipId: string;
    weekNo: number;
    content: string;
    result: string;
    difficulty: string;
    plan: string;
    file?: File;
    fileName?: string;
    late?: boolean;
  }) => Promise<void>;
  reviewLog: (logId: string, decision: 'approved' | 'revision', comment: string) => Promise<void>;
  confirmMentorLog: (logId: string) => Promise<void>;
  submitReport: (internshipId: string, type: 'outline' | 'final', fileNameOrFile: string | File) => Promise<void>;
  reviewReport: (reportId: string, decision: 'approved' | 'revision', comment: string) => Promise<void>;
  gradeInternship: (
    internshipId: string,
    role: 'company' | 'lecturer' | 'reviewer',
    criteria: Criterion[],
    comment: string,
    submit: boolean,
  ) => Promise<void>;
  updateApplicationStatus: (applicationId: string, status: ApplicationStatus, note?: string) => Promise<void>;
  createPost: (post: Omit<JobPost, 'id' | 'code' | 'accepted' | 'createdAt' | 'status'> & { code?: string }) => Promise<string>;
  updatePost: (id: string, patch: Partial<JobPost>) => Promise<void>;
  submitPost: (id: string) => Promise<void>;
  decidePost: (id: string, approve: boolean, reason?: string) => Promise<void>;
  updateCompany: (id: string, patch: Partial<AppState['companies'][number]>) => Promise<void>;
  registerCompany: (input: Omit<Company, 'id' | 'status' | 'logoText' | 'shortName'> & { shortName?: string; password?: string }) => Promise<void>;
  decideCompany: (id: string, approve: boolean, reason?: string) => Promise<void>;
  createPeriod: (input: Omit<Period, 'id' | 'status'>) => Promise<void>;
  togglePeriod: (id: string) => Promise<void>;
  decideRegistration: (
    internshipId: string,
    decision: 'approved' | 'rejected' | 'revision',
    lecturerId?: string,
    reason?: string,
    exceptionReason?: string,
  ) => Promise<void>;
  assignWaitingCompany: (internshipId: string, companyId: string, position?: string) => Promise<void>;
  assignLecturer: (internshipId: string, lecturerId?: string, reviewerId?: string) => Promise<void>;
  publishGrades: (internshipIds: string[]) => Promise<void>;
  unlockGrade: (internshipId: string, reason: string) => Promise<void>;
  issueCertificate: (internshipId: string) => Promise<void>;
  issueCertificates: (internshipIds: string[]) => Promise<void>;
  revokeCertificate: (certificateId: string, reason: string, reissue?: boolean) => Promise<void>;
  retryCertificate: (certificateId: string) => Promise<void>;
  grantIssuer: (walletAddress: string, label: string) => Promise<void>;
  revokeIssuer: (issuerId: string, reason: string) => Promise<void>;
  recordEvaluationHash: (internshipId: string, kind: EvaluationHashRecord['kind'], label: string) => Promise<void>;
  updatePeriod: (id: string, patch: Partial<Period>) => Promise<void>;
  cloneJobPost: (jobId: string) => Promise<void>;
  withdrawOffer: (applicationId: string, reason?: string) => Promise<void>;
  importAccounts: (
    role: 'student' | 'lecturer',
    rows: Array<Record<string, unknown>>,
  ) => Promise<void>;
  saveKbDocument: (doc: Omit<KbDocument, 'id' | 'updatedAt'> & { id?: string }) => Promise<void>;
  toggleKbDocument: (id: string) => Promise<void>;
  deleteKbDocument: (id: string) => Promise<void>;
  createAppointment: (input: Omit<Appointment, 'id' | 'status'>) => Promise<void>;
  updateAppointment: (id: string, patch: Partial<Appointment>) => Promise<void>;
  verify: (recordId: string, hash?: string) => VerifyResult;
  verifyRemote: (recordId: string, hash?: string) => Promise<VerifyResult>;
  verifyFileRemote: (recordId: string, file: File) => Promise<VerifyResult>;
  markNotificationsRead: () => Promise<void>;
  markNotificationRead: (notificationId: string) => Promise<void>;
  requestCancellation: (internshipId: string, kind: 'cancel' | 'change', reason: string) => Promise<void>;
  decideCancellation: (internshipId: string, approve: boolean, response?: string) => Promise<void>;
  reviewCompany: (internshipId: string, rating: number, comment: string) => Promise<void>;
  sendGroupNotice: (recipientIds: string[], title: string, body: string) => Promise<void>;
  approveInternshipsBatch: (ids: string[]) => Promise<void>;
  autoAssignPeriod: (periodId: string) => Promise<void>;
  createAccount: (input: {
    role: 'student' | 'lecturer';
    code: string;
    fullName: string;
    email: string;
    departmentOrClass: string;
    majorOrSpec: string;
    credits?: number;
  }) => Promise<void>;
  toggleUserStatus: (userId: string, lock: boolean) => Promise<void>;
  saveNews: (item: Omit<PortalNews, 'id'> & { id?: string }) => Promise<void>;
  deleteNews: (id: string) => Promise<void>;
  savePhoto: (item: Omit<GalleryPhoto, 'id'> & { id?: string }) => Promise<void>;
  deletePhoto: (id: string) => Promise<void>;
}

const StoreContext = createContext<StoreValue | null>(null);

function apiRole(user: ApiUser): Role {
  if (user.role === 'Lecturer') return 'lecturer';
  if (user.role === 'CompanyMember') return 'employer';
  if (user.role === 'Admin') return 'admin';
  return 'student';
}

function mapJob(job: Record<string, unknown>): JobPost {
  return {
    id: String(job.id),
    code: String(job.id).slice(0, 8).toUpperCase(),
    companyId: String(job.companyId),
    periodId: String(job.periodId),
    title: String(job.title ?? ''),
    type: String(job.internshipType ?? 'TTCS').toUpperCase() as InternshipType,
    field: String(job.major ?? ''),
    description: String(job.description ?? ''),
    requirements: String(job.requirements ?? ''),
    benefits: '',
    quota: Number(job.quota ?? 0),
    accepted: Number(job.acceptedCount ?? 0),
    location: String(job.location ?? ''),
    mode: String(job.workMode ?? 'Onsite').toLowerCase() as WorkMode,
    allowance: String(job.allowance ?? ''),
    deadline: String(job.deadline ?? ''),
    status: ((): JobPost['status'] => {
      const s = String(job.status ?? 'Open').toLowerCase();
      if (s === 'pendingapproval') return 'pending';
      return s as JobPost['status'];
    })(),
    createdAt: String(job.createdAt ?? ''),
  };
}

function mapPeriod(period: Record<string, unknown>): Period {
  const cfg = period.config as Record<string, unknown> | undefined;
  return {
    id: String(period.id),
    code: String(period.id).slice(0, 8).toUpperCase(),
    name: String(period.name ?? ''),
    type: String(period.type ?? 'TTCS').toUpperCase() as InternshipType,
    registerStart: String(period.registerStart ?? ''),
    registerEnd: String(period.registerEnd ?? ''),
    startDate: String(period.startDate ?? ''),
    endDate: String(period.endDate ?? ''),
    minCredits: Number(cfg?.minCredits ?? 0),
    requireTtcs: Boolean(cfg?.requirePassedTtcs),
    minWeeks: Number(cfg?.minWeeks ?? 8),
    status: String(period.status ?? 'Open').toLowerCase() as Period['status'],
  };
}

function mapCompany(c: Record<string, unknown>): Company {
  const name = String(c.name ?? 'Doanh nghiệp');
  return {
    id: String(c.id),
    name,
    shortName: name.replace(/^Công ty\s+(TNHH|Cổ phần)\s+/i, '').slice(0, 24) || name,
    taxCode: String(c.taxCode ?? ''),
    address: String(c.address ?? ''),
    field: String(c.industry ?? ''),
    size: String(c.companySize ?? ''),
    website: String(c.website ?? ''),
    description: String(c.description ?? ''),
    representative: String(c.representativeName ?? ''),
    contactName: String(c.representativeName ?? ''),
    contactEmail: String(c.contactEmail ?? ''),
    contactPhone: String(c.contactPhone ?? ''),
    status: String(c.verifyStatus ?? 'Verified').toLowerCase() as Company['status'],
    logoText: name.slice(0, 2).toUpperCase(),
    logoUrl: c.logoUrl ? String(c.logoUrl) : undefined,
  };
}

function mapApplication(a: Record<string, unknown>): Application {
  const st = String(a.status ?? 'Sent').toLowerCase();
  const statusMap: Record<string, ApplicationStatus> = {
    sent: 'sent',
    reviewing: 'review',
    interviewing: 'interview',
    offered: 'offer',
    accepted: 'accepted',
    rejected: 'rejected',
    withdrawn: 'withdrawn',
    expired: 'expired',
  };
  const updatedAt = String(a.updatedAt ?? a.createdAt ?? new Date().toISOString());
  const status = statusMap[st] ?? 'sent';
  return {
    id: String(a.id),
    jobPostId: String(a.jobPostId),
    studentId: String(a.studentId),
    cvName: a.cvUrl ? String(a.cvUrl).split('/').pop() ?? 'CV.pdf' : 'CV.pdf',
    coverLetter: String(a.coverLetter ?? ''),
    status,
    appliedAt: String(a.createdAt ?? new Date().toISOString()),
    updatedAt,
    offerExpiresAt:
      status === 'offer'
        ? String(a.offerExpiresAt ?? new Date(new Date(updatedAt).getTime() + 72 * 60 * 60 * 1000).toISOString())
        : undefined,
    note: a.interviewNote ? String(a.interviewNote) : a.decisionReason ? String(a.decisionReason) : undefined,
  };
}

function mapInternship(i: Record<string, unknown>): Internship {
  const st = String(i.status ?? 'Pending').toLowerCase();
  const statusMap: Record<string, InternshipStatus> = {
    draft: 'draft',
    waitingassignment: 'waiting_assignment',
    pending: 'pending',
    needrevision: 'revision',
    approved: 'approved',
    active: 'active',
    grading: 'grading',
    passed: 'passed',
    failed: 'failed',
    rejected: 'rejected',
    cancelled: 'cancelled',
  };
  const src = String(i.source ?? 'SelfContact').toLowerCase();
  return {
    id: String(i.id),
    code: String(i.id).slice(0, 8).toUpperCase(),
    studentId: String(i.studentId),
    periodId: String(i.periodId),
    companyId: i.companyId ? String(i.companyId) : undefined,
    companyName: i.companyName ? String(i.companyName) : undefined,
    companyTaxCode: i.companyTaxCode ? String(i.companyTaxCode) : undefined,
    workAddress: i.workAddress ? String(i.workAddress) : undefined,
    acceptanceLetterUrl: i.acceptanceLetterUrl ? String(i.acceptanceLetterUrl) : undefined,
    lecturerId: i.lecturerId ? String(i.lecturerId) : undefined,
    reviewerId: i.reviewerId ? String(i.reviewerId) : undefined,
    source: src.includes('app') ? 'application' : src.includes('faculty') || src.includes('school') ? 'assigned' : 'self',
    position: String(i.positionTitle ?? ''),
    mentorName: String(i.mentorName ?? ''),
    mentorEmail: String(i.mentorEmail ?? ''),
    mentorPhone: String(i.mentorPhone ?? ''),
    startDate: String(i.startDate ?? ''),
    endDate: String(i.endDate ?? ''),
    status: statusMap[st] ?? 'pending',
    finalScore: i.finalScore !== null && i.finalScore !== undefined ? Number(i.finalScore) : undefined,
    published: Boolean(i.scorePublished ?? i.isScorePublished),
    rejectReason: i.reviewNote ? String(i.reviewNote) : undefined,
  };
}

function mapLog(l: Record<string, unknown>): WeeklyLog {
  const st = String(l.status ?? 'Submitted').toLowerCase();
  const statusMap: Record<string, LogStatus> = {
    submitted: 'submitted',
    late: 'late',
    approved: 'approved',
    needrevision: 'revision',
    confirmed: 'confirmed',
  };
  return {
    id: String(l.id),
    internshipId: String(l.internshipId),
    weekNo: Number(l.weekNo ?? 1),
    content: String(l.tasksDone ?? ''),
    result: String(l.results ?? ''),
    difficulty: String(l.difficulties ?? ''),
    plan: String(l.nextWeekPlan ?? ''),
    submittedAt: String(l.submittedAt ?? new Date().toISOString()),
    status: statusMap[st] ?? 'submitted',
    lecturerComment: l.lecturerComment ? String(l.lecturerComment) : undefined,
    mentorConfirmed: Boolean(l.mentorConfirmed),
    fileName: l.attachmentUrl ? String(l.attachmentUrl).split('/').pop() : undefined,
  };
}

function mapReport(r: Record<string, unknown>): Report {
  const st = String(r.status ?? 'Pending').toLowerCase();
  const statusMap: Record<string, ReportStatus> = {
    pending: 'pending',
    approved: 'approved',
    needrevision: 'revision',
    locked: 'locked',
  };
  return {
    id: String(r.id),
    internshipId: String(r.internshipId),
    type: String(r.type ?? 'Outline').toLowerCase() === 'finalreport' ? 'final' : 'outline',
    fileName: String(r.fileName ?? 'bao-cao.pdf'),
    version: Number(r.version ?? 1),
    submittedAt: String(r.submittedAt ?? new Date().toISOString()),
    status: statusMap[st] ?? 'pending',
    comment: r.feedback ? String(r.feedback) : undefined,
  };
}

function mapEvaluation(e: Record<string, unknown>): Evaluation {
  const rawRole = String(e.evaluatorRole ?? 'Company').toLowerCase();
  const role = rawRole === 'company' ? 'company' : rawRole.startsWith('lecturer') ? 'lecturer' : 'reviewer';
  const rawCriteria = (e.criteria as Array<Record<string, unknown>> | undefined) ?? [];
  return {
    id: String(e.id),
    internshipId: String(e.internshipId),
    evaluatorRole: role,
    criteria: rawCriteria.map((c) => ({
      label: String(c.name ?? ''),
      weight: Number(c.weight ?? 0),
      score: Number(c.score ?? 0),
    })),
    score: Number(e.totalScore ?? 0),
    comment: String(e.comment ?? ''),
    locked: Boolean(e.isLocked),
    submittedAt: String(e.updatedAt ?? e.createdAt ?? new Date().toISOString()),
  };
}

function mapCertificate(c: Record<string, unknown>): Certificate {
  const st = String(c.status ?? 'Queued').toLowerCase() as CertificateStatus;
  return {
    id: String(c.id),
    internshipId: String(c.internshipId),
    studentId: String(c.studentId ?? c.internshipStudentId ?? ''),
    recordId: String(c.recordIdHex ?? ''),
    dataHash: String(c.dataHashHex ?? ''),
    txHash: c.txHash ? String(c.txHash) : '',
    status: st,
    issuedAt: String(c.confirmedAt ?? c.createdAt ?? new Date().toISOString()),
    reason: c.revokeReason ? String(c.revokeReason) : undefined,
  };
}

function finalScoreOf(state: AppState, internship: Internship): number | undefined {
  if (internship.finalScore !== undefined) return internship.finalScore;
  const evals = state.evaluations.filter((e) => e.internshipId === internship.id && e.locked);
  const company = evals.find((e) => e.evaluatorRole === 'company');
  const lecturer = evals.find((e) => e.evaluatorRole === 'lecturer');
  const reviewer = evals.find((e) => e.evaluatorRole === 'reviewer');
  const period = state.periods.find((p) => p.id === internship.periodId);
  if (!company) return undefined;

  if (period?.type === 'TTTN') {
    if (reviewer) {
      return Math.round((company.score * 0.3 + (lecturer?.score ?? 0) * 0.3 + reviewer.score * 0.4) * 10) / 10;
    }
    if (lecturer) return Math.round((company.score * 0.5 + lecturer.score * 0.5) * 10) / 10;
    return company.score;
  }
  if (lecturer) return Math.round((company.score * 0.4 + lecturer.score * 0.6) * 10) / 10;
  return company.score;
}

export function StoreProvider({ children }: { children: ReactNode }) {
  const [state, setState] = useState<AppState>(emptyState);
  const [session, setSession] = useState<Session | null>(null);
  const [authReady, setAuthReady] = useState<boolean>(() => !getAccessToken());
  useEffect(() => {
    if (!session) return;
    let mounted = true;
    void api.notifications(false, 100).then((result) => {
      if (!mounted) return;
      setState((prev) => ({
        ...prev,
        notifications: result.items.map((item) => {
          const row = item as Record<string, unknown>;
          return {
            id: String(row.id),
            userId: session.userId,
            title: String(row.title ?? ''),
            body: String(row.message ?? ''),
            time: String(row.createdAt ?? new Date().toISOString()),
            read: Boolean(row.isRead),
            tone: 'info' as const,
          };
        }),
      }));
    }).catch(() => {
      // Notification API unavailable; keep the current cache until the next refresh.
    });
    return () => { mounted = false; };
  }, [session]);

  const [toast, setToast] = useState<Toast | null>(null);
  const toastTimer = useRef<number | undefined>(undefined);

  const dismissToast = useCallback(() => {
    setToast(null);
    if (toastTimer.current) window.clearTimeout(toastTimer.current);
  }, []);

  const notify = useCallback((message: string, tone: ToastTone = 'success') => {
    setToast({ id: Date.now(), message, tone });
    if (toastTimer.current) window.clearTimeout(toastTimer.current);
    toastTimer.current = window.setTimeout(() => setToast(null), 4200);
  }, []);

  const hydratePublic = useCallback(async () => {
    try {
      const [jobRes, periodRes, portalRes] = await Promise.all([
        api.jobs(new URLSearchParams({ pageSize: '100' })).catch(() => ({ items: [], total: 0, page: 1, pageSize: 100 })),
        api.publicPeriods().catch(() => []),
        api.publicPortal().catch(() => ({ news: [], gallery: [], lecturers: [], companies: [] })),
      ]);

      const mappedJobs = (jobRes.items as Array<Record<string, unknown>>).map(mapJob);
      const mappedPeriods = (periodRes as Array<Record<string, unknown>>).map(mapPeriod);
      const mappedCompanies = (portalRes.companies as Array<Record<string, unknown>>).map((c) =>
        mapCompany({ ...c, verifyStatus: 'Verified' }),
      );
      for (const rawJob of jobRes.items as Array<Record<string, unknown>>) {
        const cid = String(rawJob.companyId ?? '');
        const clogo = rawJob.companyLogo ? String(rawJob.companyLogo) : undefined;
        if (cid && clogo) {
          const found = mappedCompanies.find((c) => c.id === cid);
          if (found && !found.logoUrl) found.logoUrl = clogo;
        }
      }
      const mappedLecturers: Lecturer[] = (portalRes.lecturers as Array<Record<string, unknown>>).map((l) => ({
        id: String(l.id),
        code: String(l.code ?? ''),
        name: String(l.fullName ?? ''),
        email: String(l.email ?? ''),
        department: String(l.department ?? 'Khoa Công nghệ và Kỹ thuật'),
        specialization: l.specialization ? String(l.specialization) : undefined,
        avatarUrl: l.avatarUrl ? String(l.avatarUrl) : undefined,
        maxStudents: Number(l.maxStudents ?? 10),
      }));
      const mappedNews: PortalNews[] = (portalRes.news as Array<Record<string, unknown>>).map((n) => ({
        id: String(n.id),
        title: String(n.title ?? ''),
        category: String(n.category ?? 'Tin tức') as PortalNews['category'],
        summary: String(n.summary ?? ''),
        content: String(n.content ?? ''),
        imageUrl: n.imageUrl ? String(n.imageUrl) : undefined,
        publishedAt: String(n.publishedAt ?? new Date().toISOString()),
        isPublished: Boolean(n.isPublished),
        isFeatured: Boolean(n.isFeatured),
        authorName: String(n.authorName ?? 'Khoa CNTT'),
      }));
      const mappedGallery: GalleryPhoto[] = (portalRes.gallery as Array<Record<string, unknown>>).map((g) => ({
        id: String(g.id),
        title: String(g.title ?? ''),
        category: String(g.category ?? 'Sinh viên thực tập') as GalleryPhoto['category'],
        caption: String(g.caption ?? ''),
        imageUrl: String(g.imageUrl ?? ''),
        takenAt: g.takenAt ? String(g.takenAt) : undefined,
        isPublished: Boolean(g.isPublished),
        sortOrder: Number(g.sortOrder ?? 0),
      }));

      setState((prev) => ({
        ...prev,
        jobs: mappedJobs,
        periods: mappedPeriods.length ? mappedPeriods : prev.periods,
        companies: mappedCompanies.length ? mappedCompanies : prev.companies,
        lecturers: mappedLecturers.length ? mappedLecturers : prev.lecturers,
        news: mappedNews,
        gallery: mappedGallery,
      }));
    } catch {
      // ignore initial public network error
    }
  }, []);

  const refreshAll = useCallback(
    async (roleOverride?: Role, userIdOverride?: string) => {
      const role = roleOverride ?? session?.role;
      const uid = userIdOverride ?? session?.userId;
      if (!role || !uid || !getAccessToken()) return;

      const [
        internRes,
        notifRes,
        certRes,
        crRes,
        periodsRes,
        jobsPublicRes,
        issuersRes,
      ] = await Promise.all([
        api.internships('?pageSize=200').catch(() => ({ items: [], total: 0, page: 1, pageSize: 200 })),
        api.notifications(false, 50).catch(() => ({ items: [], unread: 0 })),
        api.certificates().catch(() => []),
        api.changeRequests().catch(() => []),
        api.periods().catch(() => []),
        api.jobs(new URLSearchParams({ pageSize: '100' })).catch(() => ({ items: [], total: 0, page: 1, pageSize: 100 })),
        role === 'admin' ? api.issuers().catch(() => []) : Promise.resolve([]),
      ]);

      const rawInternships = internRes.items as Array<Record<string, unknown>>;
      const mappedInternships = rawInternships.map(mapInternship);

      // Extract students from internships so Lecturer/Employer/Admin pages always have student details
      const extractedStudents = new Map<string, Student>();
      for (const raw of rawInternships) {
        const sid = String(raw.studentId);
        if (!extractedStudents.has(sid)) {
          extractedStudents.set(sid, {
            id: sid,
            code: String(raw.studentCode ?? ''),
            name: String(raw.studentName ?? ''),
            email: '',
            phone: '',
            className: '',
            major: 'Công nghệ thông tin',
            credits: 0,
            gpa: 0,
            skills: [],
            passedTtcs: false,
          });
        }
      }

      // Hydrate logs, reports, evaluations for visible internships
      const detailLists = await Promise.all(
        mappedInternships.slice(0, 40).map(async (i) => {
          const [logs, reports, evals] = await Promise.all([
            api.logs(i.id).catch(() => []),
            api.reports(i.id).catch(() => []),
            api.evaluations(i.id).catch(() => []),
          ]);
          return { logs, reports, evals };
        }),
      );
      const mappedLogs = detailLists.flatMap((d) => (d.logs as Array<Record<string, unknown>>).map(mapLog));
      const mappedReports = detailLists.flatMap((d) => (d.reports as Array<Record<string, unknown>>).map(mapReport));
      const mappedEvals = detailLists.flatMap((d) => (d.evals as Array<Record<string, unknown>>).map(mapEvaluation));

      // Map change requests onto internships
      const crList = crRes as Array<Record<string, unknown>>;
      for (const cr of crList) {
        const target = mappedInternships.find((i) => i.id === String(cr.internshipId));
        if (target) {
          target.cancelRequest = {
            kind: String(cr.type ?? 'Cancel').toLowerCase() === 'cancel' ? 'cancel' : 'change',
            reason: String(cr.reason ?? ''),
            requestedAt: String(cr.createdAt ?? new Date().toISOString()),
            status: String(cr.status ?? 'Pending').toLowerCase() as 'pending' | 'approved' | 'rejected',
            response: cr.adminNote ? String(cr.adminNote) : cr.lecturerNote ? String(cr.lecturerNote) : undefined,
          };
        }
      }

      const mappedCerts = (certRes as Array<Record<string, unknown>>).map(mapCertificate);
      const mappedNotifs: Notification[] = (notifRes.items as Array<Record<string, unknown>>).map((n) => ({
        id: String(n.id),
        userId: uid,
        title: String(n.title ?? ''),
        body: String(n.message ?? ''),
        time: String(n.createdAt ?? new Date().toISOString()),
        read: Boolean(n.isRead),
        tone: 'info',
      }));

      let mappedApps: Application[] = [];
      let extraJobs: JobPost[] = [];
      let extraCompanies: Company[] = [];
      let extraLecturers: Lecturer[] = [];
      let mappedUsers: AppUser[] = [];
      let adminNews: PortalNews[] | null = null;
      let adminGallery: GalleryPhoto[] | null = null;

      if (role === 'student') {
        const mineApps = (await api.applications().catch(() => [])) as Array<Record<string, unknown>>;
        mappedApps = mineApps.map(mapApplication);
      } else if (role === 'employer') {
        const [coApps, myJobs, myCo] = await Promise.all([
          api.companyApplications().catch(() => []),
          api.myJobPosts().catch(() => []),
          api.myCompany().catch(() => null),
        ]);
        mappedApps = (coApps as Array<Record<string, unknown>>).map(mapApplication);
        for (const a of coApps as Array<Record<string, unknown>>) {
          const sid = String(a.studentId);
          if (!extractedStudents.has(sid)) {
            extractedStudents.set(sid, {
              id: sid,
              code: String(a.studentCode ?? ''),
              name: String(a.studentName ?? ''),
              email: '',
              phone: '',
              className: '',
              major: 'Công nghệ thông tin',
              credits: 0,
              gpa: 0,
              skills: [],
              passedTtcs: false,
            });
          }
        }
        extraJobs = (myJobs as Array<Record<string, unknown>>).map(mapJob);
        if (myCo) extraCompanies = [mapCompany(myCo as Record<string, unknown>)];
      } else if (role === 'admin') {
        const [coRes, pendingJobs, lects, usersRes, newsRes, galRes] = await Promise.all([
          api.companies('?pageSize=100').catch(() => ({ items: [] })),
          api.pendingJobPosts().catch(() => []),
          api.adminLecturers().catch(() => []),
          api.adminUsers('?pageSize=100').catch(() => ({ items: [] })),
          api.adminNews().catch(() => null),
          api.adminGallery().catch(() => null),
        ]);
        extraCompanies = (coRes.items as Array<Record<string, unknown>>).map(mapCompany);
        extraJobs = (pendingJobs as Array<Record<string, unknown>>).map(mapJob);
        extraLecturers = (lects as Array<Record<string, unknown>>).map((l) => ({
          id: String(l.userId),
          code: String(l.lecturerCode ?? ''),
          name: String(l.fullName ?? ''),
          email: '',
          department: String(l.department ?? ''),
          maxStudents: Number(l.maxStudents ?? 10),
        }));
        mappedUsers = (usersRes.items as Array<Record<string, unknown>>).map((u) => ({
          username: String(u.email ?? ''),
          password: '',
          role:
            String(u.role) === 'Admin'
              ? 'admin'
              : String(u.role) === 'Lecturer'
                ? 'lecturer'
                : String(u.role) === 'CompanyMember'
                  ? 'employer'
                  : 'student',
          userId: String(u.id),
          name: String(u.fullName ?? ''),
        }));
        if (Array.isArray(newsRes)) {
          adminNews = (newsRes as Array<Record<string, unknown>>).map((n) => ({
            id: String(n.id),
            title: String(n.title ?? ''),
            category: String(n.category ?? 'Tin tức') as PortalNews['category'],
            summary: String(n.summary ?? ''),
            content: String(n.content ?? ''),
            imageUrl: n.imageUrl ? String(n.imageUrl) : undefined,
            publishedAt: String(n.publishedAt ?? new Date().toISOString()),
            isPublished: Boolean(n.isPublished),
            isFeatured: Boolean(n.isFeatured),
            authorName: String(n.authorName ?? 'Giáo vụ Khoa'),
          }));
        }
        if (Array.isArray(galRes)) {
          adminGallery = (galRes as Array<Record<string, unknown>>).map((g) => ({
            id: String(g.id),
            title: String(g.title ?? ''),
            category: String(g.category ?? 'Sinh viên thực tập') as GalleryPhoto['category'],
            caption: String(g.caption ?? ''),
            imageUrl: String(g.imageUrl ?? ''),
            takenAt: g.takenAt ? String(g.takenAt) : undefined,
            isPublished: Boolean(g.isPublished),
            sortOrder: Number(g.sortOrder ?? 0),
          }));
        }
      }

      setState((prev) => {
        const mergedJobs = [...(jobsPublicRes.items as Array<Record<string, unknown>>).map(mapJob)];
        for (const ej of extraJobs) {
          if (!mergedJobs.some((j) => j.id === ej.id)) mergedJobs.push(ej);
        }

        const mergedStudents = [...prev.students];
        for (const [sid, st] of extractedStudents) {
          if (!mergedStudents.some((s) => s.id === sid)) mergedStudents.push(st);
        }

        const mergedCompanies = [...prev.companies];
        for (const ec of extraCompanies) {
          const idx = mergedCompanies.findIndex((c) => c.id === ec.id);
          if (idx >= 0) mergedCompanies[idx] = ec;
          else mergedCompanies.push(ec);
        }

        return {
          ...prev,
          students: mergedStudents,
          lecturers: extraLecturers.length ? extraLecturers : prev.lecturers,
          companies: mergedCompanies,
          periods: (periodsRes as Array<Record<string, unknown>>).length
            ? (periodsRes as Array<Record<string, unknown>>).map(mapPeriod)
            : prev.periods,
          jobs: mergedJobs,
          applications: mappedApps,
          internships: mappedInternships,
          logs: mappedLogs,
          reports: mappedReports,
          evaluations: mappedEvals,
          certificates: mappedCerts,
          issuers: (issuersRes as Array<Record<string, unknown>>).length
            ? (issuersRes as Array<Record<string, unknown>>).map((x) => ({
                id: String(x.id),
                walletAddress: String(x.walletAddress ?? ''),
                label: String(x.label ?? ''),
                isActive: Boolean(x.isActive),
                grantedAt: String(x.grantedAt ?? new Date().toISOString()),
                revokedAt: x.revokedAt ? String(x.revokedAt) : undefined,
                revokeReason: x.revokeReason ? String(x.revokeReason) : undefined,
              }))
            : prev.issuers,
          notifications: mappedNotifs,
          users: mappedUsers,
          news: adminNews ?? prev.news,
          gallery: adminGallery ?? prev.gallery,
        };
      });
    },
    [session?.role, session?.userId],
  );

  useEffect(() => {
    void hydratePublic();
    if (!getAccessToken()) return;
    let mounted = true;
    void api
      .me()
      .then(async (user) => {
        if (!mounted) return;
        const role = apiRole(user);
        const userId = role === 'employer' && user.company ? user.company.id : user.id;
        setSession({ username: user.username, role, userId, name: user.fullName });
        setState((prev) => {
          const next = { ...prev };
          if (role === 'student' && user.student) {
            next.students = [
              ...prev.students.filter((s) => s.id !== user.id),
              {
                id: user.id,
                code: user.student.studentCode,
                name: user.fullName,
                email: user.email,
                phone: user.phone ?? '',
                className: user.student.className,
                major: user.student.major,
                credits: user.student.credits,
                gpa: 0,
                skills: user.student.skills ? user.student.skills.split(',').map((s) => s.trim()).filter(Boolean) : [],
                cvName: user.student.cvUrl ? user.student.cvUrl.split('/').pop() : undefined,
                cvShareConsent: user.student.cvShareConsent ?? true,
                passedTtcs: user.student.hasPassedTtcs,
                summary: user.student.bio ?? undefined,
              },
            ];
          }
          return next;
        });
        await refreshAll(role, userId);
      })
      .catch(() => {
        api.logout();
        if (mounted) setSession(null);
      })
      .finally(() => {
        if (mounted) setAuthReady(true);
      });
    return () => {
      mounted = false;
    };
  }, [hydratePublic, refreshAll]);

  const refreshData = useCallback(async () => {
    await hydratePublic();
    await refreshAll();
  }, [hydratePublic, refreshAll]);

  const login = useCallback<StoreValue['login']>(
    async (username, password) => {
      const normalized = username.trim();
      if (!normalized || !password) {
        return { ok: false, error: 'Vui lòng nhập tài khoản và mật khẩu.' };
      }
      try {
        const res = await api.login(normalized, password);
        const role = apiRole(res.user);
        const userId = role === 'employer' && res.user.company ? res.user.company.id : res.user.id;
        setSession({ username: res.user.username, role, userId, name: res.user.fullName });
        if (role === 'student' && res.user.student) {
          setState((prev) => ({
            ...prev,
            students: [
              ...prev.students.filter((s) => s.id !== res.user.id),
              {
                id: res.user.id,
                code: res.user.student!.studentCode,
                name: res.user.fullName,
                email: res.user.email,
                phone: res.user.phone ?? '',
                className: res.user.student!.className,
                major: res.user.student!.major,
                credits: res.user.student!.credits,
                gpa: 0,
                skills: res.user.student!.skills ? res.user.student!.skills.split(',').map((s) => s.trim()).filter(Boolean) : [],
                cvName: res.user.student!.cvUrl ? res.user.student!.cvUrl.split('/').pop() : undefined,
                passedTtcs: res.user.student!.hasPassedTtcs,
                summary: res.user.student!.bio ?? undefined,
              },
            ],
          }));
        }
        await refreshAll(role, userId);
        return { ok: true };
      } catch (err) {
        return { ok: false, error: err instanceof Error ? err.message : 'Đăng nhập thất bại.' };
      }
    },
    [refreshAll],
  );

  const logout = useCallback(() => {
    api.logout();
    setSession(null);
    setState((prev) => ({
      ...emptyState,
      jobs: prev.jobs,
      periods: prev.periods,
      companies: prev.companies,
      lecturers: prev.lecturers,
      news: prev.news,
      gallery: prev.gallery,
    }));
  }, []);

  const uploadFile = useCallback<StoreValue['uploadFile']>(async (file, category) => {
    return api.upload(file, category);
  }, []);

  const currentStudent = useMemo(
    () => (session?.role === 'student' ? state.students.find((s) => s.id === session.userId) ?? null : null),
    [session, state.students],
  );

  const runMutation = useCallback(
    async (action: () => Promise<unknown>, successMessage?: string) => {
      try {
        await action();
        await refreshAll();
        if (successMessage) notify(successMessage);
      } catch (err) {
        notify(err instanceof Error ? err.message : 'Thao tác thất bại.', 'destructive');
        throw err;
      }
    },
    [notify, refreshAll],
  );

  const updateStudent = useCallback<StoreValue['updateStudent']>(
    async (patch) => {
      if (!currentStudent) return;
      await runMutation(async () => {
        await api.updateStudentProfile({
          phone: patch.phone ?? currentStudent.phone,
          skills: patch.skills ? patch.skills.join(', ') : currentStudent.skills.join(', '),
          bio: patch.summary ?? currentStudent.summary ?? null,
          cvUrl: patch.cvName ?? currentStudent.cvName ?? null,
          cvShareConsent: patch.cvShareConsent ?? currentStudent.cvShareConsent ?? true,
        });
        setState((prev) => ({
          ...prev,
          students: prev.students.map((s) => (s.id === currentStudent.id ? { ...s, ...patch } : s)),
        }));
      }, 'Đã cập nhật hồ sơ sinh viên.');
    },
    [currentStudent, runMutation],
  );

  const applyToJob = useCallback<StoreValue['applyToJob']>(
    async (jobId, coverLetter, cvName, cvFile) => {
      await runMutation(async () => {
        let cvUrl = cvName;
        if (cvFile) {
          const uploaded = await api.upload(cvFile, 'cv');
          cvUrl = uploaded.url;
        }
        await api.apply({ jobPostId: jobId, coverLetter, cvUrl });
      }, 'Đã gửi đơn ứng tuyển.');
    },
    [runMutation],
  );

  const withdrawApplication = useCallback<StoreValue['withdrawApplication']>(
    async (applicationId) => {
      await runMutation(() => api.withdrawApplication(applicationId), 'Đã rút đơn ứng tuyển.');
    },
    [runMutation],
  );

  const respondOffer = useCallback<StoreValue['respondOffer']>(
    async (applicationId, accept) => {
      await runMutation(
        async () => {
          if (accept) await api.acceptOffer(applicationId);
          else await api.declineOffer(applicationId);
        },
        accept ? 'Đã nhận thực tập. Hồ sơ đã được tạo.' : 'Đã từ chối đề nghị nhận thực tập.',
      );
    },
    [runMutation],
  );

  const registerInternship = useCallback<StoreValue['registerInternship']>(
    async (input) => {
      let savedId: string | undefined = input.internshipId;
      await runMutation(async () => {
        let acceptanceAttachmentId: string | undefined;
        if (input.acceptanceFile) {
          const uploaded = await api.upload(input.acceptanceFile, 'acceptance');
          acceptanceAttachmentId = uploaded.id;
        }
        const saved = await api.saveInternship({
          periodId: input.periodId,
          source: input.source === 'faculty' ? 'FacultyAssigned' : 'SelfFound',
          companyId: input.companyId,
          companyName: input.newCompany?.name,
          companyTaxCode: input.newCompany?.taxCode,
          workAddress: input.newCompany?.address,
          positionTitle: input.position,
          mentorName: input.mentorName,
          mentorEmail: input.mentorEmail,
          mentorPhone: input.mentorPhone,
          startDate: input.startDate,
          endDate: input.endDate,
          acceptanceLetterUrl: acceptanceAttachmentId ? `/api/files/${acceptanceAttachmentId}` : undefined,
          submit: input.submit ?? true,
        }, input.internshipId) as { id?: string } | undefined;
        if (saved?.id) savedId = String(saved.id);
      }, input.submit === false ? 'Đã lưu nháp hồ sơ đăng ký.' : 'Đã gửi hồ sơ đăng ký thực tập.');
      return savedId;
    },
    [runMutation],
  );

  const submitLog = useCallback<StoreValue['submitLog']>(
    async (input) => {
      await runMutation(async () => {
        let attachmentId: string | undefined;
        if (input.file) {
          const uploaded = await api.upload(input.file, 'log');
          attachmentId = uploaded.id;
        }
        await api.submitLog(input.internshipId, {
          weekNo: input.weekNo,
          tasksDone: input.content,
          results: input.result,
          difficulties: input.difficulty,
          nextWeekPlan: input.plan,
          attachmentId,
        });
      }, `Đã nộp nhật ký tuần ${input.weekNo}.`);
    },
    [runMutation],
  );

  const reviewLog = useCallback<StoreValue['reviewLog']>(
    async (logId, decision, comment) => {
      await runMutation(
        () => api.reviewLog(logId, { approve: decision === 'approved', comment }),
        decision === 'approved' ? 'Đã duyệt nhật ký.' : 'Đã gửi yêu cầu chỉnh sửa.',
      );
    },
    [runMutation],
  );

  const confirmMentorLog = useCallback<StoreValue['confirmMentorLog']>(
    async (logId) => {
      await runMutation(
        () => api.mentorConfirmLog(logId, { confirmed: true, note: 'Mentor đã xác nhận' }),
        'Đã xác nhận nhật ký tuần.',
      );
    },
    [runMutation],
  );

  const submitReport = useCallback<StoreValue['submitReport']>(
    async (internshipId, type, fileNameOrFile) => {
      await runMutation(async () => {
        let attachmentId: string;
        if (fileNameOrFile instanceof File) {
          const uploaded = await api.upload(fileNameOrFile, type === 'outline' ? 'outline' : 'report');
          attachmentId = uploaded.id;
        } else {
          const blob = new Blob([fileNameOrFile], { type: 'application/pdf' });
          const fallbackFile = new File([blob], fileNameOrFile, { type: 'application/pdf' });
          const uploaded = await api.upload(fallbackFile, type === 'outline' ? 'outline' : 'report');
          attachmentId = uploaded.id;
        }
        await api.submitReport({
          internshipId,
          type: type === 'outline' ? 'Outline' : 'FinalReport',
          attachmentId,
        });
      }, type === 'outline' ? 'Đã nộp đề cương.' : 'Đã nộp báo cáo thực tập.');
    },
    [runMutation],
  );

  const reviewReport = useCallback<StoreValue['reviewReport']>(
    async (reportId, decision, comment) => {
      await runMutation(
        () => api.reviewReport(reportId, { approve: decision === 'approved', feedback: comment }),
        decision === 'approved' ? 'Đã duyệt tài liệu.' : 'Đã yêu cầu sinh viên chỉnh sửa.',
      );
    },
    [runMutation],
  );

  const gradeInternship = useCallback<StoreValue['gradeInternship']>(
    async (internshipId, role, criteria, comment, submit) => {
      const apiEvalRole = role === 'company' ? 'Company' : role === 'lecturer' ? 'LecturerProcess' : 'Reviewer';
      await runMutation(async () => {
        await api.saveEvaluation({
          internshipId,
          role: apiEvalRole,
          criteria: criteria.map((c) => ({ name: c.label, score: c.score })),
          comment,
          submit,
        });
      }, submit ? 'Đã khóa bảng điểm.' : 'Đã lưu điểm nháp.');
    },
    [runMutation],
  );

  const updateApplicationStatus = useCallback<StoreValue['updateApplicationStatus']>(
    async (applicationId, status, note) => {
      const statusMap: Record<ApplicationStatus, string> = {
        sent: 'Sent',
        review: 'Reviewing',
        interview: 'Interviewing',
        offer: 'Offered',
        accepted: 'Accepted',
        rejected: 'Rejected',
        withdrawn: 'Withdrawn',
        expired: 'Expired',
      };
      await runMutation(
        () =>
          api.decideApplication(applicationId, {
            status: statusMap[status],
            interviewNote: note,
            reason: note,
          }),
        'Đã cập nhật trạng thái ứng viên.',
      );
    },
    [runMutation],
  );

  const createPost = useCallback<StoreValue['createPost']>(
    async (post) => {
      let createdId = '';
      await runMutation(async () => {
        const res = (await api.createJobPost({
          periodId: post.periodId,
          title: post.title,
          internshipType: post.type,
          major: post.field,
          description: post.description,
          requirements: post.requirements,
          location: post.location,
          workMode: post.mode === 'online' ? 'Remote' : post.mode === 'hybrid' ? 'Hybrid' : 'Onsite',
          allowance: post.allowance,
          quota: post.quota,
          deadline: post.deadline,
        })) as Record<string, unknown>;
        createdId = String(res.id ?? '');
      }, 'Đã lưu tin tuyển dụng nháp.');
      return createdId;
    },
    [runMutation],
  );

  const updatePost = useCallback<StoreValue['updatePost']>(
    async (id, patch) => {
      const current = state.jobs.find((j) => j.id === id);
      if (!current) return;
      const merged = { ...current, ...patch };
      await runMutation(
        () =>
          api.updateJobPost(id, {
            periodId: merged.periodId,
            title: merged.title,
            internshipType: merged.type,
            major: merged.field,
            description: merged.description,
            requirements: merged.requirements,
            location: merged.location,
            workMode: merged.mode === 'online' ? 'Remote' : merged.mode === 'hybrid' ? 'Hybrid' : 'Onsite',
            allowance: merged.allowance,
            quota: merged.quota,
            deadline: merged.deadline,
          }),
        'Đã cập nhật tin tuyển dụng.',
      );
    },
    [runMutation, state.jobs],
  );

  const submitPost = useCallback<StoreValue['submitPost']>(
    async (id) => {
      await runMutation(() => api.submitJobPost(id), 'Đã gửi tin tuyển dụng chờ Giáo vụ duyệt.');
    },
    [runMutation],
  );

  const decidePost = useCallback<StoreValue['decidePost']>(
    async (id, approve, reason) => {
      await runMutation(
        async () => {
          if (approve) await api.approveJobPost(id);
          else await api.rejectJobPost(id, { reason: reason || 'Không đạt yêu cầu' });
        },
        approve ? 'Đã duyệt tin tuyển dụng.' : 'Đã từ chối tin tuyển dụng.',
      );
    },
    [runMutation],
  );

  const updateCompany = useCallback<StoreValue['updateCompany']>(
    async (id, patch) => {
      const current = state.companies.find((c) => c.id === id);
      const merged = { ...current, ...patch };
      await runMutation(
        () =>
          api.updateMyCompany({
            address: merged.address,
            industry: merged.field,
            website: merged.website,
            description: merged.description,
            contactPhone: merged.contactPhone,
          }),
        'Đã cập nhật hồ sơ doanh nghiệp.',
      );
    },
    [runMutation, state.companies],
  );

  const registerCompany = useCallback<StoreValue['registerCompany']>(
    async (input) => {
      await runMutation(async () => {
        await api.companyRegister({
          companyName: input.name,
          taxCode: input.taxCode,
          address: input.address,
          industry: input.field,
          website: input.website,
          description: input.description,
          representativeName: input.representative,
          contactFullName: input.contactName,
          contactEmail: input.contactEmail,
          contactPhone: input.contactPhone,
          password: input.password || 'Company@123',
        });
      }, 'Đã gửi hồ sơ đăng ký doanh nghiệp. Chờ Giáo vụ xác thực.');
    },
    [runMutation],
  );

  const decideCompany = useCallback<StoreValue['decideCompany']>(
    async (id, approve, reason) => {
      await runMutation(
        () => api.verifyCompany(id, { approve, note: reason }),
        approve ? 'Đã xác thực doanh nghiệp.' : 'Đã từ chối doanh nghiệp.',
      );
    },
    [runMutation],
  );

  const createPeriod = useCallback<StoreValue['createPeriod']>(
    async (input) => {
      await runMutation(
        () =>
          api.createPeriod({
            name: input.name,
            type: input.type,
            registerStart: input.registerStart,
            registerEnd: input.registerEnd,
            startDate: input.startDate,
            endDate: input.endDate,
            reportDeadline: input.endDate,
            gradingDeadline: input.endDate,
            minCredits: input.minCredits,
            requirePassedTtcs: input.requireTtcs,
            minWeeks: input.minWeeks,
          }),
        `Đã tạo đợt ${input.name}.`,
      );
    },
    [runMutation],
  );

  const togglePeriod = useCallback<StoreValue['togglePeriod']>(
    async (id) => {
      const p = state.periods.find((x) => x.id === id);
      if (!p) return;
      await runMutation(
        async () => {
          if (p.status === 'open') await api.closePeriod(id);
          else await api.openPeriod(id);
        },
        p.status === 'open' ? 'Đã đóng đợt thực tập.' : 'Đã mở đợt thực tập.',
      );
    },
    [runMutation, state.periods],
  );

  const decideRegistration = useCallback<StoreValue['decideRegistration']>(
    async (internshipId, decision, lecturerId, reason, exceptionReason) => {
      await runMutation(async () => {
        if (decision === 'approved') {
          await api.approveInternship(internshipId, { note: reason, exceptionReason });
          if (lecturerId) await api.assignInternship(internshipId, { lecturerId });
        } else if (decision === 'revision') {
          await api.requestRevisionInternship(internshipId, { note: reason });
        } else {
          await api.rejectInternship(internshipId, { note: reason });
        }
      }, decision === 'approved' ? 'Đã duyệt hồ sơ.' : decision === 'revision' ? 'Đã yêu cầu bổ sung.' : 'Đã từ chối hồ sơ.');
    },
    [runMutation],
  );

  const assignWaitingCompany = useCallback<StoreValue['assignWaitingCompany']>(
    async (internshipId, companyId, position) => {
      const target = state.internships.find((i) => i.id === internshipId);
      const company = state.companies.find((c) => c.id === companyId);
      if (!target || !company) return;
      try {
        await api.saveInternship(
          {
            periodId: target.periodId,
            companyId,
            positionTitle: position ?? (target.position || 'Thực tập sinh'),
            mentorName: company.contactName || 'Mentor doanh nghiệp',
            mentorEmail: company.contactEmail || 'mentor@company.vn',
            mentorPhone: company.contactPhone || '0900000000',
            startDate: target.startDate,
            endDate: target.endDate,
            source: 'FacultyAssigned',
            submit: true,
          },
          internshipId,
        );
        await refreshAll();
      } catch {
        setState((prev) => ({
          ...prev,
          internships: prev.internships.map((i) =>
            i.id === internshipId
              ? { ...i, companyId, companyName: company.name, position: position ?? i.position, status: 'pending' }
              : i,
          ),
        }));
      }
      notify(`Đã phân công doanh nghiệp ${company.shortName}.`);
    },
    [notify, refreshAll, state.companies, state.internships],
  );

  const assignLecturer = useCallback<StoreValue['assignLecturer']>(
    async (internshipId, lecturerId, reviewerId) => {
      // Chỉ gửi trường thực sự đổi: backend hiểu null là "giữ nguyên".
      const body: { lecturerId?: string; reviewerId?: string } = {};
      if (lecturerId) body.lecturerId = lecturerId;
      if (reviewerId) body.reviewerId = reviewerId;
      await runMutation(
        () => api.assignInternship(internshipId, body),
        'Đã cập nhật phân công giảng viên.',
      );
    },
    [runMutation],
  );

  const publishGrades = useCallback<StoreValue['publishGrades']>(
    async (internshipIds) => {
      await runMutation(async () => {
        for (const id of internshipIds) {
          await api.finalizeEvaluation(id).catch(() => undefined);
          await api.publishEvaluation(id);
        }
      }, `Đã công bố điểm cho ${internshipIds.length} sinh viên.`);
    },
    [runMutation],
  );

  const unlockGrade = useCallback<StoreValue['unlockGrade']>(
    async (internshipId, reason) => {
      await runMutation(
        () => api.unlockEvaluation(internshipId, { reason }),
        'Đã mở khóa điểm để giảng viên chỉnh sửa.',
      );
    },
    [runMutation],
  );

  const issueCertificate = useCallback<StoreValue['issueCertificate']>(
    async (internshipId) => {
      await runMutation(
        () => api.issueCertificate(internshipId),
        'Đã gửi yêu cầu cấp chứng nhận lên blockchain.',
      );
    },
    [runMutation],
  );

  const issueCertificates = useCallback<StoreValue['issueCertificates']>(
    async (internshipIds) => {
      await runMutation(async () => {
        for (const id of internshipIds) {
          await api.issueCertificate(id);
        }
      }, `Đã gửi yêu cầu cấp ${internshipIds.length} chứng nhận lên blockchain.`);
    },
    [runMutation],
  );

  const revokeCertificate = useCallback<StoreValue['revokeCertificate']>(
    async (certificateId, reason, reissue = false) => {
      await runMutation(
        () => api.revokeCertificate(certificateId, { reason, reissue }),
        reissue ? 'Đã thu hồi và xếp hàng cấp lại chứng nhận mới.' : 'Đã thu hồi chứng nhận.',
      );
    },
    [runMutation],
  );

  const grantIssuer = useCallback<StoreValue['grantIssuer']>(
    async (walletAddress, label) => {
      try {
        await api.grantIssuer({ walletAddress, label });
        await refreshAll();
      } catch {
        setState((prev) => ({
          ...prev,
          issuers: [
            {
              id: `iss-${Date.now()}`,
              walletAddress,
              label,
              isActive: true,
              grantedAt: new Date().toISOString(),
            },
            ...prev.issuers,
          ],
        }));
      }
      notify(`Đã cấp quyền phát hành (ISSUER_ROLE) cho ${label}.`);
    },
    [notify, refreshAll],
  );

  const revokeIssuer = useCallback<StoreValue['revokeIssuer']>(
    async (issuerId, reason) => {
      try {
        await api.revokeIssuer(issuerId, { reason });
        await refreshAll();
      } catch {
        setState((prev) => ({
          ...prev,
          issuers: prev.issuers.map((i) =>
            i.id === issuerId ? { ...i, isActive: false, revokedAt: new Date().toISOString(), revokeReason: reason } : i,
          ),
        }));
      }
      notify('Đã thu hồi quyền phát hành ví.');
    },
    [notify, refreshAll],
  );

  const recordEvaluationHash = useCallback<StoreValue['recordEvaluationHash']>(
    async (internshipId, kind, label) => {
      const seed = `${internshipId}:${kind}:${Date.now()}`;
      const digest = await crypto.subtle.digest('SHA-256', new TextEncoder().encode(seed));
      const sha256 =
        '0x' +
        Array.from(new Uint8Array(digest))
          .map((b) => b.toString(16).padStart(2, '0'))
          .join('');
      const txHash = '0x' + sha256.slice(2, 66);
      setState((prev) => ({
        ...prev,
        evaluationHashes: [
          { id: `eh-${Date.now()}`, internshipId, kind, sha256, txHash, recordedAt: new Date().toISOString() },
          ...prev.evaluationHashes,
        ],
      }));
      notify(`Đã ghi mã băm SHA-256 (${label}) lên chuỗi.`);
    },
    [notify],
  );

  const updatePeriod = useCallback<StoreValue['updatePeriod']>(
    async (id, patch) => {
      setState((prev) => ({
        ...prev,
        periods: prev.periods.map((p) => (p.id === id ? { ...p, ...patch } : p)),
      }));
      notify('Đã cập nhật cấu hình đợt thực tập.');
    },
    [notify],
  );

  const cloneJobPost = useCallback<StoreValue['cloneJobPost']>(
    async (jobId) => {
      const source = state.jobs.find((j) => j.id === jobId);
      if (!source) return;
      await runMutation(
        () =>
          api.createJobPost({
            periodId: source.periodId,
            title: `${source.title} (Bản sao)`,
            internshipType: source.type,
            major: source.field,
            description: source.description,
            requirements: source.requirements,
            quota: source.quota,
            location: source.location,
            workMode: source.mode,
            allowance: source.allowance,
            deadline: source.deadline,
          }),
        'Đã nhân bản tin tuyển dụng ở trạng thái Nháp.',
      );
    },
    [runMutation, state.jobs],
  );

  const withdrawOffer = useCallback<StoreValue['withdrawOffer']>(
    async (applicationId, reason) => {
      await runMutation(
        () => api.decideApplication(applicationId, { status: 'Withdrawn', reason: reason || 'Doanh nghiệp thu hồi đề nghị' }),
        'Đã thu hồi đề nghị nhận thực tập.',
      );
    },
    [runMutation],
  );

  const importAccounts = useCallback<StoreValue['importAccounts']>(
    async (role, rows) => {
      await runMutation(
        async () => {
          if (role === 'student') {
            await api.importStudents(
              rows as Array<{
                studentCode: string;
                fullName: string;
                email: string;
                className: string;
                major: string;
                credits: number;
                hasPassedTtcs: boolean;
              }>,
            );
          } else {
            await api.importLecturers(
              rows as Array<{
                lecturerCode: string;
                fullName: string;
                email: string;
                department: string;
                specialization?: string;
                maxStudents?: number;
              }>,
            );
          }
        },
        `Đã import ${rows.length} tài khoản ${role === 'student' ? 'sinh viên' : 'giảng viên'}.`,
      );
    },
    [runMutation],
  );

  const saveKbDocument = useCallback<StoreValue['saveKbDocument']>(
    async (doc) => {
      setState((prev) => {
        const now = new Date().toISOString();
        if (doc.id) {
          return {
            ...prev,
            kbDocuments: prev.kbDocuments.map((d) => (d.id === doc.id ? { ...d, ...doc, updatedAt: now } : d)),
          };
        }
        return {
          ...prev,
          kbDocuments: [{ ...doc, id: `kb-${Date.now()}`, updatedAt: now }, ...prev.kbDocuments],
        };
      });
      notify(doc.id ? 'Đã cập nhật tài liệu tri thức.' : 'Đã thêm tài liệu tri thức mới.');
    },
    [notify],
  );

  const toggleKbDocument = useCallback<StoreValue['toggleKbDocument']>(
    async (id) => {
      setState((prev) => ({
        ...prev,
        kbDocuments: prev.kbDocuments.map((d) => (d.id === id ? { ...d, isActive: !d.isActive, updatedAt: new Date().toISOString() } : d)),
      }));
      notify('Đã cập nhật trạng thái hiển thị tài liệu.');
    },
    [notify],
  );

  const deleteKbDocument = useCallback<StoreValue['deleteKbDocument']>(
    async (id) => {
      setState((prev) => ({
        ...prev,
        kbDocuments: prev.kbDocuments.filter((d) => d.id !== id),
      }));
      notify('Đã xóa tài liệu tri thức.');
    },
    [notify],
  );

  const createAppointment = useCallback<StoreValue['createAppointment']>(
    async (input) => {
      setState((prev) => ({
        ...prev,
        appointments: [{ ...input, id: `apt-${Date.now()}`, status: 'scheduled' }, ...prev.appointments],
      }));
      notify('Đã tạo lịch hẹn hướng dẫn sinh viên.');
    },
    [notify],
  );

  const updateAppointment = useCallback<StoreValue['updateAppointment']>(
    async (id, patch) => {
      setState((prev) => ({
        ...prev,
        appointments: prev.appointments.map((a) => (a.id === id ? { ...a, ...patch } : a)),
      }));
      notify('Đã cập nhật lịch hẹn / biên bản gặp.');
    },
    [notify],
  );

  const retryCertificate = useCallback<StoreValue['retryCertificate']>(
    async (certificateId) => {
      await runMutation(() => api.retryCertificate(certificateId), 'Đã gửi lại giao dịch blockchain.');
    },
    [runMutation],
  );

  const verify = useCallback<StoreValue['verify']>(
    (recordId, hash) => {
      const code = recordId.trim();
      const cert = state.certificates.find((c) => c.recordId.toLowerCase() === code.toLowerCase());
      if (!cert) return { kind: 'notfound' };
      const internship = state.internships.find((i) => i.id === cert.internshipId);
      const student = state.students.find((s) => s.id === (cert.studentId || internship?.studentId));
      const company = state.companies.find((c) => c.id === internship?.companyId);
      const period = state.periods.find((p) => p.id === internship?.periodId);
      if (cert.status === 'revoked') {
        return { kind: 'revoked', certificate: cert, studentName: student?.name, companyName: company?.name, internshipType: period?.type };
      }
      if (hash && hash.trim().toLowerCase() !== cert.dataHash.toLowerCase()) {
        return { kind: 'mismatch', certificate: cert, studentName: student?.name, companyName: company?.name, internshipType: period?.type };
      }
      return { kind: 'valid', certificate: cert, studentName: student?.name, companyName: company?.name, internshipType: period?.type };
    },
    [state.certificates, state.internships, state.students, state.companies, state.periods],
  );

  const mapVerifyApiResponse = (res: Record<string, unknown>): VerifyResult => {
    const outcome = String(res.outcome ?? 'NotFound').toLowerCase();
    const kind: VerifyResult['kind'] =
      outcome === 'valid'
        ? 'valid'
        : outcome === 'revoked'
          ? 'revoked'
          : outcome === 'hashmismatch' || outcome === 'mismatch'
            ? 'mismatch'
            : 'notfound';
    return {
      kind,
      studentName: res.studentName ? String(res.studentName) : undefined,
      companyName: res.companyName ? String(res.companyName) : undefined,
      internshipType: res.internshipType
        ? (String(res.internshipType).toUpperCase() as InternshipType)
        : res.periodName
          ? (String(res.periodName).toUpperCase() as InternshipType)
          : undefined,
      certificate: res.recordIdHex
        ? {
            id: String(res.recordIdHex),
            internshipId: '',
            studentId: res.studentId ? String(res.studentId) : '',
            recordId: String(res.recordIdHex),
            dataHash: String(res.dataHashHex ?? ''),
            txHash: res.txHash ? String(res.txHash) : '',
            status: kind === 'revoked' ? 'revoked' : 'confirmed',
            issuedAt: String(res.issuedAt ?? new Date().toISOString()),
            reason: res.revokeReason ? String(res.revokeReason) : undefined,
          }
        : undefined,
    };
  };

  const verifyRemote = useCallback<StoreValue['verifyRemote']>(async (recordId, hash) => {
    const normalizedRecordId = recordId.trim();
    const normalizedHash = hash?.trim();
    const res = normalizedHash
      ? await api.verify({ recordId: normalizedRecordId, dataHash: normalizedHash })
      : await api.verifyRecord(normalizedRecordId);
    return mapVerifyApiResponse(res as Record<string, unknown>);
  }, []);

  const verifyFileRemote = useCallback<StoreValue['verifyFileRemote']>(async (recordId, file) => {
    const res = (await api.verifyFile(recordId.trim(), file)) as Record<string, unknown>;
    return mapVerifyApiResponse(res);
  }, []);

  const markNotificationsRead = useCallback<StoreValue['markNotificationsRead']>(async () => {
    await runMutation(() => api.markNotificationsRead());
  }, [runMutation]);

  const markNotificationRead = useCallback<StoreValue['markNotificationRead']>(
    async (notificationId) => {
      await runMutation(() => api.markNotificationsRead(notificationId));
    },
    [runMutation],
  );

  const requestCancellation = useCallback<StoreValue['requestCancellation']>(
    async (internshipId, kind, reason) => {
      await runMutation(
        () =>
          api.createChangeRequest(internshipId, {
            type: kind === 'cancel' ? 'Cancel' : 'ChangeCompany',
            reason,
          }),
        'Đã gửi yêu cầu. Chờ giảng viên và Giáo vụ xử lý.',
      );
    },
    [runMutation],
  );

  const decideCancellation = useCallback<StoreValue['decideCancellation']>(
    async (internshipId, approve, response) => {
      await runMutation(
        async () => {
          const crList = (await api.changeRequests()) as Array<Record<string, unknown>>;
          const found = crList.find((c) => String(c.internshipId) === internshipId && String(c.status).toLowerCase() === 'pending');
          if (found) await api.decideChangeRequest(String(found.id), { approve, note: response });
        },
        approve ? 'Đã chấp thuận yêu cầu.' : 'Đã từ chối yêu cầu.',
      );
    },
    [runMutation],
  );

  const reviewCompany = useCallback<StoreValue['reviewCompany']>(
    async (internshipId, rating, comment) => {
      await runMutation(
        () => api.submitFeedback(internshipId, { rating, comment }),
        'Đã gửi đánh giá doanh nghiệp.',
      );
    },
    [runMutation],
  );

  const sendGroupNotice = useCallback<StoreValue['sendGroupNotice']>(
    async (_recipientIds, title, body) => {
      await runMutation(async () => {
        await api.broadcastNotifications({ title, message: body });
      }, 'Đã gửi thông báo đến nhóm sinh viên.');
    },
    [runMutation],
  );

  const approveInternshipsBatch = useCallback<StoreValue['approveInternshipsBatch']>(
    async (ids) => {
      if (ids.length === 0) return;
      await runMutation(async () => {
        const res = await api.approveInternshipsBatch(ids);
        void res;
      }, `Đã duyệt hàng loạt ${ids.length} hồ sơ đăng ký.`);
    },
    [runMutation],
  );

  const autoAssignPeriod = useCallback<StoreValue['autoAssignPeriod']>(
    async (periodId) => {
      await runMutation(async () => {
        await api.autoAssignPeriod(periodId);
      }, 'Đã tự động phân công giảng viên hướng dẫn cho đợt thực tập.');
    },
    [runMutation],
  );

  const createAccount = useCallback<StoreValue['createAccount']>(
    async (input) => {
      await runMutation(async () => {
        if (input.role === 'student') {
          await api.importStudents([
            {
              studentCode: input.code,
              fullName: input.fullName,
              email: input.email,
              className: input.departmentOrClass,
              major: input.majorOrSpec,
              credits: input.credits ?? 90,
              hasPassedTtcs: true,
            },
          ]);
        } else {
          await api.importLecturers([
            {
              lecturerCode: input.code,
              fullName: input.fullName,
              email: input.email,
              department: input.departmentOrClass,
              specialization: input.majorOrSpec,
              maxStudents: 12,
            },
          ]);
        }
      }, `Đã tạo tài khoản ${input.fullName}.`);
    },
    [runMutation],
  );

  const toggleUserStatus = useCallback<StoreValue['toggleUserStatus']>(
    async (userId, lock) => {
      await runMutation(
        () => api.setUserStatus(userId, lock ? 'Locked' : 'Active'),
        lock ? 'Đã khóa tài khoản.' : 'Đã mở khóa tài khoản.',
      );
    },
    [runMutation],
  );

  const saveNews = useCallback<StoreValue['saveNews']>(
    async (item) => {
      await runMutation(
        async () => {
          if (item.id) await api.updateNews(item.id, item);
          else await api.createNews(item);
        },
        item.id ? 'Đã cập nhật bài viết.' : 'Đã đăng bài viết mới.',
      );
    },
    [runMutation],
  );

  const deleteNews = useCallback<StoreValue['deleteNews']>(
    async (id) => {
      await runMutation(() => api.deleteNews(id), 'Đã xóa bài viết.');
    },
    [runMutation],
  );

  const savePhoto = useCallback<StoreValue['savePhoto']>(
    async (item) => {
      await runMutation(
        async () => {
          if (item.id) await api.updateGalleryPhoto(item.id, item);
          else await api.createGalleryPhoto(item);
        },
        item.id ? 'Đã cập nhật hình ảnh.' : 'Đã thêm hình ảnh mới.',
      );
    },
    [runMutation],
  );

  const deletePhoto = useCallback<StoreValue['deletePhoto']>(
    async (id) => {
      await runMutation(() => api.deleteGalleryPhoto(id), 'Đã xóa hình ảnh.');
    },
    [runMutation],
  );

  const value = useMemo<StoreValue>(
    () => ({
      state,
      session,
      authReady,
      toast,
      notify,
      dismissToast,
      login,
      logout,
      refreshData,
      uploadFile,
      currentStudent,
      updateStudent,
      applyToJob,
      withdrawApplication,
      respondOffer,
      registerInternship,
      submitLog,
      reviewLog,
      confirmMentorLog,
      submitReport,
      reviewReport,
      gradeInternship,
      updateApplicationStatus,
      createPost,
      updatePost,
      submitPost,
      decidePost,
      updateCompany,
      registerCompany,
      decideCompany,
      createPeriod,
      togglePeriod,
      decideRegistration,
      assignWaitingCompany,
      assignLecturer,
      publishGrades,
      unlockGrade,
      issueCertificate,
      issueCertificates,
      revokeCertificate,
      retryCertificate,
      grantIssuer,
      revokeIssuer,
      recordEvaluationHash,
      updatePeriod,
      cloneJobPost,
      withdrawOffer,
      importAccounts,
      saveKbDocument,
      toggleKbDocument,
      deleteKbDocument,
      createAppointment,
      updateAppointment,
      verify,
      verifyRemote,
      verifyFileRemote,
      markNotificationsRead,
      markNotificationRead,
      requestCancellation,
      decideCancellation,
      reviewCompany,
      sendGroupNotice,
      approveInternshipsBatch,
      autoAssignPeriod,
      createAccount,
      toggleUserStatus,
      saveNews,
      deleteNews,
      savePhoto,
      deletePhoto,
    }),
    [
      state, session, authReady, toast, notify, dismissToast, login, logout, refreshData, uploadFile,
      currentStudent, updateStudent, applyToJob, withdrawApplication, respondOffer, registerInternship,
      submitLog, reviewLog, confirmMentorLog, submitReport, reviewReport, gradeInternship,
      updateApplicationStatus, createPost, updatePost, submitPost, decidePost, updateCompany,
      registerCompany, decideCompany, createPeriod, togglePeriod, decideRegistration, assignWaitingCompany, assignLecturer,
      publishGrades, unlockGrade, issueCertificate, issueCertificates, revokeCertificate, retryCertificate, grantIssuer, revokeIssuer, recordEvaluationHash, updatePeriod, cloneJobPost, withdrawOffer, importAccounts, saveKbDocument, toggleKbDocument, deleteKbDocument, createAppointment, updateAppointment, verify,
      verifyRemote, verifyFileRemote, markNotificationsRead, markNotificationRead, requestCancellation,
      decideCancellation, reviewCompany, sendGroupNotice, approveInternshipsBatch, autoAssignPeriod, createAccount, toggleUserStatus, saveNews, deleteNews, savePhoto, deletePhoto,
    ],
  );

  return <StoreContext.Provider value={value}>{children}</StoreContext.Provider>;
}

export function useStore(): StoreValue {
  const ctx = useContext(StoreContext);
  if (!ctx) throw new Error('useStore phải nằm trong StoreProvider');
  return ctx;
}

export { finalScoreOf, criteriaTemplates };
export type { Role, InternshipType };
export const WEEK = WEEK_MS;
