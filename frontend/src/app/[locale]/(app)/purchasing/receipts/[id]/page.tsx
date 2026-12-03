'use client';

import { useQuery, useQueryClient } from '@tanstack/react-query';
import { AlertTriangle, ArrowLeft, Camera, CheckCircle2, FileText, MapPin, Printer, Trash2, Undo2, XCircle } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { use, useState } from 'react';
import { toast } from 'sonner';
import { useConfirm } from '@/components/data/confirm';
import { StatusBadge, statusTone } from '@/components/data/status-badge';
import { Progress } from '@/components/documents/progress';
import { PrintButton } from '@/components/documents/print-button';
import { PageHeader } from '@/components/layout/page-header';
import { ScanInput } from '@/components/scan/scan-input';
import { LocationSelect } from '@/components/stock/selects';
import { useScanVariant } from '@/components/stock/use-scan-variant';
import { Button } from '@/components/ui/button';
import { Card, CardContent } from '@/components/ui/card';
import { Checkbox } from '@/components/ui/checkbox';
import { Dialog, DialogContent, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Link, useRouter } from '@/i18n/navigation';
import { api, type Paged } from '@/lib/api-client';
import { invalidateAreas } from '@/lib/query';
import { useApiErrorHandler } from '@/lib/errors';
import { useFormat } from '@/lib/format';
import { beep } from '@/lib/scan/feedback';
import { useCan } from '@/lib/session';
import { cn } from '@/lib/utils';

type Line = {
  id: string; purchaseOrderLineId: string | null; variantId: string; sku: string; name: string; barcode: string | null; trackLots: boolean; trackExpiry: boolean; trackSerials: boolean;
  orderedQuantity: number; expectedQuantity: number; receivedQuantity: number; rejectedQuantity: number; acceptedQuantity: number; lotNumber: string | null; expiryDate: string | null;
  locationId: string; unitCost: number; discrepancyType: string; discrepancyReason: string | null; photoFileId: string | null; serials: string[]; lotId: string | null;
};
type Receipt = { id: string; number: string; supplierId: string; supplierName: string; warehouseId: string; purchaseOrderId: string | null; purchaseOrderNumber: string | null;
  status: string; receiptDate: string; supplierDeliveryRef: string | null; notes: string | null; expected: number; received: number; lines: Line[] };
type ReceiptRow = { id: string; number: string; date: string; reference: string | null };
type Validated = { receipt: Receipt; labels: { variantId: string; quantity: number; lotNumber: string | null; expiryDate: string | null }[] };

const DISCREPANCIES = ['None', 'Missing', 'Excess', 'Damaged', 'NonCompliant'] as const;

/** Damaged / non-compliant goods need a reason before the receipt can be validated. */
const needsReason = (l: Line) => ['Damaged', 'NonCompliant'].includes(l.discrepancyType) && !l.discrepancyReason?.trim();

/**
 * Goods receipt by scanning. Each scan adds one unit (GS1 codes also bring lot, expiry and serial);
 * the progress bar compares received with expected. Validation posts stock, updates the average cost
 * and the purchase order, then proposes the labels to print.
 */
