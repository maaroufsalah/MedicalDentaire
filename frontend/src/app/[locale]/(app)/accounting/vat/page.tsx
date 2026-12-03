'use client';

import { useQuery } from '@tanstack/react-query';
import type { ColumnDef } from '@tanstack/react-table';
import { useTranslations } from 'next-intl';
import { ExportButton, PeriodFilter, presetRange, ToValidateNote, TotalTile } from '@/components/accounting/report-tools';
import { DataTable } from '@/components/data/data-table';
import { StatusBadge } from '@/components/data/status-badge';
import { PageHeader } from '@/components/layout/page-header';
import { PermissionGate } from '@/components/layout/permission-gate';
import { Tabs, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { useListParams } from '@/hooks/use-list-params';
import { api, type Paged } from '@/lib/api-client';
import { useFormat } from '@/lib/format';
import { cn } from '@/lib/utils';

type Side = 'Collected' | 'Deductible';
type Line = { date: string; documentKind: string; documentNumber: string; partnerReference: string | null; documentDate: string; partnerName: string; ice: string | null;
  identifiantFiscal: string | null; description: string; rate: number; ht: number; tax: number; ttc: number; paymentNumber: string | null; paymentDate: string | null;
  paymentMethod: string | null; paymentInfo: string | null };
type Journal = { side: Side; basis: 'Invoice' | 'Payment'; regime: 'Debits' | 'Encaissements'; lines: Paged<Line>; totals: { rate: number; ht: number; tax: number; ttc: number }[];
  totalHt: number; totalTax: number; totalTtc: number };

/**
 * « TVA »: journal of VAT collected (sales) and of deductible VAT (purchases) for a month or a quarter, built per the regime setting
 * (débits: documents of the period; encaissements: payments of the period, pro rata). The deductible export is the « Relevé des déductions ».
 */
export default function VatPage() {
  const t = useTranslations('accounting');
  const tp = useTranslations('payments');
  const fmt = useFormat();
  const [params, setParams] = useListParams({ pageSize: 50, ...presetRange('month') });
  const side = (params.side as Side | undefined) ?? 'Collected';
  const { data, isLoading, isError, refetch } = useQuery({
    queryKey: ['/accounting/vat', params, side],
    queryFn: () => api.get<Journal>('/accounting/vat', { ...params, side }),
    enabled: !!params.from && !!params.to,
  });
  const signed = (n: number) => <span className={cn('tabular', n < 0 && 'text-destructive')}>{fmt.amount(n)}</span>;

  const columns: ColumnDef<Line, unknown>[] = [
    { accessorKey: 'date', header: t('columns.date'), cell: ({ row }) => <span className="whitespace-nowrap">{fmt.date(row.original.date)}</span> },
    { accessorKey: 'documentNumber', header: t('columns.document'), cell: ({ row }) => (
      <div>
        <div className="font-mono text-xs whitespace-nowrap" dir="ltr">{row.original.documentNumber}</div>
        {row.original.partnerReference && <div className="text-muted-foreground font-mono text-xs" dir="ltr">{row.original.partnerReference}</div>}
      </div>
    ) },
    { accessorKey: 'partnerName', header: side === 'Collected' ? t('columns.customer') : t('columns.supplier'), cell: ({ row }) => (
      <div>
        <div>{row.original.partnerName}</div>
        <div className="text-muted-foreground font-mono text-xs" dir="ltr">{[row.original.ice, row.original.identifiantFiscal].filter(Boolean).join(' · ')}</div>
      </div>
    ) },
    { accessorKey: 'rate', header: t('columns.rate'), meta: { align: 'end' }, cell: ({ row }) => fmt.percent(row.original.rate) },
    { accessorKey: 'ht', header: t('columns.ht'), meta: { align: 'end' }, cell: ({ row }) => signed(row.original.ht) },
    { accessorKey: 'tax', header: t('columns.vat'), meta: { align: 'end' }, cell: ({ row }) => <span className="font-medium">{signed(row.original.tax)}</span> },
    { accessorKey: 'ttc', header: t('columns.ttc'), meta: { align: 'end' }, cell: ({ row }) => signed(row.original.ttc) },
    { id: 'payment', header: t('columns.payment'), cell: ({ row }) => row.original.paymentDate
      ? <span className="text-xs whitespace-nowrap">{fmt.date(row.original.paymentDate)} · {row.original.paymentMethod && tp(`methods.${row.original.paymentMethod}`)}</span>
      : <span className="text-muted-foreground text-xs">{t('vat.unpaid')}</span> },
  ];

  const query = { side, from: params.from as string, to: params.to as string };
  return (
    <PermissionGate permission="Accounting.View">
      <PageHeader title={t('vat.title')} description={t('vat.hint')}
        actions={params.from && params.to && (
          <ExportButton path="/accounting/vat/xlsx" query={query} label={side === 'Deductible' ? t('vat.exportDeductions') : t('vat.exportCollected')}
            fileName={`${side === 'Deductible' ? 'releve-deductions' : 'tva-collectee'}-${params.from}-${params.to}.xlsx`} />
        )} />
      <ToValidateNote />
      <div className="mb-3 flex flex-wrap items-center gap-3">
        <Tabs value={side} onValueChange={(v) => setParams({ side: v })}>
          <TabsList>
            <TabsTrigger value="Collected">{t('vat.collected')}</TabsTrigger>
            <TabsTrigger value="Deductible">{t('vat.deductible')}</TabsTrigger>
          </TabsList>
        </Tabs>
        {data && (
          <StatusBadge tone="info">{t(`vat.regimes.${data.regime}`)} · {t(`vat.bases.${data.basis}`)}</StatusBadge>
        )}
      </div>
      {data && (
        <div className="mb-3 grid grid-cols-2 gap-2 sm:grid-cols-4">
          {data.totals.map((r) => <TotalTile key={r.rate} label={t('vat.vatAt', { rate: fmt.percent(r.rate) })} value={fmt.amount(r.tax)} />)}
          <TotalTile label={t('vat.totalHt')} value={fmt.amount(data.totalHt)} />
          <TotalTile label={side === 'Collected' ? t('vat.totalCollected') : t('vat.totalDeductible')} value={fmt.amount(data.totalTax)} tone="success" />
        </div>
      )}
      <DataTable columns={columns} data={data?.lines} loading={isLoading} params={params} onParams={setParams} empty={t('vat.empty')}
        error={isError} onRetry={() => void refetch()} toolbar={<PeriodFilter params={params} onParams={setParams} />} />
    </PermissionGate>
  );
}
