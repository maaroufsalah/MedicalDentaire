'use client';

import { useQuery, useQueryClient } from '@tanstack/react-query';
import { Banknote, CreditCard, LockOpen, Minus, Plus, Printer, Receipt, ShoppingCart, Trash2, X } from 'lucide-react';
import { useLocale, useTranslations } from 'next-intl';
import { useCallback, useEffect, useRef, useState } from 'react';
import { toast } from 'sonner';
import { OpenSessionDialog, type CashRegister } from '@/components/cash/cash-dialogs';
import { StateMessage } from '@/components/data/query-state';
import { lineTotals, documentTotals, type EditLine } from '@/components/documents/lines-editor';
import { RemoteSelect } from '@/components/forms/fields';
import { PageHeader } from '@/components/layout/page-header';
import { PermissionGate } from '@/components/layout/permission-gate';
import { customerPrice } from '@/components/sales/types';
import { ScanInput } from '@/components/scan/scan-input';
import { useScanVariant } from '@/components/stock/use-scan-variant';
import { Button } from '@/components/ui/button';
import { Card, CardContent } from '@/components/ui/card';
import { Dialog, DialogContent, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Skeleton } from '@/components/ui/skeleton';
import { Link } from '@/i18n/navigation';
import { api } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';
import { useFormat } from '@/lib/format';
import { beep } from '@/lib/scan/feedback';
import { useCan, useSession } from '@/lib/session';
import type { VariantInfo } from '@/lib/types';
import { interpretScan } from '@/lib/scan/gs1';
import { cn } from '@/lib/utils';

/** Serial-tracked products carry one scanned serial per unit: their quantity is the number of serials. */
const REPRICE_DELAY_MS = 400;

type CartLine = EditLine & { variant: VariantInfo; serials?: string[] };
type PayMethod = 'Cash' | 'Card' | 'Cheque' | 'Transfer';
type PayRow = { method: PayMethod; amount: string; reference: string };
type PosReceipt = { invoiceId: string; invoiceNumber: string; salesOrderId: string; totalTtc: number; paid: number; change: number };
type Sold = PosReceipt & { lines: CartLine[]; payments: { method: PayMethod; amount: number }[]; at: Date; customerName: string | null };

const REGISTER_KEY = 'md.pos.register';
const METHODS: { method: PayMethod; icon: typeof Banknote }[] = [
  { method: 'Cash', icon: Banknote }, { method: 'Card', icon: CreditCard }, { method: 'Cheque', icon: Receipt }, { method: 'Transfer', icon: Receipt },
];
const parse = (v: string) => Number(v.replace(',', '.')) || 0;
const round2 = (n: number) => Math.round((n + Number.EPSILON) * 100) / 100;

function readRegister() {
  try {
    return localStorage.getItem(REGISTER_KEY);
  } catch {
    return null;
  }
}

/**
 * Counter sale. Scan or pick products, optionally a customer (else the walk-in customer and the
 * base sale price), take cash / card / cheque (split allowed), hand back the change. The server
 * records order, delivery (FEFO lots), issued invoice and payments in one transaction.
 * Serial-tracked products ask for the serial of each unit sold (taken from the GS1 AI 21 when scanned).
 */
export default function PosPage() {
  return (
    <PermissionGate permission="Cash.Pos">
      <PosScreen />
    </PermissionGate>
  );
}

