'use client';

import { useQuery, useQueryClient } from '@tanstack/react-query';
import { ArrowLeft, CheckCircle2, Lock, PackageCheck, Save, XCircle } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { use, useState } from 'react';
import { toast } from 'sonner';
import { useConfirm } from '@/components/data/confirm';
import { StatusBadge, statusTone } from '@/components/data/status-badge';
import { LinesEditor, type EditLine } from '@/components/documents/lines-editor';
import { isBefore, useDocumentCheck } from '@/components/documents/document-checks';
import { PrintButton } from '@/components/documents/print-button';
import { RemoteSelect } from '@/components/forms/fields';
import { PageHeader } from '@/components/layout/page-header';
import { EmailHistory } from '@/components/mail/email-history';
import { SendEmailButton } from '@/components/mail/send-email';
import { WarehouseSelect } from '@/components/stock/selects';
import { useWarehouses } from '@/components/stock/use-warehouses';
import { Button } from '@/components/ui/button';
import { Card, CardContent } from '@/components/ui/card';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Textarea } from '@/components/ui/textarea';
import { Link, useRouter } from '@/i18n/navigation';
import { api } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';
import { todayIso } from '@/lib/format';
import { useCan } from '@/lib/session';

type Order = { id: string; number: string; supplierId: string; supplierName: string; warehouseId: string; documentDate: string; expectedDate: string | null; status: string; notes: string | null;
  lines: (EditLine & { id: string; processed: number })[] };

export default function PurchaseOrderPage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  const { data } = useQuery({ queryKey: ['/purchasing/orders', id], queryFn: () => api.get<Order>(`/purchasing/orders/${id}`), enabled: id !== 'new' });
  if (id !== 'new' && !data) return null;
  return <OrderEditor key={data?.id ?? 'new'} id={id} order={data} />;
}

