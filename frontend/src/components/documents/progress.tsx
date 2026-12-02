import { cn } from '@/lib/utils';

/** Ordered vs processed bar (received, delivered, paid). Over 100 % shows as warning. */
export function Progress({ value, className }: { value: number; className?: string }) {
  const pct = Math.round(value * 100);
  return (
    <div className={cn('flex items-center gap-2', className)}>
      <div className="bg-muted h-2 flex-1 overflow-hidden rounded-full">
        <div className={cn('h-full rounded-full transition-all', pct > 100 ? 'bg-warning' : pct >= 100 ? 'bg-success' : 'bg-brand')} style={{ width: `${Math.min(pct, 100)}%` }} />
      </div>
      <span className="tabular text-muted-foreground w-10 text-end text-xs">{pct}%</span>
    </div>
  );
}
