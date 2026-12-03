'use client';

import { useQuery } from '@tanstack/react-query';
import type { ColumnDef } from '@tanstack/react-table';
import { useTranslations } from 'next-intl';
import { ExportButton, ToValidateNote, TotalTile, YearPartFilter } from '@/components/accounting/report-tools';
import { DataTable } from '@/components/data/data-table';
import { StatusBadge } from '@/components/data/status-badge';
import { PageHeader } from '@/components/layout/page-header';
import { PermissionGate } from '@/components/layout/permission-gate';
import { useListParams } from '@/hooks/use-list-params';
import { Link } from '@/i18n/navigation';
import { api, type Paged } from '@/lib/api-client';
import { useFormat } from '@/lib/format';

type Row = { supplierInvoiceId: string; supplierName: string; supplierIce: string | null; invoiceNumber: string; internalNumber: string; invoiceDate: string; dueDate: string;
  paymentDates: string[]; daysLate: number; amountPaidLate: number; amountUnpaid: number; fine: number; status: 'PaidLate' | 'Unpaid' };
type Report = { year: number; quarter: number; from: string; to: string; rows: Paged<Row>; totalPaidLate: number; totalUnpaid: number; totalFine: number;
  fineFirstMonthRate: number; fineNextMonthRate: number };

const previousQuarter = () => {
  const d = new Date();
  const q = Math.floor(d.getUTCMonth() / 3);
  return q === 0 ? { year: d.getUTCFullYear() - 1, quarter: 4 } : { year: d.getUTCFullYear(), quarter: q };
};

/** « Retards de paiement (loi 69-21) »: quarterly statement of supplier invoices paid late or still unpaid after their due date. */
export default function LatePaymentsPage() {
  const t = useTranslations('accounting');
  const fmt = useFormat();
  const initial = previousQuarter();
  const [params, setParams] = useListParams({ year: initial.year, quarter: initial.quarter });
  const year = Number(params.year);
  const quarter = Number(params.quarter);
  const { data, isLoading, isError, refetch } = useQuery({ queryKey: ['/accounting/late-payments', params], queryFn: () => api.get<Report>('/accounting/late-payments', params) });

  const columns: ColumnDef<Row, unknown>[] = [
    { accessorKey: 'supplierName', header: t('columns.supplier'), cell: ({ row }) => (
      <div><div>{row.original.supplierName}</div>{row.original.supplierIce && <div className="text-muted-foreground font-mono text-xs" dir="ltr">{row.original.supplierIce}</div>}</div>
    ) },
    { accessorKey: 'invoiceNumber', header: t('columns.invoice'), cell: ({ row }) => (
      <div>
        <Link href={`/purchasing/invoices/${row.original.supplierInvoiceId}`} className="text-primary font-mono text-xs underline-offset-4 hover:underline" dir="ltr">{row.original.invoiceNumber}</Link>
        <div className="text-muted-foreground text-xs">{fmt.date(row.original.invoiceDate)}</div>
      </div>
    ) },
    { accessorKey: 'dueDate', header: t('columns.dueDate'), cell: ({ row }) => <span className="whitespace-nowrap">{fmt.date(row.original.dueDate)}</span> },
    { accessorKey: 'paymentDates', header: t('late.paymentDates'), cell: ({ row }) => <span className="text-xs">{row.original.paymentDates.map((d) => fmt.date(d)).join(', ') || '—'}</span> },
    { accessorKey: 'daysLate', header: t('late.daysLate'), meta: { align: 'end' }, cell: ({ row }) => <span className="tabular text-warning font-medium">{row.original.daysLate}</span> },
    { accessorKey: 'amountPaidLate', header: t('late.paidLate'), meta: { align: 'end' }, cell: ({ row }) => <span className="tabular">{fmt.amount(row.original.amountPaidLate)}</span> },
    { accessorKey: 'amountUnpaid', header: t('late.unpaid'), meta: { align: 'end' }, cell: ({ row }) => <span className="tabular">{fmt.amount(row.original.amountUnpaid)}</span> },
    { accessorKey: 'fine', header: t('late.fine'), meta: { align: 'end' }, cell: ({ row }) => <span className="tabular text-muted-foreground">{fmt.amount(row.original.fine)}</span> },
    { accessorKey: 'status', header: t('columns.status'), cell: ({ row }) => (
      <StatusBadge tone={row.original.status === 'Unpaid' ? 'danger' : 'warning'}>{t(`late.statuses.${row.original.status}`)}</StatusBadge>
    ) },
  ];

  return (
    <PermissionGate permission="Accounting.View">
      <PageHeader title={t('late.title')} description={t('late.hint')}
        actions={<ExportButton path="/accounting/late-payments/xlsx" query={{ year, quarter }} fileName={`retards-paiement-${year}-T${quarter}.xlsx`} />} />
      <ToValidateNote>
        {data ? t('late.fineNote', { first: fmt.percent(data.fineFirstMonthRate), next: fmt.percent(data.fineNextMonthRate) }) : t('toValidate')}
      </ToValidateNote>
      {data && (
        <div className="mb-3 grid grid-cols-2 gap-2 sm:grid-cols-3">
          <TotalTile label={t('late.paidLate')} value={fmt.amount(data.totalPaidLate)} tone="warning" />
          <TotalTile label={t('late.unpaid')} value={fmt.amount(data.totalUnpaid)} tone={data.totalUnpaid > 0 ? 'destructive' : undefined} />
          <TotalTile label={t('late.fine')} value={fmt.amount(data.totalFine)} />
        </div>
      )}
      <DataTable columns={columns} data={data?.rows} loading={isLoading} params={params} onParams={setParams} empty={t('late.empty')}
        error={isError} onRetry={() => void refetch()}
        toolbar={<YearPartFilter year={year} part={quarter} kind="quarter" onChange={(y, q) => setParams({ year: y, quarter: q })} />} />
    </PermissionGate>
  );
}
