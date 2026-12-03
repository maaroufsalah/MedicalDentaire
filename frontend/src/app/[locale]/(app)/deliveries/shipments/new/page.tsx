'use client';

import { useQuery, useQueryClient } from '@tanstack/react-query';
import { ArrowLeft } from 'lucide-react';
import { useSearchParams } from 'next/navigation';
import { useTranslations } from 'next-intl';
import { useState } from 'react';
import { toast } from 'sonner';
import { StateMessage } from '@/components/data/query-state';
import { ShipmentForm } from '@/components/deliveries/shipment-form';
import type { Shipment, ShipmentPrefill, ShippableNote } from '@/components/deliveries/types';
import { RemoteSelect } from '@/components/forms/fields';
import { PageHeader } from '@/components/layout/page-header';
import { PermissionGate } from '@/components/layout/permission-gate';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Checkbox } from '@/components/ui/checkbox';
import { Input } from '@/components/ui/input';
import { Skeleton } from '@/components/ui/skeleton';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import { Link, useRouter } from '@/i18n/navigation';
import { api, type Paged } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';
import { todayIso, useFormat } from '@/lib/format';

export default function NewShipmentPage() {
  return (
    <PermissionGate permission="Deliveries.Manage">
      <NewShipment />
    </PermissionGate>
  );
}

/**
 * A shipment groups validated delivery notes of one customer. The address, contact and amount to
 * collect are prefilled from the customer and the notes' invoices; everything stays editable.
 */
