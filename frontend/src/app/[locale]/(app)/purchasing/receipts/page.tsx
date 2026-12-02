'use client';

import { useMutation } from '@tanstack/react-query';
import { PackagePlus } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useState } from 'react';
import { DocumentList } from '@/components/documents/document-list';
import { RemoteSelect } from '@/components/forms/fields';
import { PageHeader } from '@/components/layout/page-header';
import { WarehouseSelect } from '@/components/stock/selects';
import { useWarehouses } from '@/components/stock/use-warehouses';
import { Button } from '@/components/ui/button';
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { useRouter } from '@/i18n/navigation';
import { api } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';
import { useCan } from '@/lib/session';

export default function ReceiptsPage() {
  const t = useTranslations('purchasing');
  const tc = useTranslations('common');
  const can = useCan();
  const router = useRouter();
  const onError = useApiErrorHandler();
  const { defaultWarehouse } = useWarehouses();
  const [open, setOpen] = useState(false);
  const [supplierId, setSupplierId] = useState<string | null>(null);
  const [warehouseId, setWarehouseId] = useState<string | null>(null);
  const [ref, setRef] = useState('');
  const create = useMutation({
    mutationFn: () => api.post<{ id: string }>('/purchasing/receipts', { supplierId, warehouseId: warehouseId ?? defaultWarehouse?.id, supplierDeliveryRef: ref || null }),
    onSuccess: (r) => router.push(`/purchasing/receipts/${r.id}`),
    onError: (e) => onError(e),
  });

  return (
    <>
      <PageHeader title={t('receipts.title')} description={t('receipts.hint')} actions={can('Purchasing.ReceiveWithoutOrder') && (
        <Button size="sm" variant="outline" onClick={() => setOpen(true)}><PackagePlus className="size-4" />{t('receipts.withoutOrder')}</Button>
      )} />
      <DocumentList endpoint="/purchasing/receipts" href="/purchasing/receipts" partnerLabel={t('supplier')} showAmount={false} showProgress progressLabel={t('received')}
        referenceLabel={t('receipts.order')} statuses={['Draft', 'Validated', 'Cancelled']} />
      <Dialog open={open} onOpenChange={setOpen}>
        <DialogContent>
          <DialogHeader>
            <DialogTitle>{t('receipts.withoutOrder')}</DialogTitle>
            <DialogDescription>{t('receipts.withoutOrderHint')}</DialogDescription>
          </DialogHeader>
          <div className="flex flex-col gap-4">
            <div className="flex flex-col gap-2"><Label>{t('supplier')}</Label><RemoteSelect endpoint="/partners/suppliers" value={supplierId} onChange={setSupplierId} toLabel={(r) => String(r.name)} /></div>
            <div className="flex flex-col gap-2"><Label>{t('warehouse')}</Label><WarehouseSelect value={warehouseId ?? defaultWarehouse?.id} onChange={setWarehouseId} className="w-full" /></div>
            <div className="flex flex-col gap-2"><Label>{t('receipts.deliveryRef')}</Label><Input value={ref} onChange={(e) => setRef(e.target.value)} dir="ltr" /></div>
          </div>
          <DialogFooter>
            <Button variant="outline" onClick={() => setOpen(false)}>{tc('cancel')}</Button>
            <Button disabled={!supplierId || create.isPending} onClick={() => create.mutate()}>{tc('create')}</Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </>
  );
}
