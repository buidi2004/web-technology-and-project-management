import type { ReactNode } from 'react';
import { cn } from '@/lib/utils';
import { PageHead } from '@/components/blocks/shell';
import { StatCard } from '@/components/blocks/dashboard';
import { bdTokens } from '@/components/blocks/dashboard/tokens';
import { Badge } from '@/components/ui/badge';
import { Progress } from '@/components/ui/progress';
import { Button } from '@/components/ui/button';
import { Download } from 'lucide-react';

export function AppPage({
  title,
  description,
  actions,
  leading,
  children,
  wide = false,
  head = true,
}: {
  title?: ReactNode;
  description?: ReactNode;
  actions?: ReactNode;
  leading?: ReactNode;
  children: ReactNode;
  wide?: boolean;
  head?: boolean;
}) {
  return (
    <div className="h-full overflow-y-auto p-3 sm:p-4">
      <div
        className={cn(
          'mx-auto flex w-full flex-col gap-3',
          wide ? 'max-w-[1440px]' : 'max-w-6xl',
        )}
      >
        {head && (
          <PageHead title={title} description={description} actions={actions} leading={leading} />
        )}
        {children}
      </div>
    </div>
  );
}

export function Stat({
  label,
  value,
  unit,
  description,
  highlight,
  onClick,
}: {
  label: string;
  value: ReactNode;
  unit?: string;
  description?: ReactNode;
  highlight?: boolean;
  onClick?: () => void;
}) {
  return (
    <StatCard
      className={cn(bdTokens, 'cursor-default')}
      label={label}
      value={value}
      unit={unit}
      description={description}
      highlight={highlight}
      onClick={onClick}
    />
  );
}

export function InfoRow({
  label,
  value,
  icon,
  className,
}: {
  label: ReactNode;
  value: ReactNode;
  icon?: ReactNode;
  className?: string;
}) {
  return (
    <div className={cn('flex items-start gap-2.5 rounded-lg border bg-card px-3 py-2.5', className)}>
      {icon && (
        <span aria-hidden className="mt-0.5 flex-none text-muted-foreground [&_svg]:size-4">
          {icon}
        </span>
      )}
      <div className="min-w-0">
        <div className="text-micro font-semibold tracking-wide text-muted-foreground uppercase">
          {label}
        </div>
        <div className="mt-0.5 text-body font-medium break-words text-foreground">{value}</div>
      </div>
    </div>
  );
}

export function Field({
  label,
  htmlFor,
  hint,
  error,
  required,
  children,
  className,
}: {
  label: ReactNode;
  htmlFor?: string;
  hint?: ReactNode;
  error?: ReactNode;
  required?: boolean;
  children: ReactNode;
  className?: string;
}) {
  return (
    <div className={cn('grid gap-1.5', className)}>
      <label htmlFor={htmlFor} className="text-body font-semibold text-foreground">
        {label}
        {required && <span className="ml-0.5 text-destructive">*</span>}
      </label>
      {children}
      {hint && !error && <p className="m-0 text-small text-muted-foreground">{hint}</p>}
      {error && (
        <p role="alert" className="m-0 text-small text-destructive">
          {error}
        </p>
      )}
    </div>
  );
}

export function ProgressLine({
  value,
  label,
  tone = 'primary',
}: {
  value: number;
  label?: ReactNode;
  tone?: 'primary' | 'success' | 'destructive' | 'warning' | 'muted';
}) {
  return (
    <div className="grid gap-1">
      {label && <div className="flex items-center justify-between gap-2 text-small text-muted-foreground">{label}</div>}
      <Progress value={Math.min(100, Math.max(0, value))} tone={tone} aria-label="Tiến độ" />
    </div>
  );
}

export function ScoreCell({ score }: { score?: number }) {
  if (score === undefined) return <span className="text-muted-foreground">—</span>;
  return (
    <span
      className={cn(
        'inline-flex min-w-10 justify-center rounded-md px-1.5 py-0.5 text-body font-bold tabular-nums',
        score >= 8 ? 'bg-success/10 text-success' : score >= 5 ? 'bg-accent text-primary' : 'bg-destructive/10 text-destructive',
      )}
    >
      {score.toFixed(1)}
    </span>
  );
}

export function TypeBadge({ type }: { type: 'TTCS' | 'TTTN' }) {
  return <Badge variant={type === 'TTTN' ? 'violet' : 'info'}>{type}</Badge>;
}

export function SectionTitle({
  title,
  description,
  actions,
}: {
  title: ReactNode;
  description?: ReactNode;
  actions?: ReactNode;
}) {
  return (
    <div className="flex flex-wrap items-end justify-between gap-2">
      <div>
        <h3 className="m-0 text-emph font-semibold text-foreground">{title}</h3>
        {description && <p className="m-0 mt-0.5 text-small text-muted-foreground">{description}</p>}
      </div>
      {actions}
    </div>
  );
}

export function CsvButton({
  rows,
  filename,
  label = 'Xuất CSV',
}: {
  rows: (string | number)[][];
  filename: string;
  label?: string;
}) {
  function download() {
    const csv = rows
      .map((row) =>
        row
          .map((cell) => {
            const text = String(cell ?? '');
            return /[",;\n]/.test(text) ? `"${text.replaceAll('"', '""')}"` : text;
          })
          .join(','),
      )
      .join('\n');
    const blob = new Blob([`\ufeff${csv}`], { type: 'text/csv;charset=utf-8;' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = filename;
    a.click();
    URL.revokeObjectURL(url);
  }

  return (
    <Button variant="outline" size="toolbar" onClick={download}>
      <Download />
      {label}
    </Button>
  );
}

export function EmptyBlock({ children }: { children: ReactNode }) {
  return (
    <div className="rounded-lg border border-dashed bg-card px-4 py-8 text-center text-body text-muted-foreground">
      {children}
    </div>
  );
}
