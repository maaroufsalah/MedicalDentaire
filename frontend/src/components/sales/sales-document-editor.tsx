'use client';

import { useQueryClient } from '@tanstack/react-query';
import { ArrowLeft, CheckCircle2, CircleSlash, FileCheck2, FileText, Receipt, RotateCcw, Save, Send, ThumbsDown, ThumbsUp, Trash2, Truck, Wallet, XCircle } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useState } from 'react';
import { toast } from 'sonner';
import { useConfirm } from '@/components/data/confirm';
import { StatusBadge, statusTone } from '@/components/data/status-badge';
import { LinesEditor, type EditLine } from '@/components/documents/lines-editor';
import { isBefore, useDocumentCheck } from '@/components/documents/document-checks';
import { PrintButton, type PrintableType } from '@/components/documents/print-button';
import { EmailHistory } from '@/components/mail/email-history';
import { SendEmailButton } from '@/components/mail/send-email';
import { RemoteSelect } from '@/components/forms/fields';
import { PageHeader } from '@/components/layout/page-header';
import { WarehouseSelect } from '@/components/stock/selects';
import { useWarehouses } from '@/components/stock/use-warehouses';
import { Button } from '@/components/ui/button';
import { Card, CardContent } from '@/components/ui/card';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Textarea } from '@/components/ui/textarea';
import { Link, useRouter } from '@/i18n/navigation';
import { api, type Paged } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';
import { todayIso, useFormat } from '@/lib/format';
import { invalidateBalances } from '@/lib/query';
import { useCan } from '@/lib/session';
import { CreditNoteDialog } from './credit-note-dialog';
import { CustomerCreditSummary, useCreditLimitGuard } from './credit-limit';
import { ConvertQuoteDialog } from './convert-quote-dialog';
import { customerPrice, customerPriceById, type SalesDoc } from './types';

export type SalesKind = 'quote' | 'order' | 'invoice';

const ENDPOINT: Record<SalesKind, string> = { quote: '/sales/quotes', order: '/sales/orders', invoice: '/sales/invoices' };
const MANAGE: Record<SalesKind, string> = { quote: 'Sales.ManageQuotes', order: 'Sales.ManageOrders', invoice: 'Sales.Invoice' };
const PRINTABLE: Record<SalesKind, PrintableType> = { quote: 'quote', order: 'sales-order', invoice: 'invoice' };
// An expired quote stays editable so its validity date can be extended (it then counts as sent again).
const EDITABLE: Record<SalesKind, string[]> = { quote: ['Draft', 'Sent', 'Expired'], order: ['Draft'], invoice: ['Draft'] };

/**
 * Editor shared by quotes, orders and invoices: customer, dates, priced lines (customer price list)
 * and the actions of each document's life cycle. Locked documents are shown read-only.
 */
