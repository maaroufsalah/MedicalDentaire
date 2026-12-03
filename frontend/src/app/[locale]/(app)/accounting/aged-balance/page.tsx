'use client';

import { useQuery } from '@tanstack/react-query';
import type { ColumnDef } from '@tanstack/react-table';
import { useTranslations } from 'next-intl';
import { ExportButton, ToValidateNote, TotalTile } from '@/components/accounting/report-tools';
import { DataTable } from '@/components/data/data-table';
import { PageHeader } from '@/components/layout/page-header';
import { PermissionGate } from '@/components/layout/permission-gate';
import { Input } from '@/components/ui/input';
import { Tabs, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { useListParams } from '@/hooks/use-list-params';
import { Link } from '@/i18n/navigation';
import { api, type Paged } from '@/lib/api-client';
import { todayIso, useFormat } from '@/lib/format';
import { cn } from '@/lib/utils';

type Kind = 'Customer' | 'Supplier';
type Row = { partnerId: string; code: string; name: string; ice: string | null; notDue: number; buckets: number[]; total: number; documents: number };
type Aged = { kind: Kind; asOf: string; bucketBounds: number[]; rows: Paged<Row>; notDue: number; buckets: number[]; total: number };

/** Bucket labels from the configured bounds: 1–30, 31–60, 61–90, > 90 days. */
function bucketLabels(bounds: number[], t: (key: string, values?: Record<string, string>) => string) {
  return [
    ...bounds.map((b, i) => t('aged.bucket', { from: String(i === 0 ? 1 : bounds[i - 1]! + 1), to: String(b) })),
    t('aged.beyond', { days: String(bounds[bounds.length - 1] ?? 0) }),
  ];
}

/** « Balance âgée »: open balances of customers or suppliers at a date, split by days past due (buckets from the settings). */
export default function AgedBalancePage() {
  const t = useTranslations('accounting');
  const fmt = useFormat();
  const [params, setParams] = useListParams({ asOf: todayIso() });
  const kind = (params.kind as Kind | undefined) ?? 'Customer';
  const { data, isLoading, isError, refetch } = useQuery({
    queryKey: ['/accounting/aged-balance', params, kind],
    queryFn: () => api.get<Aged>('/accounting/aged-balance', { ...params, kind }),
  });
  const labels = data ? bucketLabels(data.bucketBounds, t) : [];
  const amount = (n: number, overdue = false) => n ? <span className={cn('tabular', overdue && 'text-warning')}>{fmt.amount(n)}</span> : <span className="text-muted-foreground">—</span>;

  const columns: ColumnDef<Row, unknown>[] = [
    { accessorKey: 'name', header: kind === 'Customer' ? t('columns.customer') : t('columns.supplier'), meta: { sortKey: 'name' }, cell: ({ row }) => (
      <div>
        <Link href={`/partners/${kind === 'Customer' ? 'customers' : 'suppliers'}/${row.original.partnerId}`} className="hover:underline">{row.original.name}</Link>
        <div className="text-muted-foreground font-mono text-xs" dir="ltr">{row.original.code}{row.original.ice ? ` · ${row.original.ice}` : ''}</div>
      </div>
    ) },
    { accessorKey: 'notDue', header: t('aged.notDue'), meta: { align: 'end' }, cell: ({ row }) => amount(row.original.notDue) },
    ...labels.map((label, i): ColumnDef<Row, unknown> => ({
      id: `b${i}`, header: label, meta: { align: 'end' }, cell: ({ row }) => amount(row.original.buckets[i] ?? 0, true),
    })),
    { accessorKey: 'total', header: t('columns.total'), meta: { align: 'end', sortKey: 'total' }, cell: ({ row }) => <span className="tabular font-semibold">{fmt.amount(row.original.total)}</span> },
  ];

  return (
    <PermissionGate permission="Accounting.View">
      <PageHeader title={t('aged.title')} description={t('aged.hint')}
        actions={<ExportButton path="/accounting/aged-balance/xlsx" query={{ kind, asOf: params.asOf as string }}
          fileName={`balance-agee-${kind === 'Customer' ? 'clients' : 'fournisseurs'}-${params.asOf}.xlsx`} />} />
      <ToValidateNote>{t('aged.bucketsNote')}</ToValidateNote>
      <Tabs value={kind} onValueChange={(v) => setParams({ kind: v })} className="mb-3">
        <TabsList>
          <TabsTrigger value="Customer">{t('aged.customers')}</TabsTrigger>
          <TabsTrigger value="Supplier">{t('aged.suppliers')}</TabsTrigger>
        </TabsList>
      </Tabs>
      {data && (
        <div className="mb-3 grid grid-cols-2 gap-2 sm:grid-cols-3 lg:grid-cols-6">
          <TotalTile label={t('aged.notDue')} value={fmt.amount(data.notDue)} />
          {labels.map((l, i) => <TotalTile key={l} label={l} value={fmt.amount(data.buckets[i] ?? 0)} tone={(data.buckets[i] ?? 0) > 0 ? 'warning' : undefined} />)}
          <TotalTile label={t('columns.total')} value={fmt.amount(data.total)} />
        </div>
      )}
      <DataTable columns={columns} data={data?.rows} loading={isLoading} params={params} onParams={setParams} empty={t('aged.empty')}
        error={isError} onRetry={() => void refetch()}
        toolbar={<Input type="date" className="h-9 w-40" aria-label={t('aged.asOf')} value={(params.asOf as string) ?? ''} onChange={(e) => setParams({ asOf: e.target.value })} />} />
    </PermissionGate>
  );
}