function NewShipment() {
  const t = useTranslations('deliveries');
  const tc = useTranslations('common');
  const tdoc = useTranslations('documents');
  const fmt = useFormat();
  const router = useRouter();
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const search = useSearchParams();
  const [selected, setSelected] = useState<string[]>(() => search.getAll('deliveryNoteIds'));
  const [customerId, setCustomerId] = useState<string | null>(null);
  const [q, setQ] = useState('');

  const ids = [...selected].sort();
  const prefill = useQuery({
    queryKey: ['/deliveries/prefill', ids],
    queryFn: () => api.get<ShipmentPrefill>('/deliveries/prefill', { deliveryNoteIds: ids }),
    enabled: ids.length > 0,
  });
  // Once a note is picked, only that customer's notes can join it.
  const lockedCustomer = prefill.data?.customerId ?? null;
  const filterCustomer = lockedCustomer ?? customerId;
  const notes = useQuery({
    queryKey: ['/deliveries/shippable-notes', filterCustomer, q],
    queryFn: () => api.get<Paged<ShippableNote>>('/deliveries/shippable-notes', { customerId: filterCustomer, q, pageSize: 50 }),
  });
  // Notes passed in the URL are already selected even if the list shows another page.
  const rows = [
    ...(prefill.data?.deliveryNotes ?? []).filter((n) => !(notes.data?.items ?? []).some((r) => r.id === n.id))
      .map((n) => ({ ...n, customerId: prefill.data!.customerId, customerName: prefill.data!.customerName })),
    ...(notes.data?.items ?? []),
  ];

  const toggle = (note: { id: string; customerId: string }, on: boolean) => {
    if (on && lockedCustomer && note.customerId !== lockedCustomer) {
      toast.error(t('form.oneCustomer'));
      return;
    }
    setSelected((s) => (on ? [...s, note.id] : s.filter((x) => x !== note.id)));
  };

  const create = async (shipment: Parameters<Parameters<typeof ShipmentForm>[0]['onSubmit']>[0]) => {
    try {
      const created = await api.post<Shipment>('/deliveries/shipments', { deliveryNoteIds: ids, shipment });
      await queryClient.invalidateQueries({ queryKey: ['/deliveries/shipments'] });
      await queryClient.invalidateQueries({ queryKey: ['/deliveries/shippable-notes'] });
      toast.success(t('form.created', { number: created.number }));
      router.push(`/deliveries/shipments/${created.id}`);
    } catch (e) {
      onError(e);
    }
  };

  return (
    <>
      <PageHeader title={t('shipments.new')} actions={
        <Button variant="outline" size="sm" asChild><Link href="/deliveries/shipments"><ArrowLeft className="size-4 rtl:-scale-x-100" />{tc('back')}</Link></Button>
      } />
      <div className="grid gap-4 xl:grid-cols-5">
        <Card className="xl:col-span-2">
          <CardHeader>
            <CardTitle className="text-base">{t('form.deliveryNotes')}</CardTitle>
            <CardDescription>{t('form.pickNotes')}</CardDescription>
          </CardHeader>
          <CardContent className="flex flex-col gap-3">
            <div className="grid gap-2 sm:grid-cols-2">
              {lockedCustomer ? (
                <div className="bg-muted/50 flex h-9 items-center rounded-md border px-3 text-sm">{prefill.data?.customerName}</div>
              ) : (
                <RemoteSelect endpoint="/partners/customers" value={customerId} onChange={(id) => setCustomerId(id)} toLabel={(r) => `${r.name} · ${r.code}`}
                  placeholder={t('form.customerFilter')} />
              )}
              <Input className="h-9" value={q} onChange={(e) => setQ(e.target.value)} placeholder={tc('search')}
                aria-label={tc('search')} />
            </div>
            <div className="overflow-x-auto rounded-lg border">
              <Table>
                <TableHeader>
                  <TableRow className="bg-muted/50">
                    <TableHead className="w-10" />
                    <TableHead>{tdoc('number')}</TableHead>
                    <TableHead>{tdoc('date')}</TableHead>
                    <TableHead>{t('form.customerFilter')}</TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {notes.isLoading && Array.from({ length: 3 }, (_, i) => (
                    <TableRow key={i}><TableCell colSpan={4}><Skeleton className="h-4 w-full" /></TableCell></TableRow>
                  ))}
                  {notes.isError && (
                    <TableRow><TableCell colSpan={4} className="h-20 text-center" role="alert">
                      <span className="text-destructive">{tc('loadError')}</span>
                      <Button variant="link" size="sm" onClick={() => void notes.refetch()}>{tc('retry')}</Button>
                    </TableCell></TableRow>
                  )}
                  {rows.map((n) => (
                    <TableRow key={n.id} className="cursor-pointer" onClick={() => toggle(n, !selected.includes(n.id))}>
                      <TableCell><Checkbox checked={selected.includes(n.id)} onClick={(e) => e.stopPropagation()} onCheckedChange={(c) => toggle(n, c === true)} aria-label={n.number} /></TableCell>
                      <TableCell>
                        <div className="font-mono text-sm" dir="ltr">{n.number}</div>
                        <div className="text-muted-foreground font-mono text-xs" dir="ltr">{n.orderNumber}{n.invoiced ? ` · ${t('form.invoiced')}` : ''}</div>
                      </TableCell>
                      <TableCell>{fmt.date(n.deliveryDate)}</TableCell>
                      <TableCell className="max-w-40 truncate">{n.customerName}</TableCell>
                    </TableRow>
                  ))}
                  {!notes.isLoading && !notes.isError && rows.length === 0 && (
                    <TableRow><TableCell colSpan={4} className="text-muted-foreground h-20 text-center">{t('form.noNotes')}</TableCell></TableRow>
                  )}
                </TableBody>
              </Table>
            </div>
          </CardContent>
        </Card>

        <Card className="xl:col-span-3">
          <CardHeader><CardTitle className="text-base">{t('form.shipment')}</CardTitle></CardHeader>
          <CardContent>
            {ids.length === 0 ? (
              <p className="text-muted-foreground py-10 text-center text-sm">{t('form.selectNotesFirst')}</p>
            ) : prefill.isError ? (
              <StateMessage title={tc('loadError')} onRetry={() => void prefill.refetch()} />
            ) : !prefill.data ? (
              <div className="flex flex-col gap-3" aria-busy="true">{Array.from({ length: 5 }, (_, i) => <Skeleton key={i} className="h-9 w-full" />)}</div>
            ) : (
              <ShipmentForm key={ids.join(',')} suggestedCod={prefill.data.suggestedCodAmount} submitLabel={t('form.create')} onSubmit={create}
                initial={{
                  mode: 'Driver', driverId: null, carrierId: null, trackingNumber: null, addressLine1: prefill.data.addressLine1, addressLine2: prefill.data.addressLine2,
                  city: prefill.data.city, postalCode: prefill.data.postalCode, contactName: prefill.data.contactName, contactPhone: prefill.data.contactPhone,
                  scheduledDate: todayIso(), timeSlot: 'AllDay', parcels: 1, weightKg: null, deliveryFee: 0, feeBillable: false,
                  codAmount: prefill.data.suggestedCodAmount, notes: null,
                }} />
            )}
          </CardContent>
        </Card>
      </div>
    </>
  );
}
