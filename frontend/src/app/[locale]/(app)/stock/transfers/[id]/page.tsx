'use client';

import { useQuery, useQueryClient } from '@tanstack/react-query';
import { ArrowLeft, CheckCircle2, Loader2, Save, Trash2 } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { use, useState } from 'react';
import { toast } from 'sonner';
import { useConfirm } from '@/components/data/confirm';
import { StatusBadge, statusTone } from '@/components/data/status-badge';
import { RemoteSelect } from '@/components/forms/fields';
import { PageHeader } from '@/components/layout/page-header';
import { ScanInput } from '@/components/scan/scan-input';
import { LocationSelect, WarehouseSelect } from '@/components/stock/selects';
import { useScanVariant } from '@/components/stock/use-scan-variant';
import { useWarehouses, type StockDetail } from '@/components/stock/use-warehouses';
import { Button } from '@/components/ui/button';
import { Card, CardContent } from '@/components/ui/card';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Link, useRouter } from '@/i18n/navigation';
import { api } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';
import { todayIso, useFormat } from '@/lib/format';
import type { VariantInfo } from '@/lib/types';
import { cn } from '@/lib/utils';

type Line = { variantId: string; sku: string; name: string; sources: StockDetail[]; levelId: string; toLocationId: string; quantity: number; serials: string; trackSerials: boolean };
type Doc = { id: string; number: string; fromWarehouseId: string; toWarehouseId: string; date: string; notes: string | null; status: string;
  lines: { variantId: string; sku: string; name: string; fromLocationId: string; toLocationId: string; lotId: string | null; lotNumber: string | null; quantity: number; serials: string[] }[] };

/**
 * Transfer between warehouses, or between two locations of the same warehouse (e.g. shelf to quarantine).
 * Source lots are proposed FEFO (earliest expiry first).
 */
export default function TransferPage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  const { data: doc } = useQuery({ queryKey: ['/stock/transfers', id], queryFn: () => api.get<Doc>(`/stock/transfers/${id}`), enabled: id !== 'new' });
  if (id !== 'new' && !doc) return null;
  // Keyed remount: the editor's local state is initialised from the loaded document once.
  return <TransferEditor key={doc?.id ?? 'new'} id={id} doc={doc} />;
}

