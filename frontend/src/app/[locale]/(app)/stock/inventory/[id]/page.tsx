'use client';

import { useQuery, useQueryClient } from '@tanstack/react-query';
import { ArrowLeft, CheckCircle2, MapPin, XCircle } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { use, useState } from 'react';
import { toast } from 'sonner';
import { useConfirm } from '@/components/data/confirm';
import { StatusBadge } from '@/components/data/status-badge';
import { PageHeader } from '@/components/layout/page-header';
import { ScanInput } from '@/components/scan/scan-input';
import { LocationSelect } from '@/components/stock/selects';
import { useScanVariant } from '@/components/stock/use-scan-variant';
import { useWarehouses } from '@/components/stock/use-warehouses';
import { Button } from '@/components/ui/button';
import { Card, CardContent } from '@/components/ui/card';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import { Link } from '@/i18n/navigation';
import { api } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';
import { useFormat } from '@/lib/format';
import { beep } from '@/lib/scan/feedback';
import { useCan } from '@/lib/session';
import { cn } from '@/lib/utils';

type Line = { id: string; variantId: string; sku: string; name: string; locationId: string; locationCode: string; lotNumber: string | null; expectedQty: number; countedQty: number | null };
type Count = { id: string; number: string; warehouseId: string; warehouseName: string; scope: 'Full' | 'Partial'; status: 'Open' | 'Validated' | 'Cancelled'; lines: Line[] };

/**
 * Scan-driven count, built for a phone or tablet in the aisle: scan a location label to set where you
 * are, then scan products (each scan +1, or type a quantity first). GS1 codes fill the lot.
 */
