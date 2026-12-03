'use client';

import { useQuery } from '@tanstack/react-query';
import type { ColumnDef } from '@tanstack/react-table';
import { useTranslations } from 'next-intl';
import { ExportButton, ToValidateNote, TotalTile, YearPartFilter } from '@/components/accounting/report-tools';
import { DataTable } from '@/components/data/data-table';
import { PageHeader } from '@/components/layout/page-header';
import { PermissionGate } from '@/components/layout/permission-gate';
import { useListParams } from '@/hooks/use-list-params';
import { api, type Paged } from '@/lib/api-client';
import { useFormat } from '@/lib/format';

type Row = { paymentId: string; number: string; date: string; customerCode: string; customerName: string; invoices: string; amount: number; stampDuty: number; chargedToCustomer: boolean };
type Report = { year: number; month: number; rows: Paged<Row>; count: number; totalAmount: number; totalStampDuty: number };

/** « État du droit de timbre »: the duty of every cash collection of the month, to declare and pay. */
export default function StampDutyPage() {
  const t = useTranslations('accounting');
  const fmt = useFormat();
  const now = new Date();
  const [params, setParams] = useListParams({ year: now.getUTCFullYear(), month: now.getUTCMonth() + 1 });
  const year = Number(params.year);
  const month = Number(params.month);
  const { data, isLoading, isError, refetch } = useQuery({ queryKey: ['/accounting/stamp-duty', params], queryFn: () => api.get<Report>('/accounting/stamp-duty', params) });

  const columns: ColumnDef<Row, unknown>[] = [
    { accessorKey: 'date', header: t('columns.date'), cell: ({ row }) => <span className="whitespace-nowrap">{fmt.date(row.original.date)}</span> },
    { accessorKey: 'number', header: t('stamp.payment'), cell: ({ row }) => <span className="font-mono text-xs" dir="ltr">{row.original.number}</span> },
    { accessorKey: 'customerName', header: t('columns.customer'), cell: ({ row }) => (
      <div><div>{row.original.customerName}</div><div className="text-muted-foreground font-mono text-xs" dir="ltr">{row.original.customerCode}</div></div>
    ) },
    { accessorKey: 'invoices', header: t('stamp.invoices'), cell: ({ row }) => <span className="font-mono text-xs" dir="ltr">{row.original.invoices || '—'}</span> },
    { accessorKey: 'amount', header: t('stamp.amount'), meta: { align: 'end' }, cell: ({ row }) => <span className="tabular">{fmt.amount(row.original.amount)}</span> },
    { accessorKey: 'stampDuty', header: t('stamp.duty'), meta: { align: 'end' }, cell: ({ row }) => <span className="tabular font-medium">{fmt.amount(row.original.stampDuty)}</span> },
    { accessorKey: 'chargedToCustomer', header: t('stamp.borneBy'), cell: ({ row }) => <span className="text-xs">{row.original.chargedToCustomer ? t('stamp.customer') : t('stamp.company')}</span> },
  ];

  return (
    <PermissionGate permission="Accounting.View">
      <PageHeader title={t('stamp.title')} description={t('stamp.hint')}
        actions={<ExportButton path="/accounting/stamp-duty/xlsx" query={{ year, month }} fileName={`droit-de-timbre-${year}-${String(month).padStart(2, '0')}.xlsx`} />} />
      <ToValidateNote />
      {data && (
        <div className="mb-3 grid grid-cols-3 gap-2">
          <TotalTile label={t('stamp.count')} value={String(data.count)} />
          <TotalTile label={t('stamp.amount')} value={fmt.amount(data.totalAmount)} />
          <TotalTile label={t('stamp.total')} value={fmt.amount(data.totalStampDuty)} tone="success" />
        </div>
      )}
      <DataTable columns={columns} data={data?.rows} loading={isLoading} params={params} onParams={setParams} empty={t('stamp.empty')}
        error={isError} onRetry={() => void refetch()}
        toolbar={<YearPartFilter year={year} part={month} kind="month" onChange={(y, m) => setParams({ year: y, month: m })} />} />
    </PermissionGate>
  );
}
