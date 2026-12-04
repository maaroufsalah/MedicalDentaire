'use client';

import { useQuery } from '@tanstack/react-query';
import { useTranslations } from 'next-intl';
import { StateMessage } from '@/components/data/query-state';
import { Button } from '@/components/ui/button';
import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { Skeleton } from '@/components/ui/skeleton';
import { api } from '@/lib/api-client';
import { useFormat } from '@/lib/format';
import type { VariantInfo } from '@/lib/types';
import { cn } from '@/lib/utils';
import { priceTtc, type PosTile, type PosVariant } from './types';

export function variantsQuery(productId: string, warehouseId: string) {
  return {
    queryKey: ['/cash/pos/products', productId, 'variants', warehouseId],
    queryFn: () => api.get<PosVariant[]>(`/cash/pos/products/${productId}/variants`, { warehouseId }),
    staleTime: 15_000,
  };
}

/** Attribute names in order of first appearance (size, colour, shade… whatever the sector uses). */
function axesOf(variants: PosVariant[]) {
  const names: string[] = [];
  for (const v of variants) for (const k of Object.keys(v.attributes)) if (!names.includes(k)) names.push(k);
  return names;
}

function valuesOf(variants: PosVariant[], axis: string) {
  const values: string[] = [];
  for (const v of variants) {
    const value = v.attributes[axis];
    if (value != null && !values.includes(value)) values.push(value);
  }
  return values;
}

/**
 * Variant choice of a product: a grid when the variants have two attributes (e.g. size × colour), a row for one,
 * a list of labels otherwise. Each cell shows its price and the stock of the register's warehouse; sold-out
 * combinations are greyed and cannot be picked.
 */
export function VariantPicker({ tile, warehouseId, onPick, onClose }: {
  tile: PosTile; warehouseId: string; onPick: (variant: VariantInfo) => void; onClose: () => void;
}) {
  const t = useTranslations('pos.variants');
  const tc = useTranslations('common');
  const fmt = useFormat();
  const query = useQuery(variantsQuery(tile.productId, warehouseId));
  const variants = query.data ?? [];
  const axes = axesOf(variants);

  const cell = (v: PosVariant | undefined, caption: string, key: string) => {
    if (!v) return <div key={key} className="bg-muted/40 rounded-lg border border-dashed" aria-hidden />;
    const out = v.available <= 0;
    return (
      <Button key={key} type="button" variant="outline" disabled={out} onClick={() => onPick(v.variant)}
        className={cn('flex h-auto min-h-16 flex-col items-center gap-0.5 whitespace-normal px-2 py-2', out && 'opacity-40')}
        aria-label={`${caption} · ${out ? t('soldOut') : t('inStock', { qty: fmt.qty(v.available) })}`}>
        <span className="text-sm font-semibold"><bdi>{caption}</bdi></span>
        <span className="tabular text-muted-foreground text-xs">{fmt.amount(priceTtc(v.variant.salePrice, v.variant.taxRate))}</span>
        <span className={cn('tabular text-xs', out ? 'text-destructive' : 'text-success')}>{out ? t('soldOut') : fmt.qty(v.available)}</span>
      </Button>
    );
  };

  let body: React.ReactNode;
  if (query.isLoading) body = <Skeleton className="h-48 w-full" />;
  else if (query.isError) body = <StateMessage title={tc('loadError')} onRetry={() => void query.refetch()} />;
  else if (axes.length === 2) {
    const [rowAxis, colAxis] = axes as [string, string];
    const rows = valuesOf(variants, rowAxis);
    const cols = valuesOf(variants, colAxis);
    body = (
      <div className="overflow-x-auto">
        <div className="grid gap-2" style={{ gridTemplateColumns: `minmax(4rem,auto) repeat(${cols.length}, minmax(5.5rem, 1fr))` }}>
          <div className="text-muted-foreground self-end text-xs"><bdi>{rowAxis}</bdi> / <bdi>{colAxis}</bdi></div>
          {cols.map((c) => <div key={c} className="text-center text-sm font-medium"><bdi>{c}</bdi></div>)}
          {rows.map((r) => (
            <div key={r} className="contents">
              <div className="self-center text-sm font-medium"><bdi>{r}</bdi></div>
              {cols.map((c) => cell(variants.find((v) => v.attributes[rowAxis] === r && v.attributes[colAxis] === c), `${r} · ${c}`, `${r}|${c}`))}
            </div>
          ))}
        </div>
      </div>
    );
  } else {
    const axis = axes.length === 1 ? axes[0]! : null;
    body = (
      <div className="grid grid-cols-[repeat(auto-fill,minmax(7rem,1fr))] gap-2">
        {variants.map((v) => cell(v, (axis ? v.attributes[axis] : null) ?? v.label ?? v.variant.sku, v.variant.variantId))}
      </div>
    );
  }

  return (
    <Dialog open onOpenChange={(o) => !o && onClose()}>
      <DialogContent className="sm:max-w-3xl">
        <DialogHeader>
          <DialogTitle><bdi>{tile.name}</bdi></DialogTitle>
          <DialogDescription>{t('hint')}</DialogDescription>
        </DialogHeader>
        {body}
      </DialogContent>
    </Dialog>
  );
}
