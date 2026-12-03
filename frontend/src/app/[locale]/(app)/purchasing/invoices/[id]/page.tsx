'use client';

import { useQuery, useQueryClient } from '@tanstack/react-query';
import { ArrowLeft, CheckCircle2, RotateCcw, Save, Scale, Wallet } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { use, useState } from 'react';
import { toast } from 'sonner';
import { useConfirm } from '@/components/data/confirm';
import { StatusBadge, statusTone } from '@/components/data/status-badge';
import { LinesEditor, type EditLine } from '@/components/documents/lines-editor';
import { isBefore, useDocumentCheck } from '@/components/documents/document-checks';
import { RemoteSelect } from '@/components/forms/fields';
import { PageHeader } from '@/components/layout/page-header';
import { Button } from '@/components/ui/button';
import { Card, CardContent } from '@/components/ui/card';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Link, useRouter } from '@/i18n/navigation';
import { api } from '@/lib/api-client';
import { invalidateAreas } from '@/lib/query';
import { useApiErrorHandler } from '@/lib/errors';
import { todayIso, useFormat } from '@/lib/format';
import { useCan } from '@/lib/session';

type Invoice = { id: string; number: string; supplierId: string; supplierName: string; supplierReference: string | null; documentDate: string; dueDate: string | null; status: string;
  totalTtc: number; paidAmount: number; creditedAmount: number; priceVariance: number; balance: number; lines: (EditLine & { id: string })[] };

export default function SupplierInvoicePage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  const { data } = useQuery({ queryKey: ['/purchasing/invoices', id], queryFn: () => api.get<Invoice>(`/purchasing/invoices/${id}`), enabled: id !== 'new' });
  if (id !== 'new' && !data) return null;
  return <InvoiceEditor key={data?.id ?? 'new'} id={id} invoice={data} />;
}

