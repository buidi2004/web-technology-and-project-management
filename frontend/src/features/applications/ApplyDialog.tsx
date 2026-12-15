import { useCallback, useState, type ComponentType } from 'react'
import { Link } from 'react-router-dom'
import { FileText, Send } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { Textarea } from '@/components/ui/textarea'
import { NativeSelect } from '@/components/ui/native-select'
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogDescription, DialogFooter } from '@/components/ui/dialog'
import { ApiError, errorText, type ApplicationApi, type Cv, type Detail } from './api'
import { ErrorNotice, StatusChip } from './shared'
import { useResource } from './useResource'

export type PickerProps = { items: Cv[]; value: string; onChange: (id: string) => void; disabled: boolean }
function CvPicker({ items, value, onChange, disabled }: PickerProps) {
  return <NativeSelect aria-label="CV ứng tuyển" value={value} onChange={e => onChange(e.target.value)} disabled={disabled}>
    <option value="">Chọn CV của bạn</option>
    {items.map(c => <option key={c.cvId} value={c.cvId}>{c.originalFilename} ({Math.ceil(c.sizeBytes / 1024)} KB)</option>)}
  </NativeSelect>
}
export type ApplyDialogProps = {
  api: ApplicationApi; postId: string; postTitle: string; Picker?: ComponentType<PickerProps>
  onApplied?: (row: Detail) => void
}
export function ApplyDialog(props: ApplyDialogProps) {
  return <ApplyForPost key={props.postId} {...props} />
}
function ApplyForPost(props: ApplyDialogProps) {
  const { api, postId } = props
  const existing = useResource(useCallback((s: AbortSignal) => api.mine(postId, s), [api, postId]))
  const [open, setOpen] = useState(false)
  const [pending, busy] = useState(false)
  const [result, setResult] = useState<Detail>()
  const row = result ?? existing.data?.items[0]
  if (row) return <Link className="inline-flex items-center gap-2 font-semibold text-primary" to={'/student/applications/' + row.applicationId}>
    <StatusChip status={row.status} />Xem đơn
  </Link>
  if (!existing.data) return existing.feedback
  return <Dialog open={open} onOpenChange={value => { if (!pending) setOpen(value) }}>
    <Button onClick={() => setOpen(true)}><Send />Ứng tuyển</Button>
    {open && <ApplyForm {...props} pending={pending} busy={busy} duplicate={() => { setOpen(false); existing.reload() }}
      onApplied={item => { setResult(item); setOpen(false); props.onApplied?.(item) }} />}
  </Dialog>
}
function ApplyForm({ api, postId, postTitle, Picker = CvPicker, onApplied, duplicate, pending, busy }: ApplyDialogProps & {
  duplicate: () => void; pending: boolean; busy: (value: boolean) => void
}) {
  const cvs = useResource(useCallback((s: AbortSignal) => api.cvs(s), [api]))
  const [cvId, choose] = useState('')
  const [note, edit] = useState('')
  const [error, report] = useState('')
  const items = cvs.data?.items.filter(c => !c.archivedAt) ?? []
  const ready = items.some(c => c.cvId === cvId) && !pending
  async function submit() {
    if (!ready) return
    busy(true)
    try { onApplied?.(await api.apply(postId, cvId, note)) }
    catch (e) {
      if (e instanceof ApiError && e.code === 'APPLICATION_DUPLICATE') duplicate()
      else report(errorText(e))
    } finally { busy(false) }
  }
  return <DialogContent onEscapeKeyDown={e => pending && e.preventDefault()} onInteractOutside={e => pending && e.preventDefault()}>
    <DialogHeader><DialogTitle>Ứng tuyển</DialogTitle><DialogDescription>{postTitle}</DialogDescription></DialogHeader>
    <div className="grid gap-4">
      <span className="flex items-center gap-2 font-semibold"><FileText className="size-4" />CV ứng tuyển</span>
      {!cvs.data ? cvs.feedback : items.length ?
        <Picker items={items} value={cvId} disabled={pending} onChange={choose} /> :
        <p>Chưa có CV đang sử dụng. Hãy tải CV PDF lên trong hồ sơ sinh viên.</p>}
      <label className="grid gap-2">Lời nhắn cho doanh nghiệp (tùy chọn)
        <Textarea maxLength={2000} rows={4} value={note} disabled={pending} onChange={e => edit(e.target.value)} />
        <span className="text-right text-xs text-slate-500">{note.length}/2000</span>
      </label>
      <p className="text-sm text-slate-600">Khi gửi, bạn chia sẻ CV đã chọn với doanh nghiệp. Bạn chỉ được nộp một lần cho vị trí này, kể cả khi rút đơn.</p>
      {error && <ErrorNotice message={error} retry={() => { choose(''); report(''); cvs.reload() }} />}
    </div>
    <DialogFooter><Button disabled={!ready} onClick={submit}><Send />{pending ? 'Đang gửi…' : 'Gửi đơn'}</Button></DialogFooter>
  </DialogContent>
}
