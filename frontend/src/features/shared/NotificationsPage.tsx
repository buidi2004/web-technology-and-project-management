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
  XCircle,
} from 'lucide-react';
import { AppPage } from '@/components/shared';
import { EmptyState } from '@/components/ui/empty-state';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Card, CardContent } from '@/components/ui/card';
import { useStore } from '@/data/store';
import type { Notification } from '@/data/types';
import { formatDateTime } from '@/lib/format';
import { cn } from '@/lib/utils';

const toneMeta = {
  info: { icon: Info, variant: 'info' as const, label: 'Thông tin' },
  success: { icon: CheckCircle2, variant: 'success' as const, label: 'Hoàn tất' },
  warning: { icon: AlertTriangle, variant: 'warning' as const, label: 'Cần chú ý' },
  destructive: { icon: XCircle, variant: 'destructive' as const, label: 'Quan trọng' },
};

function roleTarget(notification: Notification): string | null {
  if (notification.title.toLowerCase().includes('chứng nhận')) return '/app/chung-nhan-cua-toi';
  if (notification.title.toLowerCase().includes('nhật ký')) return '/app/nhat-ky';
  if (notification.title.toLowerCase().includes('điểm')) return '/app/ket-qua';
  if (notification.title.toLowerCase().includes('doanh nghiệp')) return '/app/doanh-nghiep';
  return null;
}

export function NotificationsPage() {
  const { state, session, markNotificationsRead, markNotificationRead } = useStore();
  const [filter, setFilter] = useState<'all' | 'unread'>('all');

  const mine = useMemo(
    () =>
      state.notifications
        .filter((n) => n.userId === session?.userId)
        .sort((a, b) => b.time.localeCompare(a.time)),
    [state.notifications, session?.userId],
  );
  const unread = mine.filter((n) => !n.read);
  const rows = filter === 'unread' ? unread : mine;

  return (
    <AppPage
      title="Thông báo"
      description={
        unread.length > 0
          ? `${unread.length} thông báo chưa đọc · ${mine.length} thông báo`
          : `Bạn đã đọc hết ${mine.length} thông báo`
      }
      actions={
        <Button variant="outline" size="toolbar" onClick={markNotificationsRead} disabled={unread.length === 0}>
          <CheckCheck /> Đánh dấu tất cả đã đọc
        </Button>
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
            const target = roleTarget(notification);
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
        Thông báo được gửi tự động theo ma trận sự kiện của hệ thống (mở đợt, đơn ứng tuyển, phân công, điểm, chứng nhận).
      </p>
    </AppPage>
  );
}
