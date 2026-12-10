import dthuLogo from '@/assets/dthu-logo.jpg';
import { cn } from '@/lib/utils';

export function DthuLogo({ className = 'size-9' }: { className?: string }) {
  return (
    <span
      className={cn(
        'inline-grid flex-none place-items-center overflow-hidden rounded-full bg-white p-0.5 shadow-sm ring-1 ring-border/40',
        className,
      )}
    >
      <img
        src={dthuLogo}
        alt="Logo Trường Đại học Đồng Tháp"
        className="size-full rounded-full object-contain"
      />
    </span>
  );
}