export function SalesDocumentEditor({ kind, doc }: { kind: SalesKind; doc?: SalesDoc }) {
  const t = useTranslations('sales');
  const tc = useTranslations('common');
  const td = useTranslations('documents');
  const tv = useTranslations('validation');
  const check = useDocumentCheck();
  const tp = useTranslations('pos');
  const fmt = useFormat();
  const can = useCan();
  const router = useRouter();
  const confirm = useConfirm();
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const { defaultWarehouse } = useWarehouses();
  const { guard, dialog: creditDialog } = useCreditLimitGuard();
  const endpoint = ENDPOINT[kind];
  const [customerId, setCustomerId] = useState<string | null>(doc?.customerId ?? null);
  const [customerName, setCustomerName] = useState(doc?.customerName ?? null);
  const [warehouse, setWarehouse] = useState<string | null>(doc?.warehouseId ?? null);
  const [date, setDate] = useState(doc?.documentDate ?? todayIso());
  const [second, setSecond] = useState((kind === 'quote' ? doc?.validUntil : doc?.dueDate) ?? '');
  const [notes, setNotes] = useState(doc?.notes ?? '');
  const [lines, setLines] = useState<EditLine[]>(doc?.lines ?? []);
  const [busy, setBusy] = useState(false);
  const [converting, setConverting] = useState(false);
  const [crediting, setCrediting] = useState(false);
  const status = doc?.status ?? 'Draft';
  const editable = EDITABLE[kind].includes(status) && can(MANAGE[kind]);
  const warehouseId = warehouse ?? defaultWarehouse?.id ?? null;
  const has = (...statuses: string[]) => !!doc && statuses.includes(doc.status);

  const invalidate = () => queryClient.invalidateQueries({ queryKey: [endpoint] });

  const run = async (action: () => Promise<unknown>, success?: string) => {
    setBusy(true);
    try {
      // An action may end without effect (the credit limit dialog was dismissed): no success message then.
      const result = await action();
      await invalidate();
      if (result === false) return false;
      if (success) toast.success(success);
      return true;
    } catch (e) {
      onError(e);
      return false;
    } finally {
      setBusy(false);
    }
  };

  const secondCode = kind === 'quote' ? 'validUntilBeforeDate' as const : kind === 'invoice' ? 'dueBeforeDate' as const : null;

  const save = async (): Promise<string | null> => {
    if (!customerId) {
      toast.error(t('customerRequired'));
      return null;
    }
    if (!check({ lines, date, second, secondCode: secondCode ?? undefined, secondId: 'doc-second-date' })) return null;
    const body = {
      customerId, documentDate: date, notes: notes || null, warehouseId,
      validUntil: kind === 'quote' ? second || null : undefined, dueDate: kind === 'invoice' ? second || null : undefined,
      lines: lines.map((l) => ({ id: l.id ?? null, variantId: l.variantId, quantity: l.quantity, unitPriceHt: l.unitPriceHt, discountPercent: l.discountPercent, description: l.description })),
    };
    let savedId: string | null = null;
    const ok = await run(async () => {
      const saved = doc ? await api.put<SalesDoc>(`${endpoint}/${doc.id}`, body) : await api.post<SalesDoc>(endpoint, body);
      savedId = saved.id;
      queryClient.setQueryData([endpoint, saved.id], saved);
      if (!doc) router.replace(`${endpoint}/${saved.id}`);
    }, tc('saved'));
    return ok ? savedId : null;
  };

  /** Saves pending edits first (when still editable), then runs the transition. */
  const transition = async (title: string, path: string, body: unknown, success: string, options?: { destructive?: boolean; description?: string }) => {
    if (!(await confirm({ title, destructive: options?.destructive, description: options?.description }))) return;
    const id = editable ? await save() : doc?.id;
    if (!id) return;
    // Confirming an order and issuing an invoice are checked against the customer's credit limit (override dialog).
    const checked = path === 'confirm' || path === 'issue';
    await run(async () => {
      const result = checked
        ? await guard((reason) => api.post<SalesDoc>(`${endpoint}/${id}/${path}`, reason ? { creditOverrideReason: reason } : body))
        : await api.post<SalesDoc>(`${endpoint}/${id}/${path}`, body);
      if (!result) return false;
      queryClient.setQueryData([endpoint, id], result);
      // Confirming, issuing or cancelling moves reservations, the customer's outstanding and the open invoices.
      await invalidateBalances(queryClient, '/stock');
      return true;
    }, success);
  };

  const prepareDelivery = () => run(async () => {
    const delivery = await api.post<{ id: string }>(`/sales/orders/${doc!.id}/deliveries`);
    router.push(`/sales/deliveries/${delivery.id}`);
  });

  /** Invoices every validated delivery of this order that is not invoiced yet. */
  const invoiceOrder = () => run(async () => {
    const deliveries = await api.get<Paged<{ id: string; reference: string | null }>>('/sales/deliveries', { status: 'Validated', customerId: doc!.customerId, q: doc!.number, pageSize: 100 });
    const ids = deliveries.items.filter((d) => d.reference === doc!.number).map((d) => d.id);
    const invoice = await api.post<SalesDoc>('/sales/invoices/from-deliveries', { deliveryIds: ids });
    router.push(`/sales/invoices/${invoice.id}`);
  });

  const deleteDraft = async () => {
    if (!(await confirm({ title: t('invoices.confirmDelete'), destructive: true }))) return;
    if (await run(() => api.delete(`/sales/invoices/${doc!.id}`), tc('deleted'))) router.replace('/sales/invoices');
  };

  const title = doc ? (kind === 'invoice' && doc.status === 'Draft' ? t('invoices.draftTitle') : doc.number) : t(`${kind}s.new`);
  const processedLabel = doc && status !== 'Draft' ? (kind === 'order' ? t('delivered') : kind === 'invoice' ? t('credited') : undefined) : undefined;

  return (
    <>
      <PageHeader title={title} description={doc?.customerName} actions={
        <>
          {doc && <StatusBadge tone={statusTone[doc.status]}>{td(`statuses.${doc.status}`)}</StatusBadge>}
          {doc?.channel === 'Pos' && <StatusBadge tone="info">{t('channels.Pos')}</StatusBadge>}
          <Button variant="outline" size="sm" asChild><Link href={endpoint}><ArrowLeft className="size-4 rtl:-scale-x-100" />{tc('back')}</Link></Button>
          {doc && <PrintButton type={PRINTABLE[kind]} id={doc.id} />}
          {doc && (kind === 'quote' || (kind === 'invoice' && doc.status !== 'Draft')) && <SendEmailButton type={kind} id={doc.id} />}
          {kind === 'invoice' && doc?.channel === 'Pos' && doc.status !== 'Draft' && can('Cash.Pos') && (
            <PrintButton type="pos-ticket" id={doc.id} label={tp('printTicket')} languages={['fr', 'ar']} />
          )}
          {editable && <Button variant="outline" size="sm" disabled={busy} onClick={() => void save()}><Save className="size-4" />{tc('save')}</Button>}

          {kind === 'quote' && editable && status === 'Draft' && (
            <Button variant="outline" size="sm" disabled={busy || !doc} onClick={() => transition(t('quotes.confirmSent'), 'status', { status: 'Sent' }, td('statuses.Sent'))}><Send className="size-4 rtl:-scale-x-100" />{t('quotes.markSent')}</Button>
          )}
          {kind === 'quote' && editable && doc && status !== 'Expired' && (
            <>
              <Button variant="outline" size="sm" disabled={busy} onClick={() => transition(t('quotes.confirmAccepted'), 'status', { status: 'Accepted' }, td('statuses.Accepted'))}><ThumbsUp className="size-4" />{t('quotes.accept')}</Button>
              <Button variant="outline" size="sm" className="text-destructive" disabled={busy} onClick={() => transition(t('quotes.confirmRejected'), 'status', { status: 'Rejected' }, td('statuses.Rejected'), { destructive: true })}><ThumbsDown className="size-4" />{t('quotes.reject')}</Button>
            </>
          )}
          {kind === 'quote' && has('Draft', 'Sent', 'Accepted') && can('Sales.ManageOrders') && (
            <Button size="sm" disabled={busy} onClick={async () => { if (!editable || (await save())) setConverting(true); }}><FileCheck2 className="size-4" />{t('quotes.convert')}</Button>
          )}

          {kind === 'order' && editable && (
            <Button size="sm" disabled={busy || lines.length === 0 || !customerId} onClick={() => transition(t('orders.confirmConfirm'), 'confirm', undefined, td('statuses.Confirmed'), { description: t('orders.confirmHint') })}><CheckCircle2 className="size-4" />{t('orders.confirm')}</Button>
          )}
          {kind === 'order' && has('Confirmed', 'PartiallyDelivered') && can('Sales.Deliver') && (
            <Button size="sm" disabled={busy} onClick={prepareDelivery}><Truck className="size-4 rtl:-scale-x-100" />{t('orders.deliver')}</Button>
          )}
          {kind === 'order' && has('PartiallyDelivered', 'Delivered') && can('Sales.Invoice') && (
            <Button variant="outline" size="sm" disabled={busy} onClick={invoiceOrder}><Receipt className="size-4" />{t('orders.invoice')}</Button>
          )}
          {kind === 'order' && has('PartiallyDelivered') && can('Sales.ManageOrders') && (
            <Button variant="outline" size="sm" className="text-destructive" disabled={busy} onClick={() => transition(t('orders.confirmClose'), 'close', undefined, td('statuses.Closed'), { destructive: true, description: t('orders.closeHint') })}><CircleSlash className="size-4" />{t('orders.close')}</Button>
          )}
          {kind === 'order' && has('Draft', 'Confirmed') && can('Sales.ManageOrders') && (
            <Button variant="outline" size="sm" className="text-destructive" disabled={busy} onClick={() => transition(t('orders.confirmCancel'), 'cancel', undefined, td('statuses.Cancelled'), { destructive: true, description: t('orders.cancelHint') })}><XCircle className="size-4" />{t('orders.cancel')}</Button>
          )}

          {kind === 'invoice' && editable && (
            <Button size="sm" disabled={busy || lines.length === 0 || !customerId} onClick={() => transition(t('invoices.confirmIssue'), 'issue', undefined, td('statuses.Issued'), { description: t('invoices.issueHint') })}><FileText className="size-4" />{t('invoices.issue')}</Button>
          )}
          {kind === 'invoice' && editable && doc && (
            <Button variant="outline" size="sm" className="text-destructive" disabled={busy} onClick={deleteDraft}><Trash2 className="size-4" />{tc('delete')}</Button>
          )}
          {kind === 'invoice' && has('Issued', 'PartiallyPaid') && can('Payments.Collect') && (
            <Button size="sm" asChild><Link href={`/cash/payments?new=in&customerId=${doc!.customerId}&invoiceId=${doc!.id}`}><Wallet className="size-4" />{t('invoices.collect')}</Link></Button>
          )}
          {kind === 'invoice' && has('Issued', 'PartiallyPaid', 'Paid') && can('Sales.CreditNote') && (
            <Button variant="outline" size="sm" onClick={() => setCrediting(true)}><RotateCcw className="size-4" />{t('invoices.creditNote')}</Button>
          )}
        </>
      } />

      <Card className="mb-4">
        <CardContent className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
          <div className="flex flex-col gap-2">
            <Label>{t('customer')}</Label>
            <RemoteSelect endpoint="/partners/customers" value={customerId} initialLabel={customerName} disabled={!editable}
              onChange={(id, row) => { setCustomerId(id); setCustomerName(row ? String(row.name) : null); }} toLabel={(r) => `${r.name} · ${r.code}`} />
          </div>
          {kind === 'order' && (
            <div className="flex flex-col gap-2"><Label>{t('warehouse')}</Label><WarehouseSelect value={warehouseId} onChange={setWarehouse} className="w-full" disabled={!editable} /></div>
          )}
          <div className="flex flex-col gap-2"><Label>{td('date')}</Label><Input type="date" value={date} onChange={(e) => setDate(e.target.value)} disabled={!editable} /></div>
          {kind !== 'order' && (
            <div className="flex flex-col gap-2">
              <Label>{kind === 'quote' ? t('quotes.validUntil') : td('dueDate')}</Label>
              <Input id="doc-second-date" type="date" value={second} min={date} aria-invalid={isBefore(second, date)} onChange={(e) => setSecond(e.target.value)} disabled={!editable} />
              {secondCode && isBefore(second, date) && <p className="text-destructive text-sm">{tv(secondCode)}</p>}
            </div>
          )}
          {doc?.sourceNumber && (
            <div className="flex flex-col gap-2">
              <Label>{kind === 'order' ? t('fromQuote') : t('fromOrder')}</Label>
              <Link href={`${kind === 'order' ? '/sales/quotes' : '/sales/orders'}/${doc.sourceId}`} className="text-primary h-9 font-mono text-sm leading-9 underline-offset-4 hover:underline" dir="ltr">{doc.sourceNumber}</Link>
            </div>
          )}
          {kind !== 'quote' && customerId && doc?.channel !== 'Pos' && (
            <CustomerCreditSummary customerId={customerId} className="sm:col-span-2 lg:col-span-4" />
          )}
          {doc?.creditOverrideReason && (
            <p className="text-warning text-sm sm:col-span-2 lg:col-span-4">{t('creditOverridden', { reason: doc.creditOverrideReason })}</p>
          )}
          <div className="flex flex-col gap-2 sm:col-span-2 lg:col-span-4"><Label>{tc('notes')}</Label><Textarea rows={2} value={notes} onChange={(e) => setNotes(e.target.value)} disabled={!editable} /></div>
          {kind === 'invoice' && doc && doc.status !== 'Draft' && (
            <div className="flex flex-wrap gap-x-6 gap-y-1 text-sm sm:col-span-2 lg:col-span-4">
              <span>{td('paid')}: <span className="tabular font-medium">{fmt.money(doc.paidAmount)}</span></span>
              <span>{t('credited')}: <span className="tabular font-medium">{fmt.money(doc.creditedAmount)}</span></span>
              <span>{td('balance')}: <span className={doc.balance > 0 ? 'tabular text-warning font-semibold' : 'tabular font-semibold'}>{fmt.money(doc.balance)}</span></span>
            </div>
          )}
        </CardContent>
      </Card>

      {kind === 'quote' && status === 'Expired' && <p className="text-warning mb-2 text-sm" role="status">{t('quotes.expiredHint')}</p>}
      {editable && !customerId && <p className="text-muted-foreground mb-2 text-sm">{t('pickCustomerFirst')}</p>}
      {/* Read-only lines come from the server copy: the local draft is seeded once at mount, so a cached document shown
          before a delivery or a credit note would otherwise keep its old delivered / credited quantities after the refetch. */}
      <LinesEditor lines={editable ? lines : (doc?.lines ?? lines)} onChange={setLines} readOnly={!editable} priceFor={(v, qty) => customerPrice(customerId, v, qty)} repriceFor={(variantId, qty) => customerPriceById(customerId, variantId, qty)} processedLabel={processedLabel} />

      {doc && (kind === 'quote' || kind === 'invoice') && <EmailHistory type={kind} id={doc.id} />}
      {doc && converting && <ConvertQuoteDialog quoteId={doc.id} onClose={() => setConverting(false)} />}
      {doc && crediting && <CreditNoteDialog invoice={doc} onClose={() => setCrediting(false)} />}
      {creditDialog}
    </>
  );
}
