'use client';

import { useQuery } from '@tanstack/react-query';
import type { ColumnDef } from '@tanstack/react-table';
import { useTranslations } from 'next-intl';
import { ExportButton, PeriodFilter, presetRange, ToValidateNote, TotalTile } from '@/components/accounting/report-tools';
import { DataTable } from '@/components/data/data-table';
import { PageHeader } from '@/components/layout/page-header';
import { PermissionGate } from '@/components/layout/permission-gate';
import { Tabs, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { useListParams } from '@/hooks/use-list-params';
import { api, type Paged } from '@/lib/api-client';
import { useFormat } from '@/lib/format';

type Journal = 'Sales' | 'Purchases' | 'Cash' | 'Bank' | 'Misc';
type Line = { date: string; journal: Journal; journalCode: string; piece: string; account: string; auxiliary: string | null; partnerName: string | null; label: string; debit: number; credit: number };
type Entries = { lines: Paged<Line>; totalDebit: number; totalCredit: number; journals: { journal: Journal; code: string; debit: number; credit: number; lines: number }[] };

const JOURNALS: Journal[] = ['Sales', 'Purchases', 'Cash', 'Bank', 'Misc'];

/**
 * « Journaux comptables »: the entries (CGNC) built from the posted documents of the period, per journal (ventes, achats, caisse,
 * banque, opérations diverses), with the CSV / Excel export for the accounting software. Every piece balances (checked server-side).
 */
export default function JournalsPage() {
  const t = useTranslations('accounting');
  const fmt = useFormat();
  const [params, setParams] = useListParams({ pageSize: 50, ...presetRange('month') });
  const journal = (params.journal as Journal | undefined) ?? undefined;
  const query = { from: params.from as string, to: params.to as string, journal };
  const { data, isLoading, isError, refetch } = useQuery({
    queryKey: ['/accounting/entries', params],
    queryFn: () => api.get<Entries>('/accounting/entries', params),
    enabled: !!params.from && !!params.to,
  });

  const columns: ColumnDef<Line, unknown>[] = [
    { accessorKey: 'date', header: t('columns.date'), cell: ({ row }) => <span className="whitespace-nowrap">{fmt.date(row.original.date)}</span> },
    { accessorKey: 'journalCode', header: t('columns.journal'), cell: ({ row }) => <span className="font-mono text-xs" dir="ltr">{row.original.journalCode}</span> },
    { accessorKey: 'piece', header: t('columns.piece'), cell: ({ row }) => <span className="font-mono text-xs whitespace-nowrap" dir="ltr">{row.original.piece}</span> },
    { accessorKey: 'account', header: t('columns.account'), cell: ({ row }) => <span className="font-mono text-xs" dir="ltr">{row.original.account}</span> },
    { accessorKey: 'auxiliary', header: t('columns.auxiliary'), cell: ({ row }) => row.original.auxiliary
      ? <span title={row.original.partnerName ?? undefined} className="font-mono text-xs" dir="ltr">{row.original.auxiliary}</span> : null },
    { accessorKey: 'label', header: t('columns.label'), cell: ({ row }) => <span className="text-sm">{row.original.label}</span> },
    { accessorKey: 'debit', header: t('columns.debit'), meta: { align: 'end' }, cell: ({ row }) => row.original.debit ? <span className="tabular">{fmt.amount(row.original.debit)}</span> : null },
    { accessorKey: 'credit', header: t('columns.credit'), meta: { align: 'end' }, cell: ({ row }) => row.original.credit ? <span className="tabular">{fmt.amount(row.original.credit)}</span> : null },
  ];

  const fileBase = `ecritures-${params.from}-${params.to}`;
  return (
    <PermissionGate permission="Accounting.View">
      <PageHeader title={t('journals.title')} description={t('journals.hint')}
        actions={params.from && params.to && (
          <div className="flex gap-2">
            <ExportButton path="/accounting/entries/export" query={{ ...query, format: 'Csv' }} fileName={`${fileBase}.csv`} label={t('exportCsv')} csv />
            <ExportButton path="/accounting/entries/export" query={{ ...query, format: 'Xlsx' }} fileName={`${fileBase}.xlsx`} />
          </div>
        )} />
      <ToValidateNote>{t('journals.accountsNote')}</ToValidateNote>
      <Tabs value={journal ?? 'all'} onValueChange={(v) => setParams({ journal: v === 'all' ? undefined : v })} className="mb-3">
        <TabsList className="flex-wrap">
          <TabsTrigger value="all">{t('journals.all')}</TabsTrigger>
          {JOURNALS.map((j) => <TabsTrigger key={j} value={j}>{t(`journals.kinds.${j}`)}</TabsTrigger>)}
        </TabsList>
      </Tabs>
      {data && (
        <div className="mb-3 grid grid-cols-2 gap-2 sm:grid-cols-4">
          <TotalTile label={t('columns.debit')} value={fmt.amount(data.totalDebit)} />
          <TotalTile label={t('columns.credit')} value={fmt.amount(data.totalCredit)} />
          <TotalTile label={t('journals.balance')} value={fmt.amount(data.totalDebit - data.totalCredit)} tone={data.totalDebit === data.totalCredit ? 'success' : 'destructive'} />
          <TotalTile label={t('journals.lines')} value={String(data.lines.total)} />
        </div>
      )}
      <DataTable columns={columns} data={data?.lines} loading={isLoading} params={params} onParams={setParams} empty={t('journals.empty')}
        error={isError} onRetry={() => void refetch()} toolbar={<PeriodFilter params={params} onParams={setParams} />} />
    </PermissionGate>
  );
}
