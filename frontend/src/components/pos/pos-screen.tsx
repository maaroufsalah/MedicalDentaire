'use client';

import { useQuery, useQueryClient } from '@tanstack/react-query';
import {
  BadgePercent, CircleHelp, History, LockOpen, LogOut, Maximize, Minus, PauseCircle, PlayCircle, Plus, RotateCcw, ScanLine, ShoppingCart, Trash2, UserRound, Wallet, X,
} from 'lucide-react';
import { useLocale, useTranslations } from 'next-intl';
import { useSearchParams } from 'next/navigation';
import { useCallback, useEffect, useRef, useState } from 'react';
import { toast } from 'sonner';
import { OpenSessionDialog, type CashRegister } from '@/components/cash/cash-dialogs';
import { StateMessage } from '@/components/data/query-state';
import { documentTotals, lineTotals } from '@/components/documents/lines-editor';
import { useStampDutyRule } from '@/components/payments/stamp-duty';
import { customerPrice } from '@/components/sales/types';
import { AppearanceControl, usePaletteSync } from '@/components/layout/appearance';
import { LocaleSwitcher } from '@/components/layout/locale-switcher';
import { ThemeToggle } from '@/components/layout/theme-toggle';
import { CameraScanner } from '@/components/scan/camera-scanner';
import { initials } from '@/components/site/brand-mark';
import { publicFileUrl } from '@/components/site/types';
import { useScanVariant } from '@/components/stock/use-scan-variant';
import { Button } from '@/components/ui/button';
import { Dialog, DialogContent, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Skeleton } from '@/components/ui/skeleton';
import { Link } from '@/i18n/navigation';
import { api } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';
import { useFormat } from '@/lib/format';
import { invalidateBalances } from '@/lib/query';
import { beep } from '@/lib/scan/feedback';
import { interpretScan, type ScanResult } from '@/lib/scan/gs1';
import { useScanner } from '@/lib/scan/use-scanner';
import { useCan, useSession } from '@/lib/session';
import type { VariantInfo } from '@/lib/types';
import { cn } from '@/lib/utils';
import { CustomerDialog } from './customer-dialog';
import { readHeld, writeHeld } from './held-tickets';
import { KeypadDialog } from './keypad-dialog';
import { PaymentDialog } from './payment-dialog';
import { CategoryTabs, ProductGrid } from './product-grid';
import { receiptPrinter } from './receipt-printer';
import { ReturnDialog } from './return-dialog';
import { SerialDialog } from './serial-dialog';
import { ShortcutsHelp, useShortcuts } from './shortcuts';
import { TicketHistory } from './ticket-history';
import { priceTtc, round2, type CartLine, type HeldTicket, type PosCategory, type PosCustomer, type PosReceipt, type PosSettings, type PosTile, type TicketDetail } from './types';
import { VariantPicker, variantsQuery } from './variant-picker';

const REGISTER_KEY = 'md.pos.register';
const REPRICE_DELAY_MS = 400;

function readRegister() {
  try {
    return localStorage.getItem(REGISTER_KEY);
  } catch {
    return null;
  }
}

/**
 * Full-screen store till. Picks the register (remembered per device), asks to open the drawer when no session
 * is open, then runs the counter: product grid, ticket, payment, returns, history. Cash sessions themselves
 * (open, cash movements, close and difference) stay on their own screens.
 */
