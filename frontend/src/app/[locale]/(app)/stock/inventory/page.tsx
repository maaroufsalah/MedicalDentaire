'use client';

import { Plus } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useState } from 'react';
import { PageHeader } from '@/components/layout/page-header';
import { OperationList } from '@/components/stock/operation-list';
import { WarehouseSelect } from '@/components/stock/selects';
import { useWarehouses } from '@/components/stock/use-warehouses';
import { Button } from '@/components/ui/button';
import { Dialog, DialogContent, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { useRouter } from '@/i18n/navigation';
import { api } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';

export default function InventoryPage() {
  const t = useTranslations('stock');
  const tc = useTranslations('common');
  const router = useRouter();
  const onError = useApiErrorHandler();
  const { defaultWarehouse } = useWarehouses();
  const [open, setOpen] = useState(false);
  const [warehouseId, setWarehouseId] = useState<string | null>(null);
  const [scope, setScope] = useState<'Full' | 'Partial'>('Partial');
  const [notes, setNotes] = useState('');

  const start = async () => {
    try {
      const count = await api.post<{ id: string }>('/stock/counts', { warehouseId: warehouseId ?? defaultWarehouse?.id, scope, notes });
      router.push(`/stock/inventory/${count.id}`);
    } catch (e) {
      onError(e);
    }
  };

  return (
    <>
      <PageHeader title={t('inventoryTitle')} description={t('inventoryHint')} actions={<Button size="sm" onClick={() => setOpen(true)}><Plus className="size-4" />{t('newCount')}</Button>} />
      <OperationList endpoint="/stock/counts" href="/stock/inventory" targetLabel={t('scope')} />
      <Dialog open={open} onOpenChange={setOpen}>
        <DialogContent>
          <DialogHeader><DialogTitle>{t('newCount')}</DialogTitle></DialogHeader>
          <div className="flex flex-col gap-4">
            <div className="flex flex-col gap-2"><Label>{t('warehouse')}</Label><WarehouseSelect value={warehouseId ?? defaultWarehouse?.id} onChange={setWarehouseId} className="w-full" /></div>
            <div className="flex flex-col gap-2">
              <Label>{t('scope')}</Label>
              <Select value={scope} onValueChange={(v) => setScope(v as typeof scope)}>
                <SelectTrigger className="w-full"><SelectValue /></SelectTrigger>
                <SelectContent>
                  <SelectItem value="Partial">{t('scopes.Partial')}</SelectItem>
                  <SelectItem value="Full">{t('scopes.Full')}</SelectItem>
                </SelectContent>
              </Select>
              <p className="text-muted-foreground text-xs">{t(`scopeHints.${scope}`)}</p>
            </div>
            <div className="flex flex-col gap-2"><Label>{tc('notes')}</Label><Input value={notes} onChange={(e) => setNotes(e.target.value)} /></div>
          </div>
          <DialogFooter>
            <Button variant="outline" onClick={() => setOpen(false)}>{tc('cancel')}</Button>
            <Button onClick={start}>{t('startCount')}</Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </>
  );
}
