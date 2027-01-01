const API_BASE = (import.meta.env.VITE_API_URL ?? 'http://localhost:5000/api').replace(/\/$/, '');
const TOKEN_KEY = 'internship.access-token';

export interface ApiUser {
  id: string;
  email: string;
  username: string;
  fullName: string;
  phone?: string | null;
  role: string;
  status: string;
  student?: {
    studentCode: string;
    className: string;
    major: string;
    credits: number;
    hasPassedTtcs: boolean;
    skills?: string | null;
    bio?: string | null;
    cvUrl?: string | null;
    cvFileName?: string | null;
    cvShareConsent: boolean;
  } | null;
  lecturer?: {
    lecturerCode: string;
    department: string;
    specialization?: string | null;
    maxStudents: number;
  } | null;
  company?: {
    id: string;
    name: string;
    memberRole: string;
    verifyStatus: string;
  } | null;
}

export interface LoginResponse {
  accessToken: string;
  expiresAt: string;
  user: ApiUser;
}

export interface PagedApiResult {
  items: unknown[];
  total: number;
  page: number;
  pageSize: number;
}

export interface AttachmentUploadResult {
  id: string;
  fileName: string;
  url: string;
  sizeBytes: number;
  sha256: string;
  category: string;
}

// RAG Chatbot & Knowledge Base
export type ApiChatRole = 'Guest' | 'Student' | 'Lecturer' | 'CompanyMember' | 'Admin';
export type KbCategory = 'Quy chế' | 'Hướng dẫn' | 'Biểu mẫu' | 'FAQ';

export interface ChatSessionDto {
  id: string;
  role: ApiChatRole;
  title: string;
  createdAt: string;
  lastMessageAt: string;
  suggestedQuestions: string[];
}

export interface ChatCitationDto {
  index: number;
  kind: 'document' | 'data';
  documentId: string | null;
  title: string;
  category: string;
  section: string | null;
  score: number | null;
}

export interface ChatMessageDto {
  id: string;
  sender: 'user' | 'assistant';
  content: string;
  citations: ChatCitationDto[];
  createdAt: string;
}

export interface ChatAnswerDto {
  question: ChatMessageDto;
  answer: ChatMessageDto;
  grounded: boolean;
  mode: 'llm' | 'extractive' | 'greeting' | 'guard' | 'no-info';
  followUpSuggestions?: string[];
  vectorBackend?: string;
  latencyMs?: number;
  fromCache?: boolean;
  llmModel?: string | null;
}

export interface KbStatsDto {
  totalDocuments: number;
  activeDocuments: number;
  totalChunks: number;
  embeddingModel: string;
  embeddingDimensions: number;
  vectorStore: {
    provider: string;
    healthy: boolean;
    collection: string;
    pointCount: number;
    message: string;
  };
  cache: {
    hits: number;
    misses: number;
    entries: number;
    version: number;
    avgLatencyMs: number;
  };
  llmEnabled?: boolean;
  llmModel?: string | null;
}

export interface KbRoleSessionStat {
  role: string;
  sessions: number;
  messages: number;
}

export interface KbCategoryStat {
  category: string;
  documents: number;
  chunks: number;
}

export interface KbRecentQuestionDto {
  sessionId: string;
  role: string;
  question: string;
  grounded: boolean;
  citationCount: number;
  createdAt: string;
}

export interface KbAnalyticsDto {
  totalSessions: number;
  totalUserMessages: number;
  totalAssistantMessages: number;
  groundedAnswers: number;
  noInfoAnswers: number;
  groundedRatePercent: number;
  cacheHitRatePercent: number;
  avgLatencyMs: number;
  llmEnabled: boolean;
  llmModel: string;
  embeddingModel: string;
  embeddingDimensions: number;
  vectorStore: KbStatsDto['vectorStore'];
  sessionsByRole: KbRoleSessionStat[];
  documentsByCategory: KbCategoryStat[];
  recentQuestions: KbRecentQuestionDto[];
}

export interface KbBenchmarkCaseDto {
  name: string;
  role: string;
  query: string;
  passed: boolean;
  expected: string;
  actual: string;
  topScore: number | null;
  latencyMs: number;
  detail: string;
}

export interface KbBenchmarkReportDto {
  passedCount: number;
  totalCount: number;
  passRatePercent: number;
  avgLatencyMs: number;
  vectorBackend: string;
  embeddingModel: string;
  llmEnabled: boolean;
  llmModel: string;
  ranAtUtc: string;
  cases: KbBenchmarkCaseDto[];
}

export interface ExtractionFlag {
  field: string;
  severity: 'red' | 'yellow' | 'green' | string;
  code: string;
  message: string;
}