function PosScreen() {
  const t = useTranslations('pos');
  const tc = useTranslations('common');
  const tcash = useTranslations('cash');
  const can = useCan();
  const queryClient = useQueryClient();
  const registers = useQuery({ queryKey: ['/cash/registers'], queryFn: () => api.get<CashRegister[]>('/cash/registers') });
  const [chosen, setChosen] = useState<string | null>(() => (typeof window === 'undefined' ? null : readRegister()));
  const [opening, setOpening] = useState(false);
  const active = (registers.data ?? []).filter((r) => r.isActive);
  const register = active.find((r) => r.id === chosen) ?? active.find((r) => r.openSessionId) ?? active[0];

  const choose = (id: string) => {
    setChosen(id);
    try {
      localStorage.setItem(REGISTER_KEY, id);
    } catch {
      /* per-device convenience only */
    }
  };

  if (registers.isLoading) return <><PageHeader title={t('title')} /><Skeleton className="h-96 w-full rounded-xl" /></>;
  if (registers.isError) return <><PageHeader title={t('title')} /><StateMessage title={tc('loadError')} onRetry={() => void registers.refetch()} /></>;
  if (!register) return <><PageHeader title={t('title')} /><StateMessage icon={ShoppingCart} title={tcash('registers.empty')} /></>;

  const registerPicker = active.length > 1 && (
    <Select value={register.id} onValueChange={choose}>
      <SelectTrigger className="h-9 w-52" aria-label={tcash('register')}><SelectValue /></SelectTrigger>
      <SelectContent>{active.map((r) => <SelectItem key={r.id} value={r.id}>{r.name}</SelectItem>)}</SelectContent>
    </Select>
  );

  if (!register.openSessionId) {
    return (
      <>
        <PageHeader title={t('title')} description={register.name} actions={registerPicker} />
        <div className="bg-card flex flex-col items-center gap-3 rounded-xl border px-6 py-12 text-center">
          <LockOpen className="text-muted-foreground size-8" />
          <div className="font-medium">{t('closed')}</div>
          <p className="text-muted-foreground max-w-md text-sm">{can('Cash.Operate') ? t('closedHint') : t('closedNoRight')}</p>
          {can('Cash.Operate') && <Button onClick={() => setOpening(true)}><LockOpen className="size-4" />{tcash('registers.openSession')}</Button>}
        </div>
        {opening && <OpenSessionDialog register={register} onClose={() => setOpening(false)} onOpened={() => { setOpening(false); void queryClient.invalidateQueries({ queryKey: ['/cash/registers'] }); }} />}
      </>
    );
  }

  return <Counter key={register.openSessionId} register={register} sessionId={register.openSessionId} picker={registerPicker} />;
}

