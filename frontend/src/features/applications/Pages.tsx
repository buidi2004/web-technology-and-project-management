import { useCallback, useState } from 'react'
import { Link, useParams, useSearchParams } from 'react-router-dom'
import { ArrowLeft, ChevronRight, Download, FileText, History, RefreshCw, TriangleAlert } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { NativeSelect } from '@/components/ui/native-select'
import { Textarea } from '@/components/ui/textarea'
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { errorText, labels, type ApplicationApi, type Detail, type Role, type Status } from './api'
import { ErrorNotice, StatusChip } from './shared'
import { date, useResource } from './useResource'

type Props = { api: ApplicationApi; role: Role }
const panel = 'rounded-xl border border-slate-200 bg-white p-5 shadow-sm'
const muted = 'text-sm text-slate-600'
const terminal: Status[] = ['REJECTED', 'WITHDRAWN', 'DECLINED', 'CANCELLED']
const actions: Partial<Record<Status, string>> = {
  VIEWED: 'Đánh dấu đã xem', SHORTLISTED: 'Chọn sơ tuyển', INTERVIEW: 'Mời phỏng vấn',
  ACCEPTED: 'Gửi lời mời', REJECTED: 'Từ chối ứng viên', WITHDRAWN: 'Rút đơn',
  CONFIRMED: 'Xác nhận thực tập', DECLINED: 'Từ chối lời mời', CANCELLED: 'Hủy xác nhận',
}
const employerActions: Partial<Record<Status, Status[]>> = {
  SUBMITTED: ['VIEWED', 'REJECTED'], VIEWED: ['SHORTLISTED', 'INTERVIEW', 'ACCEPTED', 'REJECTED'],
  SHORTLISTED: ['INTERVIEW', 'ACCEPTED', 'REJECTED'], INTERVIEW: ['ACCEPTED', 'REJECTED'], ACCEPTED: ['REJECTED'],
}
function options(role: Role, status: Status): Status[] {
  if (role === 'EMPLOYER') return employerActions[status] ?? []
  if (terminal.includes(status)) return []
  if (status === 'CONFIRMED') return ['CANCELLED']
  if (status === 'ACCEPTED') return ['CONFIRMED', 'DECLINED']
  return ['WITHDRAWN']
}

export function ApplicationList({ api, role }: Props) {
  const employer = role === 'EMPLOYER'
  const { id } = useParams()
  const postId = employer ? id : undefined
  const [search, setSearch] = useSearchParams()
  const status = search.get('status') ?? ''
  const page = Number(search.get('page') ?? 1)
  const list = useResource(useCallback((s: AbortSignal) => api.list(postId, page, status, s), [api, postId, page, status]))
  const data = list.data
  const navigate = (n: number, filter: string) => setSearch({ page: String(n), ...(filter && { status: filter }) })
  return <section className="grid min-w-0 gap-5">
    <div className="flex flex-wrap items-end justify-between gap-3">
      <div><h1 className="text-2xl font-bold">{employer ? 'Hồ sơ ứng viên' : 'Đơn ứng tuyển của tôi'}</h1>
        <p className={muted}>{employer ? data?.items[0]?.postTitle ?? 'Danh sách theo tin tuyển dụng' : 'Theo dõi kết quả và phản hồi lời mời thực tập.'}</p></div>
      <div className="flex max-w-full gap-2">
        <NativeSelect aria-label="Lọc trạng thái" value={status} onChange={e => navigate(1, e.target.value)}>
          <option value="">Tất cả trạng thái</option>
          {Object.entries(labels).map(([key, name]) => <option key={key} value={key}>{name}</option>)}
        </NativeSelect>
        <Button variant="outline" size="icon" aria-label="Làm mới" onClick={list.reload}><RefreshCw /></Button>
      </div>
    </div>
    {!data ? list.feedback : <>
      <div className="divide-y divide-slate-200 overflow-hidden rounded-xl border border-slate-200 bg-white">
        {!data.items.length && <p className="p-8 text-center text-slate-600">Chưa có đơn phù hợp.</p>}
        {data.items.map(row => <Link key={row.applicationId}
          to={(employer ? '/employer/posts/' + postId : '/student') + '/applications/' + row.applicationId}
          className="flex items-center gap-3 p-4 transition hover:bg-blue-50 focus-visible:bg-blue-50">
          <span className="hidden rounded-lg bg-blue-50 p-3 text-primary sm:block"><FileText /></span>
          <div className="flex min-w-0 flex-1 flex-wrap items-center justify-between gap-2">
            <div className="min-w-0 wrap-anywhere">
              <h2 className="font-semibold">{employer ? row.studentFullName ?? 'Hồ sơ giới hạn' : row.postTitle}</h2>
              <p className={muted}>{employer ? row.originalFilename : row.employerName} · {date(row.appliedAt)}</p>
            </div>
            <StatusChip status={row.status} />
          </div><ChevronRight className="size-4 shrink-0 text-slate-500" />
        </Link>)}
      </div>
      <div className="flex flex-wrap items-center justify-between gap-3 text-sm">
        <span>{data.totalItems} đơn · Trang {page}</span>
        <div className="flex gap-2">
          <Button variant="outline" disabled={page <= 1} onClick={() => navigate(page - 1, status)}>Trước</Button>
          <Button variant="outline" disabled={page * data.pageSize >= data.totalItems} onClick={() => navigate(page + 1, status)}>Sau</Button>
        </div>
      </div>
    </>}
  </section>
}