export interface ExtractionComparisonRow {
  field: string;
  label: string;
  declaredValue: string | null;
  extractedValue: string | null;
  status: string;
  note?: string | null;
}

export type ExtractionTaskType = 'AcceptanceLetter' | 'BusinessLicense' | 'KbOcr';

export interface ExtractionJobDto {
  id: string;
  taskType: ExtractionTaskType | number;
  fileId: string;
  fileHash: string;
  entityType: string | null;
  entityId: string | null;
  consentGranted: boolean;
  status: 'Pending' | 'Processing' | 'Succeeded' | 'NeedsReview' | 'Failed' | 'SkippedConsent' | string;
  rawText: string | null;
  aiJson: string | null;
  finalJson: string | null;
  flags: ExtractionFlag[];
  comparison: ExtractionComparisonRow[];
  modelVersion: string | null;
  promptVersion: string | null;
  latencyMs: number;
  pageCount: number;
  ocrPageCount: number;
  attemptCount: number;
  cacheHit: boolean;
  error: string | null;
  createdAt: string;
  completedAt: string | null;
}

export interface KbDocumentDto {
  id: string;
  title: string;
  category: KbCategory;
  visibilityRoles: string[];
  fileName: string;
  fileUrl: string | null;
  summary: string;
  content: string;
  isActive: boolean;
  chunkCount: number;
  embeddingModel: string | null;
  indexedAt: string | null;
  updatedByName: string | null;
  updatedAt: string;
  extractionMode?: string;
  ocrStatus?: string;
  ocrPageCount?: number;
  lastExtractionJobId?: string | null;
}

export interface KbDocumentInput {
  title: string;
  category: KbCategory;
  visibilityRoles: string[];
  summary: string;
  content: string;
  fileName: string;
  isActive: boolean;
}

export interface KbUploadMeta {
  title: string;
  category: KbCategory;
  visibilityRoles: string[];
  summary: string;
}

export interface KbSearchHitDto {
  documentId: string;
  title: string;
  category: string;
  section: string | null;
  snippet: string;
  score: number;
}

/** Error carrying the HTTP status so callers can react (e.g. 409 on chat sessions). */
export class ApiError extends Error {
  readonly status: number;
  constructor(message: string, status: number) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
  }
}

export function getAccessToken(): string | null {
  return localStorage.getItem(TOKEN_KEY);
}

export function clearAccessToken(): void {
  localStorage.removeItem(TOKEN_KEY);
}

async function request<T>(path: string, init: RequestInit = {}): Promise<T> {
  const headers = new Headers(init.headers);
  if (init.body && !(init.body instanceof FormData) && !headers.has('Content-Type')) {
    headers.set('Content-Type', 'application/json');
  }

  const token = getAccessToken();
  if (token) headers.set('Authorization', `Bearer ${token}`);

  const response = await fetch(`${API_BASE}${path}`, { ...init, headers });
  const text = await response.text();
  let payload: unknown = null;

  if (text) {
    try {
      payload = JSON.parse(text);
    } catch {
      payload = text;
    }
  }

  if (!response.ok) {
    const problem = payload as { detail?: string; title?: string; message?: string } | null;
    throw new ApiError(problem?.detail ?? problem?.message ?? problem?.title ?? `API error ${response.status}`, response.status);
  }

  return payload as T;
}

export interface CompanyReview {
  name: string;
  taxCode: string;
  status: 'Pending' | 'Rejected';
  note: string | null;
}

