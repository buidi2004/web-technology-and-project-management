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
import { mapCompany, mapJob } from './recruitment';
import { api, getAccessToken, type ApiUser, type AttachmentUploadResult } from '@/lib/api';
import { kbRoleToApi, mapKbDocument, toKbDocumentInput } from '@/lib/kb';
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
  LaggingStudentItem,
  Lecturer,
  LogStatus,
  Notification,
  OfferTerms,
  Period,
  PortalNews,
  PortalStats,
  Report,
  ReportStatus,
  Role,
  Session,
  Student,
  VerifyResult,
  WeeklyLog,
} from './types';

const WEEK_MS = 7 * 24 * 60 * 60 * 1000;

async function mapWithConcurrency<T, R>(
  items: readonly T[],
  limit: number,
  worker: (item: T, index: number) => Promise<R>,
): Promise<R[]> {
  if (items.length === 0) return [];
  const results = new Array<R>(items.length);
  let cursor = 0;
  const runners = Array.from({ length: Math.min(limit, items.length) }, async () => {
    while (cursor < items.length) {
      const idx = cursor++;
      results[idx] = await worker(items[idx], idx);
    }
  });
  await Promise.all(runners);
  return results;
}

export type ToastTone = 'info' | 'success' | 'warning' | 'destructive';
export interface Toast {
  id: number;
  message: string;
  tone: ToastTone;
}

const emptyState: AppState = {
  students: [],
  lecturers: [],
  companies: [],
  periods: [],
  jobs: [],
  applications: [],
  internships: [],
  laggingStudents: [],
  logs: [],
  reports: [],
  evaluations: [],
  certificates: [],
  issuers: [],
  kbDocuments: [],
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
  respondOffer: (applicationId: string, accept: boolean, reason?: string) => Promise<void>;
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
  confirmMentorLog: (logId: string, note?: string) => Promise<void>;
  assignMentor: (internshipId: string, mentorId: string) => Promise<void>;
  submitReport: (internshipId: string, type: 'outline' | 'final', fileNameOrFile: string | File) => Promise<void>;
  reviewReport: (reportId: string, decision: 'approved' | 'revision', comment: string) => Promise<void>;
  gradeInternship: (
    internshipId: string,
    role: 'company' | 'lecturer_process' | 'lecturer' | 'reviewer',
    criteria: Criterion[],
    comment: string,
    submit: boolean,
    signedFileAttachmentId?: string | null,
  ) => Promise<void>;
  updateApplicationStatus: (
    applicationId: string,
    status: ApplicationStatus,
    note?: string,
    interviewAt?: string,
    interviewLocation?: string,
    offer?: OfferTerms,
  ) => Promise<void>;
  createPost: (post: Omit<JobPost, 'id' | 'code' | 'accepted' | 'createdAt' | 'status'> & { code?: string }) => Promise<string>;
  updatePost: (id: string, patch: Partial<JobPost>) => Promise<void>;
  submitPost: (id: string) => Promise<void>;
  decidePost: (id: string, approve: boolean, reason?: string) => Promise<void>;
  updateCompany: (id: string, patch: Partial<AppState['companies'][number]>) => Promise<void>;
  registerCompany: (input: Omit<Company, 'id' | 'status' | 'logoText' | 'shortName'> & { shortName?: string; password: string; proof?: File }) => Promise<void>;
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
  cancelInternship: (internshipId: string, reason: string) => Promise<void>;
  finalizeGrade: (internshipId: string) => Promise<void>;
  publishGrades: (internshipIds: string[]) => Promise<void>;
  publishPeriodGrades: (periodId: string) => Promise<number>;
  unlockGrade: (internshipId: string, reason: string) => Promise<void>;
  issueCertificate: (internshipId: string) => Promise<void>;
  issueCertificates: (internshipIds: string[]) => Promise<void>;
  issuePeriodCertificates: (periodId: string) => Promise<void>;
  revokeCertificate: (certificateId: string, reason: string, reissue?: boolean) => Promise<void>;
  retryCertificate: (certificateId: string) => Promise<void>;
  grantIssuer: (walletAddress: string, label: string) => Promise<void>;
  revokeIssuer: (issuerId: string, reason: string) => Promise<void>;
  recordEvaluationHash: (internshipId: string, kind: EvaluationHashRecord['kind'], label: string) => Promise<void>;
  updatePeriod: (id: string, patch: Partial<Period>) => Promise<void>;
  cloneJobPost: (jobId: string) => Promise<void>;
  importAccounts: (
    role: 'student' | 'lecturer',
    rows: Array<Record<string, unknown>>,
  ) => Promise<void>;
  saveKbDocument: (doc: Omit<KbDocument, 'id' | 'updatedAt'> & { id?: string }) => Promise<void>;
  toggleKbDocument: (id: string) => Promise<void>;
  deleteKbDocument: (id: string) => Promise<void>;
  uploadKbDocument: (file: File, meta: Pick<KbDocument, 'title' | 'category' | 'visibilityRoles' | 'summary'>) => Promise<void>;
  reindexKb: () => Promise<void>;
  createAppointment: (input: Omit<Appointment, 'id' | 'status'>) => Promise<void>;
  updateAppointment: (id: string, patch: Partial<Appointment>) => Promise<void>;
  verify: (recordId: string, hash?: string) => VerifyResult;
  verifyRemote: (recordId: string, hash?: string) => Promise<VerifyResult>;
  verifyFileRemote: (recordId: string, file: File) => Promise<VerifyResult>;
  markNotificationsRead: () => Promise<void>;
  markNotificationRead: (notificationId: string) => Promise<void>;
  requestCancellation: (
    internshipId: string,
    kind: 'cancel' | 'change',
    reason: string,
    newCompany?: { name?: string; taxCode?: string; address?: string },
  ) => Promise<void>;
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

async function loadAdminUsers() {
  const pageSize = 500;
  const first = await api.adminUsers('?pageSize=' + pageSize);
  const items = [...first.items];
  for (let page = 2; page <= Math.ceil(first.total / pageSize); page++) {
    const result = await api.adminUsers('?pageSize=' + pageSize + '&page=' + page);
    items.push(...result.items);
  }
  return { items };
}

function mapPeriod(period: Record<string, unknown>): Period {
  const cfg = period.config as Record<string, unknown> | undefined;
  const cw = Number(cfg?.companyWeight ?? 0.4);
  const pw = Number(cfg?.processWeight ?? 0.2);
  const rw = Number(cfg?.reportWeight ?? 0.4);
  const rvw = Number(cfg?.reviewerWeight ?? 0);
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
    reportDeadline: String(period.reportDeadline ?? ''),
    gradingDeadline: String(period.gradingDeadline ?? ''),
    backendConfig: cfg,
    maxReviewStudents: cfg?.maxReviewStudents != null ? Number(cfg.maxReviewStudents) : undefined,
    requireTtcs: Boolean(cfg?.requirePassedTtcs),
    minWeeks: Number(cfg?.minDurationWeeks ?? cfg?.minWeeks ?? 8),
    maxWeeks: cfg?.maxDurationWeeks != null ? Number(cfg.maxDurationWeeks) : undefined,
    minLogPercent: cfg?.minLogPercent != null ? Number(cfg.minLogPercent) : undefined,
    maxStudentsPerLecturer: cfg?.maxStudentsPerLecturer != null ? Number(cfg.maxStudentsPerLecturer) : undefined,
    maxApplicationsPerStudent: cfg?.maxApplicationsPerStudent != null ? Number(cfg.maxApplicationsPerStudent) : undefined,
    offerExpiryDays: cfg?.offerExpiryDays != null ? Number(cfg.offerExpiryDays) : undefined,
    changeCompanyWindowWeeks: cfg?.changeCompanyWindowWeeks != null ? Number(cfg.changeCompanyWindowWeeks) : undefined,
    evaluationOpenBeforeEndDays: cfg?.evaluationOpenBeforeEndDays != null ? Number(cfg.evaluationOpenBeforeEndDays) : undefined,
    passScore: cfg?.passScore != null ? Number(cfg.passScore) : undefined,
    weights: {
      company: Number((cw * 100).toFixed(8)),
      process: Number((pw * 100).toFixed(8)),
      report: Number((rw * 100).toFixed(8)),
      reviewer: Number((rvw * 100).toFixed(8)),
    },
    status: period.status === 'Draft' ? 'upcoming' : String(period.status ?? 'Open').toLowerCase() as Period['status'],
  };
}

