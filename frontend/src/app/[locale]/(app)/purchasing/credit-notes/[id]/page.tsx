'use client';

import { useQuery, useQueryClient } from '@tanstack/react-query';
import { ArrowLeft, Ban, CheckCircle2, Link2, Save, Scale } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { use, useState } from 'react';
import { toast } from 'sonner';
import { useConfirm } from '@/components/data/confirm';
import { StatusBadge, statusTone } from '@/components/data/status-badge';
import { LinesEditor, type EditLine } from '@/components/documents/lines-editor';
import { PrintButton } from '@/components/documents/print-button';
import { RemoteSelect } from '@/components/forms/fields';
import { PageHeader } from '@/components/layout/page-header';
import { PermissionGate } from '@/components/layout/permission-gate';
import { AllocateDialog } from '@/components/payments/allocation';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import { Textarea } from '@/components/ui/textarea';
import { Link, useRouter } from '@/i18n/navigation';
import { api } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';
import { todayIso, useFormat } from '@/lib/format';
import { useCan } from '@/lib/session';

type CreditLine = EditLine & { id: string; goodsReceiptLineId: string | null; lotNumber: string | null };
type Allocation = { id: string; documentId: string; number: string; date: string; amount: number };
type SupplierCreditNote = {
  id: string; number: string; supplierId: string; supplierName: string; type: 'Return' | 'Discount'; status: 'Draft' | 'Validated' | 'Cancelled';
  documentDate: string; supplierReference: string | null; reason: string; notes: string | null;
  supplierInvoiceId: string | null; supplierInvoiceNumber: string | null; supplierReturnId: string | null; supplierReturnNumber: string | null; supplierReturnStatus: string | null;
  totalHt: number; totalTax: number; totalTtc: number; allocatedAmount: number; available: number; stockAdjustment: number; priceVariance: number;
  lines: CreditLine[]; allocations: Allocation[];
};

export default function SupplierCreditNotePage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  const { data } = useQuery({ queryKey: ['/purchasing/credit-notes', id], queryFn: () => api.get<SupplierCreditNote>(`/purchasing/credit-notes/${id}`), enabled: id !== 'new' });
  if (id !== 'new' && !data) return null;
  return (
    <PermissionGate permission="Purchasing.View">
      <CreditNoteEditor key={data?.id ?? 'new'} id={id} note={data} />
    </PermissionGate>
  );
}

/**
 * Supplier credit note (avoir fournisseur). « Retour »: created from a supplier return, its lines (lots, serials) are those of
 * the return and only the prices can change. « Remise »: a price reduction without stock movement, usually prefilled from an
 * invoice. Validation lowers the cost (CUMP) for what is still in stock and books the rest as a price variance.
 */
