'use client';

import { FileDown, Printer, Trash2 } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useSearchParams } from 'next/navigation';
import { useCallback, useEffect, useState } from 'react';
import { toast } from 'sonner';
import { RemoteSelect } from '@/components/forms/fields';
import { PageHeader } from '@/components/layout/page-header';
import { CameraScanner } from '@/components/scan/camera-scanner';
import { Button } from '@/components/ui/button';
import { Card, CardContent } from '@/components/ui/card';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Switch } from '@/components/ui/switch';
import { api } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';
import { beep } from '@/lib/scan/feedback';
import type { ScanResult } from '@/lib/scan/gs1';
import { useScanner } from '@/lib/scan/use-scanner';
import type { VariantInfo } from '@/lib/types';

type Line = { variant: VariantInfo; quantity: number; lotNumber?: string; expiryDate?: string };
const FORMATS = ['A4Sheet24', 'Thermal50x30', 'Thermal40x25'] as const;

/** Label printing: pick or scan products, choose quantities, get a PDF (A4 / thermal) or a ZPL file for Zebra printers. */
export default function LabelsPage() {
  const t = useTranslations('labels');
  const tc = useTranslations('common');
  const search = useSearchParams();
  const onError = useApiErrorHandler();
  const [lines, setLines] = useState<Line[]>([]);
  const [format, setFormat] = useState<(typeof FORMATS)[number]>('Thermal50x30');
  const [showPrice, setShowPrice] = useState(false);

  const add = useCallback((variant: VariantInfo, quantity = 1, lot?: string, expiry?: string) => {
    setLines((current) => {
      const i = current.findIndex((l) => l.variant.variantId === variant.variantId && l.lotNumber === lot);
      if (i >= 0) return current.map((l, j) => (j === i ? { ...l, quantity: l.quantity + quantity } : l));
      return [...current, { variant, quantity, lotNumber: lot, expiryDate: expiry }];
    });
  }, []);

  // Pre-fill from a product sheet ("Print labels") or from a goods receipt (?variant=…&qty=…&lot=…).
  const preset = search.get('variant');
  // Or a batch from a validated receipt: ?items=[{v, q, l, e}] (variant, quantity, lot, expiry).
  const batch = search.get('items');
  useEffect(() => {
    if (!preset && !batch) return;
    void (async () => {
      const all = await api.get<{ items: VariantInfo[] }>('/catalog/variants', { pageSize: 200, activeOnly: false });
      const find = (id: string) => all.items.find((x) => x.variantId === id);
      if (preset) {
        const v = find(preset);
        if (v) add(v, Number(search.get('qty') ?? 1), search.get('lot') ?? undefined, search.get('expiry') ?? undefined);
      }
      if (batch) {
        try {
          for (const item of JSON.parse(batch) as { v: string; q: number; l?: string | null; e?: string | null }[]) {
            const v = find(item.v);
            if (v) add(v, item.q, item.l ?? undefined, item.e ?? undefined);
          }
        } catch {
          /* malformed link: ignore */
        }
      }
    })();
  }, [preset, batch, search, add]);

  const onScan = useCallback(async ({ code, gs1 }: ScanResult) => {
    try {
      const v = await api.get<VariantInfo>(`/catalog/lookup/${encodeURIComponent(code)}`);
      add(v, 1, gs1?.lot, gs1?.expiry);
      beep('ok');
    } catch {
      beep('error');
      toast.error(t('unknown', { code }));
    }
  }, [add, t]);
  useScanner(onScan);

  const generate = async (zpl: boolean) => {
    try {
      const body = { format, showPrice, items: lines.map((l) => ({ variantId: l.variant.variantId, quantity: l.quantity, lotNumber: l.lotNumber, expiryDate: l.expiryDate })) };
      const response = await fetch(`/api/catalog/labels${zpl ? '?zpl=true' : ''}`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) });
      if (!response.ok) throw new Error(String(response.status));
      const blob = await response.blob();
      const url = URL.createObjectURL(blob);
      if (zpl) {
        const a = document.createElement('a');
        a.href = url;
        a.download = 'etiquettes.zpl';
        a.click();
      } else {
        window.open(url, '_blank', 'noopener');
      }
      setTimeout(() => URL.revokeObjectURL(url), 60_000);
    } catch (e) {
      onError(e);
    }
  };

  const total = lines.reduce((s, l) => s + l.quantity, 0);

  return (
    <>
      <PageHeader title={t('title')} description={t('hint')} />
      <div className="grid gap-4 lg:grid-cols-[1fr_320px]">
        <Card>
          <CardContent className="flex flex-col gap-3 pt-6">
            <div className="flex flex-wrap items-center gap-2">
              <div className="min-w-64 flex-1">
                <RemoteSelect endpoint="/catalog/variants" placeholder={t('addProduct')} toLabel={(r) => `${r.name} · ${r.sku}`}
                  onChange={(_, row) => row && add(row as unknown as VariantInfo)} value={null} />
              </div>
              <CameraScanner onScan={onScan} />
            </div>
            <p className="text-muted-foreground text-xs">{t('scanHint')}</p>
            {lines.length === 0 ? (
              <p className="text-muted-foreground py-10 text-center text-sm">{t('empty')}</p>
            ) : (
              <div className="divide-y rounded-lg border">
                {lines.map((l, i) => (
                  <div key={l.variant.variantId + (l.lotNumber ?? '')} className="flex flex-wrap items-center gap-3 p-2">
                    <div className="min-w-0 flex-1">
                      <div className="truncate text-sm font-medium">{l.variant.name}</div>
                      <div className="text-muted-foreground font-mono text-xs" dir="ltr">{l.variant.barcode ?? l.variant.sku}</div>
                    </div>
                    <Input placeholder={t('lot')} value={l.lotNumber ?? ''} dir="ltr" className="h-8 w-28"
                      onChange={(e) => setLines((c) => c.map((x, j) => (j === i ? { ...x, lotNumber: e.target.value || undefined } : x)))} />
                    <Input type="date" value={l.expiryDate ?? ''} className="h-8 w-36" aria-label={t('expiry')}
                      onChange={(e) => setLines((c) => c.map((x, j) => (j === i ? { ...x, expiryDate: e.target.value || undefined } : x)))} />
                    <Input type="number" min={1} max={1000} value={l.quantity} dir="ltr" className="tabular h-8 w-20 text-end" aria-label={t('quantity')}
                      onChange={(e) => setLines((c) => c.map((x, j) => (j === i ? { ...x, quantity: Math.max(1, Number(e.target.value) || 1) } : x)))} />
                    <Button variant="ghost" size="icon" className="text-destructive size-8" onClick={() => setLines((c) => c.filter((_, j) => j !== i))} aria-label={tc('delete')}>
                      <Trash2 className="size-4" />
                    </Button>
                  </div>
                ))}
              </div>
            )}
          </CardContent>
        </Card>
        <Card>
          <CardContent className="flex flex-col gap-4 pt-6">
            <div className="flex flex-col gap-2">
              <Label>{t('format')}</Label>
              <Select value={format} onValueChange={(v) => setFormat(v as typeof format)}>
                <SelectTrigger className="w-full"><SelectValue /></SelectTrigger>
                <SelectContent>{FORMATS.map((f) => <SelectItem key={f} value={f}>{t(`formats.${f}`)}</SelectItem>)}</SelectContent>
              </Select>
            </div>
            <label className="flex items-center justify-between gap-2 text-sm">{t('showPrice')}<Switch checked={showPrice} onCheckedChange={setShowPrice} /></label>
            <div className="text-muted-foreground text-sm">{t('total', { count: total })}</div>
            <Button disabled={lines.length === 0} onClick={() => generate(false)}><Printer className="size-4" />{t('pdf')}</Button>
            <Button variant="outline" disabled={lines.length === 0 || format === 'A4Sheet24'} onClick={() => generate(true)}><FileDown className="size-4" />{t('zpl')}</Button>
          </CardContent>
        </Card>
      </div>
    </>
  );
}
