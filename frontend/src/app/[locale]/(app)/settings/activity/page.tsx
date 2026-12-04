'use client';

import { useQuery } from '@tanstack/react-query';
import type { ColumnDef } from '@tanstack/react-table';
import { useTranslations } from 'next-intl';
import { ActivityEntry, type AuditEntry, useActivityText } from '@/components/audit/activity';
import { RenderedExportButton } from '@/components/audit/rendered-export';
import { DataTable } from '@/components/data/data-table';
import { StatusBadge, type Tone } from '@/components/data/status-badge';
import { PageHeader } from '@/components/layout/page-header';
import { PermissionGate } from '@/components/layout/permission-gate';
import { Input } from '@/components/ui/input';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { useListParams } from '@/hooks/use-list-params';
import { api, type Paged } from '@/lib/api-client';
import { useFormat } from '@/lib/format';

const MODULES = ['catalog', 'partners', 'purchasing', 'sales', 'stock', 'payments', 'deliveries', 'accounting', 'users', 'settings'] as const;
const KINDS = ['create', 'update', 'delete', 'status', 'other'] as const;
const kindTone: Record<string, Tone> = { create: 'success', update: 'info', delete: 'danger', status: 'warning', other: 'neutral' };

export default function ActivityPage() {
  const t = useTranslations('activity');
  const text = useActivityText();
  const fmt = useFormat();
  const [params, setParams] = useListParams({ sortBy: 'at', sortDir: 'desc' });
  const { data, isLoading } = useQuery({ queryKey: ['/audit-logs', params], queryFn: () => api.get<Paged<AuditEntry>>('/audit-logs', params) });
  const actors = useQuery({ queryKey: ['/audit-logs/actors'], queryFn: () => api.get<{ id: string; name: string }[]>('/audit-logs/actors') });

  const columns: ColumnDef<AuditEntry, unknown>[] = [
    { accessorKey: 'at', header: t('columns.at'), meta: { sortKey: 'at' }, cell: ({ row }) => <span className="whitespace-nowrap">{fmt.dateTime(row.original.at)}</span> },
    { id: 'user', header: t('columns.user'), meta: { sortKey: 'user' }, cell: ({ row }) => (
      <div className="min-w-32">
        <div>{row.original.userName ?? t('system')}</div>
        {row.original.userRole && <div className="text-muted-foreground text-xs">{text.role(row.original.userRole)}</div>}
      </div>
    ) },
    { id: 'action', header: t('columns.action'), cell: ({ row }) => <div className="max-w-2xl min-w-72"><ActivityEntry entry={row.original} /></div> },
    { id: 'module', header: t('columns.module'), meta: { sortKey: 'module' }, cell: ({ row }) => (
      <div className="space-y-1">
        <div className="whitespace-nowrap">{text.moduleName(row.original.module)}</div>
        <StatusBadge tone={kindTone[row.original.kind] ?? 'neutral'}>{text.kindName(row.original.kind)}</StatusBadge>
      </div>
    ) },
  ];

  const filters = { userId: params.userId, module: params.module, kind: params.kind, document: params.document, from: params.from, to: params.to, q: params.q, sortBy: params.sortBy, sortDir: params.sortDir };
  const exportRows = async () => {
    const rows = await api.get<AuditEntry[]>('/audit-logs/export', filters);
    return rows.map((e) => [
      fmt.dateTime(e.at), e.userName ?? t('system'), text.role(e.userRole), text.moduleName(e.module), text.kindName(e.kind),
      e.entityLabel ?? e.parentLabel, text.sentence(e), text.details(e).join(' | '), e.ip,
    ]);
  };

  return (
    <PermissionGate permission="Audit.View">
      <PageHeader title={t('title')} description={t('hint')}
        actions={
          <RenderedExportButton label={t('export')} path="/audit-logs/xlsx" title={t('title')} fileName={t('exportFile')} rows={exportRows}
            headers={[t('columns.at'), t('columns.user'), t('columns.role'), t('columns.module'), t('columns.kind'), t('columns.document'), t('columns.action'), t('columns.details'), t('columns.ip')]} />
        } />
      <DataTable columns={columns} data={data} loading={isLoading} params={params} onParams={setParams}
        toolbar={
          <div className="flex flex-wrap items-center gap-2">
            <Select value={(params.userId as string) ?? 'all'} onValueChange={(v) => setParams({ userId: v === 'all' ? undefined : v })}>
              <SelectTrigger className="h-9 w-48" aria-label={t('filters.user')}><SelectValue /></SelectTrigger>
              <SelectContent>
                <SelectItem value="all">{t('filters.allUsers')}</SelectItem>
                {(actors.data ?? []).map((a) => <SelectItem key={a.id} value={a.id}>{a.name}</SelectItem>)}
              </SelectContent>
            </Select>
            <Select value={(params.module as string) ?? 'all'} onValueChange={(v) => setParams({ module: v === 'all' ? undefined : v })}>
              <SelectTrigger className="h-9 w-48" aria-label={t('columns.module')}><SelectValue /></SelectTrigger>
              <SelectContent>
                <SelectItem value="all">{t('filters.allModules')}</SelectItem>
                {MODULES.map((m) => <SelectItem key={m} value={m}>{text.moduleName(m)}</SelectItem>)}
              </SelectContent>
            </Select>
            <Select value={(params.kind as string) ?? 'all'} onValueChange={(v) => setParams({ kind: v === 'all' ? undefined : v })}>
              <SelectTrigger className="h-9 w-48" aria-label={t('columns.kind')}><SelectValue /></SelectTrigger>
              <SelectContent>
                <SelectItem value="all">{t('filters.allKinds')}</SelectItem>
                {KINDS.map((k) => <SelectItem key={k} value={k}>{text.kindName(k)}</SelectItem>)}
              </SelectContent>
            </Select>
            <Input className="h-9 w-48" dir="ltr" placeholder={t('filters.document')} aria-label={t('filters.document')}
              defaultValue={(params.document as string) ?? ''} onBlur={(e) => setParams({ document: e.target.value || undefined })}
              onKeyDown={(e) => { if (e.key === 'Enter') setParams({ document: (e.target as HTMLInputElement).value || undefined }); }} />
            <Input type="date" className="h-9 w-40" value={(params.from as string) ?? ''} onChange={(e) => setParams({ from: e.target.value || undefined })} aria-label={t('filters.from')} />
            <Input type="date" className="h-9 w-40" value={(params.to as string) ?? ''} onChange={(e) => setParams({ to: e.target.value || undefined })} aria-label={t('filters.to')} />
          </div>
        } />
    </PermissionGate>
  );
}
