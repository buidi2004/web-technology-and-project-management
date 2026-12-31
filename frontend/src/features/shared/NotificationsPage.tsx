import { useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import {
  AlertTriangle,
  Bell,
  BellRing,
  CheckCheck,
  CheckCircle2,
  Info,
  Megaphone,
  Send,
  XCircle,
} from 'lucide-react';
import { AppPage, Field } from '@/components/shared';
import { EmptyState } from '@/components/ui/empty-state';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Card, CardContent } from '@/components/ui/card';
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { NativeSelect } from '@/components/ui/native-select';
import { Textarea } from '@/components/ui/textarea';
import { useStore } from '@/data/store';
import type { Notification, Role } from '@/data/types';
import { api } from '@/lib/api';
import { formatDateTime } from '@/lib/format';
import { cn } from '@/lib/utils';

const toneMeta = {
  info: { icon: Info, variant: 'info' as const, label: 'Thông tin' },
  success: { icon: CheckCircle2, variant: 'success' as const, label: 'Hoàn tất' },
  warning: { icon: AlertTriangle, variant: 'warning' as const, label: 'Cần chú ý' },
  destructive: { icon: XCircle, variant: 'destructive' as const, label: 'Quan trọng' },
};

function roleTarget(notification: Notification, role?: Role): string | null {
  const type = (notification.type ?? '').toLowerCase();
  if (type === 'evaluationpublished' || type === 'scorepublished') return role === 'admin' ? '/app/diem' : '/app/ket-qua';
  if (type === 'evaluationsubmitted') return '/app/diem';
  if (type === 'certificateissued') return role === 'admin' ? '/app/chung-nhan' : '/app/chung-nhan-cua-toi';
  if (type === 'logsubmitted' || type === 'logreminder') return role === 'lecturer' ? '/app/duyet-nhat-ky' : '/app/nhat-ky';
  if (type === 'offersent' || type === 'applicationupdated') return role === 'employer' ? '/app/ung-vien' : '/app/don-ung-tuyen';
  if (type === 'periodopened') return role === 'admin' ? '/app/dot-thuc-tap' : '/app/dang-ky';
  if (type === 'assigned') return role === 'lecturer' ? '/app/sinh-vien' : '/app/dang-ky';
  if (type.includes('changerequest')) return role === 'admin' ? '/app/yeu-cau' : '/app/ket-qua';

  const title = notification.title.toLowerCase();
  if (title.includes('chứng nhận')) return role === 'admin' ? '/app/chung-nhan' : '/app/chung-nhan-cua-toi';
  if (title.includes('nhật ký')) return role === 'lecturer' ? '/app/duyet-nhat-ky' : '/app/nhat-ky';
  if (title.includes('điểm')) return role === 'admin' ? '/app/diem' : '/app/ket-qua';
  if (title.includes('doanh nghiệp')) return '/app/doanh-nghiep';
  return null;
}

