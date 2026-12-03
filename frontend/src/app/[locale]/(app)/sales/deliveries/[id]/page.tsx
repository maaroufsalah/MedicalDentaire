'use client';

import { useQuery, useQueryClient } from '@tanstack/react-query';
import { ArrowLeft, CheckCircle2, Receipt, Truck, XCircle } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { use, useState } from 'react';
import { toast } from 'sonner';
import { useConfirm } from '@/components/data/confirm';
import { QueryState } from '@/components/data/query-state';
import { StatusBadge, statusTone } from '@/components/data/status-badge';
import { PrintButton } from '@/components/documents/print-button';
import { Progress } from '@/components/documents/progress';
import { PageHeader } from '@/components/layout/page-header';
import { PermissionGate } from '@/components/layout/permission-gate';
import { CustomerCreditSummary, useCreditLimitGuard } from '@/components/sales/credit-limit';
import { ScanInput } from '@/components/scan/scan-input';
import { useScanVariant } from '@/components/stock/use-scan-variant';
import { Button } from '@/components/ui/button';
import { Card, CardContent } from '@/components/ui/card';
import { Input } from '@/components/ui/input';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import { Link, useRouter } from '@/i18n/navigation';
import { api } from '@/lib/api-client';
import { invalidateAreas } from '@/lib/query';
import { useApiErrorHandler } from '@/lib/errors';
import { useFormat } from '@/lib/format';
import { beep } from '@/lib/scan/feedback';
import { useCan } from '@/lib/session';
import { cn } from '@/lib/utils';

type Line = {
  id: string; salesOrderLineId: string; variantId: string; sku: string; name: string; ordered: number; quantity: number; pickedQuantity: number;
  locationId: string; locationCode: string; lotId: string | null; lotNumber: string | null; expiryDate: string | null; serials: string[]; trackSerials: boolean;
};
type Delivery = { id: string; number: string; salesOrderId: string; orderNumber: string; customerId: string; customerName: string; warehouseId: string; deliveryDate: string; status: string; notes: string | null; lines: Line[] };

export default function DeliveryPage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  const query = useQuery({ queryKey: ['/sales/deliveries', id], queryFn: () => api.get<Delivery>(`/sales/deliveries/${id}`) });
  return (
    <PermissionGate permission="Sales.View">
      <QueryState query={query}>{(d) => <DeliveryView delivery={d} />}</QueryState>
    </PermissionGate>
  );
}

/**
 * Picking by scan: lines are proposed FEFO (reserved stock first). Each scan picks one unit; a GS1
 * code with another lot switches the line to the lot physically in hand. Validation posts the stock
 * exits and updates the order.
 */
