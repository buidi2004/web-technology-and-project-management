import { useMemo, useState } from 'react'
import { Link, Navigate, Route, Routes, useNavigate } from 'react-router-dom'
import { ArrowRight, BriefcaseBusiness, Building2, GraduationCap, LogOut } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { ApplicationList, ApplicationDetail, ApplyDialog, createApplicationApi, type Role } from '@/features/applications'
import './demo.css'

const posts = ['Phát triển Frontend', 'Kỹ sư dữ liệu', 'Kiểm thử phần mềm']
  .map((title, i) => ({ title, id: '40000000-0000-4000-8000-00000000010' + (i + 1) }))
type Session = { accessToken: string; role: Role }
export function Demo() {
  const [session, setSession] = useState<Session>()
  const [error, report] = useState(false)
  const navigate = useNavigate()
  const api = useMemo(() => createApplicationApi(async (url, init) => {
    const headers = new Headers(init?.headers)
    headers.set('Authorization', 'Bearer ' + session?.accessToken)
    const response = await fetch(url, { ...init, headers })
    if (response.status === 401) setSession(undefined)
    return response
  }), [session])
  async function login(n: number) {
    try {
      const r = await fetch('/dev/session/' + n, { method: 'POST' })
      if (!r.ok) throw new Error()
      setSession(await r.json())
      report(false)
    } catch { report(true) }
  }
  const employer = session?.role === 'EMPLOYER'
  const base = employer ? '/employer/posts/:id/applications' : '/student/applications'
  return <div className="min-h-full bg-[#f7f9fc] text-[#20304a]">
    <header className="border-b border-slate-200 bg-white">
      <nav className="mx-auto flex max-w-5xl flex-wrap items-center gap-4 px-4 py-4 text-sm">
        <Link to="/" className="mr-auto flex items-center gap-2 font-bold text-primary"><GraduationCap />DThU · Thực tập</Link>
        {session && <>
          <Link to="/">{employer ? 'Tin của tôi' : 'Vị trí tuyển dụng'}</Link>
          {!employer && <Link className="font-semibold text-primary" to="/student/applications">Đơn của tôi</Link>}
          <Button variant="outline" size="sm" onClick={() => { setSession(undefined); navigate('/') }}><LogOut />Đổi vai trò</Button>
        </>}
      </nav>
    </header>
    <main className="mx-auto max-w-5xl px-4 py-8">
      {!session ? <section className="mx-auto mt-12 max-w-md rounded-xl border border-slate-200 bg-white p-6 shadow-sm">
        <p className="mb-2 text-xs font-bold uppercase tracking-wide text-primary">M4 · Môi trường phát triển</p>
        <h1 className="text-2xl font-bold">Ứng tuyển thực tập</h1>
        <p className="mb-6 mt-2 text-sm text-slate-600">Chọn tài khoản mẫu để nộp đơn, xét tuyển và xác nhận nơi thực tập.</p>
        <div className="grid gap-3">
          <Button onClick={() => login(1)}><GraduationCap />Sinh viên · Nguyễn Minh An</Button>
          <Button variant="outline" onClick={() => login(2)}>Sinh viên · Trần Gia Bình</Button>
          <Button variant="outline" onClick={() => login(3)}><Building2 />Doanh nghiệp · Sen Studio</Button>
          {error && <p role="alert">Chưa kết nối được API hoặc tài khoản bị khóa.</p>}
        </div>
      </section> : <Routes>
        <Route path="/" element={<section>
          <h1 className="mb-5 text-2xl font-bold">{employer ? 'Tin của tôi' : 'Vị trí tuyển dụng'}</h1>
          <div className="grid gap-4">{posts.map(post => <article key={post.id}
            className="flex flex-wrap items-center justify-between gap-4 rounded-xl border border-slate-200 bg-white p-5 shadow-sm">
            <div className="flex items-center gap-4">
              <BriefcaseBusiness className="size-11 rounded-lg bg-blue-50 p-2.5 text-primary" />
              <div><h2 className="font-semibold">{post.title}</h2><p className="text-sm text-slate-600">Sen Studio</p></div>
            </div>
            {employer ? <Button asChild variant="outline"><Link to={'/employer/posts/' + post.id + '/applications'}>Xem ứng viên<ArrowRight /></Link></Button>
              : <ApplyDialog api={api} postId={post.id} postTitle={post.title} />}
          </article>)}</div>
        </section>} />
        <Route path={base} element={<ApplicationList api={api} role={session.role} />} />
        <Route path={base + '/:applicationId'} element={<ApplicationDetail api={api} role={session.role} />} />
        <Route path="*" element={<Navigate to="/" replace />} />
      </Routes>}
    </main>
  </div>
}