function periodRequest(input: Omit<Period, 'id' | 'status'>) {
  const isGraduation = input.type === 'TTTN';
  const weights = input.weights ?? {
    company: isGraduation ? 30 : 40,
    process: isGraduation ? 0 : 20,
    report: isGraduation ? 30 : 40,
    reviewer: isGraduation ? 40 : 0,
  };
  return {
    name: input.name,
    type: input.type,
    registerStart: input.registerStart,
    registerEnd: input.registerEnd,
    startDate: input.startDate,
    endDate: input.endDate,
    reportDeadline: input.reportDeadline || input.endDate,
    gradingDeadline: input.gradingDeadline || input.endDate,
    config: {
      requireProposal: isGraduation,
      ...input.backendConfig,
      minCredits: input.minCredits,
      requirePassedTtcs: input.requireTtcs,
      minDurationWeeks: input.minWeeks,
      maxDurationWeeks: input.maxWeeks ?? (isGraduation ? 15 : 8),
      minLogPercent: input.minLogPercent ?? 80,
      maxStudentsPerLecturer: input.maxStudentsPerLecturer ?? 15,
      maxReviewStudents: input.maxReviewStudents ?? 15,
      ...(input.maxApplicationsPerStudent != null ? { maxApplicationsPerStudent: input.maxApplicationsPerStudent } : {}),
      ...(input.offerExpiryDays != null ? { offerExpiryDays: input.offerExpiryDays } : {}),
      ...(input.changeCompanyWindowWeeks != null ? { changeCompanyWindowWeeks: input.changeCompanyWindowWeeks } : {}),
      ...(input.evaluationOpenBeforeEndDays != null ? { evaluationOpenBeforeEndDays: input.evaluationOpenBeforeEndDays } : {}),
      ...(input.passScore != null ? { passScore: input.passScore } : {}),
      companyWeight: weights.company / 100,
      processWeight: weights.process / 100,
      reportWeight: weights.report / 100,
      reviewerWeight: weights.reviewer / 100,
    },
  };
}

function mapApplication(a: Record<string, unknown>): Application {
  const st = String(a.status ?? 'Sent').toLowerCase();
  const statusMap: Record<string, ApplicationStatus> = {
    sent: 'sent',
    underreview: 'review',
    interview: 'interview',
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
    cvUrl: a.cvUrl ? String(a.cvUrl) : undefined,
    jobTitle: String(a.jobTitle ?? ''),
    companyName: String(a.companyName ?? ''),
    interviewAt: a.interviewAt ? String(a.interviewAt) : undefined,
    interviewLocation: a.interviewLocation ? String(a.interviewLocation) : undefined,
    interviewNote: a.interviewNote ? String(a.interviewNote) : undefined,
    rejectionReason: a.rejectionReason ? String(a.rejectionReason) : undefined,
    studentName: a.studentName ? String(a.studentName) : undefined,
    studentCode: a.studentCode ? String(a.studentCode) : undefined,
    major: a.major ? String(a.major) : undefined,
    credits: a.credits != null ? Number(a.credits) : undefined,
    skills: a.skills ? String(a.skills).split(',').map((s) => s.trim()).filter(Boolean) : undefined,
    cvName: a.cvUrl ? String(a.cvUrl).split('/').pop() ?? 'CV.pdf' : 'CV.pdf',
    coverLetter: String(a.coverLetter ?? ''),
    status,
    appliedAt: String(a.createdAt ?? new Date().toISOString()),
    updatedAt,
    offerExpiresAt: status === 'offer' && a.offerExpiresAt ? String(a.offerExpiresAt) : undefined,
    note: a.rejectionReason ? String(a.rejectionReason) : a.interviewNote ? String(a.interviewNote) : a.decisionReason ? String(a.decisionReason) : undefined,
    offerPositionTitle: a.offerPositionTitle ? String(a.offerPositionTitle) : undefined,
    offerMentorUserId: a.offerMentorUserId ? String(a.offerMentorUserId) : undefined,
    offerMentorName: a.offerMentorName ? String(a.offerMentorName) : undefined,
    offerStartDate: a.offerStartDate ? String(a.offerStartDate) : undefined,
    offerEndDate: a.offerEndDate ? String(a.offerEndDate) : undefined,
  };
}

function mapInternship(i: Record<string, unknown>): Internship {
  const st = String(i.status ?? 'Pending').toLowerCase();
  const statusMap: Record<string, InternshipStatus> = {
    draft: 'draft',
    waitingassignment: 'waiting_assignment',
    pending: 'pending',
    needrevision: 'revision',
    needsrevision: 'revision',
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
    periodName: i.periodName ? String(i.periodName) : undefined,
    type: i.type ? (String(i.type).toUpperCase() as InternshipType) : undefined,
    companyId: i.companyId ? String(i.companyId) : undefined,
    companyName: i.companyName ? String(i.companyName) : undefined,
    companyTaxCode: i.companyTaxCode ? String(i.companyTaxCode) : undefined,
    workAddress: i.workAddress ? String(i.workAddress) : undefined,
    acceptanceLetterUrl: i.acceptanceLetterUrl ? String(i.acceptanceLetterUrl) : undefined,
    lecturerId: i.lecturerId ? String(i.lecturerId) : undefined,
    lecturerName: i.lecturerName ? String(i.lecturerName) : undefined,
    reviewerId: i.reviewerId ? String(i.reviewerId) : undefined,
    reviewerName: i.reviewerName ? String(i.reviewerName) : undefined,
    studentClassName: i.studentClassName ? String(i.studentClassName) : undefined,
    totalWeeks: i.totalWeeks != null ? Number(i.totalWeeks) : undefined,
    createdAt: i.createdAt ? String(i.createdAt) : undefined,
    reviewNote: i.reviewNote ? String(i.reviewNote) : undefined,
    source: src.includes('offer') || src.includes('app') ? 'application' : src.includes('faculty') || src.includes('school') ? 'assigned' : 'self',
    position: String(i.positionTitle ?? ''),
    mentorName: String(i.mentorName ?? ''),
    mentorEmail: String(i.mentorEmail ?? ''),
    mentorPhone: String(i.mentorPhone ?? ''),
    startDate: String(i.startDate ?? ''),
    endDate: String(i.endDate ?? ''),
    status: statusMap[st] ?? 'pending',
    companyScore: i.companyScore !== null && i.companyScore !== undefined ? Number(i.companyScore) : undefined,
    processScore: i.processScore !== null && i.processScore !== undefined ? Number(i.processScore) : undefined,
    reportScore: i.reportScore !== null && i.reportScore !== undefined ? Number(i.reportScore) : undefined,
    reviewerScore: i.reviewerScore !== null && i.reviewerScore !== undefined ? Number(i.reviewerScore) : undefined,
    finalScore: i.finalScore !== null && i.finalScore !== undefined ? Number(i.finalScore) : undefined,
    published: Boolean(i.scorePublished ?? i.isScorePublished),
    scoreLocked: Boolean(i.scoreLocked ?? i.isScoreLocked),
    exceptionReason: i.eligibilityExceptionReason ? String(i.eligibilityExceptionReason) : undefined,
    cancellationReason: i.cancellationReason ? String(i.cancellationReason) : undefined,
    rejectReason: i.reviewNote ? String(i.reviewNote) : undefined,
    companyReview:
      i.companyFeedback && typeof i.companyFeedback === 'object'
        ? {
            rating: Number((i.companyFeedback as Record<string, unknown>).rating ?? 0),
            comment: String((i.companyFeedback as Record<string, unknown>).comment ?? ''),
            submittedAt: String((i.companyFeedback as Record<string, unknown>).submittedAt ?? new Date().toISOString()),
          }
        : undefined,
  };
}