function Counter({ register, sessionId, picker }: { register: CashRegister; sessionId: string; picker: React.ReactNode }) {
  const t = useTranslations('pos');
  const tc = useTranslations('common');
  const td = useTranslations('documents');
  const tp = useTranslations('payments');
  const fmt = useFormat();
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const scanVariant = useScanVariant();
  const can = useCan();
  const [lines, setLines] = useState<CartLine[]>([]);
  const [customerId, setCustomerId] = useState<string | null>(null);
  const [customerName, setCustomerName] = useState<string | null>(null);
  const [payments, setPayments] = useState<PayRow[]>([{ method: 'Cash', amount: '', reference: '' }]);
  const [busy, setBusy] = useState(false);
  const [sold, setSold] = useState<Sold | null>(null);
  const [askSerial, setAskSerial] = useState<VariantInfo | null>(null);
  const totals = documentTotals(lines);
  const given = round2(payments.reduce((s, p) => s + parse(p.amount), 0));
  const nonCash = round2(payments.filter((p) => p.method !== 'Cash').reduce((s, p) => s + parse(p.amount), 0));
  const remaining = round2(totals.ttc - given);
  const change = round2(Math.max(0, given - totals.ttc));
  const missingRef = payments.some((p) => (p.method === 'Cheque' || p.method === 'Transfer') && parse(p.amount) > 0 && !p.reference.trim());
  const canPay = lines.length > 0 && totals.ttc > 0 && remaining <= 0 && nonCash <= totals.ttc && !missingRef && !busy;

  // Quantity breaks: a quantity change re-resolves the unit price (debounced), on the latest cart and customer.
  const latest = useRef({ lines, customerId });
  useEffect(() => {
    latest.current = { lines, customerId };
  });
  const repriceTimers = useRef(new Map<string, ReturnType<typeof setTimeout>>());
  useEffect(() => {
    const pending = repriceTimers.current;
    return () => pending.forEach(clearTimeout);
  }, []);
  const scheduleReprice = (variantId: string) => {
    const previous = repriceTimers.current.get(variantId);
    if (previous) clearTimeout(previous);
    repriceTimers.current.set(variantId, setTimeout(async () => {
      repriceTimers.current.delete(variantId);
      const { lines: cart, customerId: forCustomer } = latest.current;
      const line = cart.find((l) => l.variantId === variantId);
      if (!line || line.quantity <= 0) return;
      const quantity = line.quantity;
      const price = await customerPrice(forCustomer, line.variant, quantity);
      if (latest.current.customerId !== forCustomer) return;
      setLines((current) => current.map((l) => (l.variantId === variantId && l.quantity === quantity ? { ...l, unitPriceHt: price } : l)));
    }, REPRICE_DELAY_MS));
  };

  /** One more unit of a serial-tracked product; the same serial twice in the cart is refused here, before the server. */
  const addSerial = async (v: VariantInfo, raw: string) => {
    const serial = raw.trim();
    if (!serial) return false;
    if (lines.some((l) => l.serials?.includes(serial))) {
      beep('error');
      toast.error(t('serialInCart', { serial }));
      return false;
    }
    const existing = lines.find((l) => l.variantId === v.variantId);
    if (existing) {
      const serials = [...(existing.serials ?? []), serial];
      setLines(lines.map((l) => (l === existing ? { ...l, serials, quantity: serials.length } : l)));
      scheduleReprice(v.variantId);
      return true;
    }
    const price = await customerPrice(customerId, v, 1);
    setLines((current) => [...current, { variant: v, variantId: v.variantId, sku: v.sku, description: v.name, quantity: 1, unitPriceHt: price, discountPercent: 0, taxRate: v.taxRate, serials: [serial] }]);
    return true;
  };

  const removeSerial = (i: number, serial: string) => {
    const serials = (lines[i]?.serials ?? []).filter((s) => s !== serial);
    setLines(serials.length === 0 ? lines.filter((_, j) => j !== i) : lines.map((l, j) => (j === i ? { ...l, serials, quantity: serials.length } : l)));
    const line = lines[i];
    if (serials.length > 0 && line) scheduleReprice(line.variantId);
  };

  const add = async (v: VariantInfo, serial?: string) => {
    if (v.trackSerials) {
      if (serial) return addSerial(v, serial);
      setAskSerial(v);
      return true;
    }
    const existing = lines.find((l) => l.variantId === v.variantId);
    if (existing) {
      setLines(lines.map((l) => (l === existing ? { ...l, quantity: l.quantity + 1 } : l)));
      scheduleReprice(v.variantId);
      return true;
    }
    const price = await customerPrice(customerId, v, 1);
    setLines((current) => [...current, { variant: v, variantId: v.variantId, sku: v.sku, description: v.name, quantity: 1, unitPriceHt: price, discountPercent: 0, taxRate: v.taxRate }]);
    return true;
  };

  const setQty = (i: number, quantity: number) => {
    setLines(quantity <= 0 ? lines.filter((_, j) => j !== i) : lines.map((l, j) => (j === i ? { ...l, quantity } : l)));
    const line = lines[i];
    if (quantity > 0 && line) scheduleReprice(line.variantId);
  };

  /** Prices follow the customer's price list; the walk-in customer pays the base sale price. */
  const changeCustomer = async (id: string | null, name: string | null) => {
    setCustomerId(id);
    setCustomerName(name);
    const repriced = await Promise.all(lines.map(async (l) => ({ ...l, unitPriceHt: await customerPrice(id, l.variant, l.quantity) })));
    setLines(repriced);
  };

  const setPayment = (i: number, patch: Partial<PayRow>) => setPayments(payments.map((p, j) => (j === i ? { ...p, ...patch } : p)));

  const reset = useCallback(() => {
    setLines([]);
    setCustomerId(null);
    setCustomerName(null);
    setPayments([{ method: 'Cash', amount: '', reference: '' }]);
  }, []);

  const checkout = useCallback(async () => {
    if (!canPay) return;
    setBusy(true);
    try {
      const paid = payments.filter((p) => parse(p.amount) > 0).map((p) => ({ method: p.method, amount: parse(p.amount), reference: p.reference || null }));
      const receipt = await api.post<PosReceipt>('/cash/pos', {
        sessionId, customerId,
        // The price shown is the price charged (D37): every line carries its unit price.
        lines: lines.map((l) => ({ variantId: l.variantId, quantity: l.quantity, unitPriceHt: l.unitPriceHt, discountPercent: l.discountPercent, serials: l.serials ?? null })),
        payments: paid,
      });
      beep('ok');
      setSold({ ...receipt, lines, payments: paid, at: new Date(), customerName });
      reset();
      await Promise.all(['/cash/sessions', '/cash/registers', '/sales/invoices', '/sales/orders', '/payments', '/stock/levels'].map((k) => queryClient.invalidateQueries({ queryKey: [k] })));
    } catch (e) {
      beep('error');
      onError(e);
    } finally {
      setBusy(false);
    }
  }, [canPay, payments, sessionId, customerId, lines, customerName, reset, queryClient, onError]);

  // F9 = cash in, from anywhere on the screen (the scan field keeps the focus).
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      if (e.key === 'F9' && !askSerial) {
        e.preventDefault();
        void checkout();
      }
    };
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [checkout, askSerial]);

  return (
    <>
      <PageHeader title={t('title')} description={register.name} actions={
        <>
          {picker}
          <Button variant="outline" size="sm" asChild><Link href={`/cash/sessions/${sessionId}`}>{t('session')}</Link></Button>
        </>
      } />
      <div className="grid gap-4 lg:grid-cols-3">
        <div className="flex flex-col gap-3 lg:col-span-2">
          <ScanInput placeholder={t('scanHint')} onScan={async (r) => { const hit = await scanVariant(r); return hit ? add(hit.variant, hit.serial) : false; }} />
          <RemoteSelect endpoint="/catalog/variants" value={null} placeholder={td('addProduct')} toLabel={(r) => `${r.name} · ${r.sku}`} onChange={(_, r) => r && void add(r as unknown as VariantInfo)} />
          <div className="bg-card overflow-hidden rounded-xl border">
            {lines.length === 0 ? (
              <div className="text-muted-foreground flex flex-col items-center gap-2 py-16 text-center text-sm">
                <ShoppingCart className="size-8" />
                {t('emptyCart')}
              </div>
            ) : (
              <ul className="divide-y">
                {lines.map((l, i) => {
                  const lt = lineTotals(l);
                  return (
                    <li key={l.variantId} className="flex flex-wrap items-center gap-3 px-3 py-2">
                      <div className="min-w-0 flex-1">
                        <div className="truncate font-medium">{l.description}</div>
                        <div className="text-muted-foreground text-xs"><span className="font-mono" dir="ltr">{l.sku}</span> · {fmt.amount(round2(l.unitPriceHt * (1 + l.taxRate / 100)))} {t('perUnitTtc')}</div>
                      </div>
                      {l.serials ? (
                        <div className="flex items-center gap-1">
                          <span className="tabular w-16 text-center font-medium" aria-label={td('quantity')}>{fmt.qty(l.quantity)}</span>
                          <Button variant="outline" size="icon" className="size-8" aria-label={t('addSerial')} title={t('addSerial')} onClick={() => setAskSerial(l.variant)}><Plus className="size-4" /></Button>
                        </div>
                      ) : (
                      <div className="flex items-center gap-1">
                        <Button variant="outline" size="icon" className="size-8" aria-label={t('less')} onClick={() => setQty(i, l.quantity - 1)}><Minus className="size-4" /></Button>
                        <Input className="tabular h-8 w-16 text-center" dir="ltr" inputMode="decimal" aria-label={td('quantity')} value={l.quantity} onChange={(e) => setQty(i, parse(e.target.value))} />
                        <Button variant="outline" size="icon" className="size-8" aria-label={t('more')} onClick={() => setQty(i, l.quantity + 1)}><Plus className="size-4" /></Button>
                      </div>
                      )}
                      <div className="tabular w-28 text-end font-semibold">{fmt.amount(lt.ttc)}</div>
                      <Button variant="ghost" size="icon" className="text-destructive size-8" aria-label={tc('delete')} onClick={() => setQty(i, 0)}><Trash2 className="size-4" /></Button>
                      {l.serials && (
                        <ul className="flex w-full flex-wrap gap-1" aria-label={t('serials')}>
                          {l.serials.map((s) => (
                            <li key={s} className="bg-muted flex items-center gap-1 rounded-md ps-2 text-xs">
                              <span className="font-mono" dir="ltr">{s}</span>
                              <Button variant="ghost" size="icon" className="size-6" aria-label={t('removeSerial', { serial: s })} onClick={() => removeSerial(i, s)}><X className="size-3" /></Button>
                            </li>
                          ))}
                        </ul>
                      )}
                    </li>
                  );
                })}
              </ul>
            )}
          </div>
        </div>

        <Card className="h-fit lg:sticky lg:top-4">
          <CardContent className="flex flex-col gap-4">
            <div className="flex flex-col gap-2">
              <Label>{t('customer')}</Label>
              {/* Without Partners.View the customer list would answer 403: the counter sells to the walk-in customer. */}
              {can('Partners.View') ? (
                <RemoteSelect endpoint="/partners/customers" value={customerId} placeholder={t('walkIn')} toLabel={(r) => `${r.name} · ${r.code}`}
                  onChange={(id, row) => void changeCustomer(id, row ? String(row.name) : null)} />
              ) : (
                <Input readOnly value={t('walkIn')} />
              )}
            </div>
            <dl className="flex flex-col gap-1 text-sm">
              <div className="flex justify-between"><dt className="text-muted-foreground">{td('totalHt')}</dt><dd className="tabular">{fmt.amount(totals.ht)}</dd></div>
              <div className="flex justify-between"><dt className="text-muted-foreground">{td('totalTax')}</dt><dd className="tabular">{fmt.amount(totals.tax)}</dd></div>
              <div className="flex flex-col gap-1 border-t pt-2"><dt className="font-medium">{t('toPay')}</dt><dd className="tabular text-end text-3xl font-semibold">{fmt.money(totals.ttc)}</dd></div>
            </dl>

            <div className="flex flex-col gap-3">
              {payments.map((p, i) => (
                <div key={i} className="flex flex-col gap-2 rounded-lg border p-2">
                  <div className="grid grid-cols-2 gap-1 2xl:grid-cols-4" role="radiogroup" aria-label={tp('method')}>
                    {METHODS.map(({ method, icon: Icon }) => (
                      <Button key={method} type="button" size="sm" variant={p.method === method ? 'default' : 'outline'} role="radio" aria-checked={p.method === method}
                        className="h-auto gap-1.5 px-1 py-1.5 text-xs" onClick={() => setPayment(i, { method, amount: method === 'Cash' ? p.amount : String(Math.max(0, round2(totals.ttc - given + parse(p.amount)))) })}>
                        <Icon className="size-4" />{tp(`methods.${method}`)}
                      </Button>
                    ))}
                  </div>
                  <div className="flex items-center gap-2">
                    <Input className="tabular h-11 flex-1 text-end text-lg" dir="ltr" inputMode="decimal" placeholder={fmt.amount(Math.max(0, round2(totals.ttc - given + parse(p.amount))))}
                      aria-label={p.method === 'Cash' ? t('given') : tp('amount')} value={p.amount} onChange={(e) => setPayment(i, { amount: e.target.value })} />
                    {payments.length > 1 && <Button variant="ghost" size="icon" aria-label={tc('delete')} onClick={() => setPayments(payments.filter((_, j) => j !== i))}><X className="size-4" /></Button>}
                  </div>
                  {p.method === 'Cash' && (
                    <div className="flex flex-wrap gap-1">
                      <Button type="button" variant="secondary" size="sm" className="h-7 px-2 text-xs" disabled={totals.ttc <= 0}
                        onClick={() => setPayment(i, { amount: String(Math.max(0, round2(totals.ttc - given + parse(p.amount)))) })}>{t('exact')}</Button>
                      {[50, 100, 200, 500].map((n) => (
                        <Button key={n} type="button" variant="secondary" size="sm" className="tabular h-7 px-2 text-xs" onClick={() => setPayment(i, { amount: String(parse(p.amount) + n) })}>+{n}</Button>
                      ))}
                    </div>
                  )}
                  {(p.method === 'Cheque' || p.method === 'Transfer') && (
                    <Input className="h-9" dir="ltr" placeholder={p.method === 'Cheque' ? tp('chequeNumber') : tp('reference')} aria-label={tp('reference')} value={p.reference} onChange={(e) => setPayment(i, { reference: e.target.value })} />
                  )}
                </div>
              ))}
              {payments.length < 3 && remaining > 0 && given > 0 && (
                <Button type="button" variant="link" size="sm" className="h-auto self-start p-0" onClick={() => setPayments([...payments, { method: 'Card', amount: String(remaining), reference: '' }])}>{t('splitPayment')}</Button>
              )}
            </div>

            <dl className="flex flex-col gap-1 text-sm">
              {remaining > 0 && given > 0 && <div className="text-warning flex justify-between font-medium"><dt>{t('remaining')}</dt><dd className="tabular">{fmt.amount(remaining)}</dd></div>}
              {nonCash > totals.ttc && <div className="text-destructive" role="alert">{t('overpaidNonCash')}</div>}
              <div className={cn('flex items-baseline justify-between', change > 0 ? 'text-success' : 'text-muted-foreground')}>
                <dt className="font-medium">{t('change')}</dt><dd className="tabular text-2xl font-semibold">{fmt.amount(change)}</dd>
              </div>
            </dl>
            <Button size="lg" className="h-14 text-lg" disabled={!canPay} onClick={() => void checkout()}>
              <Banknote className="size-5" />{t('checkout')}<kbd className="ms-2 rounded bg-primary-foreground/20 px-1.5 text-xs font-normal">F9</kbd>
            </Button>
            {lines.length > 0 && <Button variant="ghost" size="sm" className="text-destructive" onClick={reset}>{t('clear')}</Button>}
          </CardContent>
        </Card>
      </div>
      {askSerial && <SerialDialog variant={askSerial} onClose={() => setAskSerial(null)} onSerial={async (serial) => { const ok = await addSerial(askSerial, serial); if (ok) setAskSerial(null); return ok; }} />}
      {sold && <ReceiptDialog sold={sold} registerName={register.name} onClose={() => setSold(null)} />}
    </>
  );
}

