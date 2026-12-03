import { cn } from '@/lib/utils';

export type Tone = 'neutral' | 'info' | 'success' | 'warning' | 'danger';

const TONES: Record<Tone, string> = {
  neutral: 'bg-muted text-muted-foreground',
  info: 'bg-info-subtle text-info',
  success: 'bg-success-subtle text-success',
  warning: 'bg-warning-subtle text-warning',
  danger: 'bg-destructive-subtle text-destructive',
};

/** Statuses map to semantic tones only (see DESIGN_SYSTEM §2). */
export function StatusBadge({ tone = 'neutral', children, className }: { tone?: Tone; children: React.ReactNode; className?: string }) {
  return <span className={cn('inline-flex items-center rounded-md px-2 py-0.5 text-xs font-medium whitespace-nowrap', TONES[tone], className)}>{children}</span>;
}

/** Tone per document status, shared by every document list. */
export const statusTone: Record<string, Tone> = {
  Draft: 'neutral', Sent: 'info', Open: 'info', Confirmed: 'info', Preparing: 'info', PartiallyReceived: 'warning', PartiallyDelivered: 'warning',
  PartiallyPaid: 'warning', Accepted: 'success', Received: 'success', Delivered: 'success', Validated: 'success', Issued: 'info',
  Paid: 'success', Closed: 'neutral', Invoiced: 'success', Converted: 'success', Refunded: 'neutral', Rejected: 'danger',
  Expired: 'danger', Cancelled: 'danger', Returned: 'neutral', Blocked: 'danger', Active: 'success', InStock: 'success', Reserved: 'info',
};
