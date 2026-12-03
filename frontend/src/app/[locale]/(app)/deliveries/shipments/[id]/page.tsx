'use client';

import { useQuery, useQueryClient } from '@tanstack/react-query';
import {
  ArrowLeft, Ban, CalendarClock, CheckCircle2, ExternalLink, PackageCheck, Pencil, Phone, Play, Receipt, RefreshCw, RotateCcw, Undo2, XCircle,
} from 'lucide-react';
import { useTranslations } from 'next-intl';
import { use, useState } from 'react';
import { toast } from 'sonner';
import { useConfirm } from '@/components/data/confirm';
import { QueryState } from '@/components/data/query-state';
import { StatusBadge, statusTone } from '@/components/data/status-badge';
import { DeliverDialog, type DeliverPayload, FailDialog, ShipmentStatusBadge } from '@/components/deliveries/shared';
import { ShipmentForm } from '@/components/deliveries/shipment-form';
import { remittanceTone, type Shipment, type ShipmentInput, type ShipmentStatus } from '@/components/deliveries/types';
import { PrintButton } from '@/components/documents/print-button';
import { PageHeader } from '@/components/layout/page-header';
import { PermissionGate } from '@/components/layout/permission-gate';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Dialog, DialogContent, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { Link } from '@/i18n/navigation';
import { api } from '@/lib/api-client';
import { invalidateBalances } from '@/lib/query';
import { useApiErrorHandler } from '@/lib/errors';
import { useFormat } from '@/lib/format';
import { useCan } from '@/lib/session';
import { cn } from '@/lib/utils';

export default function ShipmentPage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  const query = useQuery({ queryKey: ['/deliveries/shipments', id], queryFn: () => api.get<Shipment>(`/deliveries/shipments/${id}`) });
  return (
    <PermissionGate permission="Deliveries.View">
      <QueryState query={query}>{(s) => <ShipmentView shipment={s} />}</QueryState>
    </PermissionGate>
  );
}

const EDITABLE: ShipmentStatus[] = ['ToPrepare', 'Ready', 'Failed'];

