import { AlertCircle } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { labels, type Status } from './api'

export function ErrorNotice({ message, retry }: { message: string; retry?: () => void }) {
  return <div role="alert" className="flex flex-wrap items-center gap-2 rounded-lg bg-red-50 p-3 text-sm text-red-800">
    <AlertCircle className="size-4" /><span className="flex-1">{message}</span>
    {retry && <Button type="button" variant="outline" size="sm" onClick={retry}>Tải lại</Button>}
  </div>
}

export function StatusChip({ status }: { status: Status }) {
  const tone = status === 'CONFIRMED' ? 'bg-emerald-50 text-emerald-800' :
    status === 'ACCEPTED' ? 'bg-amber-100 text-amber-900' :
    ['REJECTED', 'WITHDRAWN', 'DECLINED', 'CANCELLED'].includes(status) ?
      'bg-slate-100 text-slate-700' : 'bg-blue-50 text-blue-800'
  return <span className={'inline-flex rounded-full px-3 py-1 text-xs font-semibold ' + tone}>{labels[status]}</span>
}
