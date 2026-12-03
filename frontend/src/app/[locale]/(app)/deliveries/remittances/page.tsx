'use client';

import { useQuery, useQueryClient } from '@tanstack/react-query';
import type { ColumnDef } from '@tanstack/react-table';
import { HandCoins, Plus } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useState } from 'react';
import { DataTable } from '@/components/data/data-table';
import { StatusBadge } from '@/components/data/status-badge';
import { type PendingRemittance, REMITTANCE_STATUSES, type Remittance, type RemittanceRow, remittanceTone } from '@/components/deliveries/types';
import { PageHeader } from '@/components/layout/page-header';
import { PermissionGate } from '@/components/layout/permission-gate';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Skeleton } from '@/components/ui/skeleton';
import { useListParams } from '@/hooks/use-list-params';
import { useRouter } from '@/i18n/navigation';
import { api, type Paged } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';
import { useFormat } from '@/lib/format';
import { invalidateAreas } from '@/lib/query';
import { useCan } from '@/lib/session';
import { cn } from '@/lib/utils';

export default function RemittancesPage() {
  const t = useTranslations('deliveries.remittances');
  return (
    <PermissionGate permission="Deliveries.View">
      <PageHeader title={t('title')} description={t('hint')} />
      <Pending />
      <RemittanceList />
    </PermissionGate>
  );
}

/** Money collected by each driver / carrier and not yet in a remittance. */
function Pending() {
  const t = useTranslations('deliveries.remittances');
  const tc = useTranslations('common');
  const fmt = useFormat();
  const can = useCan();
  const router = useRouter();
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const [busy, setBusy] = useState<string | null>(null);
  const query = useQuery({ queryKey: ['/deliveries/remittances/pending'], queryFn: () => api.get<PendingRemittance[]>('/deliveries/remittances/pending') });

  const create = async (p: PendingRemittance) => {
    const key = p.driverId ?? p.carrierId ?? '';
    setBusy(key);
    try {
      const created = await api.post<Remittance>('/deliveries/remittances', { mode: p.mode, driverId: p.driverId, carrierId: p.carrierId });
      await invalidateAreas(queryClient, '/deliveries/remittances');
      router.push(`/deliveries/remittances/${created.id}`);
    } catch (e) {
      onError(e);
      setBusy(null);
    }
  };

  return (
    <Card className="mb-4 gap-3">
      <CardHeader><CardTitle className="flex items-center gap-2 text-base"><HandCoins className="text-muted-foreground size-4" />{t('pending')}</CardTitle></CardHeader>
      <CardContent>
        {query.isError ? (
          <div className="text-sm" role="alert"><span className="text-destructive">{tc('loadError')}</span><Button variant="link" size="sm" onClick={() => void query.refetch()}>{tc('retry')}</Button></div>
        ) : !query.data ? <Skeleton className="h-16 w-full" /> : query.data.length === 0 ? (
          <p className="text-muted-foreground py-4 text-center text-sm">{t('pendingEmpty')}</p>
        ) : (
          <ul className="divide-y">
            {query.data.map((p) => {
              const key = p.driverId ?? p.carrierId ?? '';
              return (
                <li key={key} className="flex flex-wrap items-center justify-between gap-3 py-2">
                  <div className="min-w-0">
                    <div className="font-medium">{p.name}</div>
                    <div className="text-muted-foreground text-xs">{t('shipmentsCount', { count: p.shipments })}</div>
                  </div>
                  <div className="flex items-center gap-3">
                    <span className="tabular font-semibold">{fmt.amount(p.collected)}</span>
                    {can('Deliveries.Remit') && (
                      <Button size="sm" disabled={busy !== null} onClick={() => void create(p)}><Plus className="size-4" />{t('create')}</Button>
                    )}
                  </div>
                </li>
              );
            })}
          </ul>
        )}
      </CardContent>
    </Card>
  );
}

function RemittanceList() {
  const t = useTranslations('deliveries');
  const tc = useTranslations('common');
  const fmt = useFormat();
  const router = useRouter();
  const [params, setParams] = useListParams();
  const { data, isLoading, isError, refetch } = useQuery({
    queryKey: ['/deliveries/remittances', params],
    queryFn: () => api.get<Paged<RemittanceRow>>('/deliveries/remittances', params),
  });

  const columns: ColumnDef<RemittanceRow, unknown>[] = [
    { accessorKey: 'number', header: t('remittances.number'), cell: ({ row }) => <span className="font-mono text-sm font-medium" dir="ltr">{row.original.number}</span> },
    { accessorKey: 'documentDate', header: t('remittances.date'), cell: ({ row }) => fmt.date(row.original.documentDate) },
    {
      id: 'by', header: t('remittances.name'),
      cell: ({ row }) => (
        <div>
          <div>{(row.original.mode === 'Driver' ? row.original.driverName : row.original.carrierName) ?? '—'}</div>
          <div className="text-muted-foreground text-xs">{t(`modes.${row.original.mode}`)}</div>
        </div>
      ),
    },
    { accessorKey: 'shipments', header: t('remittances.shipments'), meta: { align: 'end' } },
    { accessorKey: 'expectedTotal', header: t('remittances.expected'), meta: { align: 'end' }, cell: ({ row }) => fmt.amount(row.original.expectedTotal) },
    { accessorKey: 'feesTotal', header: t('remittances.fees'), meta: { align: 'end' }, cell: ({ row }) => fmt.amount(row.original.feesTotal) },
    { accessorKey: 'remittedTotal', header: t('remittances.remitted'), meta: { align: 'end' }, cell: ({ row }) => fmt.amount(row.original.remittedTotal) },
    {
      accessorKey: 'differenceTotal', header: t('remittances.difference'), meta: { align: 'end' },
      cell: ({ row }) => <span className={cn(row.original.differenceTotal < 0 && 'text-destructive font-medium')}>{fmt.amount(row.original.differenceTotal)}</span>,
    },
    { accessorKey: 'status', header: tc('status'), cell: ({ row }) => <StatusBadge tone={remittanceTone[row.original.status]}>{t(`remittanceStatuses.${row.original.status}`)}</StatusBadge> },
  ];

  return (
    <DataTable columns={columns} data={data} loading={isLoading} error={isError} onRetry={() => void refetch()} empty={t('remittances.empty')} params={params} onParams={setParams}
      onRowClick={(r) => router.push(`/deliveries/remittances/${r.id}`)}
      toolbar={
        <Select value={(params.status as string) ?? 'all'} onValueChange={(v) => setParams({ status: v === 'all' ? undefined : v })}>
          <SelectTrigger className="h-9 w-44" aria-label={tc('status')}><SelectValue /></SelectTrigger>
          <SelectContent>
            <SelectItem value="all">{t('remittances.allStatuses')}</SelectItem>
            {REMITTANCE_STATUSES.map((s) => <SelectItem key={s} value={s}>{t(`remittanceStatuses.${s}`)}</SelectItem>)}
          </SelectContent>
        </Select>
      } />
  );
}
