'use client';

import { useQuery, useQueryClient } from '@tanstack/react-query';
import { CheckCircle2, MapPin, Package, Phone, Play, XCircle } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useState } from 'react';
import { toast } from 'sonner';
import { StateMessage } from '@/components/data/query-state';
import { DeliverDialog, type DeliverPayload, FailDialog, ShipmentStatusBadge } from '@/components/deliveries/shared';
import type { DriverRoute, DriverStop } from '@/components/deliveries/types';
import { PrintButton } from '@/components/documents/print-button';
import { PageHeader } from '@/components/layout/page-header';
import { PermissionGate } from '@/components/layout/permission-gate';
import { Button } from '@/components/ui/button';
import { Card, CardContent } from '@/components/ui/card';
import { Input } from '@/components/ui/input';
import { Skeleton } from '@/components/ui/skeleton';
import { useListParams } from '@/hooks/use-list-params';
import { api } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';
import { todayIso, useFormat } from '@/lib/format';
import { cn } from '@/lib/utils';

export default function MyRoutePage() {
  return (
    <PermissionGate permission="Deliveries.Drive">
      <MyRoute />
    </PermissionGate>
  );
}

/** Driver's screen, used on a phone: one card per stop, large touch targets. */
function MyRoute() {
  const t = useTranslations('deliveries.myRoute');
  const tc = useTranslations('common');
  const fmt = useFormat();
  const [params, setParams] = useListParams();
  const date = (params.date as string) || todayIso();
  const query = useQuery({ queryKey: ['/deliveries/my-route', date], queryFn: () => api.get<DriverRoute>('/deliveries/my-route', { date }) });
  const route = query.data;

  return (
    <div className="mx-auto flex w-full max-w-2xl flex-col gap-4">
      <PageHeader className="mb-0" title={t('title')} actions={<PrintButton path="/deliveries/my-route/pdf" params={{ date }} label={t('print')} size="default" />} />
      <Input type="date" dir="ltr" className="h-11" aria-label={tc('date')} value={date} onChange={(e) => setParams({ date: e.target.value || undefined })} />

      {query.isError ? <StateMessage title={tc('loadError')} onRetry={() => void query.refetch()} /> : !route ? (
        <div className="flex flex-col gap-3" aria-busy="true">
          <Skeleton className="h-20 rounded-xl" />
          {Array.from({ length: 3 }, (_, i) => <Skeleton key={i} className="h-48 rounded-xl" />)}
        </div>
      ) : (
        <>
          <div className="grid grid-cols-2 gap-2 sm:grid-cols-4">
            <Tile label={t('stops')} value={String(route.stops.length)} />
            <Tile label={t('parcels')} value={String(route.parcels)} />
            <Tile label={t('toCollect')} value={fmt.amount(route.codTotal)} />
            <Tile label={t('collected')} value={fmt.amount(route.collectedTotal)} />
          </div>
          {route.stops.length === 0 ? <StateMessage icon={Package} title={t('empty')} /> : (
            <ol className="flex flex-col gap-3">
              {[...route.stops].sort((a, b) => a.routeOrder - b.routeOrder).map((s, i) => <StopCard key={s.id} stop={s} index={i + 1} date={date} />)}
            </ol>
          )}
        </>
      )}
    </div>
  );
}

function Tile({ label, value }: { label: string; value: string }) {
  return (
    <Card className="gap-1 py-3">
      <CardContent className="flex flex-col gap-0.5 px-3">
        <span className="text-muted-foreground text-xs">{label}</span>
        <span className="tabular text-lg font-semibold">{value}</span>
      </CardContent>
    </Card>
  );
}

