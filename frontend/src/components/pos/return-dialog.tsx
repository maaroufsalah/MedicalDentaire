'use client';

import { useQueryClient } from '@tanstack/react-query';
import { Banknote, CheckCircle2, CreditCard, Minus, Plus, ScanLine, Wallet } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useState } from 'react';
import { lineTotals } from '@/components/documents/lines-editor';
import { PrintButton } from '@/components/documents/print-button';
import { Button } from '@/components/ui/button';
import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Switch } from '@/components/ui/switch';
import { api } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';
import { useFormat } from '@/lib/format';
import { invalidateBalances } from '@/lib/query';
import { beep } from '@/lib/scan/feedback';
import { useCan } from '@/lib/session';
import { cn } from '@/lib/utils';
import { round2, type RefundMode, type ReturnReceipt, type TicketDetail } from './types';

const MODES: { mode: RefundMode; icon: typeof Banknote }[] = [{ mode: 'Cash', icon: Banknote }, { mode: 'Card', icon: CreditCard }, { mode: 'CustomerCredit', icon: Wallet }];

/**
 * Return at the counter (F8): find the ticket or invoice (scan or number), choose lines and quantities, then refund
 * in cash or by card, or keep the amount as customer credit. Each line is credited at the ticket's price and
 * discount, pro rata; returned goods go back to stock with their lot and serial numbers.
 */
