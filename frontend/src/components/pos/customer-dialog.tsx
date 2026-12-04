'use client';

import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { BadgeCheck, Search, UserRound } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useState } from 'react';
import { Button } from '@/components/ui/button';
import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { api, type Paged } from '@/lib/api-client';
import { useCan } from '@/lib/session';
import { cn } from '@/lib/utils';
import type { PosCustomer } from './types';

/**
 * Customer of the ticket (F3): search by name, code, ICE or phone. A customer with an ICE can receive an invoice;
 * "Client comptoir" goes back to the anonymous walk-in customer. `requireIce` lists only invoiceable customers.
 */
export function CustomerDialog({ current, requireIce = false, title, onPick, onClose }: {
  current: PosCustomer | null; requireIce?: boolean; title?: string; onPick: (customer: PosCustomer | null) => void; onClose: () => void;
}) {
  const t = useTranslations('pos.customer');
  const can = useCan();
  const [q, setQ] = useState('');
  const allowed = can('Partners.View');
  const query = useQuery({
    queryKey: ['/partners/customers', 'pos', q],
    queryFn: () => api.get<Paged<PosCustomer>>('/partners/customers', { q: q || undefined, pageSize: 30 }),
    enabled: allowed,
    placeholderData: keepPreviousData,
  });
  const rows = (query.data?.items ?? []).filter((c) => !requireIce || c.ice);

  return (
    <Dialog open onOpenChange={(o) => !o && onClose()}>
      <DialogContent className="sm:max-w-xl">
        <DialogHeader>
          <DialogTitle>{title ?? t('title')}</DialogTitle>
          <DialogDescription>{requireIce ? t('iceHint') : t('hint')}</DialogDescription>
        </DialogHeader>
        {!allowed ? (
          <p className="text-muted-foreground text-sm">{t('noRight')}</p>
        ) : (
          <>
            <div className="relative">
              <Search className="text-muted-foreground pointer-events-none absolute start-3 top-1/2 size-4 -translate-y-1/2" />
              <Input autoFocus className="h-12 ps-9 text-base" placeholder={t('search')} value={q} onChange={(e) => setQ(e.target.value)} aria-label={t('search')} />
            </div>
            <ul className="flex max-h-[50vh] flex-col gap-1 overflow-y-auto">
              {!requireIce && (
                <li>
                  <button type="button" onClick={() => onPick(null)}
                    className={cn('hover:bg-muted flex w-full items-center gap-3 rounded-lg border px-3 py-3 text-start', !current && 'border-primary bg-primary-subtle')}>
                    <UserRound className="text-muted-foreground size-5" />
                    <span className="font-medium">{t('walkIn')}</span>
                  </button>
                </li>
              )}
              {rows.map((c) => (
                <li key={c.id}>
                  <button type="button" onClick={() => onPick(c)}
                    className={cn('hover:bg-muted flex w-full items-center gap-3 rounded-lg border px-3 py-3 text-start', current?.id === c.id && 'border-primary bg-primary-subtle')}>
                    <span className="min-w-0 flex-1">
                      <span className="block truncate font-medium"><bdi>{c.name}</bdi></span>
                      <span className="text-muted-foreground font-mono text-xs" dir="ltr">{c.code}</span>
                    </span>
                    {c.ice ? (
                      <span className="text-success flex items-center gap-1 text-xs"><BadgeCheck className="size-4" />{t('ice')} <span className="font-mono" dir="ltr">{c.ice}</span></span>
                    ) : (
                      <span className="text-muted-foreground text-xs">{t('noIce')}</span>
                    )}
                  </button>
                </li>
              ))}
              {query.isSuccess && rows.length === 0 && <li className="text-muted-foreground py-6 text-center text-sm">{t('none')}</li>}
            </ul>
          </>
        )}
        <div className="flex justify-end"><Button variant="outline" onClick={onClose}>{t('cancel')}</Button></div>
      </DialogContent>
    </Dialog>
  );
}
