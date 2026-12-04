'use client';

import { keepPreviousData, useQuery, useQueryClient } from '@tanstack/react-query';
import { ChevronLeft, ChevronRight, FileText, Printer, RotateCcw, Search } from 'lucide-react';
import { useLocale, useTranslations } from 'next-intl';
import { useState } from 'react';
import { toast } from 'sonner';
import { StateMessage } from '@/components/data/query-state';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Skeleton } from '@/components/ui/skeleton';
import { api, type Paged } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';
import { useFormat } from '@/lib/format';
import { invalidateBalances } from '@/lib/query';
import { useCan } from '@/lib/session';
import { cn } from '@/lib/utils';
import { CustomerDialog } from './customer-dialog';
import { receiptPrinter } from './receipt-printer';
import type { DocKind, PosCustomer, TicketDetail, TicketRow } from './types';

const PAGE_SIZE = 25;

/**
 * Ticket history of the counter: search by number, customer or date, reprint, convert a ticket into an invoice
 * (customer with an ICE) and start a return. Used inside the till and as an ERP page.
 */
export function TicketHistory({ onReturn }: { onReturn?: (ticket: TicketDetail) => void }) {
  const t = useTranslations('pos.history');
  const tc = useTranslations('common');
  const fmt = useFormat();
  const [q, setQ] = useState('');
  const [from, setFrom] = useState('');
  const [to, setTo] = useState('');
  const [kind, setKind] = useState<DocKind | ''>('');
  const [page, setPage] = useState(1);
  const [selected, setSelected] = useState<string | null>(null);
  const list = useQuery({
    queryKey: ['/cash/pos/tickets', q, from, to, kind, page],
    queryFn: () => api.get<Paged<TicketRow>>('/cash/pos/tickets', { q: q || undefined, from: from || undefined, to: to || undefined, kind: kind || undefined, page, pageSize: PAGE_SIZE }),
    placeholderData: keepPreviousData,
  });
  const rows = list.data?.items ?? [];

  return (
    <div className="grid min-h-0 gap-4 lg:grid-cols-[minmax(0,1fr)_minmax(0,1fr)]">
      <div className="flex min-h-0 flex-col gap-3">
        <div className="flex flex-wrap items-end gap-2">
          <div className="relative min-w-48 flex-1">
            <Search className="text-muted-foreground pointer-events-none absolute start-3 top-1/2 size-4 -translate-y-1/2" />
            <Input className="h-10 ps-9" placeholder={t('search')} aria-label={t('search')} value={q} onChange={(e) => { setQ(e.target.value); setPage(1); }} />
          </div>
          <label className="flex flex-col gap-1 text-xs">{t('from')}<Input type="date" dir="ltr" className="h-10" value={from} onChange={(e) => { setFrom(e.target.value); setPage(1); }} /></label>
          <label className="flex flex-col gap-1 text-xs">{t('to')}<Input type="date" dir="ltr" className="h-10" value={to} onChange={(e) => { setTo(e.target.value); setPage(1); }} /></label>
          <div className="flex gap-1" role="radiogroup" aria-label={t('kind')}>
            {(['', 'Ticket', 'Invoice'] as const).map((k) => (
              <Button key={k || 'all'} type="button" size="sm" className="h-10" role="radio" aria-checked={kind === k} variant={kind === k ? 'default' : 'outline'}
                onClick={() => { setKind(k); setPage(1); }}>{k ? t(`kinds.${k}`) : tc('all')}</Button>
            ))}
          </div>
        </div>
        {list.isError ? (
          <StateMessage title={tc('loadError')} onRetry={() => void list.refetch()} />
        ) : list.isLoading ? (
          <Skeleton className="h-80 w-full" />
        ) : rows.length === 0 ? (
          <p className="text-muted-foreground py-10 text-center text-sm">{t('empty')}</p>
        ) : (
          <ul className="divide-y overflow-y-auto rounded-lg border">
            {rows.map((r) => (
              <li key={r.id}>
                <button type="button" onClick={() => setSelected(r.id)}
                  className={cn('hover:bg-muted flex w-full flex-wrap items-center gap-x-3 gap-y-1 px-3 py-2.5 text-start', selected === r.id && 'bg-primary-subtle')}>
                  <span className="font-mono text-sm font-medium" dir="ltr">{r.number}</span>
                  <Badge variant={r.kind === 'Invoice' ? 'default' : 'secondary'}>{t(`kinds.${r.kind}`)}</Badge>
                  {r.creditedAmount > 0 && <Badge variant="outline">{t('returned')}</Badge>}
                  <span className="tabular ms-auto font-semibold">{fmt.money(r.totalTtc)}</span>
                  <span className="text-muted-foreground w-full text-xs">
                    {fmt.dateTime(r.at)} · <bdi>{r.isWalkIn ? t('walkIn') : r.customerName}</bdi>{r.cashierName && <> · <bdi>{r.cashierName}</bdi></>}
                  </span>
                </button>
              </li>
            ))}
          </ul>
        )}
        {list.data && list.data.totalPages > 1 && (
          <div className="flex items-center justify-end gap-2 text-sm">
            <Button variant="outline" size="icon" aria-label={tc('previous')} disabled={page <= 1} onClick={() => setPage(page - 1)}><ChevronLeft className="size-4 rtl:-scale-x-100" /></Button>
            <span className="tabular">{tc('pageOf', { page, pages: list.data.totalPages })}</span>
            <Button variant="outline" size="icon" aria-label={tc('next')} disabled={page >= list.data.totalPages} onClick={() => setPage(page + 1)}><ChevronRight className="size-4 rtl:-scale-x-100" /></Button>
          </div>
        )}
      </div>
      <div className="min-h-0">
        {selected ? <TicketPanel id={selected} onReturn={onReturn} /> : <p className="text-muted-foreground rounded-lg border border-dashed py-16 text-center text-sm">{t('pick')}</p>}
      </div>
    </div>
  );
}