export function ReturnDialog({ sessionId, initial, onClose }: { sessionId: string; initial?: TicketDetail | null; onClose: () => void }) {
  const t = useTranslations('pos.returns');
  const fmt = useFormat();
  const can = useCan();
  const onError = useApiErrorHandler();
  const queryClient = useQueryClient();
  const [code, setCode] = useState('');
  const [ticket, setTicket] = useState<TicketDetail | null>(initial ?? null);
  const [quantities, setQuantities] = useState<Record<string, number>>({});
  const [reason, setReason] = useState('');
  const [restock, setRestock] = useState(true);
  const [refund, setRefund] = useState<RefundMode>('Cash');
  const [busy, setBusy] = useState(false);
  const [done, setDone] = useState<ReturnReceipt | null>(null);

  const find = async (raw: string) => {
    const value = raw.trim();
    if (!value) return;
    setBusy(true);
    try {
      const found = await api.get<TicketDetail>('/cash/pos/tickets/find', { code: value });
      beep('ok');
      setTicket(found);
      setQuantities({});
      setCode('');
    } catch (e) {
      beep('error');
      onError(e);
    } finally {
      setBusy(false);
    }
  };

  const chosen = (ticket?.lines ?? []).filter((l) => (quantities[l.id] ?? 0) > 0);
  const amount = round2(chosen.reduce((s, l) => s + lineTotals({ ...l, quantity: quantities[l.id]! }).ttc, 0));
  const canSubmit = !busy && ticket && chosen.length > 0 && reason.trim().length > 0 && !(refund === 'CustomerCredit' && ticket.isWalkIn);

  const submit = async () => {
    if (!canSubmit || !ticket) return;
    setBusy(true);
    try {
      const receipt = await api.post<ReturnReceipt>('/cash/pos/returns', {
        sessionId, invoiceId: ticket.id, reason: reason.trim(), restock, refund,
        lines: chosen.map((l) => ({ invoiceLineId: l.id, quantity: quantities[l.id] })),
      });
      beep('ok');
      setDone(receipt);
      await invalidateBalances(queryClient, '/cash', '/stock');
    } catch (e) {
      beep('error');
      onError(e);
    } finally {
      setBusy(false);
    }
  };

  const setQty = (id: string, max: number, value: number) => setQuantities((q) => ({ ...q, [id]: Math.max(0, Math.min(max, value)) }));

  return (
    <Dialog open onOpenChange={(o) => !o && !busy && onClose()}>
      <DialogContent className="max-h-[95dvh] overflow-y-auto sm:max-w-4xl">
        <DialogHeader>
          <DialogTitle>{t('title')}</DialogTitle>
          <DialogDescription>{t('hint')}</DialogDescription>
        </DialogHeader>

        {done ? (
          <div className="flex flex-col gap-4">
            <div className="flex items-center gap-2 text-lg font-medium"><CheckCircle2 className="text-success size-6" />{t('done')}</div>
            <p className="text-sm">{t('creditNote')} <span className="font-mono" dir="ltr">{done.creditNoteNumber}</span> · {fmt.money(done.totalTtc)}</p>
            {done.refunded > 0 && (
              <div className="bg-warning-subtle text-warning rounded-xl py-5 text-center">
                <div className="text-sm font-medium">{done.refund === 'Cash' ? t('giveBackCash') : t('giveBackCard')}</div>
                <div className="tabular text-5xl font-bold">{fmt.amount(done.refunded)}</div>
              </div>
            )}
            {done.customerCredit > 0 && <p className="text-sm">{t('creditKept', { amount: fmt.money(done.customerCredit) })}</p>}
            {done.appliedToBalance > 0 && <p className="text-muted-foreground text-sm">{t('appliedToBalance', { amount: fmt.money(done.appliedToBalance) })}</p>}
            <div className="flex justify-end gap-2">
              {can('Sales.View') && <PrintButton type="credit-note" id={done.creditNoteId} size="default" label={t('printCreditNote')} />}
              <Button autoFocus onClick={onClose}>{t('close')}</Button>
            </div>
          </div>
        ) : !ticket ? (
          <form className="flex flex-col gap-2" onSubmit={(e) => { e.preventDefault(); void find(code); }}>
            <Label htmlFor="pos-return-code">{t('findLabel')}</Label>
            <div className="relative">
              <ScanLine className="text-muted-foreground pointer-events-none absolute start-3 top-1/2 size-5 -translate-y-1/2" />
              <Input id="pos-return-code" autoFocus data-scan-target autoComplete="off" dir="ltr" className="h-12 ps-11 font-mono text-base" placeholder={t('findPlaceholder')}
                value={code} onChange={(e) => setCode(e.target.value)} />
            </div>
            <div className="flex justify-end"><Button type="submit" disabled={busy || !code.trim()}>{t('find')}</Button></div>
          </form>
        ) : (
          <div className="flex flex-col gap-4">
            <div className="bg-muted flex flex-wrap items-center gap-x-4 gap-y-1 rounded-lg px-3 py-2 text-sm">
              <span className="font-mono font-medium" dir="ltr">{ticket.number}</span>
              <span>{fmt.dateTime(ticket.at)}</span>
              <span><bdi>{ticket.customerName}</bdi></span>
              <span className="tabular ms-auto font-semibold">{fmt.money(ticket.totalTtc)}</span>
              {!initial && <Button variant="link" size="sm" className="h-auto p-0" onClick={() => setTicket(null)}>{t('other')}</Button>}
            </div>
            <ul className="divide-y rounded-lg border">
              {ticket.lines.map((l) => {
                const max = round2(l.quantity - l.creditedQuantity);
                const qty = quantities[l.id] ?? 0;
                return (
                  <li key={l.id} className={cn('flex flex-wrap items-center gap-3 px-3 py-2', max <= 0 && 'opacity-50')}>
                    <div className="min-w-0 flex-1">
                      <div className="truncate font-medium"><bdi>{l.description}</bdi></div>
                      <div className="text-muted-foreground text-xs">
                        <span className="font-mono" dir="ltr">{l.sku}</span>
                        {l.lotNumber && <> · {t('lot')} <span className="font-mono" dir="ltr">{l.lotNumber}</span></>}
                        {l.serials.length > 0 && <> · {t('serial')} <span className="font-mono" dir="ltr">{l.serials.join(', ')}</span></>}
                        {l.discountPercent > 0 && <> · {t('discount', { percent: fmt.percent(l.discountPercent) })}</>}
                      </div>
                      <div className="text-muted-foreground text-xs">{t('sold', { qty: fmt.qty(l.quantity), returned: fmt.qty(l.creditedQuantity) })}</div>
                    </div>
                    <div className="flex items-center gap-1">
                      <Button variant="outline" size="icon" className="size-10" aria-label={t('less')} disabled={qty <= 0} onClick={() => setQty(l.id, max, qty - 1)}><Minus className="size-4" /></Button>
                      <span className="tabular w-12 text-center text-lg font-semibold">{fmt.qty(qty)}</span>
                      <Button variant="outline" size="icon" className="size-10" aria-label={t('more')} disabled={qty >= max} onClick={() => setQty(l.id, max, qty + 1)}><Plus className="size-4" /></Button>
                      <Button variant="ghost" size="sm" disabled={max <= 0} onClick={() => setQty(l.id, max, max)}>{t('all')}</Button>
                    </div>
                    <div className="tabular w-24 text-end font-medium">{fmt.amount(qty > 0 ? lineTotals({ ...l, quantity: qty }).ttc : 0)}</div>
                  </li>
                );
              })}
            </ul>

            <div className="grid gap-3 sm:grid-cols-2">
              <div className="flex flex-col gap-1.5">
                <Label htmlFor="pos-return-reason">{t('reason')}</Label>
                <Input id="pos-return-reason" maxLength={300} value={reason} onChange={(e) => setReason(e.target.value)} placeholder={t('reasonPlaceholder')} />
              </div>
              <div className="flex items-center gap-3 rounded-lg border px-3 py-2">
                <Switch id="pos-return-restock" checked={restock} onCheckedChange={setRestock} />
                <Label htmlFor="pos-return-restock" className="flex flex-col items-start gap-0.5">
                  <span>{t('restock')}</span><span className="text-muted-foreground text-xs font-normal">{t('restockHint')}</span>
                </Label>
              </div>
            </div>

            <div className="flex flex-col gap-2">
              <div className="text-sm font-medium">{t('refundMode')}</div>
              <div className="grid grid-cols-3 gap-2" role="radiogroup" aria-label={t('refundMode')}>
                {MODES.map(({ mode, icon: Icon }) => (
                  <Button key={mode} type="button" role="radio" aria-checked={refund === mode} variant={refund === mode ? 'default' : 'outline'} className="h-14 flex-col gap-1"
                    disabled={mode === 'CustomerCredit' && ticket.isWalkIn} onClick={() => setRefund(mode)}>
                    <Icon className="size-5" />{t(`modes.${mode}`)}
                  </Button>
                ))}
              </div>
              {ticket.isWalkIn && <p className="text-muted-foreground text-xs">{t('creditNeedsCustomer')}</p>}
            </div>

            <div className="flex flex-wrap items-center justify-between gap-3 border-t pt-3">
              <div>
                <div className="text-muted-foreground text-sm">{t('amount')}</div>
                <div className="tabular text-4xl font-bold">{fmt.money(amount)}</div>
              </div>
              <Button size="lg" className="h-14 px-8 text-base" disabled={!canSubmit} onClick={() => void submit()}>{t('confirm')}</Button>
            </div>
          </div>
        )}
      </DialogContent>
    </Dialog>
  );
}
