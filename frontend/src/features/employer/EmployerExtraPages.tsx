import { useEffect, useMemo, useState } from 'react';
import { BarChart3, CalendarCheck2, CheckCircle2, Mail, Phone, Users } from 'lucide-react';
import { AppPage, EmptyBlock, Stat } from '@/components/shared';
import { ApplicationStatusBadge } from '@/components/StatusBadge';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Progress } from '@/components/ui/progress';
import { useStore } from '@/data/store';
import { formatDate } from '@/lib/format';

export function EmployerInterviewsPage() {
  const { state, session, updateApplicationStatus } = useStore();
  const [now, setNow] = useState(Date.now);
  useEffect(() => {
    const timer = window.setInterval(() => setNow(Date.now()), 60000);
    return () => window.clearInterval(timer);
  }, []);
  const company = state.companies.find((c) => c.id === session?.userId);
  const myJobs = useMemo(
    () => state.jobs.filter((j) => j.companyId === company?.id),
    [state.jobs, company?.id],
  );
  const interviewApps = useMemo(
    () =>
      state.applications.filter(
        (a) =>
          myJobs.some((j) => j.id === a.jobPostId) &&
          ['interview', 'offer', 'accepted'].includes(a.status),
      ),
    [state.applications, myJobs],
  );

  return (
    <AppPage
      title="Lịch phỏng vấn & đề nghị"
      description="Theo dõi ứng viên đang hẹn phỏng vấn, đề nghị nhận (72h) và kết quả xác nhận"
    >
      <div className="grid gap-3 sm:grid-cols-3">
        <Stat label="Đang hẹn phỏng vấn" value={interviewApps.filter((a) => a.status === 'interview').length} unit="ứng viên" />
        <Stat label="Đang gửi Offer (72h)" value={interviewApps.filter((a) => a.status === 'offer').length} unit="ứng viên" />
        <Stat label="SV đã xác nhận" value={interviewApps.filter((a) => a.status === 'accepted').length} unit="thực tập sinh" />
      </div>

      <Card>
        <CardHeader>
          <CardTitle className="flex items-center gap-2">
            <CalendarCheck2 className="size-4 text-primary" /> Danh sách phỏng vấn &amp; đề nghị
          </CardTitle>
        </CardHeader>
        <CardContent className="grid gap-2.5">
          {interviewApps.length === 0 && (
            <EmptyBlock>Chưa có ứng viên nào ở vòng phỏng vấn hoặc gửi đề nghị.</EmptyBlock>
          )}
          {interviewApps.map((app) => {
            const student = state.students.find((s) => s.id === app.studentId);
            const job = myJobs.find((j) => j.id === app.jobPostId);
            const hoursLeft = app.offerExpiresAt
              ? Math.max(0, Math.ceil((new Date(app.offerExpiresAt).getTime() - now) / (60 * 60 * 1000)))
              : 72;
            return (
              <div key={app.id} className="flex flex-wrap items-center justify-between gap-3 rounded-lg border px-3.5 py-3">
                <div className="min-w-0 flex-1 space-y-1">
                  <div className="flex flex-wrap items-center gap-2">
                    <strong className="text-body font-semibold">{student?.name ?? 'Ứng viên'}</strong>
                    <ApplicationStatusBadge status={app.status} />
                    {app.status === 'offer' && (
                      <Badge variant={hoursLeft <= 24 ? 'destructive' : 'warning'}>Còn {hoursLeft}h</Badge>
                    )}
                  </div>
                  <div className="text-small text-muted-foreground">
                    {job?.title} · {app.interviewAt ? new Date(app.interviewAt).toLocaleString('vi-VN') + ' · ' + app.interviewLocation : formatDate(app.updatedAt)}
                  </div>
                  {app.note && <div className="text-small text-foreground">Ghi chú lịch: {app.note}</div>}
                  <div className="flex flex-wrap gap-3 text-micro text-muted-foreground">
                    {student?.email && <span className="flex items-center gap-1"><Mail className="size-3" /> {student.email}</span>}
                    {student?.phone && <span className="flex items-center gap-1"><Phone className="size-3" /> {student.phone}</span>}
                  </div>
                </div>
                <div className="flex flex-wrap gap-1.5">
                  {app.status === 'interview' && (
                    <>
                      <Button size="xs" onClick={() => void updateApplicationStatus(app.id, 'offer', 'Đề nghị nhận thực tập (hạn 72h)').catch(() => undefined)}>
                        <CheckCircle2 /> Gửi Offer
                      </Button>
                      <Button size="xs" variant="outline" onClick={() => void updateApplicationStatus(app.id, 'rejected', 'Không đạt vòng phỏng vấn').catch(() => undefined)}>
                        Từ chối
                      </Button>
                    </>
                  )}

                </div>
              </div>
            );
          })}
        </CardContent>
      </Card>
    </AppPage>
  );
}

