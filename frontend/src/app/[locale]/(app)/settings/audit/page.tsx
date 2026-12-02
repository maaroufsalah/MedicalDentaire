'use client';

import { useQuery } from '@tanstack/react-query';
import type { ColumnDef } from '@tanstack/react-table';
import { useTranslations } from 'next-intl';
import { DataTable } from '@/components/data/data-table';
import { PageHeader } from '@/components/layout/page-header';
import { Input } from '@/components/ui/input';
import { useListParams } from '@/hooks/use-list-params';
import { api, type Paged } from '@/lib/api-client';
import { useFormat } from '@/lib/format';

type Log = { id: string; at: string; userName: string | null; action: string; entityType: string; entityId: string | null; changes: string | null; ip: string | null };

export default function AuditPage() {
  const t = useTranslations('settings.audit');
  const fmt = useFormat();
  const [params, setParams] = useListParams();
  const { data, isLoading } = useQuery({ queryKey: ['/audit-logs', params], queryFn: () => api.get<Paged<Log>>('/audit-logs', params) });

  const columns: ColumnDef<Log, unknown>[] = [
    { accessorKey: 'at', header: t('at'), cell: ({ row }) => <span className="whitespace-nowrap">{fmt.dateTime(row.original.at)}</span> },
    { accessorKey: 'userName', header: t('user') },
    { accessorKey: 'action', header: t('action') },
    { accessorKey: 'entityType', header: t('entity') },
    { accessorKey: 'changes', header: t('changes'), cell: ({ row }) => (
      <code className="text-muted-foreground line-clamp-2 max-w-xl text-xs break-all" dir="ltr" title={row.original.changes ?? ''}>{row.original.changes}</code>
    ) },
  ];

  return (
    <>
      <PageHeader title={t('title')} description={t('hint')} />
      <DataTable columns={columns} data={data} loading={isLoading} params={params} onParams={setParams}
        toolbar={
          <div className="flex items-center gap-2">
            <Input type="date" className="h-9 w-40" value={(params.from as string) ?? ''} onChange={(e) => setParams({ from: e.target.value })} aria-label={t('from')} />
            <Input type="date" className="h-9 w-40" value={(params.to as string) ?? ''} onChange={(e) => setParams({ to: e.target.value })} aria-label={t('to')} />
          </div>
        } />
    </>
  );
}
