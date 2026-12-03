'use client';

import { useQuery } from '@tanstack/react-query';
import type { ColumnDef } from '@tanstack/react-table';
import { useTranslations } from 'next-intl';
import { DataTable } from '@/components/data/data-table';
import { PageHeader } from '@/components/layout/page-header';
import { PermissionGate } from '@/components/layout/permission-gate';
import { Input } from '@/components/ui/input';
import { useListParams } from '@/hooks/use-list-params';
import { Link } from '@/i18n/navigation';
import { api, type Paged } from '@/lib/api-client';
import { useFormat } from '@/lib/format';
import { cn } from '@/lib/utils';

type Row = { id: string; date: string; variantId: string; sku: string; name: string; receiptId: string | null; receiptNumber: string | null;
  supplierInvoiceId: string | null; supplierCreditNoteId: string | null; sourceNumber: string | null; quantity: number; stockQuantity: number;
  unitDifference: number; stockAdjustment: number; amount: number; averageCostBefore: number; averageCostAfter: number };

const signed = (n: number) => (n > 0 ? 'text-warning' : n < 0 ? 'text-success' : '');

/**
 * « Écarts de prix d'achat »: each cost change known after a receipt (invoice at another price, supplier credit note). The part
 * still in stock went into the CUMP (stock revaluation); the part already sold is the variance, for the accountant.
 */
export default function PriceVariancesPage() {
  const t = useTranslations('purchasing');
  const td = useTranslations('documents');
  const fmt = useFormat();
  const [params, setParams] = useListParams();
  const { data, isLoading } = useQuery({ queryKey: ['/purchasing/price-variances', params], queryFn: () => api.get<Paged<Row>>('/purchasing/price-variances', params) });

  const columns: ColumnDef<Row, unknown>[] = [
    { accessorKey: 'date', header: td('date'), cell: ({ row }) => <span className="whitespace-nowrap">{fmt.date(row.original.date)}</span> },
    { accessorKey: 'name', header: td('product'), cell: ({ row }) => (
      <div><div>{row.original.name}</div><div className="text-muted-foreground font-mono text-xs" dir="ltr">{row.original.sku}</div></div>
    ) },
    { accessorKey: 'sourceNumber', header: t('priceVariances.source'), cell: ({ row }) => {
      const r = row.original;
      const href = r.supplierInvoiceId ? `/purchasing/invoices/${r.supplierInvoiceId}` : r.supplierCreditNoteId ? `/purchasing/credit-notes/${r.supplierCreditNoteId}` : null;
      return href ? <Link href={href} className="text-primary font-mono text-xs underline-offset-4 hover:underline" dir="ltr">{r.sourceNumber}</Link> : null;
    } },
    { accessorKey: 'receiptNumber', header: t('priceVariances.receipt'), cell: ({ row }) => row.original.receiptId
      ? <Link href={`/purchasing/receipts/${row.original.receiptId}`} className="text-primary font-mono text-xs underline-offset-4 hover:underline" dir="ltr">{row.original.receiptNumber}</Link>
      : <span className="text-muted-foreground">—</span> },
    { accessorKey: 'quantity', header: td('quantity'), meta: { align: 'end' }, cell: ({ row }) => fmt.qty(row.original.quantity) },
    { accessorKey: 'stockQuantity', header: t('priceVariances.inStock'), meta: { align: 'end' }, cell: ({ row }) => fmt.qty(row.original.stockQuantity) },
    { accessorKey: 'unitDifference', header: t('priceVariances.unitDifference'), meta: { align: 'end' }, cell: ({ row }) => <span className={cn('tabular', signed(row.original.unitDifference))}>{fmt.amount(row.original.unitDifference)}</span> },
    { id: 'cump', header: t('priceVariances.averageCost'), meta: { align: 'end' }, cell: ({ row }) => (
      <span className="tabular whitespace-nowrap" dir="ltr">{fmt.amount(row.original.averageCostBefore)} → {fmt.amount(row.original.averageCostAfter)}</span>
    ) },
    { accessorKey: 'stockAdjustment', header: t('priceVariances.stockAdjustment'), meta: { align: 'end' }, cell: ({ row }) => <span className="tabular">{fmt.amount(row.original.stockAdjustment)}</span> },
    { accessorKey: 'amount', header: t('priceVariances.amount'), meta: { align: 'end' }, cell: ({ row }) => <span className={cn('tabular font-medium', signed(row.original.amount))}>{fmt.amount(row.original.amount)}</span> },
  ];

  return (
    <PermissionGate permission="Purchasing.View">
      <PageHeader title={t('priceVariances.title')} description={t('priceVariances.hint')} />
      <DataTable columns={columns} data={data} loading={isLoading} params={params} onParams={setParams} empty={t('priceVariances.empty')}
        toolbar={
          <div className="flex flex-wrap gap-2">
            <Input type="date" className="h-9 w-40" aria-label={t('priceVariances.from')} value={(params.from as string) ?? ''} onChange={(e) => setParams({ from: e.target.value })} />
            <Input type="date" className="h-9 w-40" aria-label={t('priceVariances.to')} value={(params.to as string) ?? ''} onChange={(e) => setParams({ to: e.target.value })} />
          </div>
        } />
    </PermissionGate>
  );
}
