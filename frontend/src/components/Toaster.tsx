import { CircleAlert, CircleCheck, Info, TriangleAlert, X } from 'lucide-react';
import { cn } from '@/lib/utils';
import { useStore } from '@/data/store';

const icon = {
  info: Info,
  success: CircleCheck,
  warning: TriangleAlert,
  destructive: CircleAlert,
} as const;

const tone = {
  info: 'border-info/30 bg-card text-foreground',
  success: 'border-success/30 bg-card text-foreground',
  warning: 'border-warning/40 bg-card text-foreground',
  destructive: 'border-destructive/40 bg-card text-foreground',
} as const;

const iconTone = {
  info: 'text-info',
  success: 'text-success',
  warning: 'text-warning',
  destructive: 'text-destructive',
} as const;

export function Toaster() {
  const { toast, dismissToast } = useStore();
  if (!toast) return null;
  const Icon = icon[toast.tone];
  return (
    <div
      role="status"
      aria-live="polite"
      className={cn(
        'fixed right-4 bottom-4 z-50 flex w-[min(92vw,26rem)] items-start gap-2.5 rounded-lg border px-3.5 py-3 shadow-lg anim-pop',
        tone[toast.tone],
      )}
    >
      <Icon aria-hidden className={cn('mt-0.5 size-4 flex-none', iconTone[toast.tone])} />
      <p className="m-0 min-w-0 flex-1 text-body leading-snug">{toast.message}</p>
      <button
        type="button"
        onClick={dismissToast}
        aria-label="Đóng thông báo"
        className="grid size-6 flex-none cursor-pointer place-items-center rounded-md text-muted-foreground hover:bg-secondary hover:text-foreground"
      >
        <X className="size-3.5" />
      </button>
    </div>
  );
}
