'use client';

import { Grid3x3, Plus, X } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useState } from 'react';
import { Button } from '@/components/ui/button';
import { Dialog, DialogContent, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';

export type Attributes = Record<string, string>;

/**
 * Free attributes of one variant (size, colour, length, flavour… — whatever the sector needs): an ordered list of
 * name / value pairs. Edited as rows so the order typed is kept; empty names are dropped on change.
 */
export function VariantAttributes({ value, onChange, readOnly }: { value: Attributes | null | undefined; onChange: (next: Attributes | null) => void; readOnly?: boolean }) {
  const t = useTranslations('products.attributes');
  const [rows, setRows] = useState<[string, string][]>(() => Object.entries(value ?? {}));

  const push = (next: [string, string][]) => {
    setRows(next);
    const kept = next.filter(([k]) => k.trim() !== '');
    onChange(kept.length ? Object.fromEntries(kept.map(([k, v]) => [k.trim(), v.trim()])) : null);
  };

  if (readOnly && rows.length === 0) return null;
  return (
    <div className="flex w-full flex-wrap items-center gap-2">
      <span className="text-muted-foreground text-xs">{t('title')}</span>
      {rows.map(([k, v], i) => (
        <div key={i} className="bg-muted/50 flex items-center gap-1 rounded-md border p-1">
          <Input aria-label={t('name')} placeholder={t('namePlaceholder')} value={k} disabled={readOnly} className="h-7 w-28"
            onChange={(e) => push(rows.map((r, j) => (j === i ? [e.target.value, r[1]] : r)))} />
          <Input aria-label={t('value')} placeholder={t('valuePlaceholder')} value={v} disabled={readOnly} className="h-7 w-28"
            onChange={(e) => push(rows.map((r, j) => (j === i ? [r[0], e.target.value] : r)))} />
          {!readOnly && (
            <Button type="button" variant="ghost" size="icon" className="size-7" aria-label={t('remove')} onClick={() => push(rows.filter((_, j) => j !== i))}>
              <X className="size-3.5" />
            </Button>
          )}
        </div>
      ))}
      {!readOnly && (
        <Button type="button" variant="ghost" size="sm" className="h-7" onClick={() => push([...rows, ['', '']])}>
          <Plus className="size-3.5" />{t('add')}
        </Button>
      )}
    </div>
  );
}

export type GridVariant = { sku: string; name: string; attributes: Attributes };

const split = (text: string) => [...new Set(text.split(/[,;\n]/).map((s) => s.trim()).filter(Boolean))];
const skuPart = (s: string) => s.normalize('NFD').replace(/[̀-ͯ]/g, '').replace(/[^A-Za-z0-9]+/g, '').toUpperCase();

/**
 * Builds every combination of up to two attributes (e.g. size × colour) at once. SKUs derive from the base SKU so the
 * user only types the values; combinations that already exist (same attributes) are skipped by the caller.
 */
export function VariantGridDialog({ baseSku, onGenerate }: { baseSku: () => string; onGenerate: (variants: GridVariant[]) => void }) {
  const t = useTranslations('products.grid');
  const [open, setOpen] = useState(false);
  const [first, setFirst] = useState({ name: '', values: '' });
  const [second, setSecond] = useState({ name: '', values: '' });

  const a = split(first.values);
  const b = second.name.trim() ? split(second.values) : [];
  const count = a.length * Math.max(b.length, 1);
  const generate = () => {
    // Read when generating: the SKU may have been typed after this dialog was first rendered.
    const base = skuPart(baseSku()) || 'ART';
    const out: GridVariant[] = [];
    for (const x of a) {
      for (const y of b.length ? b : [null]) {
        const attributes: Attributes = { [first.name.trim()]: x };
        if (y !== null) attributes[second.name.trim()] = y;
        out.push({ sku: [base, skuPart(x), y !== null ? skuPart(y) : null].filter(Boolean).join('-'), name: y !== null ? `${x} / ${y}` : x, attributes });
      }
    }
    onGenerate(out);
    setOpen(false);
  };

  return (
    <>
      <Button type="button" variant="outline" size="sm" onClick={() => setOpen(true)}><Grid3x3 className="size-4" />{t('open')}</Button>
      <Dialog open={open} onOpenChange={setOpen}>
        <DialogContent>
          <DialogHeader><DialogTitle>{t('title')}</DialogTitle></DialogHeader>
          <p className="text-muted-foreground text-sm">{t('hint')}</p>
          {[{ s: first, set: setFirst, n: 1 }, { s: second, set: setSecond, n: 2 }].map(({ s, set, n }) => (
            <div key={n} className="grid gap-2 sm:grid-cols-[10rem_1fr]">
              <div className="grid gap-1">
                <Label htmlFor={`grid-name-${n}`}>{t('attribute', { n })}</Label>
                <Input id={`grid-name-${n}`} placeholder={t(n === 1 ? 'namePlaceholder1' : 'namePlaceholder2')} value={s.name} onChange={(e) => set({ ...s, name: e.target.value })} />
              </div>
              <div className="grid gap-1">
                <Label htmlFor={`grid-values-${n}`}>{t('values')}</Label>
                <Input id={`grid-values-${n}`} placeholder={t(n === 1 ? 'valuesPlaceholder1' : 'valuesPlaceholder2')} value={s.values} onChange={(e) => set({ ...s, values: e.target.value })} />
              </div>
            </div>
          ))}
          <p className="text-sm">{t('count', { count })}</p>
          <DialogFooter>
            <Button type="button" variant="outline" onClick={() => setOpen(false)}>{t('cancel')}</Button>
            <Button type="button" disabled={!first.name.trim() || a.length === 0 || count > 200} onClick={generate}>{t('generate')}</Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </>
  );
}
