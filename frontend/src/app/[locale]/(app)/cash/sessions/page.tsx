'use client';

import { useQuery } from '@tanstack/react-query';
import type { ColumnDef } from '@tanstack/react-table';
import { LockOpen, Pencil, Plus, Store } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useState } from 'react';
import { DataTable } from '@/components/data/data-table';
import { StatusBadge, statusTone } from '@/components/data/status-badge';
import { PageHeader } from '@/components/layout/page-header';
import { PermissionGate } from '@/components/layout/permission-gate';
import { Difference, OpenSessionDialog, RegisterDialog, type CashRegister } from '@/components/cash/cash-dialogs';
import { useWarehouses } from '@/components/stock/use-warehouses';
import { Button } from '@/components/ui/button';
import { Card, CardContent } from '@/components/ui/card';
import { Skeleton } from '@/components/ui/skeleton';
import { useListParams } from '@/hooks/use-list-params';
import { Link, useRouter } from '@/i18n/navigation';
import { api, type Paged } from '@/lib/api-client';
import { useFormat } from '@/lib/format';
import { useCan } from '@/lib/session';

type SessionRow = { id: string; number: string; registerName: string; openedByName: string; openedAt: string; closedAt: string | null; expectedAmount: number; difference: number | null; status: string };

/** Cash registers (open / go to the session) and the history of cash sessions. */
export default function CashSessionsPage() {
  const t = useTranslations('cash');
  const tc = useTranslations('common');
  const td = useTranslations('documents');
  const fmt = useFormat();
  const can = useCan();
  const router = useRouter();
  const { byId } = useWarehouses();
  const [params, setParams] = useListParams();
  const [opening, setOpening] = useState<CashRegister | null>(null);
  const [editing, setEditing] = useState<CashRegister | 'new' | null>(null);
  const registers = useQuery({ queryKey: ['/cash/registers'], queryFn: () => api.get<CashRegister[]>('/cash/registers') });
  const sessions = useQuery({ queryKey: ['/cash/sessions', params], queryFn: () => api.get<Paged<SessionRow>>('/cash/sessions', params) });

  const columns: ColumnDef<SessionRow, unknown>[] = [
    { accessorKey: 'number', header: td('number'), cell: ({ row }) => <span className="font-mono text-sm font-medium" dir="ltr">{row.original.number}</span> },
    { accessorKey: 'registerName', header: t('register') },
    { accessorKey: 'openedByName', header: t('openedBy') },
    { accessorKey: 'openedAt', header: t('openedAt'), cell: ({ row }) => fmt.dateTime(row.original.openedAt) },
    { accessorKey: 'closedAt', header: t('closedAt'), cell: ({ row }) => fmt.dateTime(row.original.closedAt) },
    { accessorKey: 'expectedAmount', header: t('expected'), meta: { align: 'end' }, cell: ({ row }) => (row.original.status === 'Closed' ? fmt.amount(row.original.expectedAmount) : '—') },
    { accessorKey: 'difference', header: t('difference'), meta: { align: 'end' }, cell: ({ row }) => <Difference value={row.original.difference} /> },
    { accessorKey: 'status', header: tc('status'), cell: ({ row }) => <StatusBadge tone={statusTone[row.original.status]}>{td(`statuses.${row.original.status}`)}</StatusBadge> },
  ];

  return (
    <PermissionGate permission="Cash.View">
      <PageHeader title={t('sessions.title')} description={t('sessions.hint')} actions={
        <>
          {can('Cash.ManageRegisters') && <Button size="sm" variant="outline" onClick={() => setEditing('new')}><Plus className="size-4" />{t('registers.new')}</Button>}
          {can('Cash.Pos') && <Button size="sm" asChild><Link href="/cash/pos"><Store className="size-4" />{t('goToPos')}</Link></Button>}
        </>
      } />

      <div className="mb-4 grid gap-3 sm:grid-cols-2 xl:grid-cols-3">
        {registers.isLoading && Array.from({ length: 2 }, (_, i) => <Skeleton key={i} className="h-28 rounded-xl" />)}
        {registers.isError && <p className="text-destructive text-sm" role="alert">{tc('loadError')} <Button variant="link" size="sm" onClick={() => void registers.refetch()}>{tc('retry')}</Button></p>}
        {registers.data?.length === 0 && <p className="text-muted-foreground text-sm">{t('registers.empty')}</p>}
        {registers.data?.map((r) => (
          <Card key={r.id} className={r.isActive ? '' : 'opacity-60'}>
            <CardContent className="flex flex-col gap-3">
              <div className="flex items-start justify-between gap-2">
                <div>
                  <div className="font-medium">{r.name}</div>
                  <div className="text-muted-foreground text-xs"><span className="font-mono" dir="ltr">{r.code}</span> · {byId(r.warehouseId)?.name}</div>
                </div>
                <div className="flex items-center gap-1">
                  <StatusBadge tone={r.openSessionId ? 'success' : 'neutral'}>{r.openSessionId ? t('registers.open') : t('registers.closed')}</StatusBadge>
                  {can('Cash.ManageRegisters') && <Button variant="ghost" size="icon" className="size-7" aria-label={tc('edit')} onClick={() => setEditing(r)}><Pencil className="size-3.5" /></Button>}
                </div>
              </div>
              {r.openSessionId ? (
                <Button size="sm" variant="outline" asChild><Link href={`/cash/sessions/${r.openSessionId}`}>{t('registers.viewSession')}</Link></Button>
              ) : (
                can('Cash.Operate') && r.isActive && <Button size="sm" onClick={() => setOpening(r)}><LockOpen className="size-4" />{t('registers.openSession')}</Button>
              )}
            </CardContent>
          </Card>
        ))}
      </div>

      <DataTable columns={columns} data={sessions.data} loading={sessions.isLoading} error={sessions.isError} onRetry={() => void sessions.refetch()}
        params={params} onParams={setParams} searchable={false} empty={t('sessions.empty')} onRowClick={(r) => router.push(`/cash/sessions/${r.id}`)} />

      {opening && <OpenSessionDialog register={opening} onClose={() => setOpening(null)} onOpened={(id) => router.push(`/cash/sessions/${id}`)} />}
      {editing && <RegisterDialog register={editing === 'new' ? null : editing} onClose={() => setEditing(null)} />}
    </PermissionGate>
  );
}