export default function ReceiptPage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  const t = useTranslations('purchasing');
  const tc = useTranslations('common');
  const td = useTranslations('documents');
  const fmt = useFormat();
  const can = useCan();
  const router = useRouter();
  const confirm = useConfirm();
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const scanVariant = useScanVariant();
  const key = ['/purchasing/receipts', id];
  const { data: receipt } = useQuery({ queryKey: key, queryFn: () => api.get<Receipt>(`/purchasing/receipts/${id}`) });
  const [putAway, setPutAway] = useState<string | null>(null);
  const [labels, setLabels] = useState<Validated['labels'] | null>(null);
  const [returning, setReturning] = useState(false);
  const [invoicing, setInvoicing] = useState<ReceiptRow[] | null>(null);
  const draft = receipt?.status === 'Draft';
  const set = (r: Receipt) => queryClient.setQueryData(key, r);

  const onScan = async (scan: Parameters<typeof scanVariant>[0]) => {
    const hit = await scanVariant(scan);
    if (!hit) return false;
    try {
      const r = await api.post<Receipt>(`/purchasing/receipts/${id}/scan`, { variantId: hit.variant.variantId, lotNumber: hit.lot, expiryDate: hit.expiry, serial: hit.serial, locationId: putAway });
      set(r);
      const line = r.lines.find((l) => l.variantId === hit.variant.variantId && (!hit.lot || l.lotNumber === hit.lot));
      // Another lot of an ordered product is attached to its order line: only a product absent from the order is "not ordered".
      if (line && !line.purchaseOrderLineId) {
        toast.warning(t('receipts.notOrdered', { name: hit.variant.name }));
      } else if (line && line.purchaseOrderLineId && line.receivedQuantity > line.expectedQuantity) {
        beep('error');
        toast.warning(t('receipts.overReceived', { name: hit.variant.name }));
      }
      return true;
    } catch (e) {
      beep('error');
      onError(e);
      return false;
    }
  };

  const saveLine = async (line: Line, patch: Partial<Line>) => {
    const next = { ...line, ...patch };
    try {
      set(await api.put<Receipt>(`/purchasing/receipts/${id}/lines/${line.id}`, {
        receivedQuantity: next.receivedQuantity, rejectedQuantity: next.rejectedQuantity, lotNumber: next.lotNumber, expiryDate: next.expiryDate || null,
        locationId: next.locationId, discrepancyType: next.discrepancyType, discrepancyReason: next.discrepancyReason, photoFileId: next.photoFileId, serials: next.serials, unitCost: next.unitCost,
      }));
    } catch (e) {
      onError(e);
    }
  };

  const uploadPhoto = async (line: Line, file: File) => {
    const form = new FormData();
    form.append('file', file);
    try {
      const stored = await api.post<{ id: string }>('/files', form);
      await saveLine(line, { photoFileId: stored.id });
      toast.success(t('receipts.photoAdded'));
    } catch (e) {
      onError(e);
    }
  };

  const validate = async () => {
    const missingLots = receipt!.lines.filter((l) => l.receivedQuantity > 0 && ((l.trackLots && !l.lotNumber) || (l.trackExpiry && !l.expiryDate) || (l.trackSerials && l.serials.length < l.acceptedQuantity)));
    if (missingLots.length > 0) {
      beep('error');
      toast.error(t('receipts.missingTracking', { count: missingLots.length }));
      return;
    }
    const missingReasons = receipt!.lines.filter(needsReason);
    if (missingReasons.length > 0) {
      beep('error');
      toast.error(t('receipts.missingReason', { count: missingReasons.length }));
      document.getElementById(`reason-${missingReasons[0]!.id}`)?.focus();
      return;
    }
    if (!(await confirm({ title: t('receipts.confirmValidate'), description: t('receipts.validateHint') }))) return;
    try {
      const result = await api.post<Validated>(`/purchasing/receipts/${id}/validate`);
      set(result.receipt);
      // The order (received quantities, status), stock levels and valuation all changed.
      await invalidateAreas(queryClient, '/stock', '/purchasing');
      beep('ok');
      toast.success(t('receipts.validated'));
      setLabels(result.labels);
    } catch (e) {
      onError(e);
    }
  };

  const cancel = async () => {
    if (!(await confirm({ title: t('receipts.confirmCancel'), destructive: true }))) return;
    try { set(await api.post<Receipt>(`/purchasing/receipts/${id}/cancel`)); } catch (e) { onError(e); }
  };

  const invoiceReceipts = async (receiptIds: string[]) => {
    try {
      const invoice = await api.post<{ id: string }>('/purchasing/invoices/from-receipts', { receiptIds });
      await invalidateAreas(queryClient, '/purchasing/invoices', '/purchasing/receipts');
      router.push(`/purchasing/invoices/${invoice.id}`);
    } catch (e) {
      onError(e);
    }
  };

  // One supplier invoice often covers several deliveries: offer the supplier's other receipts still to invoice.
  const createInvoice = async () => {
    try {
      const open = await api.get<Paged<ReceiptRow>>('/purchasing/receipts', { status: 'Validated', supplierId: receipt!.supplierId, toInvoice: true, pageSize: 100 });
      if (open.items.some((r) => r.id !== id)) setInvoicing(open.items.some((r) => r.id === id) ? open.items : [{ id, number: receipt!.number, date: receipt!.receiptDate, reference: receipt!.purchaseOrderNumber }, ...open.items]);
      else await invoiceReceipts([id]);
    } catch (e) {
      onError(e);
    }
  };

  const printLabels = (items: Validated['labels']) => {
    const payload = encodeURIComponent(JSON.stringify(items.map((l) => ({ v: l.variantId, q: Math.ceil(l.quantity), l: l.lotNumber, e: l.expiryDate }))));
    router.push(`/catalog/labels?items=${payload}`);
  };

  if (!receipt) return null;
  const progress = receipt.expected === 0 ? (receipt.received > 0 ? 1 : 0) : receipt.received / receipt.expected;

  return (
    <>
      <PageHeader title={receipt.number} description={`${receipt.supplierName}${receipt.purchaseOrderNumber ? ` · ${receipt.purchaseOrderNumber}` : ` · ${t('receipts.withoutOrder')}`}`} actions={
        <>
          <StatusBadge tone={statusTone[receipt.status]}>{td(`statuses.${receipt.status}`)}</StatusBadge>
          <Button variant="outline" size="sm" asChild><Link href="/purchasing/receipts"><ArrowLeft className="size-4 rtl:-scale-x-100" />{tc('back')}</Link></Button>
          <PrintButton type="goods-receipt" id={id} />
          {draft && <Button variant="outline" size="sm" className="text-destructive" onClick={cancel}><XCircle className="size-4" />{tc('cancel')}</Button>}
          {draft && can('Purchasing.ValidateReceipt') && <Button size="sm" onClick={validate} disabled={receipt.received === 0}><CheckCircle2 className="size-4" />{tc('validate')}</Button>}
          {receipt.status === 'Validated' && (
            <>
              <Button variant="outline" size="sm" onClick={() => printLabels(receipt.lines.filter((l) => l.acceptedQuantity > 0).map((l) => ({ variantId: l.variantId, quantity: l.acceptedQuantity, lotNumber: l.lotNumber, expiryDate: l.expiryDate })))}><Printer className="size-4" />{t('receipts.labels')}</Button>
              {can('Purchasing.ManageReturns') && <Button variant="outline" size="sm" onClick={() => setReturning(true)}><Undo2 className="size-4" />{t('receipts.return')}</Button>}
              {can('Purchasing.ManageInvoices') && <Button size="sm" onClick={createInvoice}><FileText className="size-4" />{t('receipts.invoice')}</Button>}
            </>
          )}
        </>
      } />

      <Card className="mb-4">
        <CardContent className="flex flex-col gap-4">
          <div className="flex flex-wrap items-center gap-4">
            <div className="min-w-56 flex-1">
              <div className="mb-1 flex justify-between text-sm"><span className="font-medium">{t('receipts.progress')}</span><span className="tabular">{fmt.qty(receipt.received)} / {fmt.qty(receipt.expected)}</span></div>
              <Progress value={progress} />
            </div>
            {draft && (
              <div className="flex flex-col gap-1">
                <Label className="text-xs"><MapPin className="me-1 inline size-3" />{t('receipts.putAway')}</Label>
                <LocationSelect warehouseId={receipt.warehouseId} value={putAway ?? receipt.lines[0]?.locationId ?? null} onChange={setPutAway} className="w-48" />
              </div>
            )}
          </div>
          {draft && <ScanInput sticky onScan={onScan} placeholder={t('receipts.scan')} />}
        </CardContent>
      </Card>

      <div className="flex flex-col gap-2">
        {receipt.lines.map((l) => <ReceiptLine key={l.id} line={l} warehouseId={receipt.warehouseId} draft={draft} onSave={saveLine} onPhoto={uploadPhoto}
          onDelete={async () => { try { set(await api.delete<Receipt>(`/purchasing/receipts/${id}/lines/${l.id}`)); } catch (e) { onError(e); } }} />)}
        {receipt.lines.length === 0 && <p className="text-muted-foreground py-10 text-center text-sm">{t('receipts.empty')}</p>}
      </div>

      <Dialog open={!!labels} onOpenChange={(o) => !o && setLabels(null)}>
        <DialogContent>
          <DialogHeader><DialogTitle>{t('receipts.labelsTitle')}</DialogTitle></DialogHeader>
          <p className="text-muted-foreground text-sm">{t('receipts.labelsHint', { count: labels?.reduce((s, l) => s + Math.ceil(l.quantity), 0) ?? 0 })}</p>
          <DialogFooter>
            <Button variant="outline" onClick={() => setLabels(null)}>{t('receipts.later')}</Button>
            <Button onClick={() => labels && printLabels(labels)}><Printer className="size-4" />{t('receipts.printNow')}</Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
      {returning && <ReturnDialog receipt={receipt} onClose={() => setReturning(false)} />}
      {invoicing && <InvoiceReceiptsDialog receipts={invoicing} currentId={id} onClose={() => setInvoicing(null)} onCreate={invoiceReceipts} />}
    </>
  );
}