function InvoiceEditor({ id, invoice }: { id: string; invoice?: Invoice }) {
  const isNew = id === 'new';
  const t = useTranslations('purchasing');
  const tc = useTranslations('common');
  const td = useTranslations('documents');
  const tv = useTranslations('validation');
  const check = useDocumentCheck();
  const fmt = useFormat();
  const can = useCan();
  const router = useRouter();
  const confirm = useConfirm();
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const [supplierId, setSupplierId] = useState<string | null>(invoice?.supplierId ?? null);
  const [ref, setRef] = useState(invoice?.supplierReference ?? '');
  const [date, setDate] = useState(invoice?.documentDate ?? todayIso());
  const [due, setDue] = useState(invoice?.dueDate ?? '');
  const [lines, setLines] = useState<EditLine[]>(invoice?.lines ?? []);
  const editable = (!invoice || invoice.status === 'Draft') && can('Purchasing.ManageInvoices');

  // « Avoir (remise) »: a discount credit note prefilled from this invoice; the user types the credited price per line.
  const createDiscountCredit = async () => {
    if (!invoice) return;
    try {
      const note = await api.post<{ id: string }>('/purchasing/credit-notes/from-invoice', { supplierInvoiceId: invoice.id });
      router.push(`/purchasing/credit-notes/${note.id}`);
    } catch (e) {
      onError(e);
    }
  };

  const save = async () => {
    if (!check({ lines, date, second: due, secondCode: 'dueBeforeDate', secondId: 'pi-due' })) return null;
    try {
      const body = { supplierId, supplierReference: ref || null, documentDate: date, dueDate: due || null, lines: lines.map((l) => ({ id: l.id ?? null, variantId: l.variantId, quantity: l.quantity, unitPriceHt: l.unitPriceHt, discountPercent: l.discountPercent, description: l.description })) };
      const saved = isNew ? await api.post<Invoice>('/purchasing/invoices', body) : await api.put<Invoice>(`/purchasing/invoices/${id}`, body);
      await queryClient.invalidateQueries({ queryKey: ['/purchasing/invoices'] });
      toast.success(tc('saved'));
      if (isNew) router.replace(`/purchasing/invoices/${saved.id}`);
      return saved.id;
    } catch (e) {
      onError(e);
      return null;
    }
  };

  const validate = async () => {
    if (!(await confirm({ title: t('invoices.confirmValidate') }))) return;
    const savedId = await save();
    if (!savedId) return;
    try {
      await api.post(`/purchasing/invoices/${savedId}/validate`);
      // A price difference revalues the average cost (stock valuation) and books price variances; receipts become invoiced.
      await invalidateAreas(queryClient, '/purchasing', '/stock', '/payments/open-documents', '/partners/suppliers');
      toast.success(td('statuses.Validated'));
    } catch (e) {
      onError(e);
    }
  };

  return (
    <>
      <PageHeader title={invoice?.number ?? t('invoices.new')} description={invoice?.supplierName} actions={
        <>
          {invoice && <StatusBadge tone={statusTone[invoice.status]}>{td(`statuses.${invoice.status}`)}</StatusBadge>}
          <Button variant="outline" size="sm" asChild><Link href="/purchasing/invoices"><ArrowLeft className="size-4 rtl:-scale-x-100" />{tc('back')}</Link></Button>
          {editable && <Button variant="outline" size="sm" onClick={save}><Save className="size-4" />{tc('save')}</Button>}
          {editable && <Button size="sm" disabled={lines.length === 0 || !supplierId} onClick={validate}><CheckCircle2 className="size-4" />{tc('validate')}</Button>}
          {invoice && ['Validated', 'PartiallyPaid', 'Paid'].includes(invoice.status) && can('Purchasing.ManageInvoices') && (
            <Button variant="outline" size="sm" onClick={createDiscountCredit}><RotateCcw className="size-4" />{t('creditNotes.createDiscount')}</Button>
          )}
          {invoice && ['Validated', 'PartiallyPaid'].includes(invoice.status) && can('Payments.Disburse') && (
            <Button size="sm" asChild><Link href={`/cash/payments?new=out&supplierId=${invoice.supplierId}&invoiceId=${invoice.id}`}><Wallet className="size-4" />{t('invoices.pay')}</Link></Button>
          )}
        </>
      } />
      <Card className="mb-4">
        <CardContent className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
          <div className="flex flex-col gap-2"><Label>{t('supplier')}</Label><RemoteSelect endpoint="/partners/suppliers" value={supplierId} onChange={setSupplierId} initialLabel={invoice?.supplierName} toLabel={(r) => String(r.name)} disabled={!editable} /></div>
          <div className="flex flex-col gap-2"><Label>{t('invoices.supplierRef')}</Label><Input value={ref} onChange={(e) => setRef(e.target.value)} dir="ltr" disabled={!editable} /></div>
          <div className="flex flex-col gap-2"><Label>{td('date')}</Label><Input type="date" value={date} onChange={(e) => setDate(e.target.value)} disabled={!editable} /></div>
          <div className="flex flex-col gap-2"><Label>{td('dueDate')}</Label><Input id="pi-due" type="date" value={due} min={date} aria-invalid={isBefore(due, date)} onChange={(e) => setDue(e.target.value)} disabled={!editable} />{isBefore(due, date) && <p className="text-destructive text-sm">{tv('dueBeforeDate')}</p>}</div>
          {invoice && invoice.status !== 'Draft' && (
            <div className="flex flex-wrap items-center gap-x-6 gap-y-1 text-sm sm:col-span-2 lg:col-span-4">
              <span>{td('paid')}: <span className="tabular font-medium">{fmt.money(invoice.paidAmount)}</span></span>
              {invoice.creditedAmount > 0 && <span>{t('creditNotes.credited')}: <span className="tabular font-medium">{fmt.money(invoice.creditedAmount)}</span></span>}
              <span>{td('balance')}: <span className="tabular font-semibold">{fmt.money(invoice.balance)}</span></span>
              {invoice.priceVariance !== 0 && (
                <Link href={`/purchasing/price-variances?supplierInvoiceId=${invoice.id}`} className="text-primary inline-flex items-center gap-1 underline-offset-4 hover:underline">
                  <Scale className="size-4" />{t('priceVariances.onInvoice')}: <span className="tabular font-medium">{fmt.money(invoice.priceVariance)}</span>
                </Link>
              )}
            </div>
          )}
        </CardContent>
      </Card>
      <LinesEditor lines={lines} onChange={setLines} readOnly={!editable} priceFor={(v) => v.purchasePrice} />
    </>
  );
}
