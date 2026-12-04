'use client';

import { Banknote, CheckCircle2, CreditCard, FileText, Landmark, Printer, ReceiptText, X } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useEffect, useRef, useState } from 'react';
import { toast } from 'sonner';
import { computeStampDuty, type StampDutyRule } from '@/components/payments/stamp-duty';
import { Button } from '@/components/ui/button';
import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { api } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';
import { useFormat } from '@/lib/format';
import { beep } from '@/lib/scan/feedback';
import { cn } from '@/lib/utils';
import { applyKey, Keypad } from './keypad';
import { receiptPrinter } from './receipt-printer';
import { parseAmount, round2, type CartLine, type DocKind, type PayMethod, type PosCustomer, type PosReceipt, type PosSettings } from './types';

const ICONS: Record<PayMethod, typeof Banknote> = { Cash: Banknote, Card: CreditCard, Cheque: ReceiptText, Transfer: Landmark };

type Paid = { method: PayMethod; amount: number; reference: string };

/**
 * Payment screen of the till: big buttons per enabled mode, keypad, quick cash amounts, split payment, the
 * change due very large and the stamp duty when cash is taken (same rule as the server). The document is
 * chosen here: a ticket by default, an invoice for a customer with an ICE.
 */
export function PaymentDialog({ sessionId, lines, total, customer, settings, stampRule, language, onDone, onClose }: {
  sessionId: string; lines: CartLine[]; total: number; customer: PosCustomer | null; settings: PosSettings; stampRule: StampDutyRule | undefined;
  language: 'fr' | 'ar'; onDone: (receipt: PosReceipt) => void; onClose: () => void;
}) {
  const t = useTranslations('pos.pay');
  const tp = useTranslations('payments');
  const fmt = useFormat();
  const onError = useApiErrorHandler();
  const methods = settings.paymentMethods;
  const defaultMethod: PayMethod = methods.includes('Cash') ? 'Cash' : (methods[0] ?? 'Cash');
  const [payments, setPayments] = useState<Paid[]>([]);
  const [entry, setEntry] = useState('');
  const [docKind, setDocKind] = useState<DocKind>('Ticket');
  const [busy, setBusy] = useState(false);
  const [done, setDone] = useState<{ receipt: PosReceipt; tendered: number } | null>(null);
  const entryRef = useRef<HTMLInputElement>(null);

  const given = round2(payments.reduce((s, p) => s + p.amount, 0));
  const nonCash = round2(payments.filter((p) => p.method !== 'Cash').reduce((s, p) => s + p.amount, 0));
  const paysCash = payments.some((p) => p.method === 'Cash');
  // Droit de timbre on the cash part, added on top when the customer pays it (same rule as the server).
  const stampDuty = paysCash ? computeStampDuty(stampRule, round2(Math.max(0, total - nonCash))) : 0;
  const dutyOnTop = stampRule?.chargedToCustomer ? stampDuty : 0;
  const toPay = round2(total + dutyOnTop);
  const remaining = round2(Math.max(0, toPay - given));
  const change = round2(Math.max(0, given - toPay));
  const invoiceable = Boolean(customer?.ice);
  const missingRef = payments.some((p) => (p.method === 'Cheque' || p.method === 'Transfer') && !p.reference.trim());
  const canPay = !busy && !done && given >= toPay && nonCash <= total && !missingRef && (docKind === 'Ticket' || invoiceable);

  const add = (method: PayMethod, amount?: number) => {
    const value = amount ?? (entry ? parseAmount(entry) : remaining);
    const capped = method === 'Cash' ? value : Math.min(value, round2(Math.max(0, total - nonCash)));
    if (!(capped > 0)) return;
    setPayments((current) => [...current, { method, amount: round2(capped), reference: '' }]);
    setEntry('');
    entryRef.current?.focus();
  };

  const submit = async () => {
    if (!canPay) return;
    setBusy(true);
    try {
      const receipt = await api.post<PosReceipt>('/cash/pos', {
        sessionId, customerId: customer?.id ?? null, document: docKind,
        // The price shown is the price charged (D37): every line carries its unit price.
        lines: lines.map((l) => ({ variantId: l.variantId, quantity: l.quantity, unitPriceHt: l.unitPriceHt, discountPercent: l.discountPercent, serials: l.serials ?? null })),
        payments: payments.map((p) => ({ method: p.method, amount: p.amount, reference: p.reference.trim() || null })),
      });
      beep('ok');
      setDone({ receipt, tendered: given });
      if (settings.autoPrint) void print(receipt.invoiceId, given);
    } catch (e) {
      beep('error');
      onError(e);
    } finally {
      setBusy(false);
    }
  };

  const print = async (id: string, tendered?: number) => {
    try {
      await receiptPrinter().print({ documentId: id, language, tendered });
    } catch (e) {
      toast.error(t('printFailed'));
      onError(e);
    }
  };

  // F9 validates from anywhere on the payment screen.
  const submitRef = useRef(submit);
  useEffect(() => {
    submitRef.current = submit;
  });
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      if (e.key !== 'F9') return;
      e.preventDefault();
      void submitRef.current();
    };
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, []);

  if (done) {
    return (
      <Dialog open onOpenChange={(o) => !o && onDone(done.receipt)}>
        <DialogContent className="sm:max-w-md">
          <DialogHeader>
            <DialogTitle className="flex items-center gap-2"><CheckCircle2 className="text-success size-5" />{t('done')}</DialogTitle>
            <DialogDescription>
              {done.receipt.kind === 'Invoice' ? t('invoiceIssued') : t('ticketIssued')} <span className="font-mono" dir="ltr">{done.receipt.invoiceNumber}</span>
            </DialogDescription>
          </DialogHeader>
          <div className="bg-success-subtle text-success rounded-xl py-6 text-center">
            <div className="text-sm font-medium">{t('change')}</div>
            <div className="tabular text-6xl font-bold">{fmt.amount(done.receipt.change)}</div>
          </div>
          <dl className="grid grid-cols-2 gap-1 text-sm">
            <dt className="text-muted-foreground">{t('total')}</dt><dd className="tabular text-end">{fmt.money(done.receipt.totalTtc)}</dd>
            {done.receipt.stampDuty > 0 && <><dt className="text-muted-foreground">{t('stampDuty')}</dt><dd className="tabular text-end">{fmt.money(done.receipt.stampDuty)}</dd></>}
            <dt className="text-muted-foreground">{t('received')}</dt><dd className="tabular text-end">{fmt.money(done.tendered)}</dd>
          </dl>
          <div className="grid grid-cols-2 gap-2">
            <Button variant="outline" size="lg" className="h-14" onClick={() => void print(done.receipt.invoiceId, done.tendered)}>
              <Printer className="size-5" />{t('print')}
            </Button>
            <Button size="lg" className="h-14 text-base" autoFocus onClick={() => onDone(done.receipt)}>{t('newSale')}</Button>
          </div>
        </DialogContent>
      </Dialog>
    );
  }

  return (
    <Dialog open onOpenChange={(o) => !o && !busy && onClose()}>
      <DialogContent className="max-h-[95dvh] overflow-y-auto sm:max-w-5xl">
        <DialogHeader>
          <DialogTitle>{t('title')}</DialogTitle>
          <DialogDescription>{customer ? customer.name : t('walkIn')}</DialogDescription>
        </DialogHeader>
        <div className="grid gap-5 lg:grid-cols-[1fr_22rem]">
          <div className="flex flex-col gap-4">
            <div className="bg-muted rounded-xl px-4 py-3">
              <div className="text-muted-foreground text-sm">{t('toPay')}</div>
              <div className="tabular text-5xl font-bold">{fmt.money(toPay)}</div>
              {stampDuty > 0 && (
                <div className="text-muted-foreground mt-1 text-sm">
                  {t('stampDutyLine', { amount: fmt.amount(stampDuty) })}{!stampRule?.chargedToCustomer && ` · ${t('stampDutyBorne')}`}
                </div>
              )}
            </div>

            <fieldset className="flex flex-col gap-2">
              <legend className="mb-1 text-sm font-medium">{t('document')}</legend>
              <div className="grid grid-cols-2 gap-2" role="radiogroup" aria-label={t('document')}>
                <Button type="button" role="radio" aria-checked={docKind === 'Ticket'} variant={docKind === 'Ticket' ? 'default' : 'outline'} className="h-12"
                  onClick={() => setDocKind('Ticket')}><ReceiptText className="size-5" />{t('ticket')}</Button>
                <Button type="button" role="radio" aria-checked={docKind === 'Invoice'} variant={docKind === 'Invoice' ? 'default' : 'outline'} className="h-12"
                  disabled={!invoiceable} onClick={() => setDocKind('Invoice')}><FileText className="size-5" />{t('invoice')}</Button>
              </div>
              {!invoiceable && <p className="text-muted-foreground text-xs">{t('invoiceNeedsIce')}</p>}
            </fieldset>

            <div className="flex flex-col gap-2">
              <div className="text-sm font-medium">{t('payments')}</div>
              {payments.length === 0 && <p className="text-muted-foreground text-sm">{t('noPayment')}</p>}
              <ul className="flex flex-col gap-2">
                {payments.map((p, i) => {
                  const Icon = ICONS[p.method];
                  return (
                    <li key={i} className="flex flex-wrap items-center gap-2 rounded-lg border px-3 py-2">
                      <Icon className="text-muted-foreground size-5" />
                      <span className="flex-1 font-medium">{tp(`methods.${p.method}`)}</span>
                      {(p.method === 'Cheque' || p.method === 'Transfer') && (
                        <Input className="h-9 w-40" dir="ltr" placeholder={p.method === 'Cheque' ? tp('chequeNumber') : tp('reference')} aria-label={tp('reference')}
                          value={p.reference} onChange={(e) => setPayments(payments.map((x, j) => (j === i ? { ...x, reference: e.target.value } : x)))} />
                      )}
                      <span className="tabular w-28 text-end text-lg font-semibold">{fmt.amount(p.amount)}</span>
                      <Button type="button" variant="ghost" size="icon" aria-label={t('removePayment')} onClick={() => setPayments(payments.filter((_, j) => j !== i))}>
                        <X className="size-4" />
                      </Button>
                    </li>
                  );
                })}
              </ul>
              {nonCash > total && <p className="text-destructive text-sm" role="alert">{t('overpaidNonCash')}</p>}
              {missingRef && <p className="text-warning text-sm" role="alert">{t('referenceRequired')}</p>}
            </div>

            <div className="grid grid-cols-2 gap-3">
              <div className={cn('rounded-xl border px-4 py-3', remaining > 0 ? 'border-warning bg-warning-subtle text-warning' : 'text-muted-foreground')}>
                <div className="text-sm font-medium">{t('remaining')}</div>
                <div className="tabular text-3xl font-bold">{fmt.amount(remaining)}</div>
              </div>
              <div className={cn('rounded-xl border px-4 py-3', change > 0 ? 'border-success bg-success-subtle text-success' : 'text-muted-foreground')}>
                <div className="text-sm font-medium">{t('change')}</div>
                <div className="tabular text-5xl font-bold">{fmt.amount(change)}</div>
              </div>
            </div>
          </div>

          <div className="flex flex-col gap-3">
            <div className="grid grid-cols-2 gap-2">
              {methods.map((m) => {
                const Icon = ICONS[m];
                return (
                  <Button key={m} type="button" variant="secondary" className="h-16 flex-col gap-1 text-sm" onClick={() => add(m)} disabled={remaining <= 0 && m !== 'Cash'}>
                    <Icon className="size-6" />{tp(`methods.${m}`)}
                  </Button>
                );
              })}
            </div>
            <form onSubmit={(e) => { e.preventDefault(); add(defaultMethod); }}>
              <Input ref={entryRef} autoFocus dir="ltr" inputMode="decimal" aria-label={t('amount')} placeholder={fmt.amount(remaining)} value={entry}
                onChange={(e) => setEntry(e.target.value.replace(/[^\d.,]/g, '').replace(',', '.'))} className="tabular h-14 text-end text-3xl font-semibold" />
            </form>
            {methods.includes('Cash') && (
              <div className="flex flex-wrap gap-2">
                <Button type="button" variant="outline" className="h-11 flex-1" disabled={remaining <= 0} onClick={() => add('Cash', remaining)}>{t('exact')}</Button>
                {settings.quickAmounts.map((a) => (
                  <Button key={a} type="button" variant="outline" className="tabular h-11 flex-1" onClick={() => add('Cash', a)}>{fmt.amount(a)}</Button>
                ))}
              </div>
            )}
            <Keypad onKey={(k) => setEntry((v) => applyKey(v, k))} />
            <Button type="button" size="lg" className="h-16 text-lg" disabled={!canPay} onClick={() => void submit()}>
              <CheckCircle2 className="size-6" />{t('validate')}<kbd dir="ltr" className="bg-primary-foreground/20 ms-2 rounded px-1.5 text-xs font-normal">F9</kbd>
            </Button>
          </div>
        </div>
      </DialogContent>
    </Dialog>
  );
}
