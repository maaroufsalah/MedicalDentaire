'use client';

import { useQuery } from '@tanstack/react-query';
import type { ColumnDef } from '@tanstack/react-table';
import { Plus } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { DataTable } from '@/components/data/data-table';
import { ShipmentStatusBadge, useCarriers, useDrivers } from '@/components/deliveries/shared';
import { SHIPMENT_STATUSES, type ShipmentRow } from '@/components/deliveries/types';
import { PageHeader } from '@/components/layout/page-header';
import { PermissionGate } from '@/components/layout/permission-gate';
import { Button } from '@/components/ui/button';
import { Checkbox } from '@/components/ui/checkbox';
import { Input } from '@/components/ui/input';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { useListParams } from '@/hooks/use-list-params';
import { Link, useRouter } from '@/i18n/navigation';
import { api, type Paged } from '@/lib/api-client';
import { useFormat } from '@/lib/format';
import { useCan } from '@/lib/session';

export default function ShipmentsPage() {
  return (
    <PermissionGate permission="Deliveries.View">
      <ShipmentList />
    </PermissionGate>
  );
}

function ShipmentList() {
  const t = useTranslations('deliveries');
  const tc = useTranslations('common');
  const fmt = useFormat();
  const can = useCan();
  const router = useRouter();
  const [params, setParams] = useListParams();
  const drivers = useDrivers();
  const carriers = useCarriers();
  const { data, isLoading, isError, refetch } = useQuery({
    queryKey: ['/deliveries/shipments', params],
    queryFn: () => api.get<Paged<ShipmentRow>>('/deliveries/shipments', params),
  });

  const columns: ColumnDef<ShipmentRow, unknown>[] = [
    { accessorKey: 'number', header: t('shipments.number'), cell: ({ row }) => <span className="font-mono text-sm font-medium" dir="ltr">{row.original.number}</span> },
    { accessorKey: 'scheduledDate', header: t('shipments.scheduledDate'), cell: ({ row }) => fmt.date(row.original.scheduledDate) },
    { accessorKey: 'timeSlot', header: t('shipments.slot'), cell: ({ row }) => t(`slots.${row.original.timeSlot}`) },
    {
      accessorKey: 'customerName', header: t('shipments.customer'),
      cell: ({ row }) => (
        <div className="min-w-0">
          <div className="truncate">{row.original.customerName}</div>
          {row.original.deliveryNoteNumbers && <div className="text-muted-foreground font-mono text-xs" dir="ltr">{row.original.deliveryNoteNumbers}</div>}
        </div>
      ),
    },
    { accessorKey: 'city', header: t('shipments.city') },
    {
      id: 'by', header: t('shipments.carrierOrDriver'),
      cell: ({ row }) => (
        <div>
          <div>{(row.original.mode === 'Driver' ? row.original.driverName : row.original.carrierName) ?? '—'}</div>
          <div className="text-muted-foreground text-xs">{t(`modes.${row.original.mode}`)}</div>
        </div>
      ),
    },
    { accessorKey: 'parcels', header: t('shipments.parcels'), meta: { align: 'end' } },
    { accessorKey: 'codAmount', header: t('shipments.cod'), meta: { align: 'end' }, cell: ({ row }) => (row.original.codAmount > 0 ? fmt.amount(row.original.codAmount) : '—') },
    { accessorKey: 'status', header: tc('status'), cell: ({ row }) => <ShipmentStatusBadge status={row.original.status} late={row.original.late} /> },
  ];

  const toggle = (key: 'late' | 'codPending', on: boolean) => setParams({ [key]: on ? 'true' : undefined });

  return (
    <>
      <PageHeader title={t('shipments.title')} description={t('shipments.hint')} actions={
        can('Deliveries.Manage') && <Button size="sm" asChild><Link href="/deliveries/shipments/new"><Plus className="size-4" />{t('shipments.new')}</Link></Button>
      } />
      <DataTable columns={columns} data={data} loading={isLoading} error={isError} onRetry={() => void refetch()} empty={t('shipments.empty')} params={params} onParams={setParams}
        onRowClick={(r) => router.push(`/deliveries/shipments/${r.id}`)} rowClassName={(r) => (r.late ? 'bg-destructive-subtle/40' : undefined)}
        toolbar={
          <div className="flex flex-wrap items-center gap-2">
            <Select value={(params.status as string) ?? 'all'} onValueChange={(v) => setParams({ status: v === 'all' ? undefined : v })}>
              <SelectTrigger className="h-9 w-40" aria-label={tc('status')}><SelectValue /></SelectTrigger>
              <SelectContent>
                <SelectItem value="all">{t('shipments.allStatuses')}</SelectItem>
                {SHIPMENT_STATUSES.map((s) => <SelectItem key={s} value={s}>{t(`statuses.${s}`)}</SelectItem>)}
              </SelectContent>
            </Select>
            <label className="flex items-center gap-1.5 text-sm">
              <span className="text-muted-foreground">{t('shipments.from')}</span>
              <Input type="date" dir="ltr" className="h-9 w-36" value={(params.from as string) ?? ''} onChange={(e) => setParams({ from: e.target.value || undefined })} />
            </label>
            <label className="flex items-center gap-1.5 text-sm">
              <span className="text-muted-foreground">{t('shipments.to')}</span>
              <Input type="date" dir="ltr" className="h-9 w-36" value={(params.to as string) ?? ''} onChange={(e) => setParams({ to: e.target.value || undefined })} />
            </label>
            <Select value={(params.driverId as string) ?? 'all'} onValueChange={(v) => setParams({ driverId: v === 'all' ? undefined : v })}>
              <SelectTrigger className="h-9 w-44" aria-label={t('form.driver')}><SelectValue /></SelectTrigger>
              <SelectContent>
                <SelectItem value="all">{t('shipments.allDrivers')}</SelectItem>
                {(drivers.data ?? []).map((d) => <SelectItem key={d.id} value={d.id}>{d.label}</SelectItem>)}
              </SelectContent>
            </Select>
            <Select value={(params.carrierId as string) ?? 'all'} onValueChange={(v) => setParams({ carrierId: v === 'all' ? undefined : v })}>
              <SelectTrigger className="h-9 w-44" aria-label={t('form.carrier')}><SelectValue /></SelectTrigger>
              <SelectContent>
                <SelectItem value="all">{t('shipments.allCarriers')}</SelectItem>
                {(carriers.data?.items ?? []).map((c) => <SelectItem key={c.id} value={c.id}>{c.name}</SelectItem>)}
              </SelectContent>
            </Select>
            <label className="flex items-center gap-2 text-sm">
              <Checkbox checked={params.late === 'true'} onCheckedChange={(c) => toggle('late', c === true)} />{t('shipments.lateOnly')}
            </label>
            <label className="flex items-center gap-2 text-sm">
              <Checkbox checked={params.codPending === 'true'} onCheckedChange={(c) => toggle('codPending', c === true)} />{t('shipments.codPending')}
            </label>
          </div>
        } />
    </>
  );
}
