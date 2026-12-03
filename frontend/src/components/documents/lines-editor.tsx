'use client';

import { Trash2 } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useEffect, useRef } from 'react';
import { RemoteSelect } from '@/components/forms/fields';
import { ScanInput } from '@/components/scan/scan-input';
import { useScanVariant } from '@/components/stock/use-scan-variant';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Table, TableBody, TableCell, TableFooter, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import { useFormat } from '@/lib/format';
import type { VariantInfo } from '@/lib/types';

export type EditLine = { id?: string | null; variantId: string; sku: string; description: string; quantity: number; unitPriceHt: number; discountPercent: number; taxRate: number; processed?: number;
  /** true once the user typed the unit price: quantity changes then keep it. undefined = loaded line, not known yet. */
  priceManual?: boolean;
  /** Quantity the current unit price was resolved for (quantity breaks). */
  pricedQty?: number;
};

const REPRICE_DELAY_MS = 400;

const round2 = (n: number) => Math.round((n + Number.EPSILON) * 100) / 100;

/** Same rounding as the backend (line HT rounded, then VAT on the rounded HT). */
export function lineTotals(l: EditLine) {
  const ht = round2(l.quantity * l.unitPriceHt * (1 - l.discountPercent / 100));
  const tax = round2((ht * l.taxRate) / 100);
  return { ht, tax, ttc: round2(ht + tax) };
}

/** Which rule a line breaks (same as the API: quantity > 0, price ≥ 0, discount 0–100), or null. */
export function lineProblem(l: EditLine): 'quantityPositive' | 'nonNegative' | 'percent' | null {
  if (!(l.quantity > 0)) return 'quantityPositive';
  if (l.unitPriceHt < 0) return 'nonNegative';
  if (l.discountPercent < 0 || l.discountPercent > 100) return 'percent';
  return null;
}

export function documentTotals(lines: EditLine[]) {
  return lines.reduce((acc, l) => {
    const t = lineTotals(l);
    return { ht: round2(acc.ht + t.ht), tax: round2(acc.tax + t.tax), ttc: round2(acc.ttc + t.ttc) };
  }, { ht: 0, tax: 0, ttc: 0 });
}

/**
 * Priced lines for orders, quotes and invoices. Add by scan or by picker; the unit price comes from
 * `priceFor` (purchase price, customer price list...). Read-only once the document is locked.
 * With `repriceFor`, a quantity change re-resolves the unit price (quantity breaks) unless the user
 * typed the price on that line.
 */