/** Asks the serial of the unit being sold: scanner or keyboard, a GS1 code gives its AI (21) serial. */
function SerialDialog({ variant, onSerial, onClose }: { variant: VariantInfo; onSerial: (serial: string) => Promise<boolean>; onClose: () => void }) {
  const t = useTranslations('pos');
  const tc = useTranslations('common');
  const [value, setValue] = useState('');

  const submit = async () => {
    const raw = value.trim();
    if (!raw) return;
    const serial = interpretScan(raw).gs1?.serial ?? raw;
    if (!(await onSerial(serial))) setValue('');
  };

  return (
    <Dialog open onOpenChange={(o) => !o && onClose()}>
      <DialogContent className="sm:max-w-sm">
        <DialogHeader><DialogTitle>{t('serialTitle')}</DialogTitle></DialogHeader>
        <form className="flex flex-col gap-2" onSubmit={(e) => { e.preventDefault(); void submit(); }}>
          <p className="text-muted-foreground text-sm">{variant.name} · <span className="font-mono" dir="ltr">{variant.sku}</span></p>
          <Label htmlFor="pos-serial">{t('serialHint')}</Label>
          <Input id="pos-serial" autoFocus autoComplete="off" className="h-11 font-mono" dir="ltr" placeholder={t('serialPlaceholder')} value={value} onChange={(e) => setValue(e.target.value)} />
          <DialogFooter className="mt-2">
            <Button type="button" variant="outline" onClick={onClose}>{tc('cancel')}</Button>
            <Button type="submit" disabled={!value.trim()}>{tc('add')}</Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  );
}