export const api = {
  companyReview(body: { identifier: string; password: string }): Promise<CompanyReview> {
    return request('/auth/company-review', { method: 'POST', body: JSON.stringify(body) });
  },

  resubmitCompany(body: { identifier: string; password: string; proofDocumentUrl: string }): Promise<CompanyReview> {
    return request('/auth/resubmit-company', { method: 'POST', body: JSON.stringify(body) });
  },

  // Auth & Account
  login(identifier: string, password: string): Promise<LoginResponse> {
    return request<LoginResponse>('/auth/login', {
      method: 'POST',
      body: JSON.stringify({ identifier, password }),
    }).then((result) => {
      localStorage.setItem(TOKEN_KEY, result.accessToken);
      return result;
    });
  },

  me(): Promise<ApiUser> {
    return request<ApiUser>('/me');
  },

  forgotPassword(identifier: string): Promise<void> {
    return request('/auth/forgot-password', { method: 'POST', body: JSON.stringify({ identifier }) });
  },

  resetPassword(token: string, newPassword: string): Promise<void> {
    return request('/auth/reset-password', { method: 'POST', body: JSON.stringify({ token, newPassword }) });
  },

  changePassword(body: { currentPassword: string; newPassword: string }): Promise<void> {
    return request('/me/change-password', { method: 'POST', body: JSON.stringify(body) });
  },

  updateStudentProfile(body: {
    phone?: string | null;
    skills?: string | null;
    bio?: string | null;
    cvUrl?: string | null;
    cvShareConsent?: boolean | null;
  }): Promise<void> {
    return request('/me/student-profile', { method: 'PUT', body: JSON.stringify(body) });
  },

  companyRegister(body: unknown): Promise<unknown> {
    return request('/auth/register-company', { method: 'POST', body: JSON.stringify(body) });
  },

  // Public portal & periods
  publicPeriods(): Promise<unknown[]> {
    return request<unknown[]>('/public/periods');
  },

  publicPortal(): Promise<{ news: unknown[]; gallery: unknown[]; lecturers: unknown[]; companies: unknown[]; stats?: Record<string, unknown> }> {
    return request('/public/portal');
  },

  // Periods
  periods(status?: string): Promise<unknown[]> {
    return request<unknown[]>(`/periods${status ? `?status=${encodeURIComponent(status)}` : ''}`);
  },

  periodEligibility(id: string, signal?: AbortSignal): Promise<{ eligible: boolean; reasons: string[] }> {
    return request("/periods/" + encodeURIComponent(id) + "/eligibility", { signal });
  },

  createPeriod(body: unknown): Promise<unknown> {
    return request('/periods', { method: 'POST', body: JSON.stringify(body) });
  },

  updatePeriod(id: string, body: unknown): Promise<unknown> {
    return request(`/periods/${id}`, { method: 'PUT', body: JSON.stringify(body) });
  },

  openPeriod(id: string): Promise<void> {
    return request(`/periods/${id}/open`, { method: 'POST' });
  },

  closePeriod(id: string): Promise<void> {
    return request(`/periods/${id}/close`, { method: 'POST' });
  },

  autoAssignPeriod(id: string): Promise<unknown> {
    return request(`/periods/${id}/auto-assign`, { method: 'POST' });
  },

  unregisteredStudents(
    periodId: string,
  ): Promise<Array<{ userId: string; studentCode: string; fullName: string; major: string; credits: number }>> {
    return request(`/periods/${periodId}/unregistered`);
  },

  publishPeriodScores(id: string): Promise<{ published: number }> {
    return request(`/periods/${id}/publish-scores`, { method: 'POST' });
  },

  // Companies
  companies(params = ''): Promise<PagedApiResult> {
    return request<PagedApiResult>(`/companies${params}`);
  },

  company(id: string): Promise<unknown> {
    return request(`/companies/${encodeURIComponent(id)}`);
  },

  myCompany(): Promise<unknown> {
    return request('/companies/me');
  },

  updateMyCompany(body: unknown): Promise<unknown> {
    return request('/companies/me', { method: 'PUT', body: JSON.stringify(body) });
  },

  companyMembers(): Promise<unknown[]> {
    return request<unknown[]>('/companies/me/members');
  },

  inviteCompanyMember(body: unknown): Promise<unknown> {
    return request('/companies/me/members', { method: 'POST', body: JSON.stringify(body) });
  },

  verifyCompany(id: string, body: { approve: boolean; note?: string | null }): Promise<unknown> {
    return request(`/companies/${id}/verify`, { method: 'POST', body: JSON.stringify(body) });
  },

  // Job Posts
  jobDetail(id: string, signal?: AbortSignal): Promise<Record<string, unknown>> {
    return request('/job-posts/' + encodeURIComponent(id), { signal });
  },

  jobMajors(signal?: AbortSignal): Promise<string[]> {
    return request('/job-posts/majors', { signal });
  },

  jobs(params: URLSearchParams = new URLSearchParams(), signal?: AbortSignal): Promise<PagedApiResult> {
    const query = params.toString();
    return request<PagedApiResult>(`/job-posts${query ? `?${query}` : ''}`, { signal });
  },

  cloneJobPost(id: string): Promise<unknown> {
    return request(`/job-posts/${id}/clone`, { method: 'POST' });
  },

  lockCompany(id: string, reason: string): Promise<void> {
    return request(`/companies/${id}/lock`, { method: 'POST', body: JSON.stringify({ reason }) });
  },

  myJobPosts(status?: string): Promise<unknown[]> {
    return request<unknown[]>(`/job-posts/mine${status ? `?status=${encodeURIComponent(status)}` : ''}`);
  },

  pendingJobPosts(): Promise<unknown[]> {
    return request<unknown[]>('/job-posts/pending');
  },

  createJobPost(body: unknown): Promise<unknown> {
    return request('/job-posts', { method: 'POST', body: JSON.stringify(body) });
  },

  updateJobPost(id: string, body: unknown): Promise<unknown> {
    return request(`/job-posts/${id}`, { method: 'PUT', body: JSON.stringify(body) });
  },

  submitJobPost(id: string): Promise<void> {
    return request(`/job-posts/${id}/submit`, { method: 'POST' });
  },

  closeJobPost(id: string): Promise<void> {
    return request(`/job-posts/${id}/close`, { method: 'POST' });
  },

  approveJobPost(id: string): Promise<void> {
    return request(`/job-posts/${id}/approve`, { method: 'POST' });
  },

  rejectJobPost(id: string, body: { reason: string }): Promise<void> {
    return request(`/job-posts/${id}/reject`, { method: 'POST', body: JSON.stringify(body) });
  },

  // Applications
  applicationHistory(id: string): Promise<Array<{ event: string; reason: string | null; createdAt: string }>> {
    return request(`/applications/${id}/history`);
  },

  applications(params = ''): Promise<unknown> {
    return request(`/applications/mine${params}`);
  },

  apply(body: unknown): Promise<unknown> {
    return request('/applications', { method: 'POST', body: JSON.stringify(body) });
  },

  withdrawApplication(id: string): Promise<void> {
    return request(`/applications/${id}/withdraw`, { method: 'POST' });
  },

  acceptOffer(id: string): Promise<{ internshipId: string }> {
    return request(`/applications/${id}/accept`, { method: 'POST' });
  },

  declineOffer(id: string, reason?: string): Promise<void> {
    return request(`/applications/${id}/decline`, { method: 'POST', body: JSON.stringify({ reason }) });
  },

  companyApplications(params = ''): Promise<unknown[]> {
    return request<unknown[]>(`/applications/company${params}`);
  },

  decideApplication(id: string, body: unknown): Promise<unknown> {
    return request(`/applications/${id}/decision`, { method: 'POST', body: JSON.stringify(body) });
  },

  // Internships & Change requests
  internships(params = ''): Promise<PagedApiResult> {
    return request<PagedApiResult>(`/internships${params}`);
  },

  internship(id: string): Promise<unknown> {
    return request(`/internships/${id}`);
  },

  saveInternship(body: unknown, id?: string): Promise<unknown> {
    return request(id ? `/internships/${id}` : '/internships', {
      method: id ? 'PUT' : 'POST',
      body: JSON.stringify(body),
    });
  },

  approveInternshipsBatch(ids: string[]): Promise<{ approved: number }> {
    return request('/internships/approve-batch', { method: 'POST', body: JSON.stringify(ids) });
  },

  assignMentor(internshipId: string, mentorId: string): Promise<void> {
    return request(`/internships/${internshipId}/mentor/${mentorId}`, { method: 'POST' });
  },

  approveInternship(id: string, body: { note?: string | null; exceptionReason?: string | null }): Promise<unknown> {
    return request(`/internships/${id}/approve`, { method: 'POST', body: JSON.stringify(body) });
  },

  rejectInternship(id: string, body: { note?: string | null; exceptionReason?: string | null }): Promise<unknown> {
    return request(`/internships/${id}/reject`, { method: 'POST', body: JSON.stringify(body) });
  },

  requestRevisionInternship(id: string, body: { note?: string | null; exceptionReason?: string | null }): Promise<unknown> {
    return request(`/internships/${id}/request-revision`, { method: 'POST', body: JSON.stringify(body) });
  },

  assignInternship(id: string, body: { lecturerId?: string | null; reviewerId?: string | null }): Promise<unknown> {
    return request(`/internships/${id}/assign`, { method: 'POST', body: JSON.stringify(body) });
  },

  assignCompany(
    id: string,
    body: {
      companyId: string;
      positionTitle?: string | null;
      mentorName?: string | null;
      mentorEmail?: string | null;
      mentorPhone?: string | null;
    },
  ): Promise<unknown> {
    return request(`/internships/${id}/assign-company`, { method: 'POST', body: JSON.stringify(body) });
  },

  cancelInternship(id: string, body: { reason: string }): Promise<void> {
    return request(`/internships/${id}/cancel`, { method: 'POST', body: JSON.stringify(body) });
  },

  changeRequests(): Promise<unknown[]> {
    return request<unknown[]>('/change-requests');
  },

  createChangeRequest(
    internshipId: string,
    body: {
      type: string;
      reason: string;
      newCompanyName?: string | null;
      newCompanyTaxCode?: string | null;
      newAddress?: string | null;
    },
  ): Promise<unknown> {
    return request(`/internships/${internshipId}/change-requests`, { method: 'POST', body: JSON.stringify(body) });
  },

  decideChangeRequest(id: string, body: { approve: boolean; note?: string | null }): Promise<void> {
    return request(`/change-requests/${id}/decision`, { method: 'POST', body: JSON.stringify(body) });
  },

  // Tracking: Logs & Reports & Feedback
  logs(internshipId: string): Promise<unknown[]> {
    return request<unknown[]>(`/internships/${internshipId}/logs`);
  },

  pendingLogs(): Promise<unknown[]> {
    return request<unknown[]>('/logs/pending');
  },

  laggingStudents(): Promise<Array<{ internshipId: string; studentName: string; studentCode: string; missingLogs: number }>> {
    return request('/lagging-students');
  },

  submitLog(internshipId: string, body: unknown): Promise<unknown> {
    return request(`/internships/${internshipId}/logs`, { method: 'POST', body: JSON.stringify(body) });
  },

  reviewLog(id: string, body: unknown): Promise<unknown> {
    return request(`/logs/${id}/review`, { method: 'POST', body: JSON.stringify(body) });
  },

  mentorConfirmLog(id: string, body: unknown): Promise<void> {
    return request(`/logs/${id}/mentor-confirm`, { method: 'POST', body: JSON.stringify(body) });
  },

  reports(internshipId: string): Promise<unknown[]> {
    return request<unknown[]>(`/internships/${internshipId}/reports`);
  },

  listMeetings(internshipId: string): Promise<unknown[]> {
    return request<unknown[]>(`/internships/${internshipId}/meetings`);
  },

  createMeeting(body: { internshipId: string; scheduledAt: string; locationOrLink: string; agenda: string; minutes?: string | null }): Promise<{ id: string }> {
    return request<{ id: string }>('/meetings', { method: 'POST', body: JSON.stringify(body) });
  },

  updateMeeting(id: string, body: { scheduledAt?: string | null; locationOrLink?: string | null; agenda?: string | null; minutes?: string | null }): Promise<unknown> {
    return request(`/meetings/${id}`, { method: 'PUT', body: JSON.stringify(body) });
  },

  submitReport(body: { internshipId: string; type: string; attachmentId: string }): Promise<unknown> {
    return request('/reports', { method: 'POST', body: JSON.stringify(body) });
  },

  reviewReport(id: string, body: { approve: boolean; feedback?: string | null }): Promise<unknown> {
    return request(`/reports/${id}/review`, { method: 'POST', body: JSON.stringify(body) });
  },

  submitFeedback(internshipId: string, body: { rating: number; comment?: string | null }): Promise<void> {
    return request(`/internships/${internshipId}/feedback`, { method: 'POST', body: JSON.stringify(body) });
  },

  // Evaluations
  evaluationTemplate(role: 'Company' | 'LecturerProcess' | 'LecturerReport' | 'Reviewer'): Promise<Array<{ name: string; weight: number }>> {
    return request(`/evaluations/template/${role}`);
  },

  evaluations(internshipId: string): Promise<unknown[]> {
    return request<unknown[]>(`/evaluations/internship/${internshipId}`);
  },

  saveEvaluation(body: unknown): Promise<unknown> {
    return request('/evaluations', { method: 'POST', body: JSON.stringify(body) });
  },

  finalizeEvaluation(id: string): Promise<unknown> {
    return request(`/evaluations/internship/${id}/finalize`, { method: 'POST' });
  },

  publishEvaluation(id: string): Promise<void> {
    return request(`/evaluations/internship/${id}/publish`, { method: 'POST' });
  },

  unlockEvaluation(id: string, body: { reason: string }): Promise<void> {
    return request(`/evaluations/internship/${id}/unlock`, { method: 'POST', body: JSON.stringify(body) });
  },

  // Files (FormData)
  upload(file: File, category: string): Promise<AttachmentUploadResult> {
    const form = new FormData();
    form.append('file', file);
    return request<AttachmentUploadResult>(`/files?category=${encodeURIComponent(category)}`, {
      method: 'POST',
      body: form,
    });
  },

  // Notifications & Dashboard
  notifications(unreadOnly = false, take = 50): Promise<{ items: unknown[]; unread: number }> {
    return request(`/notifications?unreadOnly=${unreadOnly}&take=${take}`);
  },

  markNotificationsRead(id?: string): Promise<void> {
    return request(id ? `/notifications/${id}/read` : '/notifications/read', { method: 'POST' });
  },

  broadcastNotifications(body: { title: string; message: string; periodId?: string | null }): Promise<{ sent: number }> {
    return request('/notifications/broadcast', { method: 'POST', body: JSON.stringify(body) });
  },

  dashboard(role: 'student' | 'lecturer' | 'company'): Promise<unknown> {
    return request(`/dashboard/${role}`);
  },

  // Admin: Users, Lecturers, Stats, Audit, Forms, Portal CMS
  adminUsers(params = ''): Promise<PagedApiResult> {
    return request<PagedApiResult>(`/admin/users${params}`);
  },

  importStudents(rows: Array<{ studentCode: string; fullName: string; email: string; className: string; major: string; credits: number; hasPassedTtcs: boolean }>): Promise<{ created: number; skipped: number; failed: number; errors: string[] }> {
    return request('/admin/users/import-students', { method: 'POST', body: JSON.stringify(rows) });
  },

  importLecturers(rows: Array<{ lecturerCode: string; fullName: string; email: string; department: string; specialization?: string; maxStudents?: number }>): Promise<{ created: number; skipped: number; failed: number; errors: string[] }> {
    return request('/admin/users/import-lecturers', { method: 'POST', body: JSON.stringify(rows) });
  },

  setUserStatus(id: string, status: 'Active' | 'Locked' | 'Inactive'): Promise<void> {
    return request(`/admin/users/${id}/status`, { method: 'PUT', body: JSON.stringify({ status }) });
  },

  adminLecturers(): Promise<unknown[]> {
    return request<unknown[]>('/admin/lecturers');
  },

  adminStats(periodId?: string): Promise<unknown> {
    return request(`/admin/stats${periodId ? `?periodId=${encodeURIComponent(periodId)}` : ''}`);
  },

  adminAuditLogs(params = ''): Promise<PagedApiResult> {
    return request<PagedApiResult>(`/admin/audit-logs${params}`);
  },

  failedEmailDeliveries(take = 50): Promise<Array<{ id: string; notificationId: string; email: string; title: string; attemptCount: number; lastAttemptAt: string | null }>> {
    return request(`/admin/email-outbox/failed?take=${take}`);
  },

  retryFailedEmailDelivery(id: string): Promise<void> {
    return request(`/admin/email-outbox/${encodeURIComponent(id)}/retry`, { method: 'POST' });
  },

  forms(): Promise<unknown[]> {
    return request<unknown[]>('/forms');
  },

  addForm(body: unknown): Promise<unknown> {
    return request('/forms', { method: 'POST', body: JSON.stringify(body) });
  },

  // Blockchain & Verify
  certificates(): Promise<unknown[]> {
    return request<unknown[]>('/certificates');
  },

  issuers(): Promise<unknown[]> {
    return request<unknown[]>('/certificates/issuers');
  },

  grantIssuer(body: { walletAddress: string; label: string }): Promise<unknown> {
    return request('/certificates/issuers', { method: 'POST', body: JSON.stringify(body) });
  },

  revokeIssuer(id: string, body: { reason: string }): Promise<void> {
    return request(`/certificates/issuers/${id}/revoke`, { method: 'POST', body: JSON.stringify(body) });
  },

  issueCertificate(internshipId: string): Promise<unknown> {
    return request(`/certificates/issue/${internshipId}`, { method: 'POST' });
  },

  issueCertificateBatch(periodId: string): Promise<{ issued: number }> {
    return request<{ issued: number }>(`/certificates/issue-batch/${periodId}`, { method: 'POST' });
  },

  anchorHash(internshipId: string, type: 'FinalReportHash' | 'EvaluationHash'): Promise<unknown> {
    return request(`/certificates/anchor/${internshipId}/${type}`, { method: 'POST' });
  },

  revokeCertificate(id: string, body: { reason: string; reissue: boolean }): Promise<unknown> {
    return request(`/certificates/${id}/revoke`, { method: 'POST', body: JSON.stringify(body) });
  },

  retryCertificate(id: string): Promise<void> {
    return request(`/certificates/${id}/retry`, { method: 'POST' });
  },

  processCertificateQueue(): Promise<{ confirmed: number }> {
    return request<{ confirmed: number }>('/certificates/process-queue', { method: 'POST' });
  },

  /** Tải file chứng nhận gốc (file đã băm SHA-256 ghi lên chuỗi) — dùng để chia sẻ và xác minh bằng file. */
  async downloadCertificate(id: string): Promise<{ blob: Blob; fileName: string }> {
    const headers = new Headers();
    const token = getAccessToken();
    if (token) headers.set('Authorization', `Bearer ${token}`);
    const response = await fetch(`${API_BASE}/certificates/${id}/download`, { headers });
    if (!response.ok) {
      let message = `API error ${response.status}`;
      try {
        const problem = (await response.json()) as { detail?: string; title?: string };
        message = problem.detail ?? problem.title ?? message;
      } catch {
        // phản hồi không phải JSON
      }
      throw new ApiError(message, response.status);
    }
    const disposition = response.headers.get('Content-Disposition') ?? '';
    const match = /filename\*?=(?:UTF-8'')?"?([^";]+)"?/i.exec(disposition);
    return { blob: await response.blob(), fileName: match ? decodeURIComponent(match[1]) : `chung-nhan-${id}.json` };
  },

  verify(body: { recordId: string; dataHash: string }): Promise<unknown> {
    return request('/public/verify', { method: 'POST', body: JSON.stringify(body) });
  },

  verifyRecord(recordId: string): Promise<unknown> {
    return request(`/public/verify/${encodeURIComponent(recordId)}`);
  },

  verifyFile(recordId: string, file: File): Promise<unknown> {
    const form = new FormData();
    form.append('recordId', recordId);
    form.append('file', file);
    return request('/public/verify-file', { method: 'POST', body: form });
  },

  // Portal News & Gallery (Admin)
  adminNews(): Promise<unknown[]> {
    return request('/admin/news');
  },

  createNews(body: unknown): Promise<unknown> {
    return request('/admin/news', { method: 'POST', body: JSON.stringify(body) });
  },

  updateNews(id: string, body: unknown): Promise<unknown> {
    return request(`/admin/news/${id}`, { method: 'PUT', body: JSON.stringify(body) });
  },

  deleteNews(id: string): Promise<void> {
    return request(`/admin/news/${id}`, { method: 'DELETE' });
  },

  adminGallery(): Promise<unknown[]> {
    return request('/admin/gallery');
  },

  createGalleryPhoto(body: unknown): Promise<unknown> {
    return request('/admin/gallery', { method: 'POST', body: JSON.stringify(body) });
  },

  updateGalleryPhoto(id: string, body: unknown): Promise<unknown> {
    return request(`/admin/gallery/${id}`, { method: 'PUT', body: JSON.stringify(body) });
  },

  deleteGalleryPhoto(id: string): Promise<void> {
    return request(`/admin/gallery/${id}`, { method: 'DELETE' });
  },

  // RAG Chatbot
  createChatSession(): Promise<ChatSessionDto> {
    return request<ChatSessionDto>('/chat/sessions', { method: 'POST' });
  },

  chatSessions(): Promise<ChatSessionDto[]> {
    return request<ChatSessionDto[]>('/chat/sessions');
  },

  chatMessages(sessionId: string): Promise<ChatMessageDto[]> {
    return request<ChatMessageDto[]>(`/chat/sessions/${sessionId}/messages`);
  },

  sendChatMessage(sessionId: string, content: string): Promise<ChatAnswerDto> {
    return request<ChatAnswerDto>(`/chat/sessions/${sessionId}/messages`, {
      method: 'POST',
      body: JSON.stringify({ content }),
    });
  },

  // Knowledge Base (Admin)
  kbDocuments(): Promise<KbDocumentDto[]> {
    return request<KbDocumentDto[]>('/admin/kb/documents');
  },

  kbDocument(id: string): Promise<KbDocumentDto> {
    return request<KbDocumentDto>(`/admin/kb/documents/${encodeURIComponent(id)}`);
  },

  createKbDocument(body: KbDocumentInput): Promise<KbDocumentDto> {
    return request<KbDocumentDto>('/admin/kb/documents', { method: 'POST', body: JSON.stringify(body) });
  },

  updateKbDocument(id: string, body: KbDocumentInput): Promise<KbDocumentDto> {
    return request<KbDocumentDto>(`/admin/kb/documents/${id}`, { method: 'PUT', body: JSON.stringify(body) });
  },

  setKbDocumentActive(id: string, isActive: boolean): Promise<KbDocumentDto> {
    return request<KbDocumentDto>(`/admin/kb/documents/${id}`, { method: 'PATCH', body: JSON.stringify({ isActive }) });
  },

  deleteKbDocument(id: string): Promise<void> {
    return request(`/admin/kb/documents/${id}`, { method: 'DELETE' });
  },

  uploadKbDocument(file: File, meta: KbUploadMeta): Promise<KbDocumentDto> {
    const form = new FormData();
    form.append('file', file);
    form.append('title', meta.title);
    form.append('category', meta.category);
    form.append('visibilityRoles', meta.visibilityRoles.join(','));
    form.append('summary', meta.summary);
    return request<KbDocumentDto>('/admin/kb/documents/upload', { method: 'POST', body: form });
  },

  reindexKb(): Promise<{ documents: number }> {
    return request('/admin/kb/reindex', { method: 'POST' });
  },

  searchKb(q: string, role?: string): Promise<KbSearchHitDto[]> {
    const params = new URLSearchParams({ q });
    if (role) params.set('role', role);
    return request<KbSearchHitDto[]>(`/admin/kb/search?${params.toString()}`);
  },

  kbStats(): Promise<KbStatsDto> {
    return request<KbStatsDto>('/admin/kb/stats');
  },

  kbAnalytics(): Promise<KbAnalyticsDto> {
    return request<KbAnalyticsDto>('/admin/kb/analytics');
  },

  kbBenchmark(): Promise<KbBenchmarkReportDto> {
    return request<KbBenchmarkReportDto>('/admin/kb/benchmark', { method: 'POST' });
  },

  // OCR & Vision P1
  createExtraction(body: {
    fileId: string;
    taskType: ExtractionTaskType;
    consentGranted: boolean;
    entityType?: string;
    entityId?: string;
  }): Promise<ExtractionJobDto> {
    return request<ExtractionJobDto>('/extractions', { method: 'POST', body: JSON.stringify(body) });
  },

  getExtraction(id: string): Promise<ExtractionJobDto> {
    return request<ExtractionJobDto>(`/extractions/${id}`);
  },

  async extractionForEntity(entityType: string, entityId: string): Promise<ExtractionJobDto | null> {
    const res = await request<ExtractionJobDto | undefined>(`/extractions/entity/${encodeURIComponent(entityType)}/${entityId}`);
    return res ?? null;
  },

  extractCompanyProof(companyId: string): Promise<{ jobId: string }> {
    return request<{ jobId: string }>(`/admin/companies/${companyId}/extract-proof`, { method: 'POST' });
  },

  extractionStats(): Promise<Record<string, unknown>> {
    return request<Record<string, unknown>>('/extractions/stats');
  },

  submitExtractionFinal(id: string, body: unknown): Promise<unknown> {
    return request(`/extractions/${encodeURIComponent(id)}/final`, { method: 'POST', body: JSON.stringify(body) });
  },

  runKbOcr(documentId: string): Promise<ExtractionJobDto> {
    return request<ExtractionJobDto>(`/admin/kb/documents/${documentId}/ocr`, { method: 'POST' });
  },

  approveKbOcr(documentId: string, content: string, summary?: string): Promise<KbDocumentDto> {
    return request<KbDocumentDto>(`/admin/kb/documents/${documentId}/approve-ocr`, {
      method: 'POST',
      body: JSON.stringify({ content, summary }),
    });
  },

  async downloadFile(url: string, fallbackName = 'tai-lieu'): Promise<void> {
    const token = getAccessToken();
    const origin = API_BASE.replace(/\/api$/, '');
    const resolved = /^https?:\/\//i.test(url) ? url : `${origin}${url.startsWith('/') ? url : `/${url}`}`;
    const internal = new URL(resolved, location.href).origin === new URL(API_BASE, location.href).origin;
    const res = await fetch(resolved, {
      headers: token && internal ? { Authorization: `Bearer ${token}` } : undefined,
    });
    if (!res.ok) throw new ApiError('Không thể tải tệp đính kèm.', res.status);
    const blob = await res.blob();
    const objectUrl = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = objectUrl;
    // Uploaded CVs and proofs can have different extensions even for the same category.
    let name = fallbackName;
    if (internal && !/\.[a-z0-9]{2,5}$/i.test(name)) {
      const disposition = res.headers.get('Content-Disposition') ?? '';
      const utf8Match = /filename\*\s*=\s*UTF-8''([^;]+)/i.exec(disposition);
      const plainMatch = /filename\s*=\s*"?([^";]+)"?/i.exec(disposition);
      const headerName = utf8Match ? decodeURIComponent(utf8Match[1].trim()) : plainMatch?.[1].trim();
      const headerExt = headerName ? /(\.[a-z0-9]{2,5})$/i.exec(headerName)?.[1].toLowerCase() : undefined;
      if (headerExt) {
        name += headerExt;
      } else {
        const mime = (res.headers.get('Content-Type') ?? '').toLowerCase();
        const mimeExt =
          mime.includes('wordprocessingml.document') ? '.docx'
            : mime.includes('application/pdf') ? '.pdf'
              : mime.includes('image/png') ? '.png'
                : mime.includes('image/jpeg') ? '.jpg'
                  : mime.includes('application/json') ? '.json'
                    : '';
        if (mimeExt) name += mimeExt;
      }
    }
    if (internal && /^(CV-|giay-phep-)/.test(name) && !/\.[a-z0-9]{2,5}$/i.test(name)) {
      const bytes = new Uint8Array(await blob.slice(0, 4).arrayBuffer());
      const extension = ({ 0x25: '.pdf', 0x89: '.png', 0xff: '.jpg', 0x50: '.docx' } as Record<number, string>)[bytes[0]];
      if (extension) name += extension;
    }
    a.download = name;
    document.body.appendChild(a);
    a.click();
    a.remove();
    setTimeout(() => URL.revokeObjectURL(objectUrl), 1000);
  },

  logout(): void {
    clearAccessToken();
  },
};