export function LinesEditor({ lines, onChange, readOnly, priceFor, repriceFor, processedLabel }: {
  lines: EditLine[]; onChange: (lines: EditLine[]) => void; readOnly?: boolean; priceFor: (v: VariantInfo, qty: number) => Promise<number> | number;
  repriceFor?: (variantId: string, qty: number) => Promise<number | null>; processedLabel?: string;
}) {
  const t = useTranslations('documents');
  const tc = useTranslations('common');
  const fmt = useFormat();
  const scanVariant = useScanVariant();

  // The debounced re-pricing resolves after more edits may have happened: it works on the latest lines.
  const latest = useRef({ lines, onChange, repriceFor });
  useEffect(() => {
    latest.current = { lines, onChange, repriceFor };
  });
  const timers = useRef(new Map<number, ReturnType<typeof setTimeout>>());
  useEffect(() => {
    const pending = timers.current;
    return () => pending.forEach(clearTimeout);
  }, []);

  const reprice = async (i: number) => {
    const { lines: current, repriceFor: resolve } = latest.current;
    const line = current[i];
    if (!resolve || !line || line.priceManual) return;
    const { variantId, quantity } = line;
    let manual = false;
    if (line.priceManual === undefined) {
      // A saved line: its price is automatic only if it is still the list price for the quantity it was saved with.
      const before = await resolve(variantId, line.pricedQty ?? quantity);
      manual = before === null || before !== line.unitPriceHt;
    }
    const price = manual ? null : await resolve(variantId, quantity);
    const now = latest.current;
    const target = now.lines[i];
    if (!target || target.variantId !== variantId || target.quantity !== quantity || target.priceManual) return;
    if (manual) now.onChange(now.lines.map((l, j) => (j === i ? { ...l, priceManual: true } : l)));
    else if (price !== null) now.onChange(now.lines.map((l, j) => (j === i ? { ...l, unitPriceHt: price, priceManual: false, pricedQty: quantity } : l)));
  };

  const scheduleReprice = (i: number) => {
    if (!repriceFor) return;
    const previous = timers.current.get(i);
    if (previous) clearTimeout(previous);
    timers.current.set(i, setTimeout(() => {
      timers.current.delete(i);
      void reprice(i);
    }, REPRICE_DELAY_MS));
  };

  const add = async (v: VariantInfo) => {
    const existing = lines.findIndex((l) => l.variantId === v.variantId && !l.id);
    if (existing >= 0) {
      onChange(lines.map((l, i) => (i === existing ? { ...l, quantity: l.quantity + 1 } : l)));
      scheduleReprice(existing);
      return;
    }
    const price = await priceFor(v, 1);
    onChange([...lines, { variantId: v.variantId, sku: v.sku, description: v.name, quantity: 1, unitPriceHt: price, discountPercent: 0, taxRate: v.taxRate, priceManual: false, pricedQty: 1 }]);
  };
  const update = (i: number, patch: Partial<EditLine>) => onChange(lines.map((l, j) => (j === i ? { ...l, ...patch } : l)));
  const setQuantity = (i: number, quantity: number) => {
    const line = lines[i];
    if (!line) return;
    // Remember the quantity a saved line was priced for, before its first quantity change.
    update(i, { quantity, pricedQty: line.pricedQty ?? line.quantity });
    scheduleReprice(i);
  };
  const num = (v: string) => Number(v.replace(',', '.')) || 0;
  const totals = documentTotals(lines);

  return (
    <div className="flex flex-col gap-3">
      {!readOnly && (
        <div className="flex flex-col gap-2 lg:flex-row">
          <ScanInput className="flex-1" autoFocus={false} placeholder={t('scanToAdd')} onScan={async (r) => { const hit = await scanVariant(r); if (hit) await add(hit.variant); return !!hit; }} />
          <div className="lg:w-96"><RemoteSelect endpoint="/catalog/variants" value={null} placeholder={t('addProduct')} toLabel={(r) => `${r.name} · ${r.sku}`} onChange={(_, r) => r && void add(r as unknown as VariantInfo)} /></div>
        </div>
      )}
      <div className="bg-card overflow-x-auto rounded-xl border">
        <Table>
          <TableHeader>
            <TableRow className="bg-muted/50">
              <TableHead>{t('product')}</TableHead>
              <TableHead className="w-24 text-end">{t('quantity')}</TableHead>
              {processedLabel && <TableHead className="w-24 text-end">{processedLabel}</TableHead>}
              <TableHead className="w-32 text-end">{t('unitPrice')}</TableHead>
              <TableHead className="w-24 text-end">{t('discount')}</TableHead>
              <TableHead className="w-20 text-end">{t('vat')}</TableHead>
              <TableHead className="w-32 text-end">{t('totalHt')}</TableHead>
              {!readOnly && <TableHead className="w-10" />}
            </TableRow>
          </TableHeader>
          <TableBody>
            {lines.map((l, i) => (
              <TableRow key={l.id ?? `${l.variantId}-${i}`}>
                <TableCell>
                  {readOnly ? <div>{l.description}</div> : <Input className="h-8" value={l.description} onChange={(e) => update(i, { description: e.target.value })} />}
                  <div className="text-muted-foreground mt-0.5 font-mono text-xs" dir="ltr">{l.sku}</div>
                </TableCell>
                <TableCell className="text-end">
                  {readOnly ? fmt.qty(l.quantity) : <Input id={`line-qty-${i}`} className="tabular h-8 text-end" dir="ltr" inputMode="decimal" aria-invalid={!(l.quantity > 0)} value={l.quantity} onChange={(e) => setQuantity(i, num(e.target.value))} />}
                </TableCell>
                {processedLabel && <TableCell className="tabular text-end">{fmt.qty(l.processed ?? 0)}</TableCell>}
                <TableCell className="text-end">
                  {readOnly ? fmt.amount(l.unitPriceHt) : <Input className="tabular h-8 text-end" dir="ltr" inputMode="decimal" value={l.unitPriceHt} onChange={(e) => update(i, { unitPriceHt: Math.max(0, num(e.target.value)), priceManual: true })} />}
                </TableCell>
                <TableCell className="text-end">
                  {readOnly ? `${l.discountPercent} %` : <Input className="tabular h-8 text-end" dir="ltr" inputMode="decimal" value={l.discountPercent} onChange={(e) => update(i, { discountPercent: Math.max(0, Math.min(100, num(e.target.value))) })} />}
                </TableCell>
                <TableCell className="tabular text-end">{l.taxRate} %</TableCell>
                <TableCell className="tabular text-end font-medium">{fmt.amount(lineTotals(l).ht)}</TableCell>
                {!readOnly && (
                  <TableCell>
                    <Button variant="ghost" size="icon" className="text-destructive size-8" onClick={() => onChange(lines.filter((_, j) => j !== i))} aria-label={tc('delete')}><Trash2 className="size-4" /></Button>
                  </TableCell>
                )}
              </TableRow>
            ))}
            {lines.length === 0 && <TableRow><TableCell colSpan={8} className="text-muted-foreground h-20 text-center">{t('noLines')}</TableCell></TableRow>}
          </TableBody>
          <TableFooter>
            <TotalRow label={t('totalHt')} value={fmt.amount(totals.ht)} span={processedLabel ? 6 : 5} />
            <TotalRow label={t('totalTax')} value={fmt.amount(totals.tax)} span={processedLabel ? 6 : 5} />
            <TotalRow label={t('totalTtc')} value={fmt.money(totals.ttc)} span={processedLabel ? 6 : 5} strong />
          </TableFooter>
        </Table>
      </div>
    </div>
  );
}

function TotalRow({ label, value, span, strong }: { label: string; value: string; span: number; strong?: boolean }) {
  return (
    <TableRow className="hover:bg-transparent">
      <TableCell colSpan={span} className="text-muted-foreground text-end text-sm">{label}</TableCell>
      <TableCell className={strong ? 'tabular text-end text-base font-semibold' : 'tabular text-end'}>{value}</TableCell>
      <TableCell />
    </TableRow>
  );
}