export function ApplicationDetail({ api, role }: Props) {
  const { applicationId = '', id } = useParams()
  const resource = useResource(useCallback((s: AbortSignal) => api.detail(applicationId, s), [api, applicationId]))
  const row = resource.data
  const back = role === 'EMPLOYER' ? '/employer/posts/' + id + '/applications' : '/student/applications'
  return <div className="grid min-w-0 gap-4">
    <Link to={back} className="inline-flex w-fit items-center gap-2 text-sm font-medium text-primary"><ArrowLeft className="size-4" />Danh sách đơn</Link>
    {!row ? resource.feedback : role === 'EMPLOYER' && row.postId !== id ?
      <ErrorNotice message="Đơn không thuộc tin này." /> :
      <RecordView key={applicationId} api={api} role={role} row={row} reload={resource.reload} />}
  </div>
}

function RecordView({ api, role, row, reload }: Props & { row: Detail; reload: () => void }) {
  const [target, select] = useState<Status>()
  const [reason, edit] = useState('')
  const [pending, busy] = useState(false)
  const [error, report] = useState('')
  const employer = role === 'EMPLOYER'
  const restricted = employer && !row.originalFilename
  const required = target === 'REJECTED' || target === 'CANCELLED'
  const action = (status: Status) => status === 'REJECTED' && row.status === 'ACCEPTED' ? 'Thu hồi lời mời' : actions[status]
  async function run(task: () => Promise<unknown>, refresh: boolean) {
    if (pending) return
    busy(true)
    report('')
    try {
      await task()
      if (refresh) reload()
    } catch (e) { report(errorText(e)) }
    finally { busy(false) }
  }
  const notice = error && <ErrorNotice message={error} retry={reload} />
  return <div className="grid min-w-0 gap-5 wrap-anywhere lg:grid-cols-[1.6fr_1fr]">
    <section className={panel + ' min-w-0 self-start'}>
      <div className="mb-4 flex flex-wrap items-center justify-between gap-2">
        <StatusChip status={row.status} /><span className={muted}>Học kỳ {row.termCode}</span>
      </div>
      <h1 className="text-2xl font-bold">{row.postTitle}</h1>
      <p className="mb-5 mt-1 text-slate-600">{employer ? row.studentFullName : row.employerName}</p>
      {row.confirmation?.needsReview && <p role="status" className="my-4 flex gap-2 rounded-lg bg-amber-50 p-3 text-amber-900">
        <TriangleAlert className="size-5 shrink-0" />Xác nhận vẫn có hiệu lực. Tin hoặc doanh nghiệp cần được nhà trường xem xét.</p>}
      {restricted ? <p className={muted}>Quyền xem hồ sơ và xét tuyển đang tạm dừng.</p> : <>
        <div className="flex flex-wrap items-center justify-between gap-3 rounded-lg bg-slate-50 p-3 text-sm">
          <span className="flex min-w-0 items-center gap-2"><FileText className="size-4 shrink-0" />{row.originalFilename}</span>
          {(!employer || !terminal.includes(row.status)) &&
            <Button variant="outline" size="sm" disabled={pending} onClick={() => run(() => api.download(row), false)}><Download />Tải CV</Button>}
        </div>
        {row.note && <div className="mt-5"><h2 className="font-semibold">Lời nhắn</h2><p className="mt-1 whitespace-pre-wrap text-sm">{row.note}</p></div>}
        {row.status === 'ACCEPTED' && !employer &&
          <p className="mt-5 text-sm">Mỗi học kỳ bạn chỉ có thể xác nhận một nơi thực tập. Những lời mời khác vẫn được giữ lại.</p>}
        <div className="mt-5 flex flex-wrap gap-2">
          {options(role, row.status).map(status => <Button key={status} disabled={pending}
            variant={['CANCELLED', 'REJECTED', 'WITHDRAWN', 'DECLINED'].includes(status) ? 'outline' : 'default'}
            onClick={() => { select(status); edit(''); report('') }}>{action(status)}</Button>)}
        </div>
        {!target && notice}
      </>}
    </section>
    <section className={panel}>
      <h2 className="mb-5 flex items-center gap-2 font-semibold"><History className="size-5 text-primary" />Lịch sử đơn</h2>
      {restricted ? <p className={muted}>Ngày nộp · {date(row.appliedAt)}</p> :
        <ol className="ml-2 border-l border-slate-200">
          {row.history.slice().reverse().map((step, i) => <li key={step.toStatus} className="relative pb-5 pl-5 last:pb-0">
            <span className={'absolute -left-1.5 top-1 size-3 rounded-full ring-4 ring-white ' + (i ? 'bg-slate-300' : 'bg-primary')} />
            <h3 className="text-sm font-semibold">{step.fromStatus === 'ACCEPTED' && step.toStatus === 'REJECTED' ? 'Đã thu hồi lời mời' : labels[step.toStatus]}</h3>
            <p className="mt-1 text-xs text-slate-500">{step.actorUserId === row.studentUserId ? 'Sinh viên' : 'Doanh nghiệp'} · {date(step.changedAt)}</p>
            {step.reason && <p className="mt-2 whitespace-pre-wrap rounded bg-slate-50 p-2 text-sm">{step.reason}</p>}
          </li>)}
        </ol>}
    </section>
    <Dialog open={!!target} onOpenChange={open => { if (!open && !pending) { select(undefined); report('') } }}>
      {target && <DialogContent>
        <DialogHeader><DialogTitle>{action(target)}</DialogTitle>
          <DialogDescription>{row.postTitle} · {row.employerName}</DialogDescription>
        </DialogHeader>
        <div className="grid gap-3 text-sm">
          <p>{target === 'CONFIRMED' ? 'Bạn chọn doanh nghiệp này làm nơi thực tập cho học kỳ ' + row.termCode + '?' :
            terminal.includes(target) ? 'Thao tác này sẽ kết thúc đơn. Sinh viên không thể nộp lại cùng tin.' : 'Thay đổi sẽ được lưu vào lịch sử và hiển thị cho sinh viên.'}</p>
          {target !== 'CONFIRMED' && <label className="grid gap-2">Lý do {required ? '(bắt buộc)' : '(tùy chọn)'}
            <Textarea required={required} disabled={pending} maxLength={1000} value={reason} onChange={e => edit(e.target.value)} />
          </label>}
          {notice}
        </div>
        <DialogFooter><Button variant="outline" disabled={pending} onClick={() => select(undefined)}>Quay lại</Button>
          <Button variant={terminal.includes(target) ? 'destructive' : 'default'}
            disabled={pending || (required && !reason.trim())} onClick={() => run(() => api.change(row, target, reason), true)}>
            {pending ? 'Đang lưu…' : 'Đồng ý'}</Button></DialogFooter>
      </DialogContent>}
    </Dialog>
  </div>
}