export function EmployerStatsPage() {
  const { state, session } = useStore();
  const company = state.companies.find((c) => c.id === session?.userId);
  const myJobs = useMemo(() => state.jobs.filter((j) => j.companyId === company?.id), [state.jobs, company?.id]);
  const myApps = useMemo(
    () => state.applications.filter((a) => myJobs.some((j) => j.id === a.jobPostId)),
    [state.applications, myJobs],
  );
  const myInterns = useMemo(
    () => state.internships.filter((i) => i.companyId === company?.id),
    [state.internships, company?.id],
  );

  const acceptedCount = myApps.filter((a) => a.status === 'accepted').length;
  const offerCount = myApps.filter((a) => ['offer', 'accepted'].includes(a.status)).length;
  const acceptRate = offerCount > 0 ? Math.round((acceptedCount / offerCount) * 100) : 0;

  return (
    <AppPage
      title="Thống kê tuyển dụng doanh nghiệp"
      description="Tổng hợp số tin, lượt ứng tuyển, tỷ lệ nhận và tiến độ thực tập sinh"
    >
      <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
        <Stat label="Tin tuyển dụng" value={myJobs.length} unit="tin" description={`${myJobs.filter((j) => j.status === 'open').length} tin đang mở`} />
        <Stat label="Tổng đơn ứng tuyển" value={myApps.length} unit="hồ sơ" />
        <Stat label="Tỷ lệ xác nhận Offer" value={`${acceptRate}%`} unit={`${acceptedCount}/${offerCount} đề nghị`} />
        <Stat label="Thực tập sinh" value={myInterns.length} unit="sinh viên" />
      </div>

      <div className="grid gap-3 lg:grid-cols-2">
        <Card>
          <CardHeader>
            <CardTitle className="flex items-center gap-2"><BarChart3 className="size-4 text-primary" /> Phễu tuyển dụng</CardTitle>
          </CardHeader>
          <CardContent className="grid gap-3">
            {[
              { label: 'Đã nộp', count: myApps.filter((a) => a.status === 'sent').length },
              { label: 'Đang xem xét', count: myApps.filter((a) => a.status === 'review').length },
              { label: 'Phỏng vấn', count: myApps.filter((a) => a.status === 'interview').length },
              { label: 'Đề nghị nhận (Offer)', count: myApps.filter((a) => a.status === 'offer').length },
              { label: 'SV đã xác nhận', count: acceptedCount },
            ].map((row) => (
              <div key={row.label} className="grid gap-1">
                <div className="flex justify-between text-small">
                  <span>{row.label}</span>
                  <strong className="tabular-nums">{row.count}</strong>
                </div>
                <Progress value={myApps.length ? (row.count / myApps.length) * 100 : 0} tone="primary" />
              </div>
            ))}
          </CardContent>
        </Card>

        <Card>
          <CardHeader>
            <CardTitle className="flex items-center gap-2"><Users className="size-4 text-primary" /> Chỉ tiêu theo tin tuyển dụng</CardTitle>
          </CardHeader>
          <CardContent className="grid gap-3">
            {myJobs.length === 0 && <EmptyBlock>Chưa có tin tuyển dụng nào.</EmptyBlock>}
            {myJobs.map((job) => (
              <div key={job.id} className="grid gap-1">
                <div className="flex justify-between text-small">
                  <span className="truncate font-medium">{job.title}</span>
                  <span className="tabular-nums text-muted-foreground">{job.accepted}/{job.quota} SV</span>
                </div>
                <Progress value={job.quota ? (job.accepted / job.quota) * 100 : 0} tone={job.accepted >= job.quota ? 'success' : 'primary'} />
              </div>
            ))}
          </CardContent>
        </Card>
      </div>
    </AppPage>
  );
}
