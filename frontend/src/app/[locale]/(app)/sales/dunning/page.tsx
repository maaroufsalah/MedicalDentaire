'use client';

import { useQuery } from '@tanstack/react-query';
import type { ColumnDef } from '@tanstack/react-table';
import { MailWarning, Send } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useState } from 'react';
import { DataTable } from '@/components/data/data-table';
import { StatusBadge } from '@/components/data/status-badge';
import { PageHeader } from '@/components/layout/page-header';
import { PermissionGate } from '@/components/layout/permission-gate';
import { DunningDialog } from '@/components/mail/dunning-dialog';
import { useMailStatus } from '@/components/mail/send-email';
import { Button } from '@/components/ui/button';
import { Checkbox } from '@/components/ui/checkbox';
import { Input } from '@/components/ui/input';
import { Switch } from '@/components/ui/switch';
import { useListParams } from '@/hooks/use-list-params';
import { Link } from '@/i18n/navigation';
import { api, type Paged } from '@/lib/api-client';
import { useFormat } from '@/lib/format';
import { useCan } from '@/lib/session';

type Row = {
  invoiceId: string; number: string; customerId: string; customerName: string; customerCode: string; hasEmail: boolean; documentDate: string; dueDate: string;
  daysOverdue: number; totalTtc: number; balance: number; lastLevel: number | null; lastAt: string | null; suggestedLevel: number | null; nextDate: string | null;
};

/** Ventes → Relances: overdue invoices (69-21 due dates) with their reminder state; select and send reminders (nothing is automatic). */
export default function DunningPage() {
  const t = useTranslations('mail.dunning');
  const tm = useTranslations('mail');
  const fmt = useFormat();
  const can = useCan();
  const mail = useMailStatus();
  const [params, setParams] = useListParams();
  const [selected, setSelected] = useState<Record<string, Row>>({});
  const [sending, setSending] = useState(false);
  const { data, isLoading, isError, refetch } = useQuery({ queryKey: ['/sales/dunning', params], queryFn: () => api.get<Paged<Row>>('/sales/dunning', params) });
  const rows = data?.items ?? [];
  const chosen = Object.values(selected);
  const toggle = (row: Row, on: boolean) => setSelected((s) => {
    const next = { ...s };
    if (on) next[row.invoiceId] = row;
    else delete next[row.invoiceId];
    return next;
  });
  const allOnPage = rows.length > 0 && rows.every((r) => selected[r.invoiceId]);

  const columns: ColumnDef<Row, unknown>[] = [
    {
      id: 'select',
      header: () => <Checkbox checked={allOnPage} onCheckedChange={(v) => rows.forEach((r) => toggle(r, !!v))} aria-label={t('selectAll')} />,
      cell: ({ row }) => <Checkbox checked={!!selected[row.original.invoiceId]} onCheckedChange={(v) => toggle(row.original, !!v)} aria-label={row.original.number} />,
    },
    { accessorKey: 'customerName', header: t('columns.customer'), meta: { sortKey: 'customer' }, cell: ({ row }) => (
      <div>
        <Link href={`/partners/customers/${row.original.customerId}`} className="hover:underline">{row.original.customerName}</Link>
        <div className="text-muted-foreground flex items-center gap-1 text-xs">
          <span className="font-mono" dir="ltr">{row.original.customerCode}</span>
          {!row.original.hasEmail && <span className="text-warning inline-flex items-center gap-1"><MailWarning className="size-3" />{t('noEmail')}</span>}
        </div>
      </div>
    ) },
    { accessorKey: 'number', header: t('columns.invoice'), meta: { sortKey: 'number' }, cell: ({ row }) => (
      <Link href={`/sales/invoices/${row.original.invoiceId}`} className="text-primary font-mono text-sm underline-offset-4 hover:underline" dir="ltr">{row.original.number}</Link>
    ) },
    { accessorKey: 'dueDate', header: t('columns.dueDate'), meta: { sortKey: 'dueDate' }, cell: ({ row }) => fmt.date(row.original.dueDate) },
    { accessorKey: 'daysOverdue', header: t('columns.daysOverdue'), meta: { sortKey: 'daysOverdue', align: 'end' }, cell: ({ row }) => <span className="tabular text-warning font-medium">{row.original.daysOverdue}</span> },
    { accessorKey: 'balance', header: t('columns.balance'), meta: { sortKey: 'balance', align: 'end' }, cell: ({ row }) => <span className="tabular font-semibold">{fmt.amount(row.original.balance)}</span> },
    { id: 'last', header: t('columns.lastReminder'), meta: { sortKey: 'lastAt' }, cell: ({ row }) => row.original.lastLevel
      ? <span>{t('levelOption', { level: String(row.original.lastLevel) })} · <span className="text-muted-foreground">{fmt.date(row.original.lastAt)}</span></span>
      : <span className="text-muted-foreground">{t('never')}</span> },
    { id: 'suggested', header: t('columns.suggested'), meta: { sortKey: 'suggestedLevel' }, cell: ({ row }) => row.original.suggestedLevel
      ? <StatusBadge tone={row.original.suggestedLevel >= 3 ? 'danger' : 'warning'}>{t('levelOption', { level: String(row.original.suggestedLevel) })}</StatusBadge>
      : <span className="text-muted-foreground text-xs">{row.original.nextDate ? t('nextOn', { date: fmt.date(row.original.nextDate) }) : t('maxReached')}</span> },
  ];

  const total = chosen.reduce((s, r) => s + r.balance, 0);
  return (
    <PermissionGate permission="Sales.Dunning">
      <PageHeader title={t('title')} description={t('hint')} actions={
        can('Mail.Send') && (
          <span title={!mail.enabled && mail.loaded ? tm('disabledHint') : undefined} className="inline-flex">
            <Button size="sm" disabled={chosen.length === 0 || !mail.enabled} onClick={() => setSending(true)}>
              <Send className="size-4 rtl:-scale-x-100" />{t('send')}
            </Button>
          </span>
        )
      } />
      {mail.loaded && !mail.enabled && <p className="bg-warning-subtle text-warning mb-3 rounded-md px-3 py-2 text-sm" role="note">{tm('disabledHint')}</p>}
      {chosen.length > 0 && (
        <p className="mb-2 text-sm" role="status">
          {t('selected', { count: String(chosen.length), amount: fmt.money(total) })}
          <Button variant="link" size="sm" className="h-auto px-2" onClick={() => setSelected({})}>{t('clearSelection')}</Button>
        </p>
      )}
      <DataTable columns={columns} data={data} loading={isLoading} params={params} onParams={setParams} empty={t('empty')} error={isError} onRetry={() => void refetch()}
        toolbar={
          <div className="flex flex-wrap items-center gap-3">
            <Input type="number" min={0} dir="ltr" className="h-9 w-40" placeholder={t('minDays')} aria-label={t('minDays')}
              value={(params.minDays as string | undefined) ?? ''} onChange={(e) => setParams({ minDays: e.target.value })} />
            <label className="flex items-center gap-2 text-sm">
              <Switch checked={params.onlySuggested === 'true'} onCheckedChange={(v) => setParams({ onlySuggested: v ? 'true' : undefined })} />{t('onlySuggested')}
            </label>
          </div>
        } />
      {sending && <DunningDialog invoiceIds={chosen.map((r) => r.invoiceId)} onClose={() => setSending(false)} onSent={() => { setSending(false); setSelected({}); }} />}
    </PermissionGate>
  );
}