function mapLog(l: Record<string, unknown>): WeeklyLog {
  const st = String(l.status ?? 'Submitted').toLowerCase();
  const statusMap: Record<string, LogStatus> = {
    submitted: 'submitted',
    late: 'late',
    approved: 'approved',
    needrevision: 'revision',
    needsrevision: 'revision',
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
    mentorNote: l.mentorNote ? String(l.mentorNote) : undefined,
    attachmentUrl: l.attachmentUrl ? String(l.attachmentUrl) : undefined,
    fileName: l.attachmentUrl ? String(l.attachmentUrl).split('/').pop() : undefined,
    deadline: l.deadline ? String(l.deadline) : undefined,
    isLate: Boolean(l.isLate),
  };
}

function mapReport(r: Record<string, unknown>): Report {
  const st = String(r.status ?? 'Submitted').toLowerCase();
  const statusMap: Record<string, ReportStatus> = {
    pending: 'pending',
    submitted: 'pending',
    approved: 'approved',
    needrevision: 'revision',
    needsrevision: 'revision',
    locked: 'locked',
  };
  return {
    id: String(r.id),
    internshipId: String(r.internshipId),
    type: String(r.type ?? 'Proposal').toLowerCase() === 'finalreport' ? 'final' : 'outline',
    fileName: String(r.fileName ?? 'bao-cao.pdf'),
    fileUrl: r.fileUrl ? String(r.fileUrl) : undefined,
    fileSizeBytes: r.fileSizeBytes != null ? Number(r.fileSizeBytes) : undefined,
    fileSha256: r.fileSha256 ? String(r.fileSha256) : undefined,
    isLocked: r.isLocked != null ? Boolean(r.isLocked) : undefined,
    version: Number(r.version ?? 1),
    submittedAt: String(r.createdAt ?? r.submittedAt ?? new Date().toISOString()),
    status: statusMap[st] ?? 'pending',
    comment: r.feedback ? String(r.feedback) : undefined,
  };
}

function mapEvaluation(e: Record<string, unknown>): Evaluation {
  const rawRole = String(e.evaluatorRole ?? 'Company').toLowerCase();
  const role: Evaluation['evaluatorRole'] =
    rawRole === 'company'
      ? 'company'
      : rawRole === 'lecturerprocess'
        ? 'lecturer_process'
        : rawRole.startsWith('lecturer')
          ? 'lecturer'
          : 'reviewer';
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
    score: Number(e.score ?? e.totalScore ?? 0),
    comment: String(e.comment ?? ''),
    signedFileUrl: e.signedFileUrl ? String(e.signedFileUrl) : undefined,
    isDraft: e.isDraft != null ? Boolean(e.isDraft) : undefined,
    locked: Boolean(e.isLocked),
    submittedAt: String(e.submittedAt ?? e.updatedAt ?? e.createdAt ?? new Date().toISOString()),
  };
}

function notificationToneOf(type: string): Notification['tone'] {
  const t = type.toLowerCase();
  if (t.includes('reject') || t.includes('cancel') || t.includes('revok')) return 'destructive';
  if (t.includes('remind') || t.includes('revision') || t.includes('change')) return 'warning';
  if (t.includes('publish') || t.includes('approv') || t.includes('certif') || t.includes('offer')) return 'success';
  return 'info';
}

function mapCertificate(c: Record<string, unknown>): Certificate {
  const st = String(c.status ?? 'Queued').toLowerCase() as CertificateStatus;
  const rt = String(c.recordType ?? 'Certificate');
  return {
    id: String(c.id),
    internshipId: String(c.internshipId),
    studentId: String(c.studentId ?? c.internshipStudentId ?? ''),
    studentName: c.studentName ? String(c.studentName) : undefined,
    studentCode: c.studentCode ? String(c.studentCode) : undefined,
    recordType:
      rt === 'FinalReportHash' || rt === 'EvaluationHash' ? rt : 'Certificate',
    recordId: String(c.recordId ?? c.recordIdHex ?? ''),
    dataHash: String(c.dataHash ?? c.dataHashHex ?? ''),
    txHash: c.txHash ? String(c.txHash) : '',
    chainId: c.chainId != null ? Number(c.chainId) : undefined,
    contractAddress: c.contractAddress ? String(c.contractAddress) : undefined,
    status: st,
    failureReason: c.failureReason ? String(c.failureReason) : undefined,
    retryCount: c.retryCount != null ? Number(c.retryCount) : undefined,
    replacedBy: c.replacedById ? String(c.replacedById) : undefined,
    issuedAt: String(c.confirmedAt ?? c.createdAt ?? new Date().toISOString()),
    revokedAt: c.revokedAt ? String(c.revokedAt) : undefined,
    fileUrl: c.fileUrl ? String(c.fileUrl) : undefined,
    reason: c.revokeReason ? String(c.revokeReason) : undefined,
    verifyUrl: c.verifyUrl ? String(c.verifyUrl) : undefined,
  };
}

function finalScoreOf(state: AppState, internship: Internship): number | undefined {
  if (internship.finalScore !== undefined) return internship.finalScore;
  const evals = state.evaluations.filter((e) => e.internshipId === internship.id && e.locked);
  const company = evals.find((e) => e.evaluatorRole === 'company');
  const process = evals.find((e) => e.evaluatorRole === 'lecturer_process');
  const report = evals.find((e) => e.evaluatorRole === 'lecturer');
  const reviewer = evals.find((e) => e.evaluatorRole === 'reviewer');
  const period = state.periods.find((p) => p.id === internship.periodId);
  if (!company) return undefined;

  const w = period?.weights;
  const cw = (w?.company ?? (period?.type === 'TTTN' ? 30 : 40)) / 100;
  const pw = (w?.process ?? (period?.type === 'TTTN' ? 0 : 20)) / 100;
  const rw = (w?.report ?? (period?.type === 'TTTN' ? 30 : 40)) / 100;
  const rvw = (w?.reviewer ?? (period?.type === 'TTTN' ? 40 : 0)) / 100;

  if (period?.type === 'TTTN') {
    if (reviewer && report) {
      return Math.round((company.score * cw + report.score * rw + reviewer.score * rvw) * 10) / 10;
    }
    return undefined;
  }
  if (process && report) {
    return Math.round((company.score * cw + process.score * pw + report.score * rw) * 10) / 10;
  }
  return undefined;
}

// Trang chủ chỉ cần một nhóm tin sắp hết hạn. Giáo vụ dùng toàn bộ danh sách để thống kê.
async function loadJobSummary(admin = false) {
  const params = new URLSearchParams({ pageSize: admin ? '100' : '24', sort: 'deadline' });
  const result = await api.jobs(params);
  for (let page = 2; admin && result.items.length < result.total; page++) {
    params.set('page', String(page));
    const next = await api.jobs(params);
    if (!next.items.length) break;
    result.items.push(...next.items);
  }
  return result.items as Record<string, unknown>[];
}

