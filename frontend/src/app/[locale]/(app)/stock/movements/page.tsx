'use client';

import { useQuery } from '@tanstack/react-query';
import type { ColumnDef } from '@tanstack/react-table';
import { useTranslations } from 'next-intl';
import { DataTable } from '@/components/data/data-table';
import { StatusBadge, type Tone } from '@/components/data/status-badge';
import { PageHeader } from '@/components/layout/page-header';
import { Input } from '@/components/ui/input';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { useListParams } from '@/hooks/use-list-params';
import { api, type Paged } from '@/lib/api-client';
import { useFormat } from '@/lib/format';

type Row = { id: string; occurredAt: string; type: string; sku: string; name: string; lotNumber: string | null; serial: string | null; from: string | null; to: string | null;
  quantity: number; unitCost: number; sourceDocumentType: string; sourceNumber: string | null; partnerName: string | null; reason: string | null; userName: string | null };

export const MOVEMENT_TYPES = ['Receipt', 'Delivery', 'PosSale', 'Transfer', 'AdjustmentIn', 'AdjustmentOut', 'InventoryGain', 'InventoryLoss', 'SupplierReturn', 'CustomerReturn'] as const;
const tone = (r: Row): Tone => (r.from && r.to ? 'info' : r.to ? 'success' : 'warning');

export default function MovementsPage() {
  const t = useTranslations('stock');
  const fmt = useFormat();
  const [params, setParams] = useListParams();
  const { data, isLoading } = useQuery({ queryKey: ['/stock/movements', params], queryFn: () => api.get<Paged<Row>>('/stock/movements', params) });

  const columns: ColumnDef<Row, unknown>[] = [
    { accessorKey: 'occurredAt', header: t('date'), cell: ({ row }) => <span className="whitespace-nowrap">{fmt.dateTime(row.original.occurredAt)}</span> },
    { accessorKey: 'type', header: t('type'), cell: ({ row }) => <StatusBadge tone={tone(row.original)}>{t(`movementTypes.${row.original.type}`)}</StatusBadge> },
    { accessorKey: 'name', header: t('product'), cell: ({ row }) => (
      <div><div>{row.original.name}</div><div className="text-muted-foreground font-mono text-xs" dir="ltr">{row.original.sku}{row.original.lotNumber && ` · ${row.original.lotNumber}`}{row.original.serial && ` · ${row.original.serial}`}</div></div>
    ) },
    { id: 'route', header: t('route'), cell: ({ row }) => <span className="font-mono text-xs whitespace-nowrap" dir="ltr">{row.original.from ?? '·'} → {row.original.to ?? '·'}</span> },
    { accessorKey: 'quantity', header: t('quantity'), meta: { align: 'end' }, cell: ({ row }) => (
      <span className={row.original.to && !row.original.from ? 'text-success' : !row.original.to ? 'text-warning' : ''}>{!row.original.to ? '−' : row.original.from ? '' : '+'}{fmt.qty(row.original.quantity)}</span>
    ) },
    { accessorKey: 'sourceNumber', header: t('document'), cell: ({ row }) => <span className="font-mono text-xs" dir="ltr">{row.original.sourceNumber}</span> },
    { accessorKey: 'partnerName', header: t('partner'), cell: ({ row }) => row.original.partnerName ?? row.original.reason },
    { accessorKey: 'userName', header: t('user') },
  ];

  return (
    <>
      <PageHeader title={t('movementsTitle')} description={t('movementsHint')} />
      <DataTable columns={columns} data={data} loading={isLoading} params={params} onParams={setParams}
        toolbar={
          <div className="flex flex-wrap gap-2">
            <Select value={(params.type as string) ?? 'all'} onValueChange={(v) => setParams({ type: v === 'all' ? undefined : v })}>
              <SelectTrigger className="h-9 w-48"><SelectValue /></SelectTrigger>
              <SelectContent>
                <SelectItem value="all">{t('allTypes')}</SelectItem>
                {MOVEMENT_TYPES.map((x) => <SelectItem key={x} value={x}>{t(`movementTypes.${x}`)}</SelectItem>)}
              </SelectContent>
            </Select>
            <Input type="date" className="h-9 w-40" value={(params.from as string) ?? ''} onChange={(e) => setParams({ from: e.target.value })} />
            <Input type="date" className="h-9 w-40" value={(params.to as string) ?? ''} onChange={(e) => setParams({ to: e.target.value })} />
          </div>
        } />
    </>
  );
}