function OrderEditor({ id, order }: { id: string; order?: Order }) {
  const isNew = id === 'new';
  const t = useTranslations('purchasing');
  const tc = useTranslations('common');
  const td = useTranslations('documents');
  const tv = useTranslations('validation');
  const check = useDocumentCheck();
  const can = useCan();
  const router = useRouter();
  const confirm = useConfirm();
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const { defaultWarehouse } = useWarehouses();
  const [supplierId, setSupplierId] = useState<string | null>(order?.supplierId ?? null);
  const [warehouse, setWarehouse] = useState<string | null>(order?.warehouseId ?? null);
  const [date, setDate] = useState(order?.documentDate ?? todayIso());
  const [expected, setExpected] = useState(order?.expectedDate ?? '');
  const [notes, setNotes] = useState(order?.notes ?? '');
  const [lines, setLines] = useState<EditLine[]>(order?.lines ?? []);
  const [busy, setBusy] = useState(false);
  const draft = !order || order.status === 'Draft';
  const editable = draft && can('Purchasing.ManageOrders');
  const warehouseId = warehouse ?? defaultWarehouse?.id ?? null;

  const refresh = async (savedId: string) => {
    await queryClient.invalidateQueries({ queryKey: ['/purchasing/orders'] });
    if (isNew) router.replace(`/purchasing/orders/${savedId}`);
  };

  const save = async () => {
    if (!check({ lines, date, second: expected, secondCode: 'expectedBeforeDate', secondId: 'po-expected' })) return null;
    setBusy(true);
    try {
      const body = { supplierId, warehouseId, documentDate: date, expectedDate: expected || null, notes, lines: lines.map((l) => ({ id: null, variantId: l.variantId, quantity: l.quantity, unitPriceHt: l.unitPriceHt, discountPercent: l.discountPercent, description: l.description })) };
      const saved = isNew ? await api.post<Order>('/purchasing/orders', body) : await api.put<Order>(`/purchasing/orders/${id}`, body);
      toast.success(tc('saved'));
      await refresh(saved.id);
      return saved.id;
    } catch (e) {
      onError(e);
      return null;
    } finally {
      setBusy(false);
    }
  };

  const changeStatus = async (status: 'Confirmed' | 'Cancelled' | 'Closed') => {
    if (!(await confirm({ title: t(`orders.confirm${status}`), destructive: status === 'Cancelled' }))) return;
    const savedId = draft && status === 'Confirmed' ? await save() : id;
    if (!savedId) return;
    try {
      await api.post(`/purchasing/orders/${savedId}/status`, { status });
      await queryClient.invalidateQueries({ queryKey: ['/purchasing/orders'] });
      toast.success(td(`statuses.${status}`));
    } catch (e) {
      onError(e);
    }
  };

  // The API returns the order's open draft receipt when there is one, so a second click reopens it.
  const receive = async () => {
    setBusy(true);
    try {
      const receipt = await api.post<{ id: string }>('/purchasing/receipts', { purchaseOrderId: id });
      router.push(`/purchasing/receipts/${receipt.id}`);
    } catch (e) {
      onError(e);
      setBusy(false);
    }
  };

  return (
    <>
      <PageHeader title={order?.number ?? t('orders.new')} description={order?.supplierName} actions={
        <>
          {order && <StatusBadge tone={statusTone[order.status]}>{td(`statuses.${order.status}`)}</StatusBadge>}
          <Button variant="outline" size="sm" asChild><Link href="/purchasing/orders"><ArrowLeft className="size-4 rtl:-scale-x-100" />{tc('back')}</Link></Button>
          {order && <PrintButton type="purchase-order" id={order.id} />}
          {order && <SendEmailButton type="purchase-order" id={order.id} />}
          {editable && <Button variant="outline" size="sm" disabled={busy} onClick={save}><Save className="size-4" />{tc('save')}</Button>}
          {editable && <Button size="sm" disabled={busy || lines.length === 0 || !supplierId} onClick={() => changeStatus('Confirmed')}><CheckCircle2 className="size-4" />{t('orders.confirm')}</Button>}
          {order && ['Confirmed', 'PartiallyReceived'].includes(order.status) && can('Purchasing.Receive') && <Button size="sm" disabled={busy} onClick={receive}><PackageCheck className="size-4" />{t('orders.receive')}</Button>}
          {order && ['Confirmed', 'PartiallyReceived', 'Received'].includes(order.status) && can('Purchasing.ManageOrders') && <Button variant="outline" size="sm" onClick={() => changeStatus('Closed')}><Lock className="size-4" />{t('orders.close')}</Button>}
          {order && ['Draft', 'Confirmed'].includes(order.status) && can('Purchasing.ManageOrders') && <Button variant="outline" size="sm" className="text-destructive" onClick={() => changeStatus('Cancelled')}><XCircle className="size-4" />{tc('cancel')}</Button>}
        </>
      } />
      <Card className="mb-4">
        <CardContent className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
          <div className="flex flex-col gap-2"><Label>{t('supplier')}</Label>
            <RemoteSelect endpoint="/partners/suppliers" value={supplierId} onChange={setSupplierId} initialLabel={order?.supplierName} toLabel={(r) => String(r.name)} disabled={!editable} /></div>
          <div className="flex flex-col gap-2"><Label>{t('warehouse')}</Label><WarehouseSelect value={warehouseId} onChange={setWarehouse} className="w-full" disabled={!editable} /></div>
          <div className="flex flex-col gap-2"><Label>{td('date')}</Label><Input type="date" value={date} onChange={(e) => setDate(e.target.value)} disabled={!editable} /></div>
          <div className="flex flex-col gap-2"><Label>{t('orders.expectedDate')}</Label><Input id="po-expected" type="date" value={expected} min={date} aria-invalid={isBefore(expected, date)} onChange={(e) => setExpected(e.target.value)} disabled={!editable} />{isBefore(expected, date) && <p className="text-destructive text-sm">{tv('expectedBeforeDate')}</p>}</div>
          <div className="flex flex-col gap-2 sm:col-span-2 lg:col-span-4"><Label>{tc('notes')}</Label><Textarea rows={2} value={notes} onChange={(e) => setNotes(e.target.value)} disabled={!editable} /></div>
        </CardContent>
      </Card>
      {/* Read-only lines come from the server copy: the local draft is seeded once at mount, so a cached order shown
          before a receipt would otherwise keep its old received quantities after the refetch. */}
      <LinesEditor lines={editable ? lines : (order?.lines ?? lines)} onChange={setLines} readOnly={!editable} priceFor={(v) => v.purchasePrice} processedLabel={order && !draft ? t('received') : undefined} />
      {order && <EmailHistory type="purchase-order" id={order.id} />}
    </>
  );
}