function TransferEditor({ id, doc }: { id: string; doc?: Doc }) {
  const isNew = id === 'new';
  const t = useTranslations('stock');
  const tc = useTranslations('common');
  const fmt = useFormat();
  const router = useRouter();
  const confirm = useConfirm();
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const scanVariant = useScanVariant();
  const { warehouses, byId } = useWarehouses();
  const [pickedFrom, setFrom] = useState<string | null>(doc?.fromWarehouseId ?? null);
  const [pickedTo, setTo] = useState<string | null>(doc?.toWarehouseId ?? null);
  const from = pickedFrom ?? warehouses[0]?.id ?? null;
  const to = pickedTo ?? warehouses[1]?.id ?? null;
  const [date, setDate] = useState(doc?.date ?? todayIso());
  const [lines, setLines] = useState<Line[]>(() => (doc?.lines ?? []).map((l) => ({
    variantId: l.variantId, sku: l.sku ?? '', name: l.name ?? '', levelId: `${l.fromLocationId}|${l.lotId ?? ''}`, toLocationId: l.toLocationId, quantity: l.quantity,
    serials: l.serials.join(', '), trackSerials: l.serials.length > 0,
    sources: [{ levelId: `${l.fromLocationId}|${l.lotId ?? ''}`, warehouseId: doc!.fromWarehouseId, warehouse: '', locationId: l.fromLocationId, location: '', lotId: l.lotId, lotNumber: l.lotNumber, expiryDate: null, onHand: l.quantity, reserved: 0 }],
  })));
  const [busy, setBusy] = useState(false);
  const readOnly = !!doc && doc.status !== 'Draft';

  const add = async (v: VariantInfo, lot?: string) => {
    if (!from) return;
    const sources = (await api.get<StockDetail[]>(`/stock/levels/${v.variantId}`, { warehouseId: from })).map((s) => ({ ...s, levelId: `${s.locationId}|${s.lotId ?? ''}` }));
    if (sources.length === 0) {
      toast.error(t('noStockHere', { sku: v.sku }));
      return;
    }
    const pick = sources.find((s) => !lot || s.lotNumber === lot) ?? sources[0]!;
    const toLocation = byId(to)?.locations.find((l) => l.isDefault)?.id ?? '';
    setLines((c) => [...c, { variantId: v.variantId, sku: v.sku, name: v.name, sources, levelId: pick.levelId, toLocationId: toLocation, quantity: 1, serials: '', trackSerials: v.trackSerials }]);
  };
  const sameLocation = (l: Line) => l.levelId.split('|')[0] === l.toLocationId;
  const update = (i: number, patch: Partial<Line>) => setLines((c) => c.map((l, j) => (j === i ? { ...l, ...patch } : l)));

  const body = () => ({
    fromWarehouseId: from, toWarehouseId: to, date, status: 'Draft',
    lines: lines.map((l) => {
      const [fromLocationId, lotId] = l.levelId.split('|');
      return { variantId: l.variantId, fromLocationId, toLocationId: l.toLocationId, lotId: lotId || null, quantity: l.quantity, serials: l.serials.split(/[\s,;]+/).filter(Boolean) };
    }),
  });

  const save = async (validate: boolean) => {
    if (validate && !(await confirm({ title: t('confirmValidate'), description: t('validateHint') }))) return;
    setBusy(true);
    try {
      let saved = isNew ? await api.post<Doc>('/stock/transfers', body()) : await api.put<Doc>(`/stock/transfers/${id}`, body());
      if (validate) saved = await api.post<Doc>(`/stock/transfers/${saved.id}/validate`);
      await queryClient.invalidateQueries({ queryKey: ['/stock'] });
      await queryClient.invalidateQueries({ queryKey: ['/stock/transfers'] });
      toast.success(validate ? t('validated') : tc('saved'));
      if (isNew) router.replace(`/stock/transfers/${saved.id}`);
      else await queryClient.invalidateQueries({ queryKey: ['/stock/transfers', id] });
    } catch (e) {
      onError(e);
    } finally {
      setBusy(false);
    }
  };

  return (
    <>
      <PageHeader title={doc?.number ?? t('newTransfer')} actions={
        <>
          {doc && <StatusBadge tone={statusTone[doc.status]}>{t(`statuses.${doc.status}`)}</StatusBadge>}
          <Button variant="outline" size="sm" asChild><Link href="/stock/transfers"><ArrowLeft className="size-4 rtl:-scale-x-100" />{tc('back')}</Link></Button>
          {!readOnly && (
            <>
              <Button variant="outline" size="sm" disabled={busy} onClick={() => save(false)}><Save className="size-4" />{tc('save')}</Button>
              <Button size="sm" disabled={busy || lines.length === 0 || lines.some(sameLocation)} onClick={() => save(true)}>{busy ? <Loader2 className="size-4 animate-spin" /> : <CheckCircle2 className="size-4" />}{tc('validate')}</Button>
            </>
          )}
        </>
      } />
      <Card className="mb-4">
        <CardContent className="grid gap-4 sm:grid-cols-3">
          <div className="flex flex-col gap-2"><Label>{t('fromWarehouse')}</Label><WarehouseSelect value={from} onChange={setFrom} className="w-full" disabled={readOnly || lines.length > 0} /></div>
          <div className="flex flex-col gap-2"><Label>{t('toWarehouse')}</Label><WarehouseSelect value={to} onChange={setTo} className="w-full" disabled={readOnly || lines.length > 0} /></div>
          <div className="flex flex-col gap-2"><Label>{t('date')}</Label><Input type="date" value={date} onChange={(e) => setDate(e.target.value)} disabled={readOnly} /></div>
        </CardContent>
      </Card>
      {!readOnly && (
        <div className="mb-3 flex flex-col gap-2 lg:flex-row">
          <ScanInput className="flex-1" placeholder={t('scanToAdd')} onScan={async (r) => { const hit = await scanVariant(r); if (hit) await add(hit.variant, hit.lot); return !!hit; }} />
          <div className="lg:w-80"><RemoteSelect endpoint="/catalog/variants" value={null} placeholder={t('addProduct')} toLabel={(r) => `${r.name} · ${r.sku}`} onChange={(_, r) => r && void add(r as unknown as VariantInfo)} /></div>
        </div>
      )}
      <div className="flex flex-col gap-2">
        {lines.map((l, i) => (
          <Card key={i}>
            <CardContent className="flex flex-wrap items-end gap-3 py-3">
              <div className="min-w-48 flex-1"><div className="font-medium">{l.name}</div><div className="text-muted-foreground font-mono text-xs" dir="ltr">{l.sku}</div></div>
              <div className="flex flex-col gap-1">
                <Label className="text-xs">{t('source')}</Label>
                <Select value={l.levelId} onValueChange={(v) => update(i, { levelId: v })} disabled={readOnly}>
                  <SelectTrigger className="h-9 w-64"><SelectValue /></SelectTrigger>
                  <SelectContent>
                    {l.sources.map((s) => (
                      <SelectItem key={s.levelId} value={s.levelId}>
                        <span className="font-mono" dir="ltr">{s.location || '…'}{s.lotNumber && ` · ${s.lotNumber}`}</span>
                        <span className="text-muted-foreground ms-2 text-xs">{s.expiryDate && fmt.date(s.expiryDate)} ({fmt.qty(s.onHand - s.reserved)})</span>
                      </SelectItem>
                    ))}
                  </SelectContent>
                </Select>
              </div>
              <div className="flex flex-col gap-1"><Label className="text-xs">{t('destination')}</Label>
                <LocationSelect warehouseId={to} value={l.toLocationId} onChange={(v) => update(i, { toLocationId: v })} disabled={readOnly} className={cn(!readOnly && sameLocation(l) && 'border-destructive')} />
                {!readOnly && sameLocation(l) && <span className="text-destructive text-xs">{t('sameLocation')}</span>}</div>
              {l.trackSerials && <div className="flex flex-col gap-1"><Label className="text-xs">{t('serials')}</Label><Input className="h-9 w-56" dir="ltr" value={l.serials} onChange={(e) => update(i, { serials: e.target.value })} disabled={readOnly} /></div>}
              <div className="flex flex-col gap-1"><Label className="text-xs">{t('quantity')}</Label>
                <Input className="tabular h-9 w-24 text-end" dir="ltr" inputMode="decimal" value={l.quantity} disabled={readOnly} onChange={(e) => update(i, { quantity: Number(e.target.value.replace(',', '.')) || 0 })} /></div>
              {!readOnly && <Button variant="ghost" size="icon" className="text-destructive size-9" onClick={() => setLines((c) => c.filter((_, j) => j !== i))} aria-label={tc('delete')}><Trash2 className="size-4" /></Button>}
            </CardContent>
          </Card>
        ))}
        {lines.length === 0 && <p className="text-muted-foreground py-10 text-center text-sm">{t('noLines')}</p>}
      </div>
    </>
  );
}