function StopCard({ stop: s, index, date }: { stop: DriverStop; index: number; date: string }) {
  const t = useTranslations('deliveries.myRoute');
  const td = useTranslations('deliveries');
  const tp = useTranslations('payments.methods');
  const fmt = useFormat();
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const [dialog, setDialog] = useState<'deliver' | 'fail' | null>(null);
  const [busy, setBusy] = useState(false);
  const refresh = () => queryClient.invalidateQueries({ queryKey: ['/deliveries/my-route', date] });

  const start = async () => {
    setBusy(true);
    try {
      await api.post(`/deliveries/my-route/${s.id}/start`);
      await refresh();
    } catch (e) {
      onError(e);
    } finally {
      setBusy(false);
    }
  };

  const deliver = async (payload: DeliverPayload) => {
    await api.post(`/deliveries/my-route/${s.id}/deliver`, payload);
    await refresh();
    toast.success(td('deliver.done'));
    setDialog(null);
  };

  const fail = async (note: string) => {
    await api.post(`/deliveries/my-route/${s.id}/fail`, { note });
    await refresh();
    toast.success(td('statuses.Failed'));
    setDialog(null);
  };

  const closed = ['Delivered', 'Failed', 'Returned', 'Cancelled'].includes(s.status);

  return (
    <li>
      <Card className={cn('gap-3 py-4', closed && 'opacity-70')}>
        <CardContent className="flex flex-col gap-3 px-4">
          <div className="flex items-start justify-between gap-2">
            <div className="flex min-w-0 items-start gap-3">
              <span className="bg-primary text-primary-foreground tabular flex size-8 shrink-0 items-center justify-center rounded-full text-sm font-semibold">{index}</span>
              <div className="min-w-0">
                <div className="truncate font-semibold">{s.customerName}</div>
                <div className="text-muted-foreground font-mono text-xs" dir="ltr">{s.number}</div>
              </div>
            </div>
            <ShipmentStatusBadge status={s.status} />
          </div>

          <div className="flex items-start gap-2 text-sm">
            <MapPin className="text-muted-foreground mt-0.5 size-4 shrink-0" />
            <div>
              <div>{s.addressLine1}</div>
              {s.addressLine2 && <div>{s.addressLine2}</div>}
              <div className="font-medium">{s.city}</div>
            </div>
          </div>

          <div className="grid grid-cols-2 gap-2 text-sm">
            <div><span className="text-muted-foreground text-xs">{td('form.slot')}</span><div>{td(`slots.${s.timeSlot}`)}</div></div>
            <div><span className="text-muted-foreground text-xs">{t('parcels')}</span><div className="tabular">{s.parcels}</div></div>
            <div className="col-span-2"><span className="text-muted-foreground text-xs">{t('deliveryNotes')}</span><div className="font-mono text-xs" dir="ltr">{s.deliveryNoteNumbers}</div></div>
            <div>
              <span className="text-muted-foreground text-xs">{t('toCollect')}</span>
              <div className={cn('tabular text-base font-semibold', s.codAmount > 0 && 'text-warning')}>{fmt.amount(s.codAmount)}</div>
            </div>
            {s.collectedAmount != null && (
              <div>
                <span className="text-muted-foreground text-xs">{t('collected')}</span>
                <div className="tabular text-success font-semibold">{fmt.amount(s.collectedAmount)}{s.collectedMethod && <span className="text-muted-foreground text-xs font-normal"> · {tp(s.collectedMethod)}</span>}</div>
              </div>
            )}
          </div>
          {s.notes && <p className="bg-muted/50 rounded-md p-2 text-sm whitespace-pre-line">{s.notes}</p>}

          <div className="grid grid-cols-2 gap-2">
            {s.contactPhone && (
              <Button variant="outline" className="h-12" asChild>
                <a href={`tel:${s.contactPhone}`}><Phone className="size-5" />{t('call')}</a>
              </Button>
            )}
            {s.status === 'Ready' && <Button className="h-12" disabled={busy} onClick={() => void start()}><Play className="size-5 rtl:-scale-x-100" />{t('start')}</Button>}
            {s.status === 'InTransit' && (
              <>
                <Button className="h-12" onClick={() => setDialog('deliver')}><CheckCircle2 className="size-5" />{t('delivered')}</Button>
                <Button variant="outline" className="text-destructive h-12" onClick={() => setDialog('fail')}><XCircle className="size-5" />{t('failed')}</Button>
              </>
            )}
          </div>
        </CardContent>
      </Card>
      {dialog === 'deliver' && <DeliverDialog mode="Driver" codAmount={s.codAmount} title={`${td('deliver.title')} · ${s.customerName}`} onSubmit={deliver} onClose={() => setDialog(null)} />}
      {dialog === 'fail' && <FailDialog onSubmit={fail} onClose={() => setDialog(null)} />}
    </li>
  );
}