function ReceiptLine({ line: l, warehouseId, draft, onSave, onPhoto, onDelete }: {
  line: Line; warehouseId: string; draft: boolean; onSave: (l: Line, p: Partial<Line>) => Promise<void>; onPhoto: (l: Line, f: File) => Promise<void>; onDelete: () => void;
}) {
  const t = useTranslations('purchasing');
  const tc = useTranslations('common');
  const ts = useTranslations('stock');
  const fmt = useFormat();
  const [serial, setSerial] = useState('');
  const done = l.expectedQuantity > 0 && l.receivedQuantity >= l.expectedQuantity;
  // Expected is what the order line still awaits once its other lots are counted, so it can be 0 on an extra lot.
  const over = (l.expectedQuantity > 0 || !!l.purchaseOrderLineId) && l.receivedQuantity > l.expectedQuantity;
  const needsTracking = l.receivedQuantity > 0 && ((l.trackLots && !l.lotNumber) || (l.trackExpiry && !l.expiryDate));
  const reasonRequired = ['Damaged', 'NonCompliant'].includes(l.discrepancyType);
  const reasonMissing = needsReason(l);
  const blurSave = (patch: Partial<Line>) => void onSave(l, patch);
  const num = (v: string) => Number(v.replace(',', '.')) || 0;

  return (
    <Card className={cn(over && 'border-warning', done && !over && 'border-success', (needsTracking || (draft && reasonMissing)) && 'border-destructive')}>
      <CardContent className="flex flex-col gap-3 py-3">
        <div className="flex flex-wrap items-start gap-3">
          <div className="min-w-56 flex-1">
            <div className="font-medium">{l.name}</div>
            <div className="text-muted-foreground font-mono text-xs" dir="ltr">{l.sku}{l.barcode && ` · ${l.barcode}`}</div>
          </div>
          <div className="text-center">
            <div className="text-muted-foreground text-xs">{t('receipts.expected')}</div>
            <div className="tabular text-lg font-semibold">{fmt.qty(l.expectedQuantity)}</div>
          </div>
          <div className="text-center">
            <div className="text-muted-foreground text-xs">{t('received')}</div>
            {draft ? (
              <Input key={l.receivedQuantity} defaultValue={l.receivedQuantity} className={cn('tabular h-9 w-20 text-center text-lg font-semibold', over && 'text-warning', done && !over && 'text-success')} dir="ltr" inputMode="decimal"
                onBlur={(e) => num(e.target.value) !== l.receivedQuantity && blurSave({ receivedQuantity: num(e.target.value) })} />
            ) : <div className="tabular text-lg font-semibold">{fmt.qty(l.receivedQuantity)}</div>}
          </div>
          {l.discrepancyType !== 'None' && <StatusBadge tone={l.discrepancyType === 'Excess' ? 'warning' : 'danger'}><AlertTriangle className="me-1 size-3" />{t(`discrepancies.${l.discrepancyType}`)}</StatusBadge>}
          {draft && <Button variant="ghost" size="icon" className="text-destructive size-8" onClick={onDelete} aria-label={tc('delete')}><Trash2 className="size-4" /></Button>}
        </div>
        <div className="flex flex-wrap items-end gap-3">
          {(l.trackLots || l.trackExpiry) && (
            <>
              <div className="flex flex-col gap-1"><Label className="text-xs">{ts('lot')}{l.trackLots && ' *'}</Label>
                <Input key={l.lotNumber ?? ''} defaultValue={l.lotNumber ?? ''} className={cn('h-9 w-36', l.trackLots && !l.lotNumber && l.receivedQuantity > 0 && 'border-destructive')} dir="ltr" disabled={!draft}
                  onBlur={(e) => e.target.value !== (l.lotNumber ?? '') && blurSave({ lotNumber: e.target.value || null })} /></div>
              <div className="flex flex-col gap-1"><Label className="text-xs">{ts('expiry')}{l.trackExpiry && ' *'}</Label>
                <Input type="date" key={l.expiryDate ?? ''} defaultValue={l.expiryDate ?? ''} className={cn('h-9 w-40', l.trackExpiry && !l.expiryDate && l.receivedQuantity > 0 && 'border-destructive')} disabled={!draft}
                  onBlur={(e) => e.target.value !== (l.expiryDate ?? '') && blurSave({ expiryDate: e.target.value || null })} /></div>
            </>
          )}
          <div className="flex flex-col gap-1"><Label className="text-xs">{ts('location')}</Label>
            <LocationSelect warehouseId={warehouseId} value={l.locationId} onChange={(v) => blurSave({ locationId: v })} disabled={!draft} /></div>
          <div className="flex flex-col gap-1"><Label className="text-xs">{t('receipts.rejected')}</Label>
            <Input key={l.rejectedQuantity} defaultValue={l.rejectedQuantity} className="tabular h-9 w-20 text-end" dir="ltr" inputMode="decimal" disabled={!draft}
              onBlur={(e) => num(e.target.value) !== l.rejectedQuantity && blurSave({ rejectedQuantity: num(e.target.value), discrepancyType: num(e.target.value) > 0 && !['Damaged', 'NonCompliant'].includes(l.discrepancyType) ? 'Damaged' : l.discrepancyType })} /></div>
          <div className="flex flex-col gap-1"><Label className="text-xs">{t('receipts.discrepancy')}</Label>
            <Select value={l.discrepancyType} onValueChange={(v) => blurSave({ discrepancyType: v })} disabled={!draft}>
              <SelectTrigger className="h-9 w-40"><SelectValue /></SelectTrigger>
              <SelectContent>{DISCREPANCIES.map((d) => <SelectItem key={d} value={d}>{t(`discrepancies.${d}`)}</SelectItem>)}</SelectContent>
            </Select></div>
          {l.discrepancyType !== 'None' && (
            <div className="flex min-w-48 flex-1 flex-col gap-1"><Label htmlFor={`reason-${l.id}`} className="text-xs">{t('receipts.reason')}{reasonRequired && ' *'}</Label>
              <Input id={`reason-${l.id}`} key={l.discrepancyReason ?? ''} defaultValue={l.discrepancyReason ?? ''} className={cn('h-9', draft && reasonMissing && 'border-destructive')} disabled={!draft}
                aria-invalid={draft && reasonMissing} placeholder={reasonRequired ? t('receipts.reasonRequired') : undefined}
                onBlur={(e) => e.target.value !== (l.discrepancyReason ?? '') && blurSave({ discrepancyReason: e.target.value })} /></div>
          )}
          {draft && l.discrepancyType !== 'None' && (
            <label className="border-input hover:bg-muted inline-flex h-9 cursor-pointer items-center gap-2 rounded-md border px-3 text-sm">
              <Camera className="size-4" />{l.photoFileId ? t('receipts.photoReplace') : t('receipts.photo')}
              <input type="file" accept="image/*" capture="environment" hidden onChange={(e) => { const f = e.target.files?.[0]; if (f) void onPhoto(l, f); }} />
            </label>
          )}
          {l.photoFileId && <a className="text-primary text-sm hover:underline" href={`/api/files/${l.photoFileId}`} target="_blank" rel="noreferrer">{t('receipts.seePhoto')}</a>}
        </div>
        {l.trackSerials && (
          <div className="flex flex-wrap items-center gap-2">
            <span className="text-muted-foreground text-xs">{ts('serials')} ({l.serials.length}/{fmt.qty(l.acceptedQuantity)})</span>
            {l.serials.map((s) => (
              <span key={s} className="bg-muted inline-flex items-center gap-1 rounded-md px-2 py-0.5 font-mono text-xs" dir="ltr">
                {s}{draft && <button type="button" onClick={() => blurSave({ serials: l.serials.filter((x) => x !== s) })} aria-label={tc('remove')}>×</button>}
              </span>
            ))}
            {draft && <Input value={serial} onChange={(e) => setSerial(e.target.value)} placeholder={t('receipts.addSerial')} className="h-8 w-44 font-mono text-xs" dir="ltr" data-scan-target
              onKeyDown={(e) => { if (e.key === 'Enter' && serial.trim()) { e.preventDefault(); blurSave({ serials: [...l.serials, serial.trim()] }); setSerial(''); } }} />}
          </div>
        )}
      </CardContent>
    </Card>
  );
}