function ShipmentView({ shipment: s }: { shipment: Shipment }) {
  const t = useTranslations('deliveries');
  const tc = useTranslations('common');
  const tdoc = useTranslations('documents');
  const tp = useTranslations('payments.methods');
  const fmt = useFormat();
  const can = useCan();
  const confirm = useConfirm();
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const [busy, setBusy] = useState(false);
  const [dialog, setDialog] = useState<'deliver' | 'fail' | 'edit' | null>(null);
  const manage = can('Deliveries.Manage');
  const next = new Set(s.nextStatuses);

  const done = async (updated: Shipment, message?: string) => {
    queryClient.setQueryData(['/deliveries/shipments', s.id], updated);
    await queryClient.invalidateQueries({ queryKey: ['/deliveries/shipments'], exact: false, predicate: (q) => q.queryKey[1] !== s.id });
    if (message) toast.success(message);
  };

  const run = async (action: () => Promise<Shipment>, message?: string) => {
    setBusy(true);
    try {
      await done(await action(), message);
    } catch (e) {
      onError(e);
    } finally {
      setBusy(false);
    }
  };

  const move = (status: ShipmentStatus) => run(() => api.post<Shipment>(`/deliveries/shipments/${s.id}/status`, { status, note: null }), t(`statuses.${status}`));

  const cancel = async () => {
    if (await confirm({ title: t('actions.confirmCancel'), destructive: true, confirmLabel: t('actions.cancel') })) await move('Cancelled');
  };

  const returnToStock = async () => {
    if (!(await confirm({ title: t('actions.returnTitle'), description: t('actions.returnHint'), confirmLabel: t('actions.return') }))) return;
    await run(() => api.post<Shipment>(`/deliveries/shipments/${s.id}/return`, { note: null }), t('statuses.Returned'));
    await invalidateBalances(queryClient, '/sales/deliveries', '/stock', '/deliveries');
  };

  const invoiceFee = () => run(async () => {
    const updated = await api.post<Shipment>(`/deliveries/shipments/${s.id}/invoice-fee`);
    await invalidateBalances(queryClient);
    return updated;
  }, t('actions.feeInvoiced'));

  const deliver = async (payload: DeliverPayload) => {
    await done(await api.post<Shipment>(`/deliveries/shipments/${s.id}/deliver`, payload), t('deliver.done'));
    // Cash collected on delivery is a payment against the invoice: the balances and the driver's cash change.
    await invalidateBalances(queryClient, '/deliveries');
    setDialog(null);
  };

  const fail = async (note: string) => {
    await done(await api.post<Shipment>(`/deliveries/shipments/${s.id}/status`, { status: 'Failed', note }), t('statuses.Failed'));
    setDialog(null);
  };

  const save = async (input: ShipmentInput) => {
    try {
      await done(await api.put<Shipment>(`/deliveries/shipments/${s.id}`, input), tc('saved'));
      setDialog(null);
    } catch (e) {
      onError(e);
    }
  };

  const by = s.mode === 'Driver' ? s.driverName : s.carrierName;

  return (
    <>
      <PageHeader title={s.number} description={s.customerName} actions={
        <>
          <ShipmentStatusBadge status={s.status} late={s.late} />
          <Button variant="outline" size="sm" asChild><Link href="/deliveries/shipments"><ArrowLeft className="size-4 rtl:-scale-x-100" />{tc('back')}</Link></Button>
          <PrintButton type="shipment" id={s.id} label={t('actions.slip')} />
          {manage && EDITABLE.includes(s.status) && <Button variant="outline" size="sm" onClick={() => setDialog('edit')}><Pencil className="size-4" />{t('actions.edit')}</Button>}
          {manage && s.mode === 'Carrier' && s.status !== 'Cancelled' && (
            <Button variant="outline" size="sm" disabled={busy} onClick={() => void run(() => api.post<Shipment>(`/deliveries/shipments/${s.id}/tracking`), t('actions.trackingUpdated'))}>
              <RefreshCw className="size-4" />{t('actions.tracking')}
            </Button>
          )}
          {manage && can('Sales.Invoice') && s.feeBillable && !s.feeInvoiceId && s.deliveryFee > 0 && s.status !== 'Cancelled' && (
            <Button variant="outline" size="sm" disabled={busy} onClick={() => void invoiceFee()}><Receipt className="size-4" />{t('actions.invoiceFee')}</Button>
          )}
        </>
      } />

      {manage && next.size > 0 && (
        <div className="mb-4 flex flex-wrap gap-2">
          {next.has('Ready') && s.status === 'ToPrepare' && <Button size="sm" disabled={busy} onClick={() => void move('Ready')}><PackageCheck className="size-4" />{t('actions.ready')}</Button>}
          {next.has('InTransit') && <Button size="sm" disabled={busy} onClick={() => void move('InTransit')}><Play className="size-4 rtl:-scale-x-100" />{t('actions.start')}</Button>}
          {next.has('Delivered') && <Button size="sm" disabled={busy} onClick={() => setDialog('deliver')}><CheckCircle2 className="size-4" />{t('actions.deliver')}</Button>}
          {next.has('Failed') && <Button size="sm" variant="outline" className="text-destructive" disabled={busy} onClick={() => setDialog('fail')}><XCircle className="size-4" />{t('actions.fail')}</Button>}
          {next.has('Ready') && s.status === 'Failed' && <Button size="sm" disabled={busy} onClick={() => void move('Ready')}><CalendarClock className="size-4" />{t('actions.reschedule')}</Button>}
          {next.has('Returned') && can('Sales.Deliver') && <Button size="sm" variant="outline" disabled={busy} onClick={() => void returnToStock()}><Undo2 className="size-4" />{t('actions.return')}</Button>}
          {next.has('ToPrepare') && <Button size="sm" variant="outline" disabled={busy} onClick={() => void move('ToPrepare')}><RotateCcw className="size-4" />{t('actions.toPrepare')}</Button>}
          {next.has('Cancelled') && <Button size="sm" variant="outline" className="text-destructive" disabled={busy} onClick={() => void cancel()}><Ban className="size-4" />{t('actions.cancel')}</Button>}
        </div>
      )}

      <div className="grid gap-4 lg:grid-cols-3">
        <Card className="lg:col-span-2">
          <CardHeader><CardTitle className="text-base">{t('detail.info')}</CardTitle></CardHeader>
          <CardContent>
            <dl className="grid gap-x-6 gap-y-3 text-sm sm:grid-cols-2">
              <Info label={t('form.address')}>
                <div>{s.addressLine1}</div>
                {s.addressLine2 && <div>{s.addressLine2}</div>}
                <div>{[s.postalCode, s.city].filter(Boolean).join(' ')}</div>
              </Info>
              <Info label={t('form.contact')}>
                <div>{s.contactName ?? '—'}</div>
                {s.contactPhone && <a href={`tel:${s.contactPhone}`} className="text-primary inline-flex items-center gap-1 hover:underline" dir="ltr"><Phone className="size-3.5" />{s.contactPhone}</a>}
              </Info>
              <Info label={t('form.scheduledDate')}>{fmt.date(s.scheduledDate)} · {t(`slots.${s.timeSlot}`)}</Info>
              <Info label={t('form.mode')}>{t(`modes.${s.mode}`)}{by ? ` · ${by}` : ''}</Info>
              {s.mode === 'Carrier' && (
                <Info label={t('form.tracking')}>
                  <span className="font-mono" dir="ltr">{s.trackingNumber ?? '—'}</span>
                  {s.trackingUrl && (
                    <a href={s.trackingUrl} target="_blank" rel="noreferrer noopener" className="text-primary ms-2 inline-flex items-center gap-1 hover:underline">
                      {t('detail.trackingLink')}<ExternalLink className="size-3.5" />
                    </a>
                  )}
                </Info>
              )}
              <Info label={t('form.parcels')}>
                <span className="tabular">{s.parcels}</span>{s.weightKg != null && <span className="text-muted-foreground"> · <span className="tabular">{fmt.qty(s.weightKg)}</span> kg</span>}
              </Info>
              <Info label={t('form.fee')}>
                <span className="tabular">{fmt.amount(s.deliveryFee)}</span>
                <span className="text-muted-foreground"> · {s.feeBillable ? t('detail.feeBilled') : t('detail.feeNotBilled')}</span>
                {s.feeInvoiceId && <> · <Link href={`/sales/invoices/${s.feeInvoiceId}`} className="text-primary font-mono hover:underline" dir="ltr">{s.feeInvoiceNumber}</Link></>}
              </Info>
              <Info label={t('form.cod')}><span className="tabular font-medium">{fmt.amount(s.codAmount)}</span></Info>
              {s.failureReason && <Info label={t('detail.failureReason')} className="sm:col-span-2"><span className="text-destructive">{s.failureReason}</span></Info>}
              {s.notes && <Info label={t('form.notes')} className="sm:col-span-2"><span className="whitespace-pre-line">{s.notes}</span></Info>}
            </dl>
          </CardContent>
        </Card>

        <div className="flex flex-col gap-4">
          <Card>
            <CardHeader><CardTitle className="text-base">{t('detail.proof')}</CardTitle></CardHeader>
            <CardContent className="flex flex-col gap-3 text-sm">
              {s.status !== 'Delivered' && !s.receiverName ? <p className="text-muted-foreground">{t('detail.noProof')}</p> : (
                <>
                  <Info label={t('detail.receiver')}>{s.receiverName ?? '—'}</Info>
                  <Info label={t('detail.deliveredAt')}>{fmt.dateTime(s.deliveredAt)}</Info>
                  {s.signatureFileId && (
                    <Info label={t('detail.signature')}>
                      {/* eslint-disable-next-line @next/next/no-img-element -- authenticated file or object URL, not optimisable */}
                      <img src={`/api/files/${s.signatureFileId}`} alt={t('detail.signature')} className="max-h-32 rounded-md border object-contain" />
                    </Info>
                  )}
                  {s.photoFileId && (
                    <Info label={t('detail.photo')}>
                      <a href={`/api/files/${s.photoFileId}`} target="_blank" rel="noreferrer">
                        {/* eslint-disable-next-line @next/next/no-img-element -- authenticated file or object URL, not optimisable */}
                        <img src={`/api/files/${s.photoFileId}`} alt={t('detail.photo')} className="max-h-40 rounded-md border object-contain" />
                      </a>
                    </Info>
                  )}
                </>
              )}
            </CardContent>
          </Card>
          <Card>
            <CardHeader><CardTitle className="text-base">{t('detail.collection')}</CardTitle></CardHeader>
            <CardContent className="flex flex-col gap-3 text-sm">
              <Info label={t('detail.collected')}>
                <span className="tabular font-medium">{fmt.amount(s.collectedAmount)}</span>
                {s.collectedMethod && <span className="text-muted-foreground"> · {tp(s.collectedMethod)}</span>}
                {s.collectedReference && <span className="text-muted-foreground font-mono" dir="ltr"> · {s.collectedReference}</span>}
              </Info>
              {s.codRemittanceId && (
                <Info label={t('detail.remittance')}>
                  <Link href={`/deliveries/remittances/${s.codRemittanceId}`} className="text-primary font-mono hover:underline" dir="ltr">{s.codRemittanceNumber}</Link>
                  {s.codRemittanceStatus && <StatusBadge className="ms-2" tone={remittanceTone[s.codRemittanceStatus]}>{t(`remittanceStatuses.${s.codRemittanceStatus}`)}</StatusBadge>}
                </Info>
              )}
            </CardContent>
          </Card>
        </div>

        <Card>
          <CardHeader><CardTitle className="text-base">{t('detail.deliveryNotes')}</CardTitle></CardHeader>
          <CardContent>
            <ul className="divide-y text-sm">
              {s.deliveryNotes.map((n) => (
                <li key={n.id} className="flex items-center justify-between gap-2 py-2">
                  <div>
                    <Link href={`/sales/deliveries/${n.id}`} className="text-primary font-mono hover:underline" dir="ltr">{n.number}</Link>
                    <div className="text-muted-foreground text-xs">{fmt.date(n.deliveryDate)} · <span className="font-mono" dir="ltr">{n.orderNumber}</span></div>
                  </div>
                  <StatusBadge tone={statusTone[n.status]}>{tdoc(`statuses.${n.status}`)}</StatusBadge>
                </li>
              ))}
            </ul>
          </CardContent>
        </Card>

        <Card>
          <CardHeader><CardTitle className="text-base">{t('detail.invoices')}</CardTitle></CardHeader>
          <CardContent>
            {s.invoices.length === 0 ? <p className="text-muted-foreground text-sm">{t('detail.noInvoices')}</p> : (
              <ul className="divide-y text-sm">
                {s.invoices.map((i) => (
                  <li key={i.id} className="flex items-center justify-between gap-2 py-2">
                    <div>
                      <Link href={`/sales/invoices/${i.id}`} className="text-primary font-mono hover:underline" dir="ltr">{i.number}</Link>
                      <div className="text-muted-foreground text-xs">
                        {tdoc('totalTtc')} <span className="tabular">{fmt.amount(i.totalTtc)}</span> · {tdoc('balance')} <span className="tabular">{fmt.amount(i.balance)}</span>
                      </div>
                    </div>
                    <StatusBadge tone={statusTone[i.status]}>{tdoc(`statuses.${i.status}`)}</StatusBadge>
                  </li>
                ))}
              </ul>
            )}
          </CardContent>
        </Card>

        <Card>
          <CardHeader><CardTitle className="text-base">{t('detail.history')}</CardTitle></CardHeader>
          <CardContent>
            <ol className="flex flex-col gap-3 border-s ps-4 text-sm">
              {s.history.map((h, i) => (
                <li key={i} className="relative">
                  <span className={cn('absolute -start-[1.3rem] top-1.5 size-2 rounded-full', h.status === 'Failed' ? 'bg-destructive' : 'bg-primary')} aria-hidden />
                  <div className="flex flex-wrap items-center gap-2"><ShipmentStatusBadge status={h.status} /><span className="text-muted-foreground text-xs">{fmt.dateTime(h.at)}</span></div>
                  {h.userName && <div className="text-muted-foreground text-xs">{h.userName}</div>}
                  {h.note && <div className="mt-0.5">{h.note}</div>}
                </li>
              ))}
            </ol>
          </CardContent>
        </Card>
      </div>

      {dialog === 'deliver' && <DeliverDialog mode={s.mode} codAmount={s.codAmount} onSubmit={deliver} onClose={() => setDialog(null)} />}
      {dialog === 'fail' && <FailDialog onSubmit={fail} onClose={() => setDialog(null)} />}
      <Dialog open={dialog === 'edit'} onOpenChange={(o) => !o && setDialog(null)}>
        <DialogContent className="max-h-[90dvh] overflow-y-auto sm:max-w-3xl">
          <DialogHeader><DialogTitle>{t('form.editTitle')} · <span dir="ltr">{s.number}</span></DialogTitle></DialogHeader>
          <ShipmentForm submitLabel={tc('save')} suggestedCod={s.suggestedCodAmount} onSubmit={save} onCancel={() => setDialog(null)}
            initial={{
              mode: s.mode, driverId: s.driverId, carrierId: s.carrierId, trackingNumber: s.trackingNumber, addressLine1: s.addressLine1, addressLine2: s.addressLine2,
              city: s.city, postalCode: s.postalCode, contactName: s.contactName, contactPhone: s.contactPhone, scheduledDate: s.scheduledDate, timeSlot: s.timeSlot,
              parcels: s.parcels, weightKg: s.weightKg, deliveryFee: s.deliveryFee, feeBillable: s.feeBillable, codAmount: s.codAmount, notes: s.notes,
            }} />
        </DialogContent>
      </Dialog>
    </>
  );
}

function Info({ label, children, className }: { label: string; children: React.ReactNode; className?: string }) {
  return (
    <div className={className}>
      <dt className="text-muted-foreground mb-0.5 text-xs">{label}</dt>
      <dd>{children}</dd>
    </div>
  );
}