export default function CountPage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  const t = useTranslations('stock');
  const tc = useTranslations('common');
  const fmt = useFormat();
  const confirm = useConfirm();
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const scanVariant = useScanVariant();
  const canValidate = useCan()('Stock.ValidateCount');
  const { byId } = useWarehouses();
  const key = ['/stock/counts', id];
  const { data: count } = useQuery({ queryKey: key, queryFn: () => api.get<Count>(`/stock/counts/${id}`) });
  const [locationId, setLocationId] = useState<string | null>(null);
  const [qty, setQty] = useState('1');
  const [lot, setLot] = useState('');
  const open = count?.status === 'Open';
  const warehouse = byId(count?.warehouseId);
  const currentLocation = locationId ?? warehouse?.locations.find((l) => l.isDefault)?.id ?? null;

  const onScan = async (r: Parameters<typeof scanVariant>[0]) => {
    // A location label switches the current location instead of counting.
    const loc = warehouse?.locations.find((l) => l.code.toUpperCase() === r.raw.trim().toUpperCase());
    if (loc) {
      setLocationId(loc.id);
      beep('ok');
      toast.success(t('locationSet', { code: loc.code }));
      return true;
    }
    const hit = await scanVariant(r);
    if (!hit || !currentLocation) return false;
    try {
      await api.post(`/stock/counts/${id}/lines`, { variantId: hit.variant.variantId, locationId: currentLocation, lotNumber: hit.lot ?? (lot || null), expiryDate: hit.expiry ?? null, quantity: Number(qty) || 1, replace: false });
      await queryClient.invalidateQueries({ queryKey: key });
      setQty('1');
      return true;
    } catch (e) {
      beep('error');
      onError(e);
      return false;
    }
  };

  const setCounted = async (line: Line, value: string) => {
    try {
      await api.post(`/stock/counts/${id}/lines`, { variantId: line.variantId, locationId: line.locationId, lotNumber: line.lotNumber, quantity: Number(value) || 0, replace: true });
      await queryClient.invalidateQueries({ queryKey: key });
    } catch (e) {
      onError(e);
    }
  };

  const finish = async (action: 'validate' | 'cancel') => {
    if (!(await confirm({ title: t(action === 'validate' ? 'confirmCountValidate' : 'confirmCountCancel'), description: action === 'validate' ? `${t(`scopeHints.${count!.scope}`)} ${t('countRefreshHint')}` : undefined, destructive: action === 'cancel' }))) return;
    try {
      await api.post(`/stock/counts/${id}/${action}`);
      await queryClient.invalidateQueries({ queryKey: ['/stock'] });
      await queryClient.invalidateQueries({ queryKey: key });
      toast.success(t(action === 'validate' ? 'validated' : 'cancelled'));
    } catch (e) {
      onError(e);
    }
  };

  const lines = count?.lines ?? [];
  const counted = lines.filter((l) => l.countedQty !== null).length;
  const gaps = lines.filter((l) => l.countedQty !== null && l.countedQty !== l.expectedQty).length;

  return (
    <>
      <PageHeader title={count ? `${count.number} · ${count.warehouseName}` : '…'} description={count ? t(`scopes.${count.scope}`) : undefined} actions={
        <>
          {count && <StatusBadge tone={open ? 'info' : count.status === 'Validated' ? 'success' : 'danger'}>{t(`countStatuses.${count.status}`)}</StatusBadge>}
          <Button variant="outline" size="sm" asChild><Link href="/stock/inventory"><ArrowLeft className="size-4 rtl:-scale-x-100" />{tc('back')}</Link></Button>
          {open && canValidate && (
            <>
              <Button variant="outline" size="sm" className="text-destructive" onClick={() => finish('cancel')}><XCircle className="size-4" />{tc('cancel')}</Button>
              <Button size="sm" onClick={() => finish('validate')}><CheckCircle2 className="size-4" />{tc('validate')}</Button>
            </>
          )}
        </>
      } />
      {open && (
        <Card className="mb-4">
          <CardContent className="flex flex-col gap-3">
            <div className="flex flex-wrap items-end gap-3">
              <div className="flex flex-col gap-1"><Label className="text-xs"><MapPin className="me-1 inline size-3" />{t('currentLocation')}</Label>
                <LocationSelect warehouseId={count?.warehouseId} value={currentLocation} onChange={setLocationId} className="w-48" /></div>
              <div className="flex flex-col gap-1"><Label className="text-xs">{t('quantity')}</Label>
                <Input className="tabular h-9 w-24 text-end" dir="ltr" inputMode="decimal" value={qty} onChange={(e) => setQty(e.target.value)} /></div>
              <div className="flex flex-col gap-1"><Label className="text-xs">{t('lot')}</Label>
                <Input className="h-9 w-36" dir="ltr" value={lot} onChange={(e) => setLot(e.target.value)} placeholder={t('lotIfNoGs1')} /></div>
            </div>
            <ScanInput sticky onScan={onScan} placeholder={t('scanCount')} />
            <div className="text-muted-foreground flex gap-4 text-sm">
              <span>{t('countedLines', { count: counted, total: lines.length })}</span>
              {gaps > 0 && <span className="text-warning">{t('gaps', { count: gaps })}</span>}
            </div>
          </CardContent>
        </Card>
      )}
      <div className="bg-card overflow-x-auto rounded-xl border">
        <Table>
          <TableHeader><TableRow className="bg-muted/50">
            <TableHead>{t('location')}</TableHead><TableHead>{t('product')}</TableHead><TableHead>{t('lot')}</TableHead>
            <TableHead className="text-end">{t('expected')}</TableHead><TableHead className="text-end">{t('counted')}</TableHead><TableHead className="text-end">{t('difference')}</TableHead>
          </TableRow></TableHeader>
          <TableBody>
            {lines.map((l) => {
              const diff = l.countedQty === null ? null : l.countedQty - l.expectedQty;
              return (
                <TableRow key={l.id} className={cn(diff !== null && diff !== 0 && 'bg-warning-subtle/60')}>
                  <TableCell className="font-mono text-xs" dir="ltr">{l.locationCode}</TableCell>
                  <TableCell><div>{l.name}</div><div className="text-muted-foreground font-mono text-xs" dir="ltr">{l.sku}</div></TableCell>
                  <TableCell className="font-mono text-xs" dir="ltr">{l.lotNumber ?? '—'}</TableCell>
                  <TableCell className="tabular text-end">{fmt.qty(l.expectedQty)}</TableCell>
                  <TableCell className="text-end">
                    {open ? (
                      <Input key={l.countedQty ?? 'x'} defaultValue={l.countedQty ?? ''} className="tabular ms-auto h-8 w-20 text-end" dir="ltr" inputMode="decimal"
                        onBlur={(e) => e.target.value !== String(l.countedQty ?? '') && void setCounted(l, e.target.value)} />
                    ) : fmt.qty(l.countedQty)}
                  </TableCell>
                  <TableCell className={cn('tabular text-end font-medium', diff && diff > 0 && 'text-success', diff && diff < 0 && 'text-destructive')}>
                    {diff === null ? '—' : `${diff > 0 ? '+' : ''}${fmt.qty(diff)}`}
                  </TableCell>
                </TableRow>
              );
            })}
            {lines.length === 0 && <TableRow><TableCell colSpan={6} className="text-muted-foreground h-24 text-center">{t('noLines')}</TableCell></TableRow>}
          </TableBody>
        </Table>
      </div>
    </>
  );
}
