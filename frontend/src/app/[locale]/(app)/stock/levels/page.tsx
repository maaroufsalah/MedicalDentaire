'use client';

import { useQuery } from '@tanstack/react-query';
import type { ColumnDef } from '@tanstack/react-table';
import { useTranslations } from 'next-intl';
import { useState } from 'react';
import { DataTable } from '@/components/data/data-table';
import { StatusBadge } from '@/components/data/status-badge';
import { PageHeader } from '@/components/layout/page-header';
import { WarehouseSelect } from '@/components/stock/selects';
import type { StockDetail } from '@/components/stock/use-warehouses';
import { Card, CardContent } from '@/components/ui/card';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Sheet, SheetContent, SheetHeader, SheetTitle } from '@/components/ui/sheet';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import { useListParams } from '@/hooks/use-list-params';
import { Link } from '@/i18n/navigation';
import { api, type Paged } from '@/lib/api-client';
import { useFormat } from '@/lib/format';
import { useCan } from '@/lib/session';
import { useLocale } from 'next-intl';

type Row = { variantId: string; productId: string; sku: string; name: string; onHand: number; reserved: number; available: number; minStock: number; maxStock: number; averageCost: number; value: number; state: 'Ok' | 'Low' | 'Out' };
const TONE = { Ok: 'success', Low: 'warning', Out: 'danger' } as const;

export default function StockLevelsPage() {
  const t = useTranslations('stock');
  const tc = useTranslations('common');
  const fmt = useFormat();
  const locale = useLocale();
  const canValue = useCan()('Stock.ViewValuation');
  const [params, setParams] = useListParams();
  const { data, isLoading } = useQuery({ queryKey: ['/stock/levels', params], queryFn: () => api.get<Paged<Row>>('/stock/levels', params) });
  const { data: valuation } = useQuery({ queryKey: ['/stock/valuation', params.warehouseId], queryFn: () => api.get<{ total: number; variantsInStock: number }>('/stock/valuation', { warehouseId: params.warehouseId as string }), enabled: canValue });
  const [selected, setSelected] = useState<Row | null>(null);

  const columns: ColumnDef<Row, unknown>[] = [
    { accessorKey: 'name', header: t('product'), meta: { sortKey: 'name' }, cell: ({ row }) => (
      <div><div className="font-medium">{row.original.name}</div><div className="text-muted-foreground font-mono text-xs" dir="ltr">{row.original.sku}</div></div>
    ) },
    { accessorKey: 'onHand', header: t('onHand'), meta: { align: 'end', sortKey: 'onHand' }, cell: ({ row }) => fmt.qty(row.original.onHand) },
    { accessorKey: 'reserved', header: t('reserved'), meta: { align: 'end' }, cell: ({ row }) => fmt.qty(row.original.reserved) },
    { accessorKey: 'available', header: t('available'), meta: { align: 'end' }, cell: ({ row }) => <span className="font-semibold">{fmt.qty(row.original.available)}</span> },
    { accessorKey: 'minStock', header: t('min'), meta: { align: 'end' }, cell: ({ row }) => fmt.qty(row.original.minStock) },
    ...(canValue ? [
      { accessorKey: 'averageCost', header: t('cump'), meta: { align: 'end' }, cell: ({ row }) => fmt.amount(row.original.averageCost) },
      { accessorKey: 'value', header: t('value'), meta: { align: 'end', sortKey: 'value' }, cell: ({ row }) => fmt.amount(row.original.value) },
    ] as ColumnDef<Row, unknown>[] : []),
    { accessorKey: 'state', header: tc('status'), cell: ({ row }) => <StatusBadge tone={TONE[row.original.state]}>{t(`states.${row.original.state}`)}</StatusBadge> },
  ];

  return (
    <>
      <PageHeader title={t('levelsTitle')} description={t('levelsHint')} />
      {canValue && valuation && (
        <Card className="mb-4"><CardContent className="flex flex-wrap gap-8 pt-6">
          <div><div className="text-muted-foreground text-xs">{t('stockValue')}</div><div className="tabular text-2xl font-semibold">{fmt.money(valuation.total)}</div></div>
          <div><div className="text-muted-foreground text-xs">{t('referencesInStock')}</div><div className="tabular text-2xl font-semibold">{valuation.variantsInStock}</div></div>
        </CardContent></Card>
      )}
      <DataTable columns={columns} data={data} loading={isLoading} params={params} onParams={setParams} onRowClick={setSelected}
        toolbar={
          <div className="flex flex-wrap gap-2">
            <WarehouseSelect allowAll value={(params.warehouseId as string) ?? null} onChange={(id) => setParams({ warehouseId: id ?? undefined })} />
            <Select value={(params.state as string) ?? 'all'} onValueChange={(v) => setParams({ state: v === 'all' ? undefined : v })}>
              <SelectTrigger className="h-9 w-40"><SelectValue /></SelectTrigger>
              <SelectContent>
                <SelectItem value="all">{tc('all')}</SelectItem>
                {(['Ok', 'Low', 'Out'] as const).map((s) => <SelectItem key={s} value={s}>{t(`states.${s}`)}</SelectItem>)}
              </SelectContent>
            </Select>
          </div>
        } />
      <Sheet open={!!selected} onOpenChange={(o) => !o && setSelected(null)}>
        <SheetContent side={locale === 'ar' ? 'left' : 'right'} className="w-full overflow-y-auto sm:max-w-xl">
          {selected && <VariantStock row={selected} warehouseId={params.warehouseId as string | undefined} />}
        </SheetContent>
      </Sheet>
    </>
  );
}

function VariantStock({ row, warehouseId }: { row: Row; warehouseId?: string }) {
  const t = useTranslations('stock');
  const fmt = useFormat();
  const { data = [] } = useQuery({ queryKey: ['/stock/levels', row.variantId, warehouseId], queryFn: () => api.get<StockDetail[]>(`/stock/levels/${row.variantId}`, { warehouseId }) });
  const today = new Date().toISOString().slice(0, 10);
  return (
    <>
      <SheetHeader>
        <SheetTitle>{row.name}</SheetTitle>
        <p className="text-muted-foreground font-mono text-xs" dir="ltr">{row.sku}</p>
      </SheetHeader>
      <div className="flex flex-col gap-4 p-4">
        <Table>
          <TableHeader><TableRow>
            <TableHead>{t('warehouse')}</TableHead><TableHead>{t('location')}</TableHead><TableHead>{t('lot')}</TableHead><TableHead>{t('expiry')}</TableHead>
            <TableHead className="text-end">{t('onHand')}</TableHead><TableHead className="text-end">{t('reserved')}</TableHead>
          </TableRow></TableHeader>
          <TableBody>
            {data.map((d) => (
              <TableRow key={d.levelId}>
                <TableCell>{d.warehouse}</TableCell>
                <TableCell className="font-mono text-xs" dir="ltr">{d.location}</TableCell>
                <TableCell className="font-mono text-xs" dir="ltr">{d.lotNumber ?? '—'}</TableCell>
                <TableCell>{d.expiryDate ? <StatusBadge tone={d.expiryDate < today ? 'danger' : 'neutral'}>{fmt.date(d.expiryDate)}</StatusBadge> : '—'}</TableCell>
                <TableCell className="tabular text-end">{fmt.qty(d.onHand)}</TableCell>
                <TableCell className="tabular text-end">{fmt.qty(d.reserved)}</TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
        <Link className="text-primary text-sm hover:underline" href={`/stock/movements?variantId=${row.variantId}`}>{t('seeMovements')}</Link>
      </div>
    </>
  );
}