async function loadAllInternships() {
  const pageSize = 200;
  const first = await api.internships(`?pageSize=${pageSize}`);
  const items = [...first.items];
  const pages = Math.ceil(first.total / pageSize);
  for (let page = 2; page <= pages; page++) {
    const next = await api.internships(`?pageSize=${pageSize}&page=${page}`);
    if (!next.items.length) break;
    items.push(...next.items);
  }
  return { items, total: first.total, page: 1, pageSize };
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
          const type = String(row.type ?? 'General');
          return {
            id: String(row.id),
            userId: session.userId,
            title: String(row.title ?? ''),
            body: String(row.message ?? ''),
            type,
            referenceId: row.referenceId ? String(row.referenceId) : undefined,
            time: String(row.createdAt ?? new Date().toISOString()),
            read: Boolean(row.isRead),
            tone: notificationToneOf(type),
          };
        }),
      }));
    }).catch((err: unknown) => {
      console.warn('[notifications] Auto-refresh failed:', err);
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
        loadJobSummary().catch(() => []),
        api.publicPeriods().catch(() => []),
        api.publicPortal().catch(() => ({ news: [], gallery: [], lecturers: [], companies: [], stats: undefined })),
      ]);

      const mappedJobs = jobRes.map(mapJob);
      const mappedPeriods = (periodRes as Array<Record<string, unknown>>).map(mapPeriod);
      const mappedCompanies = (portalRes.companies as Array<Record<string, unknown>>).map((c) =>
        mapCompany({ ...c, verifyStatus: 'Verified' }),
      );
      for (const rawJob of jobRes) {
        const cid = String(rawJob.companyId ?? '');
        const clogo = rawJob.companyLogo ? String(rawJob.companyLogo) : undefined;
        if (cid && !mappedCompanies.some(c => c.id === cid))
          mappedCompanies.push(mapCompany({ id: cid, name: rawJob.companyName, logoUrl: clogo }));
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

      const rawStats = portalRes.stats;
      const mappedStats: PortalStats | undefined = rawStats
        ? {
            verifiedCompanies: Number(rawStats.verifiedCompanies ?? 0),
            openJobs: Number(rawStats.openJobs ?? 0),
            activeInternships: Number(rawStats.activeInternships ?? 0),
            completedInternships: Number(rawStats.completedInternships ?? 0),
            onTrackRatePercent: Number(rawStats.onTrackRatePercent ?? 0),
            kbDocumentCount: Number(rawStats.kbDocumentCount ?? 0),
          }
        : undefined;

      setState((prev) => ({
        ...prev,
        jobs: mappedJobs,
        periods: mappedPeriods.length ? mappedPeriods : prev.periods,
        companies: mappedCompanies.length ? mappedCompanies : prev.companies,
        lecturers: mappedLecturers.length ? mappedLecturers : prev.lecturers,
        news: mappedNews,
        gallery: mappedGallery,
        portalStats: mappedStats ?? prev.portalStats,
      }));
    } catch (err) {
      console.warn('[hydratePublic] Failed to load public portal data:', err);
    }
  }, []);

  // Giữ hàm tải ổn định để khi đăng nhập, đổi session không chạy lại cả bước khôi phục phiên.
  const loadSessionData = useCallback(
    async (role?: Role, uid?: string, memberRole?: string, verification?: string) => {
      const recruiter = memberRole !== 'Mentor' && verification === 'Verified';
      if (!role || !uid || !getAccessToken()) return;

      const loadErrors: string[] = [];
      const track = <T,>(label: string, p: Promise<T>, fallback: T): Promise<T> =>
        p.catch((err: unknown) => {
          console.warn(`[loadSessionData] ${label} failed:`, err);
          loadErrors.push(label);
          return fallback;
        });

      const [
        internRes,
        notifRes,
        certRes,
        crRes,
        periodsRes,
        jobsPublicRes,
        issuersRes,
        laggingRes,
        pendingLogsRes,
      ] = await Promise.all([
        track('hồ sơ thực tập', loadAllInternships(), { items: [], total: 0, page: 1, pageSize: 200 }),
        track('thông báo', api.notifications(false, 50), { items: [], unread: 0 }),
        track('chứng nhận', api.certificates(), []),
        role !== 'employer' ? track('yêu cầu đổi/hủy', api.changeRequests(), []) : Promise.resolve([]),
        track('đợt thực tập', api.periods(), []),
        track('tin tuyển dụng', loadJobSummary(role === 'admin'), []),
        role === 'admin' ? track('ví cấp phát', api.issuers(), []) : Promise.resolve([]),
        role === 'lecturer' || role === 'admin'
          ? track('cảnh báo chậm tiến độ', api.laggingStudents(), [] as LaggingStudentItem[])
          : Promise.resolve([] as LaggingStudentItem[]),
        role === 'lecturer' ? track('nhật ký chờ duyệt', api.pendingLogs(), []) : Promise.resolve([]),
      ]);
      if (loadErrors.length > 0) {
        notify(`Không tải được một số dữ liệu từ máy chủ: ${loadErrors.slice(0, 3).join(', ')}${loadErrors.length > 3 ? ` (+${loadErrors.length - 3})` : ''}.`, 'destructive');
      }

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
            className: String(raw.studentClassName ?? ''),
            major: String(raw.major || 'Công nghệ thông tin'),
            credits: Number(raw.studentCredits ?? 0),
            gpa: 0,
            skills: [],
            passedTtcs: Boolean(raw.studentHasPassedTtcs),
          });
        }
      }

      // Hydrate logs, reports, evaluations, meetings for visible internships (prioritize active/grading/pending, cap concurrency at 6)
      const hydratedTargets = mappedInternships.slice(0, 60);
      if (mappedInternships.length > 60) {
        console.warn(`[loadSessionData] Hydrating details for first 60/${mappedInternships.length} internships.`);
      }
      const detailLists = await mapWithConcurrency(
        hydratedTargets,
        6,
        async (i) => {
          const skipAll = i.status === 'draft' || i.status === 'rejected';
          const skipEarly = skipAll || i.status === 'pending' || i.status === 'revision' || i.status === 'waiting_assignment';
          const needLogs = !skipEarly && i.status !== 'approved';
          const needReports = !skipEarly;
          const needEvals = !skipEarly && i.status !== 'approved';
          const needMeetings = !skipAll && Boolean(i.lecturerId);

          const [logs, reports, evals, meetings] = await Promise.all([
            needLogs ? api.logs(i.id).catch(() => []) : Promise.resolve([]),
            needReports ? api.reports(i.id).catch(() => []) : Promise.resolve([]),
            needEvals ? api.evaluations(i.id).catch(() => []) : Promise.resolve([]),
            needMeetings ? api.listMeetings(i.id).catch(() => []) : Promise.resolve([]),
          ]);
          return { internship: i, logs, reports, evals, meetings };
        },
      );
      const mappedLogs = detailLists.flatMap((d) => (d.logs as Array<Record<string, unknown>>).map(mapLog));
      const logById = new Map(mappedLogs.map((l) => [l.id, l]));
      for (const rawPending of pendingLogsRes as Array<Record<string, unknown>>) {
        const pl = mapLog(rawPending);
        if (!logById.has(pl.id)) logById.set(pl.id, pl);
      }
      const mergedLogs = Array.from(logById.values());
      const mappedReports = detailLists.flatMap((d) => (d.reports as Array<Record<string, unknown>>).map(mapReport));
      const mappedEvals = detailLists.flatMap((d) => (d.evals as Array<Record<string, unknown>>).map(mapEvaluation));
      const mappedAppointments: Appointment[] = detailLists.flatMap((d) =>
        (d.meetings as Array<Record<string, unknown>>).map((m) => ({
          id: String(m.id),
          internshipId: String(m.internshipId ?? d.internship.id),
          lecturerId: String(m.lecturerId ?? d.internship.lecturerId ?? ''),
          studentId: d.internship.studentId,
          scheduledAt: String(m.scheduledAt ?? new Date().toISOString()),
          locationOrLink: String(m.locationOrLink ?? ''),
          agenda: String(m.agenda ?? ''),
          minutes: m.minutes ? String(m.minutes) : undefined,
          status: m.minutes ? ('completed' as const) : ('scheduled' as const),
        })),
      );

      // Map latest change request onto internships in O(1) lookup (API orders by CreatedAt DESC)
      const internshipById = new Map(mappedInternships.map((i) => [i.id, i]));
      const crList = crRes as Array<Record<string, unknown>>;
      for (const cr of crList) {
        const target = internshipById.get(String(cr.internshipId));
        if (target && !target.cancelRequest) {
          const rawType = String(cr.type ?? 'CancelInternship').toLowerCase();
          const rawStatus = String(cr.status ?? 'Pending').toLowerCase();
          const status =
            rawStatus === 'lecturerapproved'
              ? 'lecturer_approved'
              : rawStatus === 'approved'
                ? 'approved'
                : rawStatus === 'rejected'
                  ? 'rejected'
                  : 'pending';
          target.cancelRequest = {
            id: cr.id ? String(cr.id) : undefined,
            kind: rawType.startsWith('cancel') ? 'cancel' : 'change',
            reason: String(cr.reason ?? ''),
            requestedAt: String(cr.createdAt ?? new Date().toISOString()),
            status,
            response: cr.adminNote ? String(cr.adminNote) : cr.lecturerNote ? String(cr.lecturerNote) : undefined,
            lecturerNote: cr.lecturerNote ? String(cr.lecturerNote) : undefined,
            adminNote: cr.adminNote ? String(cr.adminNote) : undefined,
            newCompanyName: cr.newCompanyName ? String(cr.newCompanyName) : undefined,
            newCompanyTaxCode: cr.newCompanyTaxCode ? String(cr.newCompanyTaxCode) : undefined,
            newAddress: cr.newAddress ? String(cr.newAddress) : undefined,
          };
        }
      }

      const allBlockchainRecords = (certRes as Array<Record<string, unknown>>).map(mapCertificate);
      const mappedCerts = allBlockchainRecords.filter((c) => !c.recordType || c.recordType === 'Certificate');
      const mappedEvalHashes: EvaluationHashRecord[] = allBlockchainRecords
        .filter((c) => c.recordType === 'FinalReportHash' || c.recordType === 'EvaluationHash')
        .map((c) => ({
          id: c.id,
          internshipId: c.internshipId,
          studentName: c.studentName,
          kind: c.recordType === 'FinalReportHash' ? 'report' : 'company_eval',
          sha256: c.dataHash,
          txHash: c.txHash,
          status: c.status,
          recordedAt: c.issuedAt,
        }));
      const mappedNotifs: Notification[] = (notifRes.items as Array<Record<string, unknown>>).map((n) => {
        const type = String(n.type ?? 'General');
        return {
          id: String(n.id),
          userId: uid,
          title: String(n.title ?? ''),
          body: String(n.message ?? ''),
          type,
          referenceId: n.referenceId ? String(n.referenceId) : undefined,
          time: String(n.createdAt ?? new Date().toISOString()),
          read: Boolean(n.isRead),
          tone: notificationToneOf(type),
        };
      });

      let mappedApps: Application[] = [];
      let extraJobs: JobPost[] = [];
      let extraCompanies: Company[] = [];
      let extraLecturers: Lecturer[] = [];
      let mappedUsers: AppUser[] = [];
      let adminNews: PortalNews[] | null = null;
      let adminGallery: GalleryPhoto[] | null = null;
      let adminKb: KbDocument[] | null = null;

      if (role === 'student') {
        const mineApps = (await track('đơn ứng tuyển', api.applications(), [])) as Array<Record<string, unknown>>;
        mappedApps = mineApps.map(mapApplication);
      } else if (role === 'employer') {
        const [coApps, myJobs, myCo] = await Promise.all([
          recruiter ? track('đơn ứng tuyển DN', api.companyApplications(), []) : [],
          recruiter ? track('tin tuyển dụng DN', api.myJobPosts(), []) : [],
          track('hồ sơ doanh nghiệp', api.myCompany(), null),
        ]);
        mappedApps = (coApps as Array<Record<string, unknown>>).map(mapApplication);
        for (const a of coApps as Array<Record<string, unknown>>) {
          const sid = String(a.studentId);
          const previous = extractedStudents.get(sid);
          extractedStudents.set(sid, {
            id: sid, code: String(a.studentCode ?? ''), name: String(a.studentName ?? ''),
            email: previous?.email ?? '', phone: previous?.phone ?? '', className: previous?.className ?? '',
            major: String(a.major ?? ''), credits: Number(a.credits ?? 0), gpa: previous?.gpa ?? 0,
            skills: String(a.skills ?? '').split(',').map(s => s.trim()).filter(Boolean),
            passedTtcs: previous?.passedTtcs ?? false,
          });
        }
        extraJobs = (myJobs as Array<Record<string, unknown>>).map(mapJob);
        if (myCo) extraCompanies = [mapCompany(myCo as Record<string, unknown>)];
      } else if (role === 'admin') {
        const [coRes, pendingJobs, lects, usersRes, newsRes, galRes, kbRes] = await Promise.all([
          track('doanh nghiệp', api.companies('?pageSize=500'), { items: [], total: 0, page: 1, pageSize: 500 }),
          track('tin chờ duyệt', api.pendingJobPosts(), []),
          track('giảng viên', api.adminLecturers(), []),
          track('người dùng', loadAdminUsers(), { items: [] }),
          track('tin tức cổng', api.adminNews(), null),
          track('thư viện ảnh', api.adminGallery(), null),
          track('kho tri thức', api.kbDocuments(), null),
        ]);
        if (Array.isArray(kbRes)) adminKb = kbRes.map(mapKbDocument);
        extraCompanies = (coRes.items as Array<Record<string, unknown>>).map(mapCompany);
        extraJobs = (pendingJobs as Array<Record<string, unknown>>).map(mapJob);
        extraLecturers = (lects as Array<Record<string, unknown>>).map((l) => ({
          id: String(l.userId),
          code: String(l.lecturerCode ?? ''),
          name: String(l.fullName ?? ''),
          email: l.email ? String(l.email) : '',
          department: String(l.department ?? ''),
          specialization: l.specialization ? String(l.specialization) : undefined,
          avatarUrl: l.avatarUrl ? String(l.avatarUrl) : undefined,
          maxStudents: Number(l.maxStudents ?? 10),
        }));
        mappedUsers = (usersRes.items as Array<Record<string, unknown>>).map((u) => ({
          username: String(u.username ?? u.email ?? ''),
          email: typeof u.email === 'string' ? u.email : undefined,
          status: u.status as AppUser['status'],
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
        const mergedJobs = [...jobsPublicRes.map(mapJob)];
        for (const ej of extraJobs) {
          if (!mergedJobs.some((j) => j.id === ej.id)) mergedJobs.push(ej);
        }

        const mergedStudents = [...prev.students];
        for (const [sid, st] of extractedStudents) {
          const idx = mergedStudents.findIndex((s) => s.id === sid);
          if (idx >= 0) {
            const existing = mergedStudents[idx];
            mergedStudents[idx] = {
              ...existing,
              code: existing.code || st.code,
              name: existing.name || st.name,
              major: existing.major || st.major,
              className: existing.className || st.className,
              credits: existing.credits || st.credits,
              passedTtcs: existing.passedTtcs || st.passedTtcs,
            };
          } else {
            mergedStudents.push(st);
          }
        }

        const mergedCompanies = [...prev.companies];
        for (const raw of jobsPublicRes) {
          if (!mergedCompanies.some(c => c.id === raw.companyId))
            mergedCompanies.push(mapCompany({ id: raw.companyId, name: raw.companyName, logoUrl: raw.companyLogo }));
        }
        for (const ec of extraCompanies) {
          const idx = mergedCompanies.findIndex((c) => c.id === ec.id);
          if (idx >= 0) mergedCompanies[idx] = ec;
          else mergedCompanies.push(ec);
        }

        return {
          ...prev,
          students: mergedStudents,
          lecturers: extraLecturers.length
            ? extraLecturers.map((el) => {
                const prevLect = prev.lecturers.find((pl) => pl.id === el.id || (el.code && pl.code === el.code));
                return {
                  ...prevLect,
                  ...el,
                  email: el.email || prevLect?.email || '',
                  specialization: el.specialization ?? prevLect?.specialization,
                  avatarUrl: el.avatarUrl ?? prevLect?.avatarUrl,
                };
              })
            : prev.lecturers,
          companies: mergedCompanies,
          periods: (periodsRes as Array<Record<string, unknown>>).length
            ? (periodsRes as Array<Record<string, unknown>>).map(mapPeriod)
            : prev.periods,
          jobs: mergedJobs,
          applications: mappedApps,
          internships: mappedInternships,
          laggingStudents: laggingRes,
          logs: mergedLogs,
          reports: mappedReports,
          evaluations: mappedEvals,
          appointments: mappedAppointments,
          certificates: mappedCerts,
          evaluationHashes: mappedEvalHashes,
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
          kbDocuments: adminKb ?? (role === 'admin' ? prev.kbDocuments : []),
        };
      });
    },
    [notify],
  );

  const refreshAll = useCallback(
    () => loadSessionData(session?.role, session?.userId, session?.memberRole, session?.verifyStatus),
    [loadSessionData, session],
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
        setSession({ username: user.username, role, userId, name: user.fullName, memberRole: user.company?.memberRole, verifyStatus: user.company?.verifyStatus });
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
                cvName: user.student.cvFileName ?? (user.student.cvUrl ? 'CV đã lưu' : undefined),
                cvUrl: user.student.cvUrl ?? undefined,
                cvShareConsent: user.student.cvShareConsent,
                passedTtcs: user.student.hasPassedTtcs,
                summary: user.student.bio ?? undefined,
              },
            ];
          }
          return next;
        });
        setAuthReady(true);
        await loadSessionData(role, userId, user.company?.memberRole, user.company?.verifyStatus).catch((error: unknown) => {
          if (mounted && getAccessToken()) notify(error instanceof Error ? error.message : 'Chưa tải được dữ liệu tài khoản.', 'destructive');
        });
      })
      .catch(() => {
        if (!mounted) return;
        api.logout();
        setSession(null);
      })
      .finally(() => {
        if (mounted) setAuthReady(true);
      });
    return () => {
      mounted = false;
    };
  }, [hydratePublic, loadSessionData, notify]);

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
        setSession({ username: res.user.username, role, userId, name: res.user.fullName, memberRole: res.user.company?.memberRole, verifyStatus: res.user.company?.verifyStatus });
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
                cvName: res.user.student!.cvFileName ?? (res.user.student!.cvUrl ? 'CV đã lưu' : undefined),
                cvUrl: res.user.student!.cvUrl ?? undefined,
                cvShareConsent: res.user.student!.cvShareConsent,
                passedTtcs: res.user.student!.hasPassedTtcs,
                summary: res.user.student!.bio ?? undefined,
              },
            ],
          }));
        }
        setAuthReady(true);
        await loadSessionData(role, userId, res.user.company?.memberRole, res.user.company?.verifyStatus).catch((error: unknown) => {
          if (getAccessToken()) notify(error instanceof Error ? error.message : 'Chưa tải được dữ liệu tài khoản.', 'destructive');
        });
        return { ok: true };
      } catch (err) {
        return { ok: false, error: err instanceof Error ? err.message : 'Đăng nhập thất bại.' };
      }
    },
    [loadSessionData, notify],
  );

  const logout = useCallback(() => {
    api.logout();
    setSession(null);
    setState((prev) => ({
      ...emptyState,
      jobs: prev.jobs.filter(j => j.status === 'open'),
      periods: prev.periods,
      companies: prev.companies.filter(c => c.status === 'verified').map(c => ({ ...c, proofDocumentUrl: undefined, note: undefined })),
      lecturers: prev.lecturers,
      news: prev.news,
      gallery: prev.gallery,
      portalStats: prev.portalStats,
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
          phone: patch.phone,
          skills: patch.skills?.join(', '),
          bio: patch.summary,
          cvUrl: patch.cvUrl,
          cvShareConsent: patch.cvShareConsent,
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
    async (applicationId, accept, reason) => {
      await runMutation(
        async () => {
          if (accept) await api.acceptOffer(applicationId);
          else await api.declineOffer(applicationId, reason);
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
    async (logId, note) => {
      await runMutation(
        () => api.mentorConfirmLog(logId, { confirmed: true, note: note?.trim() || 'Mentor đã xác nhận' }),
        'Đã xác nhận nhật ký tuần.',
      );
    },
    [runMutation],
  );

  const assignMentor = useCallback<StoreValue['assignMentor']>(
    async (internshipId, mentorId) => {
      await runMutation(
        () => api.assignMentor(internshipId, mentorId),
        'Đã gán Mentor phụ trách thực tập sinh.',
      );
    },
    [runMutation],
  );

  const submitReport = useCallback<StoreValue['submitReport']>(
    async (internshipId, type, fileNameOrFile) => {
      await runMutation(async () => {
        let attachmentId: string;
        const category = type === 'outline' ? 'proposal' : 'report';
        if (fileNameOrFile instanceof File) {
          const uploaded = await api.upload(fileNameOrFile, category);
          attachmentId = uploaded.id;
        } else {
          const blob = new Blob([fileNameOrFile], { type: 'application/pdf' });
          const fallbackFile = new File([blob], fileNameOrFile, { type: 'application/pdf' });
          const uploaded = await api.upload(fallbackFile, category);
          attachmentId = uploaded.id;
        }
        await api.submitReport({
          internshipId,
          type: type === 'outline' ? 'Proposal' : 'FinalReport',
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
    async (internshipId, role, criteria, comment, submit, signedFileAttachmentId) => {
      const apiEvalRole =
        role === 'company'
          ? 'Company'
          : role === 'lecturer_process'
            ? 'LecturerProcess'
            : role === 'lecturer'
              ? 'LecturerReport'
              : 'Reviewer';
      await runMutation(async () => {
        await api.saveEvaluation({
          internshipId,
          role: apiEvalRole,
          criteria: criteria.map((c) => ({ name: c.label, score: c.score })),
          comment,
          submit,
          signedFileAttachmentId: signedFileAttachmentId ?? null,
        });
      }, submit ? 'Đã nộp và khóa phiếu đánh giá.' : 'Đã lưu nháp phiếu đánh giá.');
    },
    [runMutation],
  );

  const updateApplicationStatus = useCallback<StoreValue['updateApplicationStatus']>(
    async (applicationId, status, note, interviewAt, interviewLocation, offer) => {
      const statusMap: Record<ApplicationStatus, string> = {
        sent: 'Sent',
        review: 'UnderReview',
        interview: 'Interview',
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
            interviewAt, interviewLocation,
            interviewNote: note,
            reason: note,
            offerPositionTitle: offer?.positionTitle?.trim() || undefined,
            offerMentorUserId: offer?.mentorUserId || undefined,
            offerStartDate: offer?.startDate ? `${offer.startDate}T00:00:00.000Z` : undefined,
            offerEndDate: offer?.endDate ? `${offer.endDate}T00:00:00.000Z` : undefined,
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
      const current = state.jobs.find((j) => j.id === id) ?? mapJob(await api.jobDetail(id));
      if (patch.status === 'closed') {
        await runMutation(() => api.closeJobPost(id), 'Đã đóng tin tuyển dụng.');
        return;
      }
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
            logoUrl: merged.logoUrl,
            proofDocumentUrl: merged.proofDocumentUrl,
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
          name: input.name,
          proofDocumentUrl: input.proof ? (await api.upload(input.proof, 'company')).url : undefined,
          taxCode: input.taxCode,
          address: input.address,
          industry: input.field,
          website: input.website,
          description: input.description,
          representativeName: input.representative,
          fullName: input.contactName,
          contactEmail: input.contactEmail,
          contactPhone: input.contactPhone,
          password: input.password,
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
        () => api.createPeriod(periodRequest(input)),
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
      await runMutation(
        () =>
          api.assignCompany(internshipId, {
            companyId,
            positionTitle: position ?? (target.position || 'Thực tập sinh'),
            mentorName: company.contactName || company.representative || null,
            mentorEmail: company.contactEmail || null,
            mentorPhone: company.contactPhone || null,
          }),
        `Đã phân công doanh nghiệp ${company.shortName}.`,
      );
    },
    [runMutation, state.companies, state.internships],
  );

  const assignLecturer = useCallback<StoreValue['assignLecturer']>(
    async (internshipId, lecturerId, reviewerId) => {
      // Chỉ gửi trường thực sự đổi: backend hiểu null là "giữ nguyên".
      const body: { lecturerId?: string; reviewerId?: string } = {};
      if (lecturerId) body.lecturerId = lecturerId;
      if (reviewerId) body.reviewerId = reviewerId;
      if (!body.lecturerId && !body.reviewerId) return;
      await runMutation(
        () => api.assignInternship(internshipId, body),
        'Đã cập nhật phân công giảng viên.',
      );
    },
    [runMutation],
  );

  const cancelInternship = useCallback<StoreValue['cancelInternship']>(
    async (internshipId, reason) => {
      await runMutation(
        () => api.cancelInternship(internshipId, { reason }),
        'Đã hủy hồ sơ thực tập.',
      );
    },
    [runMutation],
  );

  const finalizeGrade = useCallback<StoreValue['finalizeGrade']>(
    async (internshipId) => {
      await runMutation(
        () => api.finalizeEvaluation(internshipId),
        'Đã tổng hợp và chốt điểm tổng kết.',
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

  const publishPeriodGrades = useCallback<StoreValue['publishPeriodGrades']>(
    async (periodId) => {
      try {
        const res = await api.publishPeriodScores(periodId);
        await refreshAll();
        notify(
          res.published > 0
            ? `Đã công bố điểm hàng loạt cho ${res.published} hồ sơ trong đợt.`
            : 'Không có hồ sơ đã chốt điểm nào chờ công bố trong đợt này.',
          res.published > 0 ? 'success' : 'info',
        );
        return res.published;
      } catch (err) {
        notify(err instanceof Error ? err.message : 'Không công bố được điểm của đợt.', 'destructive');
        return 0;
      }
    },
    [notify, refreshAll],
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

  const issuePeriodCertificates = useCallback<StoreValue['issuePeriodCertificates']>(
    async (periodId) => {
      try {
        const res = await api.issueCertificateBatch(periodId);
        await refreshAll();
        notify(
          res.issued > 0
            ? `Đã xếp hàng cấp ${res.issued} chứng nhận cho toàn đợt.`
            : 'Không có hồ sơ mới đủ điều kiện (Đạt, đã công bố và đã khóa điểm) trong đợt này.',
          res.issued > 0 ? 'success' : 'info',
        );
      } catch (err) {
        notify(err instanceof Error ? err.message : 'Không thể cấp chứng nhận hàng loạt.', 'destructive');
        throw err;
      }
    },
    [notify, refreshAll],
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
      await runMutation(
        () => api.grantIssuer({ walletAddress, label }),
        `Đã cấp quyền phát hành (ISSUER_ROLE) cho ${label}.`,
      );
    },
    [runMutation],
  );

  const revokeIssuer = useCallback<StoreValue['revokeIssuer']>(
    async (issuerId, reason) => {
      await runMutation(() => api.revokeIssuer(issuerId, { reason }), 'Đã thu hồi quyền phát hành ví.');
    },
    [runMutation],
  );

  const recordEvaluationHash = useCallback<StoreValue['recordEvaluationHash']>(
    async (internshipId, kind, label) => {
      const recordType = kind === 'report' ? 'FinalReportHash' : 'EvaluationHash';
      await runMutation(
        () => api.anchorHash(internshipId, recordType),
        `Đã xếp hàng ghi mã băm SHA-256 (${label}) lên chuỗi.`,
      );
    },
    [runMutation],
  );

  const updatePeriod = useCallback<StoreValue['updatePeriod']>(
    async (id, patch) => {
      const existing = state.periods.find((p) => p.id === id);
      if (!existing) return;
      await runMutation(
        () => api.updatePeriod(id, periodRequest({ ...existing, ...patch })),
        'Đã cập nhật cấu hình đợt thực tập vào cơ sở dữ liệu.',
      );
    },
    [runMutation, state.periods],
  );

  const cloneJobPost = useCallback<StoreValue['cloneJobPost']>(
    async (jobId) => {
      await runMutation(() => api.cloneJobPost(jobId), 'Đã nhân bản tin tuyển dụng ở trạng thái Nháp.');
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
      const body = toKbDocumentInput(doc);
      await runMutation(
        () => (doc.id ? api.updateKbDocument(doc.id, body) : api.createKbDocument(body)),
        doc.id ? 'Đã cập nhật và lập chỉ mục lại tài liệu tri thức.' : 'Đã thêm và lập chỉ mục tài liệu tri thức mới.',
      );
    },
    [runMutation],
  );

  const toggleKbDocument = useCallback<StoreValue['toggleKbDocument']>(
    async (id) => {
      const doc = state.kbDocuments.find((d) => d.id === id);
      if (!doc) return;
      await runMutation(
        () => api.setKbDocumentActive(id, !doc.isActive),
        doc.isActive ? 'Đã ẩn tài liệu khỏi trợ lý ảo.' : 'Đã kích hoạt lại tài liệu tri thức.',
      );
    },
    [runMutation, state.kbDocuments],
  );

  const deleteKbDocument = useCallback<StoreValue['deleteKbDocument']>(
    async (id) => {
      await runMutation(() => api.deleteKbDocument(id), 'Đã xóa tài liệu tri thức.');
    },
    [runMutation],
  );

  const uploadKbDocument = useCallback<StoreValue['uploadKbDocument']>(
    async (file, meta) => {
      await runMutation(
        () =>
          api.uploadKbDocument(file, {
            title: meta.title.trim(),
            category: meta.category,
            visibilityRoles: meta.visibilityRoles.map(kbRoleToApi),
            summary: meta.summary,
          }),
        `Đã tải lên và lập chỉ mục tệp "${file.name}".`,
      );
    },
    [runMutation],
  );

  const reindexKb = useCallback<StoreValue['reindexKb']>(async () => {
    let count = 0;
    await runMutation(async () => {
      const res = await api.reindexKb();
      count = res?.documents ?? 0;
    });
    notify(`Đã đánh chỉ mục lại ${count} tài liệu tri thức.`);
  }, [notify, runMutation]);

  const createAppointment = useCallback<StoreValue['createAppointment']>(
    async (input) => {
      await runMutation(
        () =>
          api.createMeeting({
            internshipId: input.internshipId,
            scheduledAt: new Date(input.scheduledAt).toISOString(),
            locationOrLink: input.locationOrLink,
            agenda: input.agenda,
            minutes: input.minutes ?? null,
          }),
        'Đã tạo lịch hẹn hướng dẫn sinh viên.',
      );
    },
    [runMutation],
  );

  const updateAppointment = useCallback<StoreValue['updateAppointment']>(
    async (id, patch) => {
      const existing = state.appointments.find((a) => a.id === id);
      const nextMinutes =
        patch.minutes !== undefined
          ? patch.minutes
          : patch.status === 'completed'
            ? (existing?.minutes || 'Đã hoàn thành buổi gặp theo kế hoạch.')
            : undefined;
      await runMutation(
        () =>
          api.updateMeeting(id, {
            scheduledAt: patch.scheduledAt ? new Date(patch.scheduledAt).toISOString() : undefined,
            locationOrLink: patch.locationOrLink,
            agenda: patch.agenda,
            minutes: nextMinutes,
          }),
        'Đã cập nhật lịch hẹn / biên bản gặp.',
      );
    },
    [runMutation, state.appointments],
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
    const periodName = res.periodName ? String(res.periodName) : undefined;
    const rawType = res.internshipType ? String(res.internshipType).toUpperCase() : '';
    const periodFold = (periodName ?? '').toLowerCase();
    const internshipType: InternshipType | undefined =
      rawType === 'TTCS' || rawType === 'TTTN'
        ? rawType
        : periodFold.includes('tttn') || periodFold.includes('tốt nghiệp')
          ? 'TTTN'
          : periodFold.includes('ttcs') || periodFold.includes('công sở')
            ? 'TTCS'
            : undefined;
    const chainId = res.chainId != null ? Number(res.chainId) : undefined;
    const contractAddress = res.contractAddress ? String(res.contractAddress) : undefined;
    return {
      kind,
      message: res.message ? String(res.message) : undefined,
      studentName: res.studentName ? String(res.studentName) : undefined,
      companyName: res.companyName ? String(res.companyName) : undefined,
      periodName,
      internshipType,
      contractAddress,
      chainId,
      certificate:
        kind !== 'notfound' && res.recordIdHex
          ? {
              id: String(res.recordIdHex),
              internshipId: '',
              studentId: res.studentId ? String(res.studentId) : '',
              recordId: String(res.recordIdHex),
              dataHash: String(res.dataHashHex ?? ''),
              txHash: res.txHash ? String(res.txHash) : '',
              chainId,
              contractAddress,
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
    async (internshipId, kind, reason, newCompany) => {
      await runMutation(
        () =>
          api.createChangeRequest(internshipId, {
            type: kind === 'cancel' ? 'CancelInternship' : 'ChangeCompany',
            reason,
            newCompanyName: newCompany?.name?.trim() || null,
            newCompanyTaxCode: newCompany?.taxCode?.trim() || null,
            newAddress: newCompany?.address?.trim() || null,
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
          const found = crList.find((c) => {
            const st = String(c.status).toLowerCase();
            return String(c.internshipId) === internshipId && (st === 'pending' || st === 'lecturerapproved');
          });
          if (!found) throw new Error('Không tìm thấy yêu cầu đang chờ xử lý.');
          await api.decideChangeRequest(String(found.id), { approve, note: response });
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
      try {
        const res = await api.approveInternshipsBatch(ids);
        await refreshAll();
        const approved = Number(res?.approved ?? 0);
        if (approved < ids.length) {
          notify(
            `Đã duyệt ${approved}/${ids.length} hồ sơ (${ids.length - approved} hồ sơ chưa đủ điều kiện BR-02 cần duyệt riêng kèm lý do ngoại lệ).`,
            approved > 0 ? 'info' : 'warning',
          );
        } else {
          notify(`Đã duyệt hàng loạt ${approved} hồ sơ đăng ký.`);
        }
      } catch (err) {
        notify(err instanceof Error ? err.message : 'Không thể duyệt hàng loạt hồ sơ.', 'destructive');
        throw err;
      }
    },
    [notify, refreshAll],
  );

  const autoAssignPeriod = useCallback<StoreValue['autoAssignPeriod']>(
    async (periodId) => {
      try {
        const res = (await api.autoAssignPeriod(periodId)) as { assigned?: number; unassigned?: number } | undefined;
        await refreshAll();
        const assigned = Number(res?.assigned ?? 0);
        const unassigned = Number(res?.unassigned ?? 0);
        notify(
          unassigned > 0
            ? `Đã tự động phân công ${assigned} hồ sơ; còn ${unassigned} hồ sơ chưa phân công do vượt trần giảng viên (BR-09).`
            : `Đã tự động phân công ${assigned} hồ sơ cho đợt thực tập.`,
          unassigned > 0 ? 'info' : 'success',
        );
      } catch (err) {
        notify(err instanceof Error ? err.message : 'Không thể tự động phân công giảng viên.', 'destructive');
        throw err;
      }
    },
    [notify, refreshAll],
  );

  const createAccount = useCallback<StoreValue['createAccount']>(
    async (input) => {
      await runMutation(async () => {
        const result = input.role === 'student'
          ? await api.importStudents([{
              studentCode: input.code,
              fullName: input.fullName,
              email: input.email,
              className: input.departmentOrClass,
              major: input.majorOrSpec,
              credits: input.credits ?? 0,
              hasPassedTtcs: false,
            }])
          : await api.importLecturers([{
              lecturerCode: input.code,
              fullName: input.fullName,
              email: input.email,
              department: input.departmentOrClass,
              specialization: input.majorOrSpec,
            }]);
        if (result.created !== 1) throw new Error(result.errors[0] ?? 'Không tạo được tài khoản.');
      }, 'Đã tạo tài khoản ' + input.fullName + '.');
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
      assignMentor,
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
      cancelInternship,
      finalizeGrade,
      publishGrades,
      publishPeriodGrades,
      unlockGrade,
      issueCertificate,
      issueCertificates,
      issuePeriodCertificates,
      revokeCertificate,
      retryCertificate,
      grantIssuer,
      revokeIssuer,
      recordEvaluationHash,
      updatePeriod,
      cloneJobPost,
      importAccounts,
      saveKbDocument,
      toggleKbDocument,
      deleteKbDocument,
      uploadKbDocument,
      reindexKb,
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
      submitLog, reviewLog, confirmMentorLog, assignMentor, submitReport, reviewReport, gradeInternship,
      updateApplicationStatus, createPost, updatePost, submitPost, decidePost, updateCompany,
      registerCompany, decideCompany, createPeriod, togglePeriod, decideRegistration, assignWaitingCompany, assignLecturer, cancelInternship,
      finalizeGrade, publishGrades, publishPeriodGrades, unlockGrade, issueCertificate, issueCertificates, issuePeriodCertificates, revokeCertificate, retryCertificate, grantIssuer, revokeIssuer, recordEvaluationHash, updatePeriod, cloneJobPost, importAccounts, saveKbDocument, toggleKbDocument, deleteKbDocument, uploadKbDocument, reindexKb, createAppointment, updateAppointment, verify,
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