export function PosScreen() {
  usePaletteSync();
  const t = useTranslations('pos');
  const tc = useTranslations('common');
  const tcash = useTranslations('cash');
  const can = useCan();
  const queryClient = useQueryClient();
  const registers = useQuery({ queryKey: ['/cash/registers'], queryFn: () => api.get<CashRegister[]>('/cash/registers') });
  const settings = useQuery({ queryKey: ['/cash/pos/settings'], queryFn: () => api.get<PosSettings>('/cash/pos/settings'), staleTime: 60_000 });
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

  if (registers.isLoading || settings.isLoading) return <div className="p-6"><Skeleton className="h-[80dvh] w-full rounded-xl" /></div>;
  if (registers.isError || settings.isError || !settings.data) {
    return <Centered><StateMessage title={tc('loadError')} onRetry={() => { void registers.refetch(); void settings.refetch(); }} /></Centered>;
  }
  if (!register) return <Centered><StateMessage icon={ShoppingCart} title={tcash('registers.empty')} /><ExitLink /></Centered>;

  const picker = active.length > 1 && (
    <Select value={register.id} onValueChange={choose}>
      <SelectTrigger className="h-9 w-48" aria-label={tcash('register')}><SelectValue /></SelectTrigger>
      <SelectContent>{active.map((r) => <SelectItem key={r.id} value={r.id}>{r.name}</SelectItem>)}</SelectContent>
    </Select>
  );

  if (!register.openSessionId) {
    return (
      <Centered>
        <h1 className="sr-only">{t('title')}</h1>
        <div className="bg-card flex max-w-md flex-col items-center gap-4 rounded-2xl border px-8 py-10 text-center">
          <LockOpen className="text-muted-foreground size-10" />
          <div className="text-xl font-semibold">{t('closed')}</div>
          <div className="text-muted-foreground"><bdi>{register.name}</bdi></div>
          {picker}
          <p className="text-muted-foreground text-sm">{can('Cash.Operate') ? t('closedHint') : t('closedNoRight')}</p>
          {can('Cash.Operate') && <Button size="lg" className="h-12" onClick={() => setOpening(true)}><LockOpen className="size-5" />{tcash('registers.openSession')}</Button>}
          <ExitLink />
        </div>
        {opening && <OpenSessionDialog register={register} onClose={() => setOpening(false)} onOpened={() => { setOpening(false); void queryClient.invalidateQueries({ queryKey: ['/cash/registers'] }); }} />}
      </Centered>
    );
  }

  return <Till key={register.openSessionId} register={register} sessionId={register.openSessionId} settings={settings.data} picker={picker} />;
}

function Centered({ children }: { children: React.ReactNode }) {
  return (
    <main className="relative flex min-h-dvh flex-col items-center justify-center gap-4 p-6">
      <div className="absolute end-3 top-3 flex gap-1"><LocaleSwitcher /><ThemeToggle /><AppearanceControl /></div>
      {children}
    </main>
  );
}

function ExitLink({ href = '/dashboard' }: { href?: string }) {
  const t = useTranslations('pos');
  return (
    <Button variant="ghost" asChild>
      <Link href={href}><LogOut className="size-4 rtl:-scale-x-100" />{t('exit')}</Link>
    </Button>
  );
}

type Dialogs = 'help' | 'customer' | 'discount' | 'quantity' | 'held' | 'history' | 'return' | 'pay' | null;