function DeliveryView({ delivery }: { delivery: Delivery }) {
  const t = useTranslations('sales');
  const tc = useTranslations('common');
  const td = useTranslations('documents');
  const tl = useTranslations('deliveries.actions');
  const fmt = useFormat();
  const can = useCan();
  const router = useRouter();
  const confirm = useConfirm();
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const scanVariant = useScanVariant();
  const { guard, dialog: creditDialog } = useCreditLimitGuard();
  const [busy, setBusy] = useState(false);
  const key = ['/sales/deliveries', delivery.id];
  const draft = delivery.status === 'Draft';
  const canDeliver = draft && can('Sales.Deliver');
  const total = delivery.lines.reduce((s, l) => s + l.quantity, 0);
  const picked = delivery.lines.reduce((s, l) => s + Math.min(l.pickedQuantity, l.quantity), 0);
  const set = (d: Delivery) => queryClient.setQueryData(key, d);

  const onScan = async (scan: Parameters<typeof scanVariant>[0]) => {
    const hit = await scanVariant(scan);
    if (!hit) return false;
    try {
      set(await api.post<Delivery>(`/sales/deliveries/${delivery.id}/pick`, { variantId: hit.variant.variantId, lotNumber: hit.lot ?? null, serial: hit.serial ?? null }));
      return true;
    } catch (e) {
      beep('error');
      onError(e);
      return false;
    }
  };

  const saveLines = async (lines: Line[]) => {
    try {
      set(await api.put<Delivery>(`/sales/deliveries/${delivery.id}`, {
        deliveryDate: delivery.deliveryDate, notes: delivery.notes,
        lines: lines.filter((l) => l.quantity > 0).map((l) => ({ id: l.id, salesOrderLineId: l.salesOrderLineId, quantity: l.quantity, locationId: l.locationId, lotId: l.lotId, serials: l.serials })),
      }));
      return true;
    } catch (e) {
      onError(e);
      return false;
    }
  };

  const validate = async () => {
    // A started but incomplete picking: deliver what was actually picked rather than the proposal.
    if (picked > 0 && picked < total) {
      if (!(await confirm({ title: t('deliveries.partialTitle'), description: t('deliveries.partialHint', { picked: fmt.qty(picked), total: fmt.qty(total) }) }))) return;
      if (!(await saveLines(delivery.lines.map((l) => ({ ...l, quantity: Math.min(l.pickedQuantity, l.quantity) }))))) return;
    } else if (!(await confirm({ title: t('deliveries.confirmValidate'), description: t('deliveries.validateHint') }))) {
      return;
    }
    setBusy(true);
    try {
      // Refused beyond the customer's credit limit (unless its order was forced): the dialog offers the override.
      const validated = await guard((reason) => api.post<Delivery>(`/sales/deliveries/${delivery.id}/validate`, reason ? { creditOverrideReason: reason } : undefined));
      if (!validated) return;
      set(validated);
      // Stock went out and reservations were released.
      await invalidateAreas(queryClient, '/sales/deliveries', '/sales/orders', '/sales/customers', '/stock', '/deliveries');
      beep('ok');
      toast.success(td('statuses.Validated'));
    } catch (e) {
      onError(e);
    } finally {
      setBusy(false);
    }
  };

  const cancel = async () => {
    if (!(await confirm({ title: t('deliveries.confirmCancel'), destructive: true }))) return;
    try {
      set(await api.post<Delivery>(`/sales/deliveries/${delivery.id}/cancel`));
      await invalidateAreas(queryClient, '/sales/deliveries', '/sales/orders');
    } catch (e) {
      onError(e);
    }
  };

  const invoice = async () => {
    setBusy(true);
    try {
      const created = await api.post<{ id: string }>('/sales/invoices/from-deliveries', { deliveryIds: [delivery.id] });
      await queryClient.invalidateQueries({ queryKey: ['/sales/invoices'] });
      router.push(`/sales/invoices/${created.id}`);
    } catch (e) {
      onError(e);
      setBusy(false);
    }
  };

  return (
    <>
      <PageHeader title={delivery.number} description={delivery.customerName} actions={
        <>
          <StatusBadge tone={statusTone[delivery.status]}>{td(`statuses.${delivery.status}`)}</StatusBadge>
          <Button variant="outline" size="sm" asChild><Link href="/sales/deliveries"><ArrowLeft className="size-4 rtl:-scale-x-100" />{tc('back')}</Link></Button>
          <PrintButton type="delivery-note" id={delivery.id} />
          {canDeliver && <Button variant="outline" size="sm" className="text-destructive" onClick={cancel}><XCircle className="size-4" />{tc('cancel')}</Button>}
          {canDeliver && <Button size="sm" disabled={busy} onClick={validate}><CheckCircle2 className="size-4" />{tc('validate')}</Button>}
          {delivery.status === 'Validated' && can('Sales.Invoice') && <Button size="sm" disabled={busy} onClick={invoice}><Receipt className="size-4" />{t('deliveries.invoice')}</Button>}
          {delivery.status === 'Validated' && can('Deliveries.Manage') && (
            <Button variant="outline" size="sm" asChild><Link href={`/deliveries/shipments/new?deliveryNoteIds=${delivery.id}`}><Truck className="size-4" />{tl('ship')}</Link></Button>
          )}
        </>
      } />

      <Card className="mb-4">
        <CardContent className="flex flex-col gap-4">
          <div className="flex flex-wrap items-center gap-x-6 gap-y-2 text-sm">
            <span>{t('order')}: <Link href={`/sales/orders/${delivery.salesOrderId}`} className="text-primary font-mono underline-offset-4 hover:underline" dir="ltr">{delivery.orderNumber}</Link></span>
            <span>{td('date')}: {fmt.date(delivery.deliveryDate)}</span>
            <span className="flex items-center gap-2">{t('deliveries.picked')}: <span className="tabular font-medium">{fmt.qty(picked)} / {fmt.qty(total)}</span><Progress value={total ? picked / total : 0} className="w-40" /></span>
          </div>
          {draft && <CustomerCreditSummary customerId={delivery.customerId} />}
          {canDeliver && <ScanInput sticky onScan={onScan} placeholder={t('deliveries.scanHint')} />}
        </CardContent>
      </Card>
      {creditDialog}

      <div className="bg-card overflow-x-auto rounded-xl border">
        <Table>
          <TableHeader>
            <TableRow className="bg-muted/50">
              <TableHead>{td('product')}</TableHead>
              <TableHead>{t('deliveries.location')}</TableHead>
              <TableHead>{td('lot')}</TableHead>
              <TableHead className="text-end">{t('deliveries.ordered')}</TableHead>
              <TableHead className="w-28 text-end">{t('deliveries.toDeliver')}</TableHead>
              <TableHead className="text-end">{t('deliveries.picked')}</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {delivery.lines.map((l) => {
              const done = l.pickedQuantity >= l.quantity;
              return (
                <TableRow key={l.id} className={cn(draft && done && 'bg-success-subtle/50')}>
                  <TableCell>
                    <div>{l.name}</div>
                    <div className="text-muted-foreground font-mono text-xs" dir="ltr">{l.sku}</div>
                    {l.serials.length > 0 && <div className="text-muted-foreground mt-0.5 font-mono text-xs" dir="ltr">{l.serials.join(', ')}</div>}
                  </TableCell>
                  <TableCell className="font-mono text-sm" dir="ltr">{l.locationCode}</TableCell>
                  <TableCell>
                    {l.lotNumber ? <span className="font-mono text-sm" dir="ltr">{l.lotNumber}</span> : <span className="text-muted-foreground">—</span>}
                    {l.expiryDate && <div className="text-muted-foreground text-xs">{fmt.date(l.expiryDate)}</div>}
                  </TableCell>
                  <TableCell className="tabular text-end">{fmt.qty(l.ordered)}</TableCell>
                  <TableCell className="text-end">
                    {canDeliver ? (
                      <Input key={l.quantity} className="tabular h-8 text-end" dir="ltr" inputMode="decimal" defaultValue={l.quantity} aria-label={t('deliveries.toDeliver')}
                        onBlur={(e) => {
                          const value = Number(e.target.value.replace(',', '.')) || 0;
                          if (value !== l.quantity) void saveLines(delivery.lines.map((x) => (x.id === l.id ? { ...x, quantity: value } : x)));
                        }} />
                    ) : fmt.qty(l.quantity)}
                  </TableCell>
                  <TableCell className={cn('tabular text-end font-medium', done ? 'text-success' : l.pickedQuantity > 0 && 'text-warning')}>{fmt.qty(l.pickedQuantity)}</TableCell>
                </TableRow>
              );
            })}
            {delivery.lines.length === 0 && <TableRow><TableCell colSpan={6} className="text-muted-foreground h-20 text-center">{td('noLines')}</TableCell></TableRow>}
          </TableBody>
        </Table>
      </div>
    </>
  );
}