export function NotificationsPage() {
  const { state, session, markNotificationsRead, markNotificationRead, notify } = useStore();
  const [filter, setFilter] = useState<'all' | 'unread'>('all');
  const [openBroadcast, setOpenBroadcast] = useState(false);
  const [broadcastTitle, setBroadcastTitle] = useState('');
  const [broadcastBody, setBroadcastBody] = useState('');
  const [broadcastPeriodId, setBroadcastPeriodId] = useState('');
  const [sending, setSending] = useState(false);

  const mine = useMemo(
    () =>
      state.notifications
        .filter((n) => n.userId === session?.userId)
        .sort((a, b) => b.time.localeCompare(a.time)),
    [state.notifications, session?.userId],
  );
  const unread = mine.filter((n) => !n.read);
  const rows = filter === 'unread' ? unread : mine;
  const canBroadcast = session?.role === 'lecturer' || session?.role === 'admin';

  async function handleBroadcast() {
    if (!broadcastTitle.trim() || !broadcastBody.trim()) return;
    setSending(true);
    try {
      const res = await api.broadcastNotifications({
        title: broadcastTitle.trim(),
        message: broadcastBody.trim(),
        periodId: session?.role === 'admin' && broadcastPeriodId ? broadcastPeriodId : null,
      });
      notify(`Đã gửi thông báo đến ${res.sent} sinh viên.`);
      setBroadcastTitle('');
      setBroadcastBody('');
      setBroadcastPeriodId('');
      setOpenBroadcast(false);
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Không gửi được thông báo nhóm.', 'destructive');
    } finally {
      setSending(false);
    }
  }

  return (
    <AppPage
      title="Thông báo"
      description={
        unread.length > 0
          ? `${unread.length} thông báo chưa đọc · ${mine.length} thông báo`
          : `Bạn đã đọc hết ${mine.length} thông báo`
      }
      actions={
        <div className="flex flex-wrap items-center gap-2">
          {canBroadcast && (
            <Button size="toolbar" onClick={() => setOpenBroadcast(true)}>
              <Megaphone /> Gửi thông báo nhóm
            </Button>
          )}
          <Button variant="outline" size="toolbar" onClick={markNotificationsRead} disabled={unread.length === 0}>
            <CheckCheck /> Đánh dấu tất cả đã đọc
          </Button>
        </div>
      }
    >
      <div className="flex flex-wrap items-center gap-2">
        <Button size="sm" variant={filter === 'all' ? 'default' : 'outline'} onClick={() => setFilter('all')}>
          <Bell /> Tất cả ({mine.length})
        </Button>
        <Button size="sm" variant={filter === 'unread' ? 'default' : 'outline'} onClick={() => setFilter('unread')}>
          <BellRing /> Chưa đọc ({unread.length})
        </Button>
      </div>

      {rows.length === 0 ? (
        <Card>
          <EmptyState
            icon={<Bell />}
            title={filter === 'unread' ? 'Không còn thông báo chưa đọc' : 'Chưa có thông báo'}
            description="Thông báo về đơn ứng tuyển, nhật ký, điểm và chứng nhận sẽ xuất hiện tại đây."
          />
        </Card>
      ) : (
        <div className="grid gap-2">
          {rows.map((notification) => {
            const meta = toneMeta[notification.tone ?? 'info'];
            const Icon = meta.icon;
            const target = roleTarget(notification, session?.role);
            return (
              <Card
                key={notification.id}
                className={cn('transition-colors', !notification.read && 'border-primary/30 bg-primary/[0.03]')}
              >
                <CardContent className="flex items-start gap-3 py-3.5">
                  <span
                    className={cn(
                      'mt-0.5 grid size-9 flex-none place-items-center rounded-lg',
                      notification.tone === 'warning' && 'bg-warning/10 text-warning',
                      notification.tone === 'destructive' && 'bg-destructive/10 text-destructive',
                      notification.tone === 'success' && 'bg-success/10 text-success',
                      (!notification.tone || notification.tone === 'info') && 'bg-info/10 text-info',
                    )}
                  >
                    <Icon className="size-4.5" />
                  </span>
                  <div className="min-w-0 flex-1">
                    <div className="flex flex-wrap items-center gap-2">
                      <strong className="text-body font-semibold text-foreground">{notification.title}</strong>
                      {!notification.read && <Badge variant="default" dot>Mới</Badge>}
                      <Badge variant={meta.variant} className="hidden sm:inline-flex">{meta.label}</Badge>
                    </div>
                    <p className="m-0 mt-1 text-body text-muted-foreground">{notification.body}</p>
                    <div className="mt-1.5 flex flex-wrap items-center gap-x-3 gap-y-1 text-micro text-muted-foreground">
                      <span>{formatDateTime(notification.time)}</span>
                      {notification.referenceId && (
                        <span className="font-mono">#{notification.referenceId.slice(0, 8)}</span>
                      )}
                      {target && (
                        <Link to={target} className="font-medium text-primary no-underline hover:underline" onClick={() => markNotificationRead(notification.id)}>
                          Xem chi tiết
                        </Link>
                      )}
                    </div>
                  </div>
                  {!notification.read && (
                    <Button size="xs" variant="ghost" onClick={() => markNotificationRead(notification.id)}>
                      Đã đọc
                    </Button>
                  )}
                </CardContent>
              </Card>
            );
          })}
        </div>
      )}

      <p className="m-0 flex items-center gap-1.5 text-micro text-muted-foreground">
        <Megaphone className="size-3.5" />
        Thông báo được gửi tự động theo ma trận sự kiện của hệ thống (mở đợt, đơn ứng tuyển, phân công, nhật ký, điểm, chứng nhận).
      </p>

      <Dialog open={openBroadcast} onOpenChange={setOpenBroadcast}>
        <DialogContent className="sm:max-w-lg">
          <DialogHeader>
            <DialogTitle>Gửi thông báo nhóm</DialogTitle>
            <DialogDescription>
              {session?.role === 'admin'
                ? 'Gửi thông báo tới toàn bộ sinh viên đang thực tập (hoặc lọc theo 1 đợt cụ thể).'
                : 'Gửi thông báo tới toàn bộ sinh viên đang thuộc quyền hướng dẫn của bạn.'}
            </DialogDescription>
          </DialogHeader>
          <div className="grid gap-3">
            {session?.role === 'admin' && (
              <Field label="Phạm vi đợt thực tập" htmlFor="broadcast-period">
                <NativeSelect id="broadcast-period" value={broadcastPeriodId} onChange={(e) => setBroadcastPeriodId(e.target.value)}>
                  <option value="">Tất cả sinh viên đang thực tập</option>
                  {state.periods.map((p) => (
                    <option key={p.id} value={p.id}>{p.name}</option>
                  ))}
                </NativeSelect>
              </Field>
            )}
            <Field label="Tiêu đề" htmlFor="broadcast-title" required>
              <Input
                id="broadcast-title"
                value={broadcastTitle}
                onChange={(e) => setBroadcastTitle(e.target.value)}
                placeholder="Nhập tiêu đề thông báo..."
              />
            </Field>
            <Field label="Nội dung" htmlFor="broadcast-body" required>
              <Textarea
                id="broadcast-body"
                className="min-h-24 w-full rounded-md border border-input bg-background px-3 py-2 text-control outline-none focus-visible:border-primary focus-visible:shadow-focus-field"
                value={broadcastBody}
                onChange={(e) => setBroadcastBody(e.target.value)}
                placeholder="Nhập nội dung thông báo gửi sinh viên..."
              />
            </Field>
          </div>
          <DialogFooter>
            <Button variant="outline" onClick={() => setOpenBroadcast(false)}>Hủy</Button>
            <Button disabled={sending || !broadcastTitle.trim() || !broadcastBody.trim()} onClick={() => void handleBroadcast()}>
              <Send /> Gửi thông báo
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </AppPage>
  );
}
