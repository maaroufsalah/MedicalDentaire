'use client';

import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { PackageSearch } from 'lucide-react';
import { useLocale, useTranslations } from 'next-intl';
import { initials } from '@/components/site/brand-mark';
import { Skeleton } from '@/components/ui/skeleton';
import { api, type Paged } from '@/lib/api-client';
import { useFormat } from '@/lib/format';
import { cn } from '@/lib/utils';
import { priceTtc, type PosCategory, type PosTile } from './types';

/** Category tabs of the grid ("Tout" first), scrollable sideways on a narrow till. */
export function CategoryTabs({ categories, value, onChange }: { categories: PosCategory[]; value: string | null; onChange: (id: string | null) => void }) {
  const t = useTranslations('pos.grid');
  const locale = useLocale();
  const tabs = [{ id: null as string | null, label: t('all') }, ...categories.map((c) => ({ id: c.id as string | null, label: locale === 'ar' && c.nameAr ? c.nameAr : c.name }))];
  return (
    <div role="tablist" aria-label={t('categories')} className="flex gap-2 overflow-x-auto pb-1">
      {tabs.map((tab) => (
        <button key={tab.id ?? 'all'} type="button" role="tab" aria-selected={value === tab.id} onClick={() => onChange(tab.id)}
          className={cn('h-11 shrink-0 rounded-lg border px-4 text-sm font-medium transition-colors',
            value === tab.id ? 'bg-primary text-primary-foreground border-primary' : 'bg-card hover:bg-muted')}>
          <bdi>{tab.label}</bdi>
        </button>
      ))}
    </div>
  );
}

/**
 * Product tiles of the register's warehouse: image (or monogram), name, price TTC and stock. A tile with
 * several variants opens the variant picker; a sold-out product is greyed and cannot be added.
 */
export function ProductGrid({ warehouseId, categoryId, search, onPick }: {
  warehouseId: string; categoryId: string | null; search: string; onPick: (tile: PosTile) => void;
}) {
  const t = useTranslations('pos.grid');
  const locale = useLocale();
  const fmt = useFormat();
  const query = useQuery({
    queryKey: ['/cash/pos/products', warehouseId, categoryId, search],
    queryFn: () => api.get<Paged<PosTile>>('/cash/pos/products', { warehouseId, categoryId, q: search || undefined, pageSize: 120 }),
    placeholderData: keepPreviousData,
    staleTime: 15_000,
  });

  if (query.isLoading) {
    return (
      <div className="grid grid-cols-[repeat(auto-fill,minmax(9.5rem,1fr))] gap-3">
        {Array.from({ length: 12 }, (_, i) => <Skeleton key={i} className="h-44 rounded-xl" />)}
      </div>
    );
  }
  const tiles = query.data?.items ?? [];
  if (tiles.length === 0) {
    return (
      <div className="text-muted-foreground flex flex-col items-center gap-2 py-16 text-center text-sm">
        <PackageSearch className="size-8" />
        {search ? t('noMatch', { q: search }) : t('empty')}
      </div>
    );
  }

  return (
    <ul className="grid grid-cols-[repeat(auto-fill,minmax(9.5rem,1fr))] gap-3" aria-label={t('products')}>
      {tiles.map((tile) => {
        const out = tile.available <= 0;
        const name = locale === 'ar' && tile.nameAr ? tile.nameAr : tile.name;
        return (
          <li key={tile.productId}>
            <button type="button" disabled={out} onClick={() => onPick(tile)}
              className={cn('bg-card hover:border-primary focus-visible:ring-ring/50 flex h-full w-full flex-col overflow-hidden rounded-xl border text-start transition-colors outline-none focus-visible:ring-[3px]',
                out && 'cursor-not-allowed opacity-45')}>
              <div className="bg-muted grid aspect-[4/3] w-full place-items-center overflow-hidden">
                {tile.imageFileId ? (
                  // eslint-disable-next-line @next/next/no-img-element -- tenant file served by the API (authenticated, cached)
                  <img src={`/api/files/${tile.imageFileId}`} alt="" loading="lazy" className="size-full object-cover" />
                ) : (
                  <span className="text-muted-foreground text-2xl font-semibold" aria-hidden>{initials(tile.name)}</span>
                )}
              </div>
              <div className="flex flex-1 flex-col gap-1 p-2.5">
                <span className="line-clamp-2 text-sm leading-snug font-medium"><bdi>{name}</bdi></span>
                <span className="mt-auto flex items-end justify-between gap-1">
                  <span className="tabular text-base font-semibold">
                    {tile.variantCount > 1 && <span className="text-muted-foreground me-1 text-xs font-normal">{t('from')}</span>}
                    {fmt.amount(priceTtc(tile.salePriceHt, tile.taxRate))}
                  </span>
                  <span className={cn('tabular text-xs', out ? 'text-destructive' : 'text-muted-foreground')}>
                    {out ? t('soldOut') : t('stock', { qty: fmt.qty(tile.available) })}
                  </span>
                </span>
                {tile.variantCount > 1 && <span className="text-muted-foreground text-xs">{t('variants', { count: tile.variantCount })}</span>}
              </div>
            </button>
          </li>
        );
      })}
    </ul>
  );
}