function TicketPanel({ id, onReturn }: { id: string; onReturn?: (ticket: TicketDetail) => void }) {
  const t = useTranslations('pos.history');
  const tp = useTranslations('payments');
  const fmt = useFormat();
  const locale = useLocale();
  const can = useCan();
  const onError = useApiErrorHandler();
  const queryClient = useQueryClient();
  const [converting, setConverting] = useState(false);
  const [busy, setBusy] = useState(false);
  const query = useQuery({ queryKey: ['/cash/pos/tickets', id], queryFn: () => api.get<TicketDetail>(`/cash/pos/tickets/${id}`) });
  const x = query.data;
  if (query.isLoading) return <Skeleton className="h-80 w-full" />;
  if (!x) return <StateMessage title={t('loadError')} onRetry={() => void query.refetch()} />;

  const reprint = async () => {
    try {
      await receiptPrinter().print({ documentId: x.id, language: locale === 'ar' ? 'ar' : 'fr' });
    } catch (e) {
      onError(e);
    }
  };

  const convert = async (customer: PosCustomer | null) => {
    setBusy(true);
    try {
      const updated = await api.post<TicketDetail>(`/cash/pos/tickets/${x.id}/invoice`, { customerId: customer?.id ?? null });
      toast.success(t('converted', { number: updated.number }));
      setConverting(false);
      queryClient.setQueryData(['/cash/pos/tickets', x.id], updated);
      await invalidateBalances(queryClient, '/cash/pos/tickets', '/sales');
    } catch (e) {
      onError(e);
    } finally {
      setBusy(false);
    }
  };

  const returnable = x.lines.some((l) => l.quantity > l.creditedQuantity);

  return (
    <div className="bg-card flex flex-col gap-3 rounded-xl border p-4">
      <div className="flex flex-wrap items-center gap-2">
        <span className="font-mono text-lg font-semibold" dir="ltr">{x.number}</span>
        <Badge variant={x.kind === 'Invoice' ? 'default' : 'secondary'}>{t(`kinds.${x.kind}`)}</Badge>
        {x.ticketNumber && <span className="text-muted-foreground text-xs">{t('fromTicket')} <span className="font-mono" dir="ltr">{x.ticketNumber}</span></span>}
      </div>
      <div className="text-muted-foreground text-sm">
        {fmt.dateTime(x.at)} · <bdi>{x.isWalkIn ? t('walkIn') : x.customerName}</bdi>
        {x.customerIce && <> · ICE <span className="font-mono" dir="ltr">{x.customerIce}</span></>}
        {x.registerName && <> · <bdi>{x.registerName}</bdi></>}{x.cashierName && <> · <bdi>{x.cashierName}</bdi></>}
      </div>
      <ul className="divide-y text-sm">
        {x.lines.map((l) => (
          <li key={l.id} className="flex items-start gap-2 py-1.5">
            <span className="min-w-0 flex-1">
              <bdi>{l.description}</bdi>
              <span className="text-muted-foreground block text-xs">
                {fmt.qty(l.quantity)} × {fmt.amount(Math.round(l.unitPriceHt * (1 + l.taxRate / 100) * 100) / 100)}
                {l.discountPercent > 0 && <> · −{fmt.percent(l.discountPercent)}</>}
                {l.lotNumber && <> · <span className="font-mono" dir="ltr">{l.lotNumber}</span></>}
                {l.serials.length > 0 && <> · <span className="font-mono" dir="ltr">{l.serials.join(', ')}</span></>}
                {l.creditedQuantity > 0 && <> · {t('lineReturned', { qty: fmt.qty(l.creditedQuantity) })}</>}
              </span>
            </span>
            <span className="tabular">{fmt.amount(l.totalTtc)}</span>
          </li>
        ))}
      </ul>
      <dl className="grid grid-cols-2 gap-1 border-t pt-2 text-sm">
        <dt className="text-muted-foreground">{t('totalHt')}</dt><dd className="tabular text-end">{fmt.amount(x.totalHt)}</dd>
        <dt className="text-muted-foreground">{t('totalTax')}</dt><dd className="tabular text-end">{fmt.amount(x.totalTax)}</dd>
        <dt className="font-semibold">{t('total')}</dt><dd className="tabular text-end text-lg font-semibold">{fmt.money(x.totalTtc)}</dd>
        {x.payments.map((p, i) => (
          <div key={i} className="contents">
            <dt className="text-muted-foreground">{p.direction === 'Out' ? t('refunded', { method: tp(`methods.${p.method}`) }) : tp(`methods.${p.method}`)}</dt>
            <dd className="tabular text-end">{p.direction === 'Out' ? '−' : ''}{fmt.amount(p.amount)}{p.stampDuty > 0 && <span className="text-muted-foreground text-xs"> (+{fmt.amount(p.stampDuty)})</span>}</dd>
          </div>
        ))}
      </dl>
      {x.returns.length > 0 && (
        <div className="text-sm">
          <div className="font-medium">{t('returns')}</div>
          <ul className="text-muted-foreground text-xs">
            {x.returns.map((r) => (
              <li key={r.id}><span className="font-mono" dir="ltr">{r.number}</span> · {fmt.money(r.totalTtc)}{r.available > 0 && <> · {t('creditLeft', { amount: fmt.amount(r.available) })}</>}</li>
            ))}
          </ul>
        </div>
      )}
      <div className="flex flex-wrap gap-2 border-t pt-3">
        <Button variant="outline" onClick={() => void reprint()}><Printer className="size-4" />{t('reprint')}</Button>
        {x.kind === 'Ticket' && (
          <Button variant="outline" disabled={busy} onClick={() => (x.customerIce ? void convert(null) : setConverting(true))}>
            <FileText className="size-4" />{t('toInvoice')}
          </Button>
        )}
        {onReturn && can('Cash.PosReturn') && returnable && (
          <Button variant="outline" onClick={() => onReturn(x)}><RotateCcw className="size-4" />{t('return')}</Button>
        )}
      </div>
      {converting && (
        <CustomerDialog current={null} requireIce title={t('toInvoiceTitle')} onClose={() => setConverting(false)} onPick={(c) => c && void convert(c)} />
      )}
    </div>
  );
}
