'use client';

import { useQuery } from '@tanstack/react-query';
import type { ColumnDef } from '@tanstack/react-table';
import { useTranslations } from 'next-intl';
import { DataTable } from '@/components/data/data-table';
import { StatusBadge, statusTone } from '@/components/data/status-badge';
import { useListParams } from '@/hooks/use-list-params';
import { useRouter } from '@/i18n/navigation';
import { api, type Paged } from '@/lib/api-client';
import { useFormat } from '@/lib/format';

export type OperationRow = { id: string; number: string; date: string; warehouse: string; target: string | null; reason: string | null; status: string; lineCount: number };

/** List shared by adjustments, transfers and inventory counts. */
export function OperationList({ endpoint, href, targetLabel, toolbar }: { endpoint: string; href: string; targetLabel?: string; toolbar?: React.ReactNode }) {
  const t = useTranslations('stock');
  const tc = useTranslations('common');
  const fmt = useFormat();
  const router = useRouter();
  const [params, setParams] = useListParams();
  const { data, isLoading } = useQuery({ queryKey: [endpoint, params], queryFn: () => api.get<Paged<OperationRow>>(endpoint, params) });
  const columns: ColumnDef<OperationRow, unknown>[] = [
    { accessorKey: 'number', header: t('number'), cell: ({ row }) => <span className="font-mono text-sm font-medium" dir="ltr">{row.original.number}</span> },
    { accessorKey: 'date', header: t('date'), cell: ({ row }) => fmt.date(row.original.date) },
    { accessorKey: 'warehouse', header: t('warehouse') },
    ...(targetLabel ? [{ accessorKey: 'target', header: targetLabel } as ColumnDef<OperationRow, unknown>] : []),
    { accessorKey: 'reason', header: t('reason'), cell: ({ row }) => <span className="line-clamp-1">{row.original.reason}</span> },
    { accessorKey: 'lineCount', header: t('lines'), meta: { align: 'end' } },
    { accessorKey: 'status', header: tc('status'), cell: ({ row }) => <StatusBadge tone={statusTone[row.original.status]}>{t(`statuses.${row.original.status}`)}</StatusBadge> },
  ];
  return <DataTable columns={columns} data={data} loading={isLoading} params={params} onParams={setParams} toolbar={toolbar} onRowClick={(r) => router.push(`${href}/${r.id}`)} />;
}