function Till({ register, sessionId, settings, picker }: { register: CashRegister; sessionId: string; settings: PosSettings; picker: React.ReactNode }) {
  const t = useTranslations('pos');
  const fmt = useFormat();
  const locale = useLocale();
  const language = locale === 'ar' ? 'ar' : 'fr';
  const can = useCan();
  const { data: user } = useSession();
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const scanVariant = useScanVariant();
  const stampRule = useStampDutyRule();
  const searchParams = useSearchParams();
  const searchRef = useRef<HTMLInputElement>(null);

  const [lines, setLines] = useState<CartLine[]>([]);
  const [selected, setSelected] = useState<string | null>(null);
  const [customer, setCustomer] = useState<PosCustomer | null>(null);
  const [categoryId, setCategoryId] = useState<string | null>(null);
  const [search, setSearch] = useState('');
  const [debounced, setDebounced] = useState('');
  const [dialog, setDialog] = useState<Dialogs>(null);
  const [askSerial, setAskSerial] = useState<VariantInfo | null>(null);
  const [pickVariants, setPickVariants] = useState<PosTile | null>(null);
  const [returning, setReturning] = useState<TicketDetail | null>(null);
  const [held, setHeld] = useState<HeldTicket[]>(() => readHeld(register.id));
  const [last, setLast] = useState<PosReceipt | null>(null);

  useEffect(() => {
    const timer = setTimeout(() => setDebounced(search.trim()), 250);
    return () => clearTimeout(timer);
  }, [search]);

  const session = useQuery({
    queryKey: ['/cash/sessions', sessionId],
    queryFn: () => api.get<{ number: string }>(`/cash/sessions/${sessionId}`),
    enabled: can('Cash.View'),
  });
  const categories = useQuery({ queryKey: ['/cash/pos/categories'], queryFn: () => api.get<PosCategory[]>('/cash/pos/categories'), staleTime: 60_000 });

  // A return started from the ERP ticket history (?return=<id>) opens here, on the open session.
  const returnId = searchParams.get('return');
  useEffect(() => {
    if (!returnId || !can('Cash.PosReturn')) return;
    api.get<TicketDetail>(`/cash/pos/tickets/${returnId}`).then((ticket) => { setReturning(ticket); setDialog('return'); }, onError);
    // eslint-disable-next-line react-hooks/exhaustive-deps -- once per requested ticket
  }, [returnId]);

  const totals = documentTotals(lines);
  const selectedLine = lines.find((l) => l.variantId === selected) ?? null;

  // Quantity breaks: a quantity change re-resolves the unit price (debounced), on the latest cart and customer.
  const latest = useRef({ lines, customer });
  useEffect(() => {
    latest.current = { lines, customer };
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
      const { lines: cart, customer: forCustomer } = latest.current;
      const line = cart.find((l) => l.variantId === variantId);
      if (!line || line.quantity <= 0) return;
      const quantity = line.quantity;
      const price = await customerPrice(forCustomer?.id ?? null, line.variant, quantity);
      if (latest.current.customer?.id !== forCustomer?.id) return;
      setLines((current) => current.map((l) => (l.variantId === variantId && l.quantity === quantity ? { ...l, unitPriceHt: price } : l)));
    }, REPRICE_DELAY_MS));
  };

  /** One more unit of a serial-tracked product; the same serial twice on the ticket is refused before the server. */
  const addSerial = async (v: VariantInfo, raw: string) => {
    const serial = raw.trim();
    if (!serial) return false;
    if (latest.current.lines.some((l) => l.serials?.includes(serial))) {
      beep('error');
      toast.error(t('serialInCart', { serial }));
      return false;
    }
    const existing = latest.current.lines.find((l) => l.variantId === v.variantId);
    if (existing) {
      const serials = [...(existing.serials ?? []), serial];
      setLines((current) => current.map((l) => (l.variantId === v.variantId ? { ...l, serials, quantity: serials.length } : l)));
      scheduleReprice(v.variantId);
    } else {
      const price = await customerPrice(customer?.id ?? null, v, 1);
      setLines((current) => [...current, { variant: v, variantId: v.variantId, sku: v.sku, description: v.name, quantity: 1, unitPriceHt: price, discountPercent: 0, taxRate: v.taxRate, serials: [serial] }]);
    }
    setSelected(v.variantId);
    return true;
  };

  const add = async (v: VariantInfo, serial?: string) => {
    if (v.trackSerials) {
      if (serial) return addSerial(v, serial);
      setAskSerial(v);
      return true;
    }
    const existing = latest.current.lines.find((l) => l.variantId === v.variantId);
    if (existing) {
      setLines((current) => current.map((l) => (l.variantId === v.variantId ? { ...l, quantity: l.quantity + 1 } : l)));
      scheduleReprice(v.variantId);
    } else {
      const price = await customerPrice(customer?.id ?? null, v, 1);
      setLines((current) => [...current, { variant: v, variantId: v.variantId, sku: v.sku, description: v.name, quantity: 1, unitPriceHt: price, discountPercent: 0, taxRate: v.taxRate }]);
    }
    setSelected(v.variantId);
    return true;
  };

  const setQty = (variantId: string, quantity: number) => {
    setLines((current) => (quantity <= 0 ? current.filter((l) => l.variantId !== variantId) : current.map((l) => (l.variantId === variantId ? { ...l, quantity } : l))));
    if (quantity > 0) scheduleReprice(variantId);
    else if (selected === variantId) setSelected(null);
  };

  const removeSerial = (variantId: string, serial: string) => {
    const line = lines.find((l) => l.variantId === variantId);
    const serials = (line?.serials ?? []).filter((s) => s !== serial);
    setLines((current) => (serials.length === 0 ? current.filter((l) => l.variantId !== variantId) : current.map((l) => (l.variantId === variantId ? { ...l, serials, quantity: serials.length } : l))));
    if (serials.length > 0) scheduleReprice(variantId);
  };

  /** Prices follow the customer's price list; the walk-in customer pays the base sale price. */
  const changeCustomer = async (next: PosCustomer | null) => {
    setCustomer(next);
    setDialog(null);
    const repriced = await Promise.all(latest.current.lines.map(async (l) => ({ ...l, unitPriceHt: await customerPrice(next?.id ?? null, l.variant, l.quantity) })));
    setLines(repriced);
  };

  const reset = useCallback(() => {
    setLines([]);
    setCustomer(null);
    setSelected(null);
  }, []);

  const pickTile = async (tile: PosTile) => {
    if (tile.variantCount > 1) {
      setPickVariants(tile);
      return;
    }
    try {
      const variants = await queryClient.fetchQuery(variantsQuery(tile.productId, register.warehouseId));
      const first = variants[0];
      if (first) await add(first.variant);
    } catch (e) {
      onError(e);
    }
  };

  const onScan = async ({ code, gs1, raw }: ScanResult) => {
    setSearch((s) => (s.trim() === raw.trim() || raw.includes(s.trim()) ? '' : s));
    const hit = await scanVariant({ code, gs1, raw });
    return hit ? add(hit.variant, hit.serial) : false;
  };

  // A scanner burst anywhere on the screen (outside text fields) is a scan; the search box is a scan target too.
  useScanner((r) => void onScan(r), { enabled: dialog === null && !askSerial && !pickVariants });

  const hold = () => {
    if (lines.length === 0) return;
    const next = [...held, { id: crypto.randomUUID(), at: new Date().toISOString(), customer, lines }];
    setHeld(next);
    writeHeld(register.id, next);
    reset();
    toast.success(t('held.done'));
  };

  const recall = (ticket: HeldTicket) => {
    // The ticket in progress takes the recalled one's place on hold, so nothing is lost.
    const rest = held.filter((h) => h.id !== ticket.id);
    const next = lines.length > 0 ? [...rest, { id: crypto.randomUUID(), at: new Date().toISOString(), customer, lines }] : rest;
    setHeld(next);
    writeHeld(register.id, next);
    setLines(ticket.lines);
    setCustomer(ticket.customer);
    setSelected(null);
    setDialog(null);
  };

  const dropHeld = (id: string) => {
    const next = held.filter((h) => h.id !== id);
    setHeld(next);
    writeHeld(register.id, next);
  };

  const applyDiscount = (percent: number, scope?: 'line' | 'ticket') => {
    const value = Math.min(100, Math.max(0, percent));
    setLines((current) => current.map((l) => (scope === 'line' && l.variantId !== selected ? l : { ...l, discountPercent: value })));
    setDialog(null);
  };

  const canPay = lines.length > 0 && totals.ttc > 0;
  const openPay = () => canPay && setDialog('pay');
  const reprintLast = () => last && void receiptPrinter().print({ documentId: last.invoiceId, language }).catch(onError);
  const fullScreen = () => {
    if (document.fullscreenElement) void document.exitFullscreen();
    else void document.documentElement.requestFullscreen?.().catch(() => undefined);
  };

  useShortcuts({
    F1: () => setDialog('help'),
    F2: () => searchRef.current?.focus(),
    F3: () => setDialog('customer'),
    F4: () => lines.length > 0 && setDialog('discount'),
    F5: hold,
    F6: () => held.length > 0 && setDialog('held'),
    F7: () => setDialog('history'),
    F8: () => can('Cash.PosReturn') && setDialog('return'),
    F9: openPay,
    F10: () => selectedLine && !selectedLine.serials && setDialog('quantity'),
    F11: fullScreen,
    F12: reprintLast,
  });

  const name = user?.companyName || user?.tenantName || '';

  return (
    <main className="bg-background flex h-dvh flex-col">
      <header className="bg-card flex h-14 shrink-0 items-center gap-3 border-b px-3">
        <h1 className="sr-only">{t('title')}</h1>
        {user?.logoFileId ? (
          // eslint-disable-next-line @next/next/no-img-element -- public tenant logo served by the API with long-lived cache headers
          <img src={publicFileUrl(user.logoFileId)} alt={name} className="h-8 w-auto max-w-[120px] object-contain" />
        ) : (
          <div className="bg-brand text-primary-foreground grid size-8 shrink-0 place-items-center rounded-lg text-xs font-bold" aria-hidden>{initials(name)}</div>
        )}
        <div className="min-w-0 leading-tight">
          <div className="truncate text-sm font-semibold"><bdi>{register.name}</bdi></div>
          <div className="text-muted-foreground truncate text-xs">
            {session.data && <span className="font-mono" dir="ltr">{session.data.number}</span>}
            {user && <> · <bdi>{user.fullName}</bdi></>}
          </div>
        </div>
        {picker}
        <div className="ms-auto flex items-center gap-1">
          <LocaleSwitcher />
          <ThemeToggle />
          <AppearanceControl />
          <HeaderButton icon={History} label={t('actions.history')} hotkey="F7" onClick={() => setDialog('history')} />
          <HeaderButton icon={Maximize} label={t('actions.fullScreen')} hotkey="F11" onClick={fullScreen} />
          <HeaderButton icon={CircleHelp} label={t('actions.help')} hotkey="F1" onClick={() => setDialog('help')} />
          <Button variant="outline" size="sm" className="h-9" asChild>
            <Link href={`/cash/sessions/${sessionId}`}><LogOut className="size-4 rtl:-scale-x-100" />{t('exit')}</Link>
          </Button>
        </div>
      </header>

      <div className="grid min-h-0 flex-1 grid-cols-1 lg:grid-cols-[minmax(0,1fr)_minmax(22rem,30rem)]">
        <section className="flex min-h-0 flex-col gap-3 p-3" aria-label={t('grid.products')}>
          <div className="flex items-center gap-2">
            <div className="relative flex-1">
              <ScanLine className="text-muted-foreground pointer-events-none absolute start-3 top-1/2 size-5 -translate-y-1/2" />
              <Input ref={searchRef} data-scan-target dir="auto" autoComplete="off" className="h-12 ps-11 text-base" placeholder={t('searchHint')} aria-label={t('searchHint')}
                value={search} onChange={(e) => setSearch(e.target.value)}
                onKeyDown={(e) => {
                  // A typed code + Enter adds the product like a scan; a scanner burst is already handled globally.
                  if (e.key !== 'Enter' || e.defaultPrevented || !search.trim()) return;
                  e.preventDefault();
                  void onScan(interpretScan(search.trim()));
                }} />
              {search && (
                <Button variant="ghost" size="icon" className="absolute end-1 top-1/2 -translate-y-1/2" aria-label={t('clearSearch')} onClick={() => setSearch('')}><X className="size-4" /></Button>
              )}
            </div>
            <CameraScanner onScan={(r) => void onScan(r)} />
          </div>
          <CategoryTabs categories={categories.data ?? []} value={categoryId} onChange={setCategoryId} />
          <div className="min-h-0 flex-1 overflow-y-auto pe-1">
            <ProductGrid warehouseId={register.warehouseId} categoryId={categoryId} search={debounced} onPick={(tile) => void pickTile(tile)} />
          </div>
        </section>

        <aside className="bg-card flex min-h-0 flex-col border-t lg:border-s lg:border-t-0" aria-label={t('ticket.title')}>
          <button type="button" onClick={() => setDialog('customer')} className="hover:bg-muted flex items-center gap-2 border-b px-4 py-3 text-start">
            <UserRound className="text-muted-foreground size-5" />
            <span className="min-w-0 flex-1">
              <span className="block truncate font-medium"><bdi>{customer?.name ?? t('walkIn')}</bdi></span>
              {customer?.ice && <span className="text-muted-foreground font-mono text-xs" dir="ltr">ICE {customer.ice}</span>}
            </span>
            <kbd dir="ltr" className="text-muted-foreground font-mono text-xs">F3</kbd>
          </button>
          <div className="min-h-0 flex-1 overflow-y-auto">
            {lines.length === 0 ? (
              <div className="text-muted-foreground flex h-full flex-col items-center justify-center gap-2 p-8 text-center text-sm">
                <ShoppingCart className="size-10" />
                {t('emptyCart')}
              </div>
            ) : (
              <ul className="divide-y">
                {lines.map((l) => {
                  const lt = lineTotals(l);
                  const isSelected = l.variantId === selected;
                  return (
                    <li key={l.variantId} className={cn('flex flex-col gap-2 px-3 py-2.5', isSelected && 'bg-primary-subtle')} onClick={() => setSelected(l.variantId)}>
                      <div className="flex items-start gap-2">
                        <div className="min-w-0 flex-1">
                          <div className="truncate font-medium"><bdi>{l.description}</bdi></div>
                          <div className="text-muted-foreground text-xs">
                            <span className="font-mono" dir="ltr">{l.sku}</span> · {fmt.amount(priceTtc(l.unitPriceHt, l.taxRate))} {t('perUnitTtc')}
                            {l.discountPercent > 0 && <span className="text-success"> · −{fmt.percent(l.discountPercent)}</span>}
                          </div>
                        </div>
                        <div className="tabular text-end text-lg font-semibold">{fmt.amount(lt.ttc)}</div>
                      </div>
                      <div className="flex items-center gap-1">
                        {l.serials ? (
                          <>
                            <span className="tabular w-10 text-center font-semibold">{fmt.qty(l.quantity)}</span>
                            <Button variant="outline" size="icon" className="size-10" aria-label={t('addSerial')} title={t('addSerial')} onClick={(e) => { e.stopPropagation(); setAskSerial(l.variant); }}><Plus className="size-4" /></Button>
                          </>
                        ) : (
                          <>
                            <Button variant="outline" size="icon" className="size-10" aria-label={t('less')} onClick={(e) => { e.stopPropagation(); setQty(l.variantId, l.quantity - 1); }}><Minus className="size-4" /></Button>
                            <button type="button" className="tabular hover:bg-muted h-10 min-w-12 rounded-md border px-2 text-center text-lg font-semibold" aria-label={t('ticket.quantity')}
                              onClick={(e) => { e.stopPropagation(); setSelected(l.variantId); setDialog('quantity'); }}>{fmt.qty(l.quantity)}</button>
                            <Button variant="outline" size="icon" className="size-10" aria-label={t('more')} onClick={(e) => { e.stopPropagation(); setQty(l.variantId, l.quantity + 1); }}><Plus className="size-4" /></Button>
                          </>
                        )}
                        <Button variant="outline" size="sm" className="ms-auto h-10" onClick={(e) => { e.stopPropagation(); setSelected(l.variantId); setDialog('discount'); }}>
                          <BadgePercent className="size-4" />{t('ticket.lineDiscount')}
                        </Button>
                        <Button variant="ghost" size="icon" className="text-destructive size-10" aria-label={t('ticket.remove')} onClick={(e) => { e.stopPropagation(); setQty(l.variantId, 0); }}><Trash2 className="size-4" /></Button>
                      </div>
                      {l.serials && (
                        <ul className="flex flex-wrap gap-1" aria-label={t('serials')}>
                          {l.serials.map((s) => (
                            <li key={s} className="bg-muted flex items-center gap-1 rounded-md ps-2 text-xs">
                              <span className="font-mono" dir="ltr">{s}</span>
                              <Button variant="ghost" size="icon" className="size-7" aria-label={t('removeSerial', { serial: s })} onClick={(e) => { e.stopPropagation(); removeSerial(l.variantId, s); }}><X className="size-3" /></Button>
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
          <dl className="flex flex-col gap-1 border-t px-4 py-3 text-sm">
            <div className="flex justify-between"><dt className="text-muted-foreground">{t('ticket.totalHt')}</dt><dd className="tabular">{fmt.amount(totals.ht)}</dd></div>
            <div className="flex justify-between"><dt className="text-muted-foreground">{t('ticket.totalTax')}</dt><dd className="tabular">{fmt.amount(totals.tax)}</dd></div>
            <div className="flex items-baseline justify-between gap-2 pt-1">
              <dt className="text-base font-semibold">{t('toPay')}</dt>
              <dd className="tabular text-5xl font-bold tracking-tight">{fmt.money(totals.ttc)}</dd>
            </div>
            <div className="text-muted-foreground text-end text-xs">{t('ticket.items', { count: round2(lines.reduce((s, l) => s + l.quantity, 0)) })}</div>
          </dl>
        </aside>
      </div>

      <footer className="bg-card grid shrink-0 grid-cols-3 gap-2 border-t p-2 sm:grid-cols-6">
        <ActionButton icon={UserRound} label={t('actions.customer')} hotkey="F3" onClick={() => setDialog('customer')} />
        <ActionButton icon={BadgePercent} label={t('actions.discount')} hotkey="F4" disabled={lines.length === 0} onClick={() => setDialog('discount')} />
        <ActionButton icon={PauseCircle} label={t('actions.hold')} hotkey="F5" disabled={lines.length === 0} onClick={hold} />
        <ActionButton icon={PlayCircle} label={t('actions.recall')} hotkey="F6" disabled={held.length === 0} badge={held.length || undefined} onClick={() => setDialog('held')} />
        <ActionButton icon={RotateCcw} label={t('actions.return')} hotkey="F8" disabled={!can('Cash.PosReturn')} onClick={() => setDialog('return')} />
        <Button size="lg" className="h-16 flex-col gap-0.5 text-lg font-semibold" disabled={!canPay} onClick={openPay}>
          <span className="flex items-center gap-2"><Wallet className="size-5" />{t('actions.pay')}</span>
          <kbd dir="ltr" className="text-xs font-normal opacity-80">F9</kbd>
        </Button>
      </footer>

      {dialog === 'help' && <ShortcutsHelp onClose={() => setDialog(null)} />}
      {dialog === 'customer' && <CustomerDialog current={customer} onPick={(c) => void changeCustomer(c)} onClose={() => setDialog(null)} />}
      {dialog === 'discount' && (
        <KeypadDialog title={t('discount.title')} description={t('discount.hint')} suffix="%" max={100}
          initial={selectedLine?.discountPercent ?? 0}
          scopes={selectedLine ? [{ value: 'line', label: t('discount.line') }, { value: 'ticket', label: t('discount.ticket') }] : [{ value: 'ticket', label: t('discount.ticket') }]}
          onConfirm={applyDiscount} onClose={() => setDialog(null)} />
      )}
      {dialog === 'quantity' && selectedLine && (
        <KeypadDialog title={t('ticket.quantity')} description={selectedLine.description} initial={selectedLine.quantity}
          onConfirm={(q) => { setQty(selectedLine.variantId, q); setDialog(null); }} onClose={() => setDialog(null)} />
      )}
      {dialog === 'held' && <HeldDialog held={held} onRecall={recall} onDrop={dropHeld} onClose={() => setDialog(null)} />}
      {dialog === 'history' && (
        <Dialog open onOpenChange={(o) => !o && setDialog(null)}>
          <DialogContent className="max-h-[95dvh] overflow-y-auto sm:max-w-6xl">
            <DialogHeader><DialogTitle>{t('history.title')}</DialogTitle></DialogHeader>
            <TicketHistory onReturn={(ticket) => { setReturning(ticket); setDialog('return'); }} />
          </DialogContent>
        </Dialog>
      )}
      {dialog === 'return' && <ReturnDialog sessionId={sessionId} initial={returning} onClose={() => { setReturning(null); setDialog(null); }} />}
      {dialog === 'pay' && (
        <PaymentDialog sessionId={sessionId} lines={lines} total={totals.ttc} customer={customer} settings={settings} stampRule={stampRule} language={language}
          onClose={() => setDialog(null)}
          onDone={(receipt) => {
            setLast(receipt);
            setDialog(null);
            reset();
            void invalidateBalances(queryClient, '/cash', '/stock');
          }} />
      )}
      {askSerial && <SerialDialog variant={askSerial} onClose={() => setAskSerial(null)} onSerial={async (serial) => { const ok = await addSerial(askSerial, serial); if (ok) setAskSerial(null); return ok; }} />}
      {pickVariants && (
        <VariantPicker tile={pickVariants} warehouseId={register.warehouseId} onClose={() => setPickVariants(null)}
          onPick={(v) => { setPickVariants(null); void add(v); }} />
      )}
    </main>
  );
}

function HeaderButton({ icon: Icon, label, hotkey, onClick }: { icon: typeof History; label: string; hotkey: string; onClick: () => void }) {
  return (
    <Button variant="ghost" size="sm" className="h-9" onClick={onClick} title={`${label} (${hotkey})`}>
      <Icon className="size-4" /><span className="hidden xl:inline">{label}</span>
    </Button>
  );
}

function ActionButton({ icon: Icon, label, hotkey, onClick, disabled, badge }: {
  icon: typeof History; label: string; hotkey: string; onClick: () => void; disabled?: boolean; badge?: number;
}) {
  return (
    <Button variant="outline" className="relative h-16 flex-col gap-0.5" disabled={disabled} onClick={onClick}>
      <span className="flex items-center gap-2 text-sm font-medium"><Icon className="size-5" />{label}</span>
      <kbd dir="ltr" className="text-muted-foreground text-xs font-normal">{hotkey}</kbd>
      {badge != null && <span className="bg-primary text-primary-foreground tabular absolute end-2 top-2 grid size-5 place-items-center rounded-full text-xs">{badge}</span>}
    </Button>
  );
}

function HeldDialog({ held, onRecall, onDrop, onClose }: { held: HeldTicket[]; onRecall: (h: HeldTicket) => void; onDrop: (id: string) => void; onClose: () => void }) {
  const t = useTranslations('pos.held');
  const tc = useTranslations('common');
  const fmt = useFormat();
  return (
    <Dialog open onOpenChange={(o) => !o && onClose()}>
      <DialogContent className="sm:max-w-lg">
        <DialogHeader><DialogTitle>{t('title')}</DialogTitle></DialogHeader>
        {held.length === 0 ? <p className="text-muted-foreground text-sm">{t('empty')}</p> : (
          <ul className="flex flex-col gap-2">
            {held.map((h) => (
              <li key={h.id} className="flex items-center gap-2 rounded-lg border p-2">
                <button type="button" className="hover:bg-muted flex min-w-0 flex-1 flex-col items-start rounded-md px-2 py-1 text-start" onClick={() => onRecall(h)}>
                  <span className="font-medium"><bdi>{h.customer?.name ?? t('walkIn')}</bdi></span>
                  <span className="text-muted-foreground text-xs">{fmt.dateTime(h.at)} · {t('lines', { count: h.lines.length })} · <span className="tabular">{fmt.money(documentTotals(h.lines).ttc)}</span></span>
                </button>
                <Button variant="ghost" size="icon" className="text-destructive" aria-label={tc('delete')} onClick={() => onDrop(h.id)}><Trash2 className="size-4" /></Button>
              </li>
            ))}
          </ul>
        )}
      </DialogContent>
    </Dialog>
  );
}