function ReceiptDialog({ sold, registerName, onClose }: { sold: Sold; registerName: string; onClose: () => void }) {
  const t = useTranslations('pos');
  const td = useTranslations('documents');
  const tp = useTranslations('payments');
  const fmt = useFormat();
  const locale = useLocale();
  const { data: user } = useSession();

  /** 80 mm ticket in a separate window: the thermal printer prints it as is. */
  const print = () => {
    const w = window.open('', '_blank', 'width=360,height=640');
    if (!w) return;
    const esc = (s: string) => s.replace(/[&<>"]/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' })[c]!);
    const row = (a: string, b: string, strong = false) => `<tr${strong ? ' class="b"' : ''}><td>${esc(a)}</td><td class="r">${esc(b)}</td></tr>`;
    w.document.write(`<!doctype html><html lang="${locale}" dir="${locale === 'ar' ? 'rtl' : 'ltr'}"><head><meta charset="utf-8"><title>${esc(sold.invoiceNumber)}</title>
      <style>body{font:12px/1.4 system-ui,sans-serif;width:72mm;margin:0 auto;padding:4mm 0}h1{font-size:14px;text-align:center;margin:0 0 2mm}
      p{text-align:center;margin:0}table{width:100%;border-collapse:collapse;margin-top:3mm}td{padding:1px 0;vertical-align:top}.r{text-align:end;white-space:nowrap}
      .b td{font-weight:700;font-size:14px;border-top:1px dashed #000;padding-top:2mm}.n{direction:ltr;unicode-bidi:embed}</style></head><body>
      <h1>${esc(user?.tenantName ?? '')}</h1><p>${esc(registerName)}</p><p class="n">${esc(sold.invoiceNumber)} · ${esc(fmt.dateTime(sold.at))}</p>
      ${sold.customerName ? `<p>${esc(sold.customerName)}</p>` : ''}
      <table>${sold.lines.map((l) => row(`${fmt.qty(l.quantity)} × ${l.description}${l.serials ? ` (${t('serialsShort')} ${l.serials.join(', ')})` : ''}`, fmt.amount(lineTotals(l).ttc))).join('')}
      ${row(td('totalTtc'), fmt.money(sold.totalTtc), true)}
      ${sold.payments.map((p) => row(tp(`methods.${p.method}`), fmt.amount(p.amount))).join('')}
      ${sold.change > 0 ? row(t('change'), fmt.amount(sold.change), true) : ''}</table>
      <p style="margin-top:4mm">${esc(t('thanks'))}</p><script>window.onload=()=>{window.print();}</script></body></html>`);
    w.document.close();
  };

  return (
    <Dialog open onOpenChange={(o) => !o && onClose()}>
      <DialogContent className="sm:max-w-sm">
        <DialogHeader><DialogTitle>{t('done')}</DialogTitle></DialogHeader>
        <div className="flex flex-col gap-3 text-center">
          <Link href={`/sales/invoices/${sold.invoiceId}`} className="text-primary font-mono text-sm underline-offset-4 hover:underline" dir="ltr">{sold.invoiceNumber}</Link>
          <div><div className="text-muted-foreground text-xs">{td('totalTtc')}</div><div className="tabular text-xl font-semibold">{fmt.money(sold.totalTtc)}</div></div>
          <div className="bg-success-subtle text-success rounded-lg py-3">
            <div className="text-xs">{t('change')}</div>
            <div className="tabular text-4xl font-bold">{fmt.amount(sold.change)}</div>
          </div>
        </div>
        <DialogFooter>
          <Button variant="outline" onClick={print}><Printer className="size-4" />{t('printTicket')}</Button>
          <Button onClick={onClose} autoFocus>{t('newSale')}</Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
