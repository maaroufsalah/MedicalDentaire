'use client';

import { useQueryClient } from '@tanstack/react-query';
import { useTranslations } from 'next-intl';
import { useState } from 'react';
import { WarehouseSelect } from '@/components/stock/selects';
import { useWarehouses } from '@/components/stock/use-warehouses';
import { Button } from '@/components/ui/button';
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { Label } from '@/components/ui/label';
import { useRouter } from '@/i18n/navigation';
import { api } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';

/** Converts a quote into a draft order; the warehouse it will ship from is chosen here. */
export function ConvertQuoteDialog({ quoteId, onClose }: { quoteId: string; onClose: () => void }) {
  const t = useTranslations('sales');
  const tc = useTranslations('common');
  const router = useRouter();
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const { defaultWarehouse } = useWarehouses();
  const [warehouse, setWarehouse] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const warehouseId = warehouse ?? defaultWarehouse?.id ?? null;

  const convert = async () => {
    setBusy(true);
    try {
      const order = await api.post<{ id: string }>(`/sales/quotes/${quoteId}/convert`, { warehouseId });
      await queryClient.invalidateQueries({ queryKey: ['/sales/quotes'] });
      await queryClient.invalidateQueries({ queryKey: ['/sales/orders'] });
      router.push(`/sales/orders/${order.id}`);
    } catch (e) {
      onError(e);
      setBusy(false);
    }
  };

  return (
    <Dialog open onOpenChange={(open) => !open && onClose()}>
      <DialogContent className="sm:max-w-md">
        <DialogHeader>
          <DialogTitle>{t('quotes.convert')}</DialogTitle>
          <DialogDescription>{t('quotes.convertHint')}</DialogDescription>
        </DialogHeader>
        <div className="flex flex-col gap-2"><Label>{t('warehouse')}</Label><WarehouseSelect value={warehouseId} onChange={setWarehouse} className="w-full" /></div>
        <DialogFooter>
          <Button variant="outline" onClick={onClose}>{tc('cancel')}</Button>
          <Button disabled={busy || !warehouseId} onClick={convert}>{t('quotes.convert')}</Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