function CreditNoteEditor({ id, note }: { id: string; note?: SupplierCreditNote }) {
  const isNew = id === 'new';
  const t = useTranslations('purchasing');
  const tc = useTranslations('common');
  const td = useTranslations('documents');
  const tp = useTranslations('payments');
  const fmt = useFormat();
  const can = useCan();
  const router = useRouter();
  const confirm = useConfirm();
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const [supplierId, setSupplierId] = useState<string | null>(note?.supplierId ?? null);
  const [type, setType] = useState<'Return' | 'Discount'>(note?.type ?? 'Discount');
  const [ref, setRef] = useState(note?.supplierReference ?? '');
  const [date, setDate] = useState(note?.documentDate ?? todayIso());
  const [reason, setReason] = useState(note?.reason ?? '');
  const [notes, setNotes] = useState(note?.notes ?? '');
  const [lines, setLines] = useState<EditLine[]>(note?.lines ?? []);
  const [allocating, setAllocating] = useState(false);
  const [busy, setBusy] = useState(false);
  const manage = can('Purchasing.ManageInvoices');
  const editable = (!note || note.status === 'Draft') && manage;
  const status = note?.status ?? 'Draft';

  const refresh = async (saved: SupplierCreditNote) => {
    queryClient.setQueryData(['/purchasing/credit-notes', saved.id], saved);
    await Promise.all(['/purchasing/credit-notes', '/purchasing/invoices', '/purchasing/returns', '/purchasing/price-variances', '/payments/open-documents', '/stock']
      .map((k) => queryClient.invalidateQueries({ queryKey: [k] })));
  };

  const save = async () => {
    setBusy(true);
    try {
      const body = {
        supplierId, type, documentDate: date, supplierReference: ref || null, reason, supplierInvoiceId: note?.supplierInvoiceId ?? null, notes: notes || null,
        lines: lines.map((l) => ({
          id: l.id ?? null, variantId: l.variantId, quantity: l.quantity, unitPriceHt: l.unitPriceHt, discountPercent: l.discountPercent, description: l.description,
          goodsReceiptLineId: (l as Partial<CreditLine>).goodsReceiptLineId ?? null,
        })),
      };
      const saved = isNew ? await api.post<SupplierCreditNote>('/purchasing/credit-notes', body) : await api.put<SupplierCreditNote>(`/purchasing/credit-notes/${id}`, body);
      await refresh(saved);
      toast.success(tc('saved'));
      if (isNew) router.replace(`/purchasing/credit-notes/${saved.id}`);
      return saved;
    } catch (e) {
      onError(e);
      return null;
    } finally {
      setBusy(false);
    }
  };

  const act = async (path: 'validate' | 'cancel', title: string, description: string, done: string) => {
    if (!(await confirm({ title, description, destructive: path === 'cancel' }))) return;
    const saved = path === 'validate' ? await save() : note;
    if (!saved) return;
    setBusy(true);
    try {
      await refresh(await api.post<SupplierCreditNote>(`/purchasing/credit-notes/${saved.id}/${path}`));
      toast.success(done);
    } catch (e) {
      onError(e);
    } finally {
      setBusy(false);
    }
  };

  const allocate = async (allocations: { documentId: string; amount: number }[]) => {
    if (!note) return;
    await refresh(await api.post<SupplierCreditNote>(`/purchasing/credit-notes/${note.id}/allocate`, { allocations }));
    toast.success(tp('allocatedDone'));
  };

  return (
    <>
      <PageHeader title={note?.number ?? t('creditNotes.new')} description={note?.supplierName} actions={
        <>
          {note && <StatusBadge tone={statusTone[status]}>{td(`statuses.${status}`)}</StatusBadge>}
          <Button variant="outline" size="sm" asChild><Link href="/purchasing/credit-notes"><ArrowLeft className="size-4 rtl:-scale-x-100" />{tc('back')}</Link></Button>
          {note && <PrintButton type="supplier-credit-note" id={note.id} />}
          {note && status === 'Validated' && note.available > 0 && manage && (
            <Button variant="outline" size="sm" onClick={() => setAllocating(true)}><Link2 className="size-4" />{t('creditNotes.allocate')}</Button>
          )}
          {note && status === 'Draft' && manage && (
            <Button variant="outline" size="sm" disabled={busy} onClick={() => act('cancel', t('creditNotes.confirmCancel'), t('creditNotes.cancelHint'), td('statuses.Cancelled'))}>
              <Ban className="size-4" />{tc('cancel')}
            </Button>
          )}
          {editable && <Button variant="outline" size="sm" disabled={busy || !supplierId || !reason.trim()} onClick={save}><Save className="size-4" />{tc('save')}</Button>}
          {editable && note && (
            <Button size="sm" disabled={busy || lines.length === 0 || !reason.trim()}
              onClick={() => act('validate', t('creditNotes.confirmValidate'), type === 'Return' ? t('creditNotes.validateReturnHint') : t('creditNotes.validateDiscountHint'), td('statuses.Validated'))}>
              <CheckCircle2 className="size-4" />{tc('validate')}
            </Button>
          )}
        </>
      } />
      <Card className="mb-4">
        <CardContent className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
          <div className="flex flex-col gap-2">
            <Label>{t('supplier')}</Label>
            <RemoteSelect endpoint="/partners/suppliers" value={supplierId} onChange={setSupplierId} initialLabel={note?.supplierName} toLabel={(r) => String(r.name)}
              disabled={!editable || !!note?.supplierInvoiceId || !!note?.supplierReturnId} />
          </div>
          <div className="flex flex-col gap-2">
            <Label>{t('creditNotes.type')}</Label>
            <Select value={type} onValueChange={(v) => setType(v as 'Return' | 'Discount')} disabled={!isNew}>
              <SelectTrigger><SelectValue /></SelectTrigger>
              <SelectContent>
                <SelectItem value="Discount">{t('creditNotes.types.Discount')}</SelectItem>
                {!isNew && <SelectItem value="Return">{t('creditNotes.types.Return')}</SelectItem>}
              </SelectContent>
            </Select>
          </div>
          <div className="flex flex-col gap-2"><Label htmlFor="scn-ref">{t('creditNotes.supplierRef')}</Label><Input id="scn-ref" value={ref} onChange={(e) => setRef(e.target.value)} dir="ltr" disabled={!editable} /></div>
          <div className="flex flex-col gap-2"><Label htmlFor="scn-date">{td('date')}</Label><Input id="scn-date" type="date" value={date} onChange={(e) => setDate(e.target.value)} disabled={!editable} /></div>
          <div className="flex flex-col gap-2 sm:col-span-2">
            <Label htmlFor="scn-reason">{t('creditNotes.reason')}<span aria-hidden className="text-destructive -ms-1">*</span></Label>
            <Input id="scn-reason" value={reason} maxLength={300} onChange={(e) => setReason(e.target.value)} disabled={!editable} />
          </div>
          <div className="flex flex-col gap-2 sm:col-span-2"><Label htmlFor="scn-notes">{tc('notes')}</Label><Textarea id="scn-notes" rows={1} value={notes} onChange={(e) => setNotes(e.target.value)} disabled={!editable} /></div>
          {note && (note.supplierInvoiceId || note.supplierReturnId) && (
            <div className="flex flex-wrap items-center gap-x-6 gap-y-1 text-sm sm:col-span-2 lg:col-span-4">
              {note.supplierInvoiceId && <span>{t('creditNotes.invoice')}: <Link href={`/purchasing/invoices/${note.supplierInvoiceId}`} className="text-primary font-mono underline-offset-4 hover:underline" dir="ltr">{note.supplierInvoiceNumber}</Link></span>}
              {note.supplierReturnId && (
                <span>{t('creditNotes.return')}: <Link href={`/purchasing/returns/${note.supplierReturnId}`} className="text-primary font-mono underline-offset-4 hover:underline" dir="ltr">{note.supplierReturnNumber}</Link>
                  {note.supplierReturnStatus && <> · {td(`statuses.${note.supplierReturnStatus}`)}</>}</span>
              )}
            </div>
          )}
          {note && status === 'Validated' && (
            <div className="flex flex-wrap items-center gap-x-6 gap-y-1 text-sm sm:col-span-2 lg:col-span-4">
              <span>{t('creditNotes.allocatedAmount')}: <span className="tabular font-medium">{fmt.money(note.allocatedAmount)}</span></span>
              <span>{t('creditNotes.available')}: <span className="tabular font-semibold">{fmt.money(note.available)}</span></span>
              {note.stockAdjustment !== 0 && <span>{t('priceVariances.stockAdjustment')}: <span className="tabular font-medium">{fmt.money(note.stockAdjustment)}</span></span>}
              {note.priceVariance !== 0 && (
                <Link href={`/purchasing/price-variances?supplierCreditNoteId=${note.id}`} className="text-primary inline-flex items-center gap-1 underline-offset-4 hover:underline">
                  <Scale className="size-4" />{t('priceVariances.amount')}: <span className="tabular font-medium">{fmt.money(note.priceVariance)}</span>
                </Link>
              )}
            </div>
          )}
        </CardContent>
      </Card>
      {editable && <p className="text-muted-foreground mb-2 text-sm">{type === 'Return' ? t('creditNotes.returnLinesHint') : t('creditNotes.discountLinesHint')}</p>}
      <LinesEditor lines={lines} onChange={setLines} readOnly={!editable} priceFor={(v) => v.purchasePrice} />
      {!!note?.allocations.length && (
        <Card className="mt-4">
          <CardHeader><CardTitle className="text-base">{t('creditNotes.allocations')}</CardTitle></CardHeader>
          <CardContent>
            <Table>
              <TableHeader>
                <TableRow><TableHead>{td('date')}</TableHead><TableHead>{t('creditNotes.invoice')}</TableHead><TableHead className="text-end">{tp('amount')}</TableHead></TableRow>
              </TableHeader>
              <TableBody>
                {note.allocations.map((a) => (
                  <TableRow key={a.id}>
                    <TableCell>{fmt.date(a.date)}</TableCell>
                    <TableCell><Link href={`/purchasing/invoices/${a.documentId}`} className="text-primary font-mono underline-offset-4 hover:underline" dir="ltr">{a.number}</Link></TableCell>
                    <TableCell className="tabular text-end">{fmt.money(a.amount)}</TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </CardContent>
        </Card>
      )}
      {allocating && note && (
        <AllocateDialog title={t('creditNotes.allocateTitle', { number: note.number })} hint={t('creditNotes.allocateHint')} available={note.available}
          partner={{ supplierId: note.supplierId }} onSubmit={allocate} onClose={() => setAllocating(false)} />
      )}
    </>
  );
}
