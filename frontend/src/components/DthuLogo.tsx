import dthuLogo from '@/assets/dthu-logo.png';
import { cn } from '@/lib/utils';

export function DthuLogo({ className = 'size-9' }: { className?: string }) {
  return (
    <img
      src={dthuLogo}
      alt="Logo Trường Đại học Đồng Tháp"
      className={cn('inline-block flex-none rounded-full object-contain drop-shadow-sm', className)}
    />
  );
}
