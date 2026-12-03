'use client';

import { useQuery, useQueryClient } from '@tanstack/react-query';
import { ArrowDown, ArrowUp, Save } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useState } from 'react';
import { toast } from 'sonner';
import { StateMessage } from '@/components/data/query-state';
import { FieldLabel, ShipmentStatusBadge, useDrivers } from '@/components/deliveries/shared';
import type { ShipmentRow } from '@/components/deliveries/types';
import { PrintButton } from '@/components/documents/print-button';
import { PageHeader } from '@/components/layout/page-header';
import { PermissionGate } from '@/components/layout/permission-gate';
import { Button } from '@/components/ui/button';
import { Card, CardContent } from '@/components/ui/card';
import { Input } from '@/components/ui/input';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Skeleton } from '@/components/ui/skeleton';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import { useListParams } from '@/hooks/use-list-params';
import { Link } from '@/i18n/navigation';
import { api, type Paged } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';
import { todayIso, useFormat } from '@/lib/format';
import { useCan } from '@/lib/session';

export default function RoutesPage() {
  return (
    <PermissionGate permission="Deliveries.View">
      <Routes />
    </PermissionGate>
  );
}

/** A driver's stops for one day, in the order he will visit them (printed on the route sheet). */
function Routes() {
  const t = useTranslations('deliveries');
  const [params, setParams] = useListParams();
  const date = (params.date as string) || todayIso();
  const driverId = (params.driverId as string) || null;
  const drivers = useDrivers();

  return (
    <>
      <PageHeader title={t('routes.title')} description={t('routes.hint')} actions={
        driverId && <PrintButton path="/deliveries/route-sheet/pdf" params={{ date, driverId }} label={t('routes.sheet')} />
      } />
      <Card className="mb-4">
        <CardContent className="flex flex-wrap items-end gap-4">
          <div className="flex flex-col gap-2">
            <FieldLabel htmlFor="route-date">{t('routes.date')}</FieldLabel>
            <Input id="route-date" type="date" dir="ltr" className="w-44" value={date} onChange={(e) => setParams({ date: e.target.value || undefined })} />
          </div>
          <div className="flex flex-col gap-2">
            <FieldLabel>{t('routes.driver')}</FieldLabel>
            <Select value={driverId ?? undefined} onValueChange={(v) => setParams({ driverId: v })}>
              <SelectTrigger className="w-60"><SelectValue placeholder={t('routes.pickDriver')} /></SelectTrigger>
              <SelectContent>{(drivers.data ?? []).map((d) => <SelectItem key={d.id} value={d.id}>{d.label}</SelectItem>)}</SelectContent>
            </Select>
          </div>
        </CardContent>
      </Card>
      {driverId ? <Stops key={`${date}-${driverId}`} date={date} driverId={driverId} /> : <StateMessage title={t('routes.pickDriver')} />}
    </>
  );
}

function Stops({ date, driverId }: { date: string; driverId: string }) {
  const t = useTranslations('deliveries');
  const tc = useTranslations('common');
  const fmt = useFormat();
  const can = useCan();
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const key = ['/deliveries/shipments', { driverId, from: date, to: date, pageSize: 200 }];
  const query = useQuery({
    queryKey: key,
    queryFn: () => api.get<Paged<ShipmentRow>>('/deliveries/shipments', { driverId, from: date, to: date, pageSize: 200 }),
  });
  const [order, setOrder] = useState<string[] | null>(null);
  const [busy, setBusy] = useState(false);
  const manage = can('Deliveries.Manage');

  if (query.isError) return <StateMessage title={tc('loadError')} onRetry={() => void query.refetch()} />;
  if (!query.data) return <Skeleton className="h-64 w-full rounded-xl" />;

  const active = query.data.items.filter((s) => s.status !== 'Cancelled').sort((a, b) => a.routeOrder - b.routeOrder);
  const ids = order ?? active.map((s) => s.id);
  const rows = ids.map((id) => active.find((s) => s.id === id)).filter((s): s is ShipmentRow => !!s);
  const dirty = order !== null;

  const swap = (i: number, j: number) => {
    const next = [...ids];
    [next[i], next[j]] = [next[j]!, next[i]!];
    setOrder(next);
  };

  const save = async () => {
    setBusy(true);
    try {
      await api.post('/deliveries/route/reorder', { shipmentIds: ids });
      await queryClient.invalidateQueries({ queryKey: ['/deliveries/shipments'] });
      setOrder(null);
      toast.success(t('routes.saved'));
    } catch (e) {
      onError(e);
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="bg-card rounded-xl border">
      {manage && rows.length > 1 && (
        <div className="flex justify-end border-b p-3">
          <Button size="sm" disabled={!dirty || busy} onClick={() => void save()}><Save className="size-4" />{t('routes.saveOrder')}</Button>
        </div>
      )}
      <div className="overflow-x-auto">
        <Table>
          <TableHeader>
            <TableRow className="bg-muted/50">
              <TableHead className="w-12 text-center">{t('routes.stop')}</TableHead>
              <TableHead>{t('shipments.number')}</TableHead>
              <TableHead>{t('shipments.customer')}</TableHead>
              <TableHead>{t('shipments.city')}</TableHead>
              <TableHead>{t('shipments.slot')}</TableHead>
              <TableHead className="text-end">{t('shipments.parcels')}</TableHead>
              <TableHead className="text-end">{t('shipments.cod')}</TableHead>
              <TableHead>{tc('status')}</TableHead>
              {manage && <TableHead className="w-24" />}
            </TableRow>
          </TableHeader>
          <TableBody>
            {rows.map((s, i) => (
              <TableRow key={s.id}>
                <TableCell className="tabular text-center font-medium">{i + 1}</TableCell>
                <TableCell><Link href={`/deliveries/shipments/${s.id}`} className="text-primary font-mono hover:underline" dir="ltr">{s.number}</Link></TableCell>
                <TableCell>{s.customerName}</TableCell>
                <TableCell>{s.city}</TableCell>
                <TableCell>{t(`slots.${s.timeSlot}`)}</TableCell>
                <TableCell className="tabular text-end">{s.parcels}</TableCell>
                <TableCell className="tabular text-end">{s.codAmount > 0 ? fmt.amount(s.codAmount) : '—'}</TableCell>
                <TableCell><ShipmentStatusBadge status={s.status} late={s.late} /></TableCell>
                {manage && (
                  <TableCell>
                    <div className="flex gap-1">
                      <Button variant="ghost" size="icon-sm" disabled={i === 0} onClick={() => swap(i, i - 1)} aria-label={t('routes.up')}><ArrowUp className="size-4" /></Button>
                      <Button variant="ghost" size="icon-sm" disabled={i === rows.length - 1} onClick={() => swap(i, i + 1)} aria-label={t('routes.down')}><ArrowDown className="size-4" /></Button>
                    </div>
                  </TableCell>
                )}
              </TableRow>
            ))}
            {rows.length === 0 && (
              <TableRow><TableCell colSpan={manage ? 9 : 8} className="text-muted-foreground h-24 text-center">{t('routes.empty')}</TableCell></TableRow>
            )}
          </TableBody>
        </Table>
      </div>
    </div>
  );
}
