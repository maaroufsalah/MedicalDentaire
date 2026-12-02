'use client';

import { useQuery } from '@tanstack/react-query';
import type { ColumnDef } from '@tanstack/react-table';
import { useTranslations } from 'next-intl';
import { DataTable } from '@/components/data/data-table';
import { StatusBadge, statusTone } from '@/components/data/status-badge';
import { Progress } from '@/components/documents/progress';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { useListParams } from '@/hooks/use-list-params';
import { useRouter } from '@/i18n/navigation';
import { api, type Paged } from '@/lib/api-client';
import { useFormat } from '@/lib/format';

export type DocumentRow = { id: string; number: string; date: string; partnerId: string; partnerName: string; totalTtc: number; status: string; progress: number; reference: string | null; balance: number };

/** Generic document list (orders, receipts, invoices...): number, date, partner, amount, status. */
export function DocumentList({ endpoint, href, statuses, partnerLabel, showAmount = true, showProgress, progressLabel, showBalance, referenceLabel, toolbar, extraQuery, empty }: {
  endpoint: string; href: string; statuses: readonly string[]; partnerLabel: string; showAmount?: boolean; showProgress?: boolean; progressLabel?: string;
  showBalance?: boolean; referenceLabel?: string; toolbar?: React.ReactNode; extraQuery?: Record<string, string>; empty?: string;
}) {
  const t = useTranslations('documents');
  const tc = useTranslations('common');
  const fmt = useFormat();
  const router = useRouter();
  const [params, setParams] = useListParams();
  const query = { ...params, ...extraQuery };
  const { data, isLoading, isError, refetch } = useQuery({ queryKey: [endpoint, query], queryFn: () => api.get<Paged<DocumentRow>>(endpoint, query) });

  const columns: ColumnDef<DocumentRow, unknown>[] = [
    { accessorKey: 'number', header: t('number'), cell: ({ row }) => <span className="font-mono text-sm font-medium" dir="ltr">{row.original.number}</span> },
    { accessorKey: 'date', header: t('date'), cell: ({ row }) => fmt.date(row.original.date) },
    { accessorKey: 'partnerName', header: partnerLabel },
    ...(referenceLabel ? [{ accessorKey: 'reference', header: referenceLabel, cell: ({ row }) => <span className="font-mono text-xs" dir="ltr">{row.original.reference}</span> } as ColumnDef<DocumentRow, unknown>] : []),
    ...(showAmount ? [{ accessorKey: 'totalTtc', header: t('totalTtc'), meta: { align: 'end' }, cell: ({ row }) => fmt.amount(row.original.totalTtc) } as ColumnDef<DocumentRow, unknown>] : []),
    ...(showBalance ? [{ accessorKey: 'balance', header: t('balance'), meta: { align: 'end' }, cell: ({ row }) => <span className={row.original.balance > 0 ? 'text-warning font-medium' : ''}>{fmt.amount(row.original.balance)}</span> } as ColumnDef<DocumentRow, unknown>] : []),
    ...(showProgress ? [{ accessorKey: 'progress', header: progressLabel ?? '', cell: ({ row }) => <Progress value={row.original.progress} className="w-28" /> } as ColumnDef<DocumentRow, unknown>] : []),
    { accessorKey: 'status', header: tc('status'), cell: ({ row }) => <StatusBadge tone={statusTone[row.original.status]}>{t(`statuses.${row.original.status}`)}</StatusBadge> },
  ];

  return (
    <DataTable columns={columns} data={data} loading={isLoading} error={isError} onRetry={() => void refetch()} empty={empty} params={params} onParams={setParams} onRowClick={(r) => router.push(`${href}/${r.id}`)}
      toolbar={
        <div className="flex flex-wrap items-center gap-2">
          <Select value={(params.status as string) ?? 'all'} onValueChange={(v) => setParams({ status: v === 'all' ? undefined : v })}>
            <SelectTrigger className="h-9 w-48"><SelectValue /></SelectTrigger>
            <SelectContent>
              <SelectItem value="all">{t('allStatuses')}</SelectItem>
              {statuses.map((s) => <SelectItem key={s} value={s}>{t(`statuses.${s}`)}</SelectItem>)}
            </SelectContent>
          </Select>
          {toolbar}
        </div>
      } />
  );
}
