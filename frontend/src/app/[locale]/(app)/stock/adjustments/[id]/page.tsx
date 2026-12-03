'use client';

import { useQuery, useQueryClient } from '@tanstack/react-query';
import { ArrowLeft, CheckCircle2, Loader2, Minus, Plus, Save, Trash2 } from 'lucide-react';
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
import { useWarehouses } from '@/components/stock/use-warehouses';
import { Button } from '@/components/ui/button';
import { Card, CardContent } from '@/components/ui/card';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Link, useRouter } from '@/i18n/navigation';
import { api } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';
import { useCan } from '@/lib/session';
import { todayIso } from '@/lib/format';
import type { VariantInfo } from '@/lib/types';

type Line = { variantId: string; sku: string; name: string; locationId: string; lotNumber: string; expiryDate: string; quantity: number; serials: string; trackLots: boolean; trackExpiry: boolean; trackSerials: boolean };
type Doc = { id: string; number: string; warehouseId: string; date: string; reason: string; status: string; lines: { variantId: string; sku: string; name: string; locationId: string; lotNumber: string | null; expiryDate: string | null; quantity: number; serials: string[] }[] };

export default function AdjustmentPage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  const { data: doc } = useQuery({ queryKey: ['/stock/adjustments', id], queryFn: () => api.get<Doc>(`/stock/adjustments/${id}`), enabled: id !== 'new' });
  if (id !== 'new' && !doc) return null;
  // Keyed remount: the editor's local state is initialised from the loaded document once.
  return <AdjustmentEditor key={doc?.id ?? 'new'} id={id} doc={doc} />;
}

