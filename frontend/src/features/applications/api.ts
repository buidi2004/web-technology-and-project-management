export const labels = {
  SUBMITTED: 'Đã nộp', VIEWED: 'Đã xem', SHORTLISTED: 'Qua sơ tuyển', INTERVIEW: 'Phỏng vấn',
  ACCEPTED: 'Có lời mời', REJECTED: 'Không trúng tuyển', WITHDRAWN: 'Đã rút',
  CONFIRMED: 'Đã xác nhận', DECLINED: 'Đã từ chối', CANCELLED: 'Đã hủy xác nhận',
}
export type Status = keyof typeof labels
export type Role = 'STUDENT' | 'EMPLOYER'
export type Page<T> = { items: T[]; totalItems: number; page: number; pageSize: number }
export type Cv = { cvId: string; originalFilename: string; archivedAt: string | null; sizeBytes: number }
export type Submission = {
  applicationId: string; studentUserId: string; postId: string; cvId: string; termCode: string
  status: Status; note: string | null; version: number; appliedAt: string; updatedAt: string
  postTitle: string; employerName: string; studentFullName: string | null; originalFilename: string
}
export type Detail = Submission & {
  history: { fromStatus: Status | null; toStatus: Status; reason: string | null; changedAt: string; actorUserId: string }[]
  confirmation: { applicationId: string; termCode: string; confirmedAt: string; needsReview: boolean } | null
}

const messages: Record<string, string> = {
  VALIDATION_ERROR: 'Kiểm tra lại thông tin và độ dài nội dung.',
  UNAUTHENTICATED: 'Phiên làm việc đã hết hạn hoặc tài khoản đã bị khóa. Vui lòng đăng nhập lại.',
  FORBIDDEN: 'Bạn không có quyền thực hiện thao tác này.',
  NOT_FOUND: 'Không tìm thấy dữ liệu thuộc tài khoản của bạn.',
  CV_NOT_FOUND: 'Không tìm thấy CV. Vui lòng kiểm tra lại hồ sơ.',
  PROFILE_INCOMPLETE: 'Vui lòng hoàn thiện tên và ngành học trong hồ sơ trước khi nộp.',
  STUDENT_NOT_ELIGIBLE: 'Chưa có thông tin sinh viên hợp lệ cho kỳ này.',
  CV_NOT_SELECTABLE: 'CV đã được lưu trữ. Vui lòng tải lại và chọn CV khác.',
  APPLICATION_DUPLICATE: 'Bạn đã nộp đơn cho vị trí này.',
  POST_NOT_AVAILABLE: 'Tin tuyển dụng hiện không cho phép thao tác này.',
  CONFIRMATION_NOT_AVAILABLE: 'Tin hoặc doanh nghiệp chưa đủ điều kiện xác nhận. Bạn vẫn có thể từ chối lời mời.',
  CONFIRMATION_EXISTS: 'Bạn đã xác nhận một nơi trong kỳ này. Hãy kiểm tra đơn đã xác nhận trước khi đổi nơi.',
  INVALID_STATE_TRANSITION: 'Trạng thái hiện tại không cho phép thao tác này. Hãy tải lại đơn.',
  VERSION_CONFLICT: 'Đơn đã được cập nhật. Hãy tải lại để kiểm tra trước khi tiếp tục.',
  RETRY_LATER: 'Hệ thống đang bận. Vui lòng thử lại sau.',
}

export class ApiError extends Error {
  code: string
  constructor(code: string) {
    super(messages[code] ?? 'Chưa thể xử lý yêu cầu. Vui lòng thử lại.')
    this.code = code
  }
}
export function errorText(error: unknown) {
  return error instanceof ApiError ? error.message : 'Không kết nối được máy chủ. Vui lòng thử lại.'
}

// Inject the shell's authenticated fetch. Tokens never enter local or session storage.
export function createApplicationApi(send: typeof fetch) {
  async function request(path: string, init?: RequestInit) {
    const response = await send('/api/v1/' + path, init)
    if (!response.ok) {
      const body = await response.json().catch(() => ({}))
      throw new ApiError(body?.code ?? 'INTERNAL_ERROR')
    }
    return response
  }
  async function read<T>(path: string, signal?: AbortSignal): Promise<T> {
    return (await request(path, { signal })).json()
  }
  async function write(path: string, data: object, method = 'POST'): Promise<Detail> {
    return (await request('applications' + path, {
      method, headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(data),
    })).json()
  }
  return {
    cvs: (signal?: AbortSignal) => read<Page<Cv>>('students/me/cvs', signal),
    mine: (postId: string, signal?: AbortSignal) =>
      read<Page<Submission>>('applications/me?postId=' + encodeURIComponent(postId), signal),
    apply: (postId: string, cvId: string, note: string) => write('', { postId, cvId, note: note.trim() || null }),
    list(postId: string | undefined, page: number, status: string, signal?: AbortSignal) {
      const path = postId ? 'employers/me/posts/' + encodeURIComponent(postId) + '/applications' : 'applications/me'
      const query = new URLSearchParams({ page: String(page) })
      if (status) query.set('status', status)
      return read<Page<Submission>>(path + '?' + query, signal)
    },
    detail: (id: string, signal?: AbortSignal) => read<Detail>('applications/' + encodeURIComponent(id), signal),
    change(row: Detail, status: Status, reason: string) {
      const student: Partial<Record<Status, string>> = {
        WITHDRAWN: 'withdraw', DECLINED: 'decline', CONFIRMED: 'confirm', CANCELLED: 'cancel-confirmation',
      }
      const path = '/' + row.applicationId + '/'
      const body = { expectedVersion: row.version, reason: reason.trim() || undefined }
      return student[status] ? write(path + student[status], body) : write(path + 'status', { ...body, status }, 'PATCH')
    },
    async download(row: Submission) {
      const response = await request('applications/' + row.applicationId + '/cv')
      const url = URL.createObjectURL(await response.blob())
      const link = document.createElement('a')
      link.href = url
      link.download = row.originalFilename
      link.click()
      setTimeout(() => URL.revokeObjectURL(url), 30000)
    },
  }
}
export type ApplicationApi = ReturnType<typeof createApplicationApi>
