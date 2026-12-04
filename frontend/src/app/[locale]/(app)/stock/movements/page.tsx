'use client';

import { useQuery } from '@tanstack/react-query';
import type { ColumnDef } from '@tanstack/react-table';
import { useTranslations } from 'next-intl';
import { documentHref, useActivityText } from '@/components/audit/activity';
import { RenderedExportButton } from '@/components/audit/rendered-export';
import { DataTable } from '@/components/data/data-table';
import { StatusBadge, type Tone } from '@/components/data/status-badge';
import { RemoteSelect } from '@/components/forms/fields';
import { PageHeader } from '@/components/layout/page-header';
import { WarehouseSelect } from '@/components/stock/selects';
import { Input } from '@/components/ui/input';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { useListParams } from '@/hooks/use-list-params';
import { Link } from '@/i18n/navigation';
import { api, type Paged } from '@/lib/api-client';
import { useFormat } from '@/lib/format';

type Row = {
  id: string; occurredAt: string; type: string; sku: string; name: string; lotNumber: string | null; serial: string | null; from: string | null; to: string | null;
  quantity: number; unitCost: number; sourceDocumentType: string; sourceDocumentId: string; sourceNumber: string | null; partnerName: string | null; reason: string | null;
  userName: string | null; userId: string | null; userRole: string | null; productId: string; unit: string | null; fromLabel: string | null; toLabel: string | null; expiryDate: string | null;
};

export const MOVEMENT_TYPES = ['Receipt', 'Delivery', 'PosSale', 'Transfer', 'AdjustmentIn', 'AdjustmentOut', 'InventoryGain', 'InventoryLoss', 'SupplierReturn', 'CustomerReturn'] as const;
const tone = (r: Row): Tone => (r.from && r.to ? 'info' : r.to ? 'success' : 'warning');