function AdjustmentEditor({ id, doc }: { id: string; doc?: Doc }) {
  const isNew = id === 'new';
  const t = useTranslations('stock');
  const tc = useTranslations('common');
  const router = useRouter();
  const confirm = useConfirm();
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const scanVariant = useScanVariant();
  const { defaultWarehouse, byId } = useWarehouses();
  const [pickedWarehouse, setWarehouseId] = useState<string | null>(doc?.warehouseId ?? null);
  const warehouseId = pickedWarehouse ?? defaultWarehouse?.id ?? null;
  const [date, setDate] = useState(doc?.date ?? todayIso());
  const [reason, setReason] = useState(doc?.reason ?? '');
  const [lines, setLines] = useState<Line[]>(() => (doc?.lines ?? []).map((l) => ({
    ...l, lotNumber: l.lotNumber ?? '', expiryDate: l.expiryDate ?? '', serials: l.serials.join(', '), trackLots: !!l.lotNumber, trackExpiry: !!l.expiryDate, trackSerials: l.serials.length > 0,
  })));
  const [busy, setBusy] = useState(false);
  const can = useCan();
  // Drafting needs Stock.Adjust; posting to stock is a separate right (Stock.ValidateAdjustment, "Responsable stock").
  const readOnly = (!!doc && doc.status !== 'Draft') || !can('Stock.Adjust');
  const canValidate = can('Stock.ValidateAdjustment');

  const defaultLocation = byId(warehouseId)?.locations.find((l) => l.isDefault)?.id ?? '';
  const add = (v: VariantInfo, lot = '', expiry = '', serial = '') =>
    setLines((c) => [...c, { variantId: v.variantId, sku: v.sku, name: v.name, locationId: defaultLocation, lotNumber: lot, expiryDate: expiry, quantity: 1, serials: serial, trackLots: v.trackLots, trackExpiry: v.trackExpiry, trackSerials: v.trackSerials }]);
  const update = (i: number, patch: Partial<Line>) => setLines((c) => c.map((l, j) => (j === i ? { ...l, ...patch } : l)));

  const body = () => ({
    warehouseId, date, reason, status: 'Draft',
    lines: lines.map((l) => ({ variantId: l.variantId, locationId: l.locationId, lotNumber: l.lotNumber || null, expiryDate: l.expiryDate || null, quantity: l.quantity, serials: l.serials.split(/[\s,;]+/).filter(Boolean) })),
  });

  const save = async (validate: boolean) => {
    if (validate && !(await confirm({ title: t('confirmValidate'), description: t('validateHint') }))) return;
    setBusy(true);
    try {
      let saved = isNew ? await api.post<Doc>('/stock/adjustments', body()) : await api.put<Doc>(`/stock/adjustments/${id}`, body());
      if (validate) saved = await api.post<Doc>(`/stock/adjustments/${saved.id}/validate`);
      await queryClient.invalidateQueries({ queryKey: ['/stock'] });
      await queryClient.invalidateQueries({ queryKey: ['/stock/adjustments'] });
      toast.success(validate ? t('validated') : tc('saved'));
      if (isNew) router.replace(`/stock/adjustments/${saved.id}`);
      else await queryClient.invalidateQueries({ queryKey: ['/stock/adjustments', id] });
    } catch (e) {
      onError(e);
    } finally {
      setBusy(false);
    }
  };

  return (
    <>
      <PageHeader title={doc?.number ?? t('newAdjustment')} actions={
        <>
          {doc && <StatusBadge tone={statusTone[doc.status]}>{t(`statuses.${doc.status}`)}</StatusBadge>}
          <Button variant="outline" size="sm" asChild><Link href="/stock/adjustments"><ArrowLeft className="size-4 rtl:-scale-x-100" />{tc('back')}</Link></Button>
          {!readOnly && (
            <>
              <Button variant="outline" size="sm" disabled={busy} onClick={() => save(false)}><Save className="size-4" />{tc('save')}</Button>
              {canValidate && <Button size="sm" disabled={busy || lines.length === 0 || !reason.trim()} onClick={() => save(true)}>{busy ? <Loader2 className="size-4 animate-spin" /> : <CheckCircle2 className="size-4" />}{tc('validate')}</Button>}
              {!canValidate && <span className="text-muted-foreground text-xs">{t('awaitingValidation')}</span>}
            </>
          )}
        </>
      } />
      <Card className="mb-4">
        <CardContent className="grid gap-4 sm:grid-cols-3">
          <div className="flex flex-col gap-2"><Label>{t('warehouse')}</Label><WarehouseSelect value={warehouseId} onChange={setWarehouseId} className="w-full" disabled={readOnly || lines.length > 0} /></div>
          <div className="flex flex-col gap-2"><Label>{t('date')}</Label><Input type="date" value={date} onChange={(e) => setDate(e.target.value)} disabled={readOnly} /></div>
          <div className="flex flex-col gap-2"><Label>{t('reason')}</Label><Input value={reason} onChange={(e) => setReason(e.target.value)} placeholder={t('reasonPlaceholder')} disabled={readOnly} /></div>
        </CardContent>
      </Card>
      {!readOnly && (
        <div className="mb-3 flex flex-col gap-2 lg:flex-row">
          <ScanInput className="flex-1" placeholder={t('scanToAdd')} onScan={async (r) => { const hit = await scanVariant(r); if (hit) add(hit.variant, hit.lot, hit.expiry, hit.serial); return !!hit; }} />
          <div className="lg:w-80"><RemoteSelect endpoint="/catalog/variants" value={null} placeholder={t('addProduct')} toLabel={(r) => `${r.name} · ${r.sku}`} onChange={(_, r) => r && add(r as unknown as VariantInfo)} /></div>
        </div>
      )}
      <div className="flex flex-col gap-2">
        {lines.map((l, i) => (
          <Card key={i}>
            <CardContent className="flex flex-wrap items-end gap-3 py-3">
              <div className="min-w-48 flex-1">
                <div className="font-medium">{l.name}</div>
                <div className="text-muted-foreground font-mono text-xs" dir="ltr">{l.sku}</div>
              </div>
              <div className="flex flex-col gap-1"><Label className="text-xs">{t('location')}</Label><LocationSelect warehouseId={warehouseId} value={l.locationId} onChange={(v) => update(i, { locationId: v })} disabled={readOnly} /></div>
              {(l.trackLots || l.trackExpiry) && (
                <>
                  <div className="flex flex-col gap-1"><Label className="text-xs">{t('lot')}</Label><Input className="h-9 w-32" dir="ltr" value={l.lotNumber} onChange={(e) => update(i, { lotNumber: e.target.value })} disabled={readOnly} /></div>
                  {l.quantity > 0 && <div className="flex flex-col gap-1"><Label className="text-xs">{t('expiry')}</Label><Input type="date" className="h-9 w-40" value={l.expiryDate} onChange={(e) => update(i, { expiryDate: e.target.value })} disabled={readOnly} /></div>}
                </>
              )}
              {l.trackSerials && <div className="flex flex-col gap-1"><Label className="text-xs">{t('serials')}</Label><Input className="h-9 w-56" dir="ltr" value={l.serials} onChange={(e) => update(i, { serials: e.target.value })} placeholder="SN1, SN2" disabled={readOnly} /></div>}
              <div className="flex flex-col gap-1">
                <Label className="text-xs">{t('quantity')}</Label>
                <div className="flex items-center gap-1">
                  <Button type="button" variant={l.quantity < 0 ? 'destructive' : 'outline'} size="icon" className="size-9" disabled={readOnly} onClick={() => update(i, { quantity: -Math.abs(l.quantity) })} aria-label={t('remove')}><Minus className="size-4" /></Button>
                  <Input className="tabular h-9 w-20 text-end" dir="ltr" inputMode="decimal" value={Math.abs(l.quantity)} disabled={readOnly}
                    onChange={(e) => { const n = Number(e.target.value.replace(',', '.')) || 0; update(i, { quantity: l.quantity < 0 ? -n : n }); }} />
                  <Button type="button" variant={l.quantity > 0 ? 'default' : 'outline'} size="icon" className="size-9" disabled={readOnly} onClick={() => update(i, { quantity: Math.abs(l.quantity) })} aria-label={t('addStock')}><Plus className="size-4" /></Button>
                </div>
              </div>
              {!readOnly && <Button variant="ghost" size="icon" className="text-destructive size-9" onClick={() => setLines((c) => c.filter((_, j) => j !== i))} aria-label={tc('delete')}><Trash2 className="size-4" /></Button>}
            </CardContent>
          </Card>
        ))}
        {lines.length === 0 && <p className="text-muted-foreground py-10 text-center text-sm">{t('noLines')}</p>}
      </div>
    </>
  );
}