function ReturnDialog({ receipt, onClose }: { receipt: Receipt; onClose: () => void }) {
  const t = useTranslations('purchasing');
  const tc = useTranslations('common');
  const router = useRouter();
  const onError = useApiErrorHandler();
  const [reason, setReason] = useState('');
  const [qty, setQty] = useState<Record<string, number>>({});
  const [serials, setSerials] = useState<Record<string, string[]>>({});
  const lines = receipt.lines.filter((l) => l.acceptedQuantity > 0);
  // Serialised lines: the quantity is the number of serials picked, one per unit leaving.
  const quantityOf = (l: Line) => (l.trackSerials ? (serials[l.id]?.length ?? 0) : (qty[l.id] ?? 0));
  const submit = async () => {
    try {
      const body = lines.filter((l) => quantityOf(l) > 0).map((l) => ({ goodsReceiptLineId: l.id, quantity: quantityOf(l), serials: l.trackSerials ? serials[l.id] : [] }));
      const ret = await api.post<{ id: string }>('/purchasing/returns', { goodsReceiptId: receipt.id, reason, lines: body });
      router.push(`/purchasing/returns/${ret.id}`);
    } catch (e) {
      onError(e);
    }
  };
  return (
    <Dialog open onOpenChange={(o) => !o && onClose()}>
      <DialogContent className="sm:max-w-xl">
        <DialogHeader><DialogTitle>{t('receipts.return')}</DialogTitle></DialogHeader>
        <div className="flex flex-col gap-3">
          {lines.map((l) => (
            <div key={l.id} className="flex flex-col gap-2 text-sm">
              <div className="flex items-center justify-between gap-3">
                <div className="min-w-0"><div className="truncate">{l.name}</div><div className="text-muted-foreground font-mono text-xs" dir="ltr">{l.lotNumber}</div></div>
                {l.trackSerials
                  ? <span className="tabular text-muted-foreground">{quantityOf(l)}</span>
                  : <Input type="number" min={0} max={l.acceptedQuantity} className="tabular h-8 w-24 text-end" dir="ltr" value={qty[l.id] ?? 0} onChange={(e) => setQty({ ...qty, [l.id]: Number(e.target.value) })} />}
              </div>
              {l.trackSerials && <ReturnSerials line={l} value={serials[l.id] ?? []} onChange={(v) => setSerials({ ...serials, [l.id]: v })} />}
            </div>
          ))}
          <div className="flex flex-col gap-2"><Label>{t('receipts.reason')}</Label><Input value={reason} onChange={(e) => setReason(e.target.value)} /></div>
        </div>
        <DialogFooter>
          <Button variant="outline" onClick={onClose}>{tc('cancel')}</Button>
          <Button disabled={!reason.trim() || !lines.some((l) => quantityOf(l) > 0)} onClick={submit}>{tc('create')}</Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}

/** Serials of this line still in stock where it was put away: the units that can go back to the supplier. */
function ReturnSerials({ line, value, onChange }: { line: Line; value: string[]; onChange: (v: string[]) => void }) {
  const t = useTranslations('purchasing');
  const { data: available } = useQuery({
    queryKey: ['/stock/serials', line.variantId, line.locationId, line.lotId],
    queryFn: () => api.get<string[]>('/stock/serials', { variantId: line.variantId, locationId: line.locationId, ...(line.lotId ? { lotId: line.lotId } : {}) }),
  });
  if (!available) return null;
  if (available.length === 0) return <p className="text-muted-foreground text-xs">{t('receipts.noSerialInStock')}</p>;
  return (
    <div className="flex flex-col gap-1">
      <span className="text-muted-foreground text-xs">{t('receipts.pickSerials')}</span>
      <div className="flex flex-wrap gap-1.5">
        {available.map((s) => {
          const on = value.includes(s);
          return (
            <button key={s} type="button" aria-pressed={on} dir="ltr" onClick={() => onChange(on ? value.filter((x) => x !== s) : [...value, s])}
              className={cn('rounded-md border px-2 py-0.5 font-mono text-xs', on ? 'border-primary bg-primary text-primary-foreground' : 'border-input hover:bg-muted')}>
              {s}
            </button>
          );
        })}
      </div>
    </div>
  );
}

/** Picks the validated receipts of the same supplier that one supplier invoice covers (the current one pre-checked). */
function InvoiceReceiptsDialog({ receipts, currentId, onClose, onCreate }: {
  receipts: ReceiptRow[]; currentId: string; onClose: () => void; onCreate: (ids: string[]) => Promise<void>;
}) {
  const t = useTranslations('purchasing');
  const tc = useTranslations('common');
  const fmt = useFormat();
  const [selected, setSelected] = useState<string[]>([currentId]);
  const [busy, setBusy] = useState(false);
  const toggle = (rid: string, on: boolean) => setSelected((s) => (on ? [...s, rid] : s.filter((x) => x !== rid)));
  const create = async () => {
    setBusy(true);
    try { await onCreate(selected); } finally { setBusy(false); }
  };

  return (
    <Dialog open onOpenChange={(o) => !o && onClose()}>
      <DialogContent>
        <DialogHeader><DialogTitle>{t('receipts.invoiceTitle')}</DialogTitle></DialogHeader>
        <p className="text-muted-foreground text-sm">{t('receipts.invoiceHint')}</p>
        <div className="flex flex-col gap-2">
          {receipts.map((r) => (
            <label key={r.id} className="flex items-center gap-3 rounded-md border p-2 text-sm">
              <Checkbox checked={selected.includes(r.id)} onCheckedChange={(c) => toggle(r.id, c === true)} aria-label={r.number} />
              <span className="font-medium" dir="ltr">{r.number}</span>
              <span className="text-muted-foreground">{fmt.date(r.date)}</span>
              {r.reference && <span className="text-muted-foreground ms-auto" dir="ltr">{r.reference}</span>}
            </label>
          ))}
        </div>
        <DialogFooter>
          <Button variant="outline" onClick={onClose}>{tc('cancel')}</Button>
          <Button onClick={create} disabled={busy || selected.length === 0}><FileText className="size-4" />{t('receipts.invoiceCreate', { count: selected.length })}</Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
