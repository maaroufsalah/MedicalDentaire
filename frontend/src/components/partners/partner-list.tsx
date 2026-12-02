'use client';

import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import type { ColumnDef } from '@tanstack/react-table';
import { Plus, Tags } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useState } from 'react';
import { toast } from 'sonner';
import { DataTable } from '@/components/data/data-table';
import { StatusBadge } from '@/components/data/status-badge';
import { PageHeader } from '@/components/layout/page-header';
import { Button } from '@/components/ui/button';
import { Dialog, DialogContent, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { useListParams } from '@/hooks/use-list-params';
import { Link } from '@/i18n/navigation';
import { api, type Paged } from '@/lib/api-client';
import { useFormat } from '@/lib/format';
import { useCan } from '@/lib/session';

export const CUSTOMER_TYPES = ['DentalOffice', 'Doctor', 'Clinic', 'Laboratory', 'Reseller', 'Individual'] as const;

type Row = { id: string; code: string; name: string; type: string | null; ice: string | null; phone: string | null; email: string | null; city: string | null; isActive: boolean; balance: number };

export function PartnerList({ kind }: { kind: 'customers' | 'suppliers' }) {
  const t = useTranslations('partners');
  const tc = useTranslations('common');
  const fmt = useFormat();
  const can = useCan();
  const [params, setParams] = useListParams();
  const endpoint = `/partners/${kind}`;
  const { data, isLoading } = useQuery({ queryKey: [endpoint, params], queryFn: () => api.get<Paged<Row>>(endpoint, params) });
  const [mapping, setMapping] = useState(false);

  const columns: ColumnDef<Row, unknown>[] = [
    { accessorKey: 'name', header: tc('name'), meta: { sortKey: 'name' }, cell: ({ row }) => (
      <Link href={`${endpoint}/${row.original.id}`} className="hover:text-primary block">
        <div className="font-medium">{row.original.name}</div>
        <div className="text-muted-foreground font-mono text-xs" dir="ltr">{row.original.code}</div>
      </Link>
    ) },
    ...(kind === 'customers' ? [{ accessorKey: 'type', header: t('type'), cell: ({ row }) => row.original.type && <StatusBadge tone="info">{t(`types.${row.original.type}`)}</StatusBadge> } as ColumnDef<Row, unknown>] : []),
    { accessorKey: 'ice', header: 'ICE', cell: ({ row }) => <span className="font-mono text-xs" dir="ltr">{row.original.ice}</span> },
    { accessorKey: 'phone', header: t('phone'), cell: ({ row }) => <span dir="ltr">{row.original.phone}</span> },
    { accessorKey: 'city', header: t('city') },
    { accessorKey: 'balance', header: t('balance'), meta: { align: 'end' }, cell: ({ row }) => (
      <span className={row.original.balance > 0 ? 'text-warning font-medium' : ''}>{fmt.amount(row.original.balance)}</span>
    ) },
    { accessorKey: 'isActive', header: tc('status'), cell: ({ row }) => <StatusBadge tone={row.original.isActive ? 'success' : 'neutral'}>{row.original.isActive ? tc('active') : tc('inactive')}</StatusBadge> },
  ];

  return (
    <>
      <PageHeader title={t(`${kind}.title`)} description={t(`${kind}.hint`)} actions={
        <>
          {kind === 'customers' && can('Catalog.ManagePrices') && <Button variant="outline" size="sm" onClick={() => setMapping(true)}><Tags className="size-4" />{t('typePriceLists')}</Button>}
          {can('Partners.Manage') && <Button size="sm" asChild><Link href={`${endpoint}/new`}><Plus className="size-4" />{t(`${kind}.new`)}</Link></Button>}
        </>
      } />
      <DataTable columns={columns} data={data} loading={isLoading} params={params} onParams={setParams}
        toolbar={kind === 'customers' && (
          <Select value={(params.type as string) ?? 'all'} onValueChange={(v) => setParams({ type: v === 'all' ? undefined : v })}>
            <SelectTrigger className="h-9 w-52"><SelectValue /></SelectTrigger>
            <SelectContent>
              <SelectItem value="all">{t('allTypes')}</SelectItem>
              {CUSTOMER_TYPES.map((x) => <SelectItem key={x} value={x}>{t(`types.${x}`)}</SelectItem>)}
            </SelectContent>
          </Select>
        )} />
      {mapping && <TypePriceLists onClose={() => setMapping(false)} />}
    </>
  );
}

type Mapping = { type: string; priceListId: string | null };

function TypePriceLists({ onClose }: { onClose: () => void }) {
  const t = useTranslations('partners');
  const tc = useTranslations('common');
  const queryClient = useQueryClient();
  const { data: lists = [] } = useQuery({ queryKey: ['/catalog/price-lists'], queryFn: () => api.get<{ id: string; name: string }[]>('/catalog/price-lists') });
  const { data } = useQuery({ queryKey: ['/partners/customer-type-price-lists'], queryFn: () => api.get<Mapping[]>('/partners/customer-type-price-lists') });
  const [draft, setDraft] = useState<Mapping[] | null>(null);
  const rows = draft ?? data ?? [];
  const save = useMutation({
    mutationFn: () => api.put('/partners/customer-type-price-lists', rows),
    onSuccess: async () => { await queryClient.invalidateQueries({ queryKey: ['/partners/customer-type-price-lists'] }); toast.success(tc('saved')); onClose(); },
  });
  return (
    <Dialog open onOpenChange={(o) => !o && onClose()}>
      <DialogContent>
        <DialogHeader><DialogTitle>{t('typePriceLists')}</DialogTitle></DialogHeader>
        <p className="text-muted-foreground text-sm">{t('typePriceListsHint')}</p>
        <div className="flex flex-col gap-2">
          {rows.map((m, i) => (
            <div key={m.type} className="flex items-center justify-between gap-3">
              <span className="text-sm">{t(`types.${m.type}`)}</span>
              <Select value={m.priceListId ?? 'default'} onValueChange={(v) => setDraft(rows.map((x, j) => (j === i ? { ...x, priceListId: v === 'default' ? null : v } : x)))}>
                <SelectTrigger className="w-56"><SelectValue /></SelectTrigger>
                <SelectContent>
                  <SelectItem value="default">{t('defaultList')}</SelectItem>
                  {lists.map((l) => <SelectItem key={l.id} value={l.id}>{l.name}</SelectItem>)}
                </SelectContent>
              </Select>
            </div>
          ))}
        </div>
        <DialogFooter>
          <Button variant="outline" onClick={onClose}>{tc('cancel')}</Button>
          <Button onClick={() => save.mutate()} disabled={save.isPending}>{tc('save')}</Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
