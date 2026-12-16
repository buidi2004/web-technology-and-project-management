import { useMemo, useState } from 'react';
import { CalendarClock, CheckCircle2, FileText, MapPin, Plus } from 'lucide-react';
import { AppPage, EmptyBlock, Field, Stat } from '@/components/shared';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { NativeSelect } from '@/components/ui/native-select';
import { Textarea } from '@/components/ui/textarea';
import { useStore } from '@/data/store';
import type { Appointment } from '@/data/types';
import { formatDateTime } from '@/lib/format';

export function LecturerAppointmentsPage() {
  const { state, session, createAppointment, updateAppointment } = useStore();
  const [openCreate, setOpenCreate] = useState(false);
  const [editingMinutes, setEditingMinutes] = useState<Appointment | null>(null);
  const [minutesText, setMinutesText] = useState('');
  const [createError, setCreateError] = useState<string | null>(null);
  const [minutesError, setMinutesError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);

  const myInternships = useMemo(
    () =>
      state.internships.filter(
        (i) => i.lecturerId === session?.userId && !['draft', 'rejected', 'cancelled'].includes(i.status),
      ),
    [state.internships, session?.userId],
  );
  const myAppointments = useMemo(
    () =>
      state.appointments
        .filter((a) => a.lecturerId === session?.userId)
        .sort((a, b) => b.scheduledAt.localeCompare(a.scheduledAt)),
    [state.appointments, session?.userId],
  );

  const [form, setForm] = useState({
    internshipId: '',
    scheduledAt: '',
    locationOrLink: 'Phòng B2.04 hoặc Google Meet',
    agenda: '',
  });

  async function submitCreate() {
    const intern = myInternships.find((i) => i.id === form.internshipId) ?? myInternships[0];
    if (!intern || !session) {
      setCreateError('Không có sinh viên hợp lệ để tạo lịch hẹn.');
      return;
    }
    if (!form.scheduledAt) {
      setCreateError('Vui lòng chọn thời gian buổi gặp.');
      return;
    }
    if (!form.locationOrLink.trim()) {
      setCreateError('Vui lòng nhập địa điểm hoặc đường dẫn cuộc họp.');
      return;
    }
    if (!form.agenda.trim()) {
      setCreateError('Vui lòng nhập nội dung trao đổi.');
      return;
    }
    setCreateError(null);
    setSubmitting(true);
    try {
      await createAppointment({
        internshipId: intern.id,
        lecturerId: session.userId,
        studentId: intern.studentId,
        scheduledAt: form.scheduledAt,
        locationOrLink: form.locationOrLink.trim(),
        agenda: form.agenda.trim(),
      });
      setOpenCreate(false);
      setForm({ internshipId: '', scheduledAt: '', locationOrLink: 'Phòng B2.04 hoặc Google Meet', agenda: '' });
    } catch (err) {
      setCreateError(err instanceof Error ? err.message : 'Không tạo được lịch hẹn.');
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <AppPage
      title="Lịch hẹn & biên bản gặp"
      description="Lên lịch trao đổi tiến độ và lưu biên bản hướng dẫn sinh viên"
      actions={
        <Button size="toolbar" disabled={myInternships.length === 0} onClick={() => setOpenCreate(true)}>
          <Plus /> Tạo lịch hẹn
        </Button>
      }
    >
      <div className="grid gap-3 sm:grid-cols-3">
        <Stat label="Tổng lịch hẹn" value={myAppointments.length} unit="buổi" />
        <Stat label="Sắp diễn ra" value={myAppointments.filter((a) => a.status === 'scheduled').length} unit="buổi" />
        <Stat label="Đã hoàn thành" value={myAppointments.filter((a) => a.status === 'completed').length} unit="biên bản" />
      </div>

      <Card>
        <CardHeader>
          <CardTitle className="flex items-center gap-2">
            <CalendarClock className="size-4 text-primary" /> Danh sách lịch hẹn
          </CardTitle>
        </CardHeader>
        <CardContent className="grid gap-2.5">
          {myAppointments.length === 0 && (
            <EmptyBlock>Chưa có lịch hẹn nào. Bấm “Tạo lịch hẹn” để lên lịch gặp sinh viên.</EmptyBlock>
          )}
          {myAppointments.map((apt) => {
            const student = state.students.find((s) => s.id === apt.studentId);
            return (
              <div key={apt.id} className="grid gap-2 rounded-lg border px-3.5 py-3">
                <div className="flex flex-wrap items-center justify-between gap-2">
                  <div className="min-w-0">
                    <div className="text-body font-semibold text-foreground">
                      {student?.name ?? 'Sinh viên'} · {student?.code}
                    </div>
                    <div className="flex flex-wrap items-center gap-3 text-small text-muted-foreground">
                      <span>{formatDateTime(apt.scheduledAt)}</span>
                      <span className="flex items-center gap-1"><MapPin className="size-3.5" /> {apt.locationOrLink}</span>
                    </div>
                  </div>
                  <Badge variant={apt.status === 'completed' ? 'success' : apt.status === 'cancelled' ? 'secondary' : 'info'} dot>
                    {apt.status === 'completed' ? 'Đã gặp' : apt.status === 'cancelled' ? 'Đã hủy' : 'Đã lên lịch'}
                  </Badge>
                </div>
                <p className="m-0 text-small text-foreground"><strong>Nội dung: </strong>{apt.agenda}</p>
                {apt.minutes && (
                  <div className="rounded-md bg-secondary/50 px-3 py-2 text-small text-muted-foreground">
                    <strong className="text-foreground">Biên bản: </strong>{apt.minutes}
                  </div>
                )}
                <div className="flex flex-wrap justify-end gap-2">
                  <Button
                    size="xs"
                    variant="outline"
                    onClick={() => {
                      setEditingMinutes(apt);
                      setMinutesText(apt.minutes ?? '');
                      setMinutesError(null);
                    }}
                  >
                    <FileText /> {apt.minutes ? 'Sửa biên bản' : 'Ghi biên bản'}
                  </Button>
                  {apt.status === 'scheduled' && (
                    <Button
                      size="xs"
                      onClick={() => void updateAppointment(apt.id, { status: 'completed' }).catch(() => undefined)}
                    >
                      <CheckCircle2 /> Hoàn thành
                    </Button>
                  )}
                </div>
              </div>
            );
          })}
        </CardContent>
      </Card>

      <Dialog open={openCreate} onOpenChange={setOpenCreate}>
        <DialogContent className="sm:max-w-lg">
          <DialogHeader>
            <DialogTitle>Tạo lịch hẹn hướng dẫn</DialogTitle>
            <DialogDescription>Chọn sinh viên phụ trách, thời gian và địa điểm hoặc link họp.</DialogDescription>
          </DialogHeader>
          <div className="grid gap-3">
            <Field label="Sinh viên" htmlFor="apt-intern" required>
              <NativeSelect
                id="apt-intern"
                value={form.internshipId || (myInternships[0]?.id ?? '')}
                onChange={(e) => setForm((f) => ({ ...f, internshipId: e.target.value }))}
              >
                {myInternships.map((i) => {
                  const st = state.students.find((s) => s.id === i.studentId);
                  return (
                    <option key={i.id} value={i.id}>{st?.name} · {i.position}</option>
                  );
                })}
              </NativeSelect>
            </Field>
            <Field label="Thời gian" htmlFor="apt-time" required>
              <Input
                id="apt-time"
                type="datetime-local"
                value={form.scheduledAt}
                onChange={(e) => setForm((f) => ({ ...f, scheduledAt: e.target.value }))}
              />
            </Field>
            <Field label="Địa điểm / Link họp" htmlFor="apt-loc" required>
              <Input
                id="apt-loc"
                value={form.locationOrLink}
                onChange={(e) => setForm((f) => ({ ...f, locationOrLink: e.target.value }))}
              />
            </Field>
            <Field label="Nội dung trao đổi" htmlFor="apt-agenda" required>
              <Textarea
                id="apt-agenda"
                value={form.agenda}
                onChange={(e) => setForm((f) => ({ ...f, agenda: e.target.value }))}
                placeholder="VD: Góp ý đề cương, kiểm tra tiến độ tuần 3..."
              />
            </Field>
            {createError && (
              <p role="alert" className="m-0 rounded-md border border-destructive/40 bg-destructive/10 px-3 py-2 text-small text-destructive">
                {createError}
              </p>
            )}
          </div>
          <DialogFooter>
            <Button variant="outline" onClick={() => setOpenCreate(false)}>Hủy</Button>
            <Button disabled={submitting} onClick={() => void submitCreate()}><Plus /> Tạo lịch hẹn</Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>

      <Dialog open={!!editingMinutes} onOpenChange={(o) => !o && setEditingMinutes(null)}>
        <DialogContent className="sm:max-w-lg">
          <DialogHeader>
            <DialogTitle>Biên bản buổi gặp</DialogTitle>
            <DialogDescription>Ghi nhận kết quả trao đổi và các yêu cầu chỉnh sửa cho sinh viên.</DialogDescription>
          </DialogHeader>
          <Field label="Nội dung biên bản" htmlFor="apt-min" required>
            <Textarea
              id="apt-min"
              className="min-h-28"
              value={minutesText}
              onChange={(e) => setMinutesText(e.target.value)}
              placeholder="Sinh viên đã hoàn thành các phần..., cần bổ sung..."
            />
          </Field>
          {minutesError && (
            <p role="alert" className="m-0 rounded-md border border-destructive/40 bg-destructive/10 px-3 py-2 text-small text-destructive">
              {minutesError}
            </p>
          )}
          <DialogFooter>
            <Button variant="outline" onClick={() => setEditingMinutes(null)}>Đóng</Button>
            <Button
              disabled={submitting}
              onClick={async () => {
                if (!editingMinutes) return;
                if (!minutesText.trim()) {
                  setMinutesError('Vui lòng nhập nội dung biên bản buổi gặp.');
                  return;
                }
                setMinutesError(null);
                setSubmitting(true);
                try {
                  await updateAppointment(editingMinutes.id, {
                    minutes: minutesText.trim(),
                    status: 'completed',
                  });
                  setEditingMinutes(null);
                } catch (err) {
                  setMinutesError(err instanceof Error ? err.message : 'Không lưu được biên bản.');
                } finally {
                  setSubmitting(false);
                }
              }}
            >
              Lưu biên bản
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </AppPage>
  );
}
