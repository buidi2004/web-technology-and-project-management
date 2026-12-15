import { useEffect, useState } from 'react'
import { LoaderCircle } from 'lucide-react'
import { ErrorNotice } from './shared'
import { errorText } from './api'

export const date = (value: string) => new Intl.DateTimeFormat('vi-VN', {
  timeZone: 'Asia/Ho_Chi_Minh', dateStyle: 'short', timeStyle: 'short',
}).format(new Date(value))

export function useResource<T>(load: (signal: AbortSignal) => Promise<T>) {
  const [attempt, retry] = useState(0)
  const [state, setState] = useState<{ load: typeof load; attempt: number; data?: T; error?: string }>()
  useEffect(() => {
    const controller = new AbortController()
    load(controller.signal).then(
      data => { if (!controller.signal.aborted) setState({ load, attempt, data }) },
      e => { if (!controller.signal.aborted) setState({ load, attempt, error: errorText(e) }) },
    )
    return () => controller.abort()
  }, [load, attempt])
  const current = state?.load === load && state.attempt === attempt ? state : undefined
  const reload = () => retry(i => i + 1)
  const feedback = current?.error ? <ErrorNotice message={current.error} retry={reload} /> :
    <span role="status" className="flex items-center gap-2 py-3 text-sm"><LoaderCircle className="size-4 animate-spin" />Đang tải…</span>
  return { data: current?.data, feedback, reload }
}