export default function MovementsPage() {
  const t = useTranslations('stock');
  const ta = useTranslations('activity');
  const text = useActivityText();
  const fmt = useFormat();
  const [params, setParams] = useListParams();
  const { data, isLoading } = useQuery({ queryKey: ['/stock/movements', params], queryFn: () => api.get<Paged<Row>>('/stock/movements', params) });
  const actors = useQuery({ queryKey: ['/stock/movements/actors'], queryFn: () => api.get<{ id: string; label: string }[]>('/stock/movements/actors') });

  const signed = (r: Row) => (!r.to ? '−' : r.from ? '' : '+') + fmt.qty(r.quantity);
  const where = (r: Row) => (r.fromLabel && r.toLabel ? `${r.fromLabel} → ${r.toLabel}` : (r.toLabel ?? r.fromLabel ?? ''));
  /** « Karim (Magasinier) — Réception BR-2026-00008 : +75 Boîte Gants nitrile M, lot L123, Entrepôt principal / A-01-02 » */
  const sentence = (r: Row) => {
    const base = ta('movements.sentence', {
      actor: text.actor(r.userName, r.userRole), type: t(`movementTypes.${r.type}`), document: r.sourceNumber ?? '',
      qty: signed(r), unit: r.unit ?? '', product: r.name,
    });
    return [base, r.lotNumber ? ta('lines.lot', { lot: r.lotNumber }) : null, r.serial, where(r) || null].filter(Boolean).join(', ').replace(/\s+/g, ' ');
  };

  const columns: ColumnDef<Row, unknown>[] = [
    { accessorKey: 'occurredAt', header: t('date'), cell: ({ row }) => <span className="whitespace-nowrap">{fmt.dateTime(row.original.occurredAt)}</span> },
    { accessorKey: 'type', header: t('type'), cell: ({ row }) => <StatusBadge tone={tone(row.original)}>{t(`movementTypes.${row.original.type}`)}</StatusBadge> },
    { id: 'sentence', header: ta('columns.action'), cell: ({ row }) => {
      const href = documentHref(row.original.sourceDocumentType, row.original.sourceDocumentId);
      const s = sentence(row.original);
      return (
        <div className="max-w-2xl min-w-72">
          {href ? <Link href={href} className="hover:text-primary hover:underline">{s}</Link> : s}
          {(row.original.partnerName || row.original.reason) && <div className="text-muted-foreground text-xs">{row.original.partnerName ?? row.original.reason}</div>}
        </div>
      );
    } },
    { accessorKey: 'quantity', header: t('quantity'), meta: { align: 'end' }, cell: ({ row }) => (
      <span className={row.original.to && !row.original.from ? 'text-success' : !row.original.to ? 'text-warning' : ''}>{signed(row.original)}</span>
    ) },
  ];

  const filters = { ...params, page: undefined, pageSize: undefined };
  const exportRows = async () => {
    const rows = await api.get<Row[]>('/stock/movements/export', filters);
    return rows.map((r) => [
      fmt.dateTime(r.occurredAt), r.userName ?? ta('system'), text.role(r.userRole), t(`movementTypes.${r.type}`), r.sourceNumber, r.name, r.sku,
      r.lotNumber, r.expiryDate ? fmt.date(r.expiryDate) : null, r.serial, signed(r), r.unit, where(r), r.partnerName ?? r.reason, sentence(r),
    ]);
  };

  return (
    <>
      <PageHeader title={t('movementsTitle')} description={ta('movements.hint')}
        actions={
          <RenderedExportButton label={ta('export')} path="/stock/movements/xlsx" title={t('movementsTitle')} fileName={ta('movements.exportFile')} rows={exportRows}
            headers={[t('date'), ta('columns.user'), ta('columns.role'), t('type'), ta('columns.document'), ta('movements.product'), ta('movements.sku'), ta('movements.lot'),
              ta('movements.expiry'), ta('movements.serial'), ta('movements.quantity'), ta('movements.unit'), ta('movements.location'), ta('movements.partner'), ta('columns.action')]} />
        } />
      <DataTable columns={columns} data={data} loading={isLoading} params={params} onParams={setParams}
        toolbar={
          <div className="flex flex-wrap items-center gap-2">
            <RemoteSelect endpoint="/catalog/products" className="h-9 w-56" value={(params.productId as string) ?? null} placeholder={ta('movements.allProducts')}
              toLabel={(r) => String(r.name ?? '')} onChange={(id) => setParams({ productId: id ?? undefined, variantId: undefined })} />
            <Input className="h-9 w-36" dir="ltr" placeholder={ta('movements.lot')} aria-label={ta('movements.lot')} defaultValue={(params.lot as string) ?? ''}
              onBlur={(e) => setParams({ lot: e.target.value || undefined })}
              onKeyDown={(e) => { if (e.key === 'Enter') setParams({ lot: (e.target as HTMLInputElement).value || undefined }); }} />
            <WarehouseSelect allowAll value={(params.warehouseId as string) ?? null} onChange={(id) => setParams({ warehouseId: id ?? undefined })} className="w-48" />
            <Select value={(params.userId as string) ?? 'all'} onValueChange={(v) => setParams({ userId: v === 'all' ? undefined : v })}>
              <SelectTrigger className="h-9 w-48" aria-label={ta('movements.user')}><SelectValue /></SelectTrigger>
              <SelectContent>
                <SelectItem value="all">{ta('movements.allUsers')}</SelectItem>
                {(actors.data ?? []).map((a) => <SelectItem key={a.id} value={a.id}>{a.label}</SelectItem>)}
              </SelectContent>
            </Select>
            <Select value={(params.type as string) ?? 'all'} onValueChange={(v) => setParams({ type: v === 'all' ? undefined : v })}>
              <SelectTrigger className="h-9 w-48"><SelectValue /></SelectTrigger>
              <SelectContent>
                <SelectItem value="all">{t('allTypes')}</SelectItem>
                {MOVEMENT_TYPES.map((x) => <SelectItem key={x} value={x}>{t(`movementTypes.${x}`)}</SelectItem>)}
              </SelectContent>
            </Select>
            <Input type="date" className="h-9 w-40" value={(params.from as string) ?? ''} onChange={(e) => setParams({ from: e.target.value || undefined })} aria-label={ta('filters.from')} />
            <Input type="date" className="h-9 w-40" value={(params.to as string) ?? ''} onChange={(e) => setParams({ to: e.target.value || undefined })} aria-label={ta('filters.to')} />
          </div>
        } />
    </>
  );
}
