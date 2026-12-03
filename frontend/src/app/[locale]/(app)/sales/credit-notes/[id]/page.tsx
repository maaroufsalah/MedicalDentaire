'use client';

import { useQuery, useQueryClient } from '@tanstack/react-query';
import { ArrowLeft, Banknote, FileText, Link2 } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { use, useState } from 'react';
import { toast } from 'sonner';
import { useConfirm } from '@/components/data/confirm';
import { QueryState } from '@/components/data/query-state';
import { StatusBadge, statusTone } from '@/components/data/status-badge';
import { LinesEditor } from '@/components/documents/lines-editor';
import { PrintButton } from '@/components/documents/print-button';
import { PageHeader } from '@/components/layout/page-header';
import { EmailHistory } from '@/components/mail/email-history';
import { SendEmailButton } from '@/components/mail/send-email';
import { PermissionGate } from '@/components/layout/permission-gate';
import { AllocateDialog } from '@/components/payments/allocation';
import { RefundDialog } from '@/components/payments/refund-dialog';
import type { SalesDoc } from '@/components/sales/types';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import { Link } from '@/i18n/navigation';
import { api } from '@/lib/api-client';
import { invalidateAreas } from '@/lib/query';
import { useApiErrorHandler } from '@/lib/errors';
import { useFormat } from '@/lib/format';
import { useCan } from '@/lib/session';

export default function CreditNotePage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  const query = useQuery({ queryKey: ['/sales/credit-notes', id], queryFn: () => api.get<SalesDoc>(`/sales/credit-notes/${id}`) });
  return (
    <PermissionGate permission="Sales.View">
      <QueryState query={query}>{(note) => <CreditNoteView note={note} />}</QueryState>
    </PermissionGate>
  );
}

/** A credit note is created from an invoice (lines fixed there); here it is reviewed and issued. */
function CreditNoteView({ note }: { note: SalesDoc }) {
  const t = useTranslations('sales');
  const tc = useTranslations('common');
  const td = useTranslations('documents');
  const tp = useTranslations('payments');
  const fmt = useFormat();
  const can = useCan();
  const confirm = useConfirm();
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const [busy, setBusy] = useState(false);
  const [allocating, setAllocating] = useState(false);
  const [refunding, setRefunding] = useState(false);
  const available = note.status === 'Issued' ? note.balance : 0;

  const refresh = async () => {
    queryClient.setQueryData(['/sales/credit-notes', note.id], await api.get<SalesDoc>(`/sales/credit-notes/${note.id}`));
    await Promise.all(['/sales/credit-notes', '/sales/invoices', '/payments/open-documents'].map((k) => queryClient.invalidateQueries({ queryKey: [k] })));
  };

  const allocate = async (allocations: { documentId: string; amount: number }[]) => {
    await api.post(`/sales/credit-notes/${note.id}/allocate`, { allocations });
    await refresh();
    toast.success(t('creditNotes.allocated'));
  };

  const issue = async () => {
    if (!(await confirm({ title: t('creditNotes.confirmIssue'), description: note.restock ? t('creditNotes.issueRestockHint') : t('creditNotes.issueHint') }))) return;
    setBusy(true);
    try {
      queryClient.setQueryData(['/sales/credit-notes', note.id], await api.post<SalesDoc>(`/sales/credit-notes/${note.id}/issue`));
      // A credit note with restocking puts the goods back on hand.
      await invalidateAreas(queryClient, '/sales/credit-notes', '/sales/invoices', '/stock');
      toast.success(td('statuses.Issued'));
    } catch (e) {
      onError(e);
    } finally {
      setBusy(false);
    }
  };

  return (
    <>
      <PageHeader title={note.number} description={note.customerName} actions={
        <>
          <StatusBadge tone={statusTone[note.status]}>{td(`statuses.${note.status}`)}</StatusBadge>
          <Button variant="outline" size="sm" asChild><Link href="/sales/credit-notes"><ArrowLeft className="size-4 rtl:-scale-x-100" />{tc('back')}</Link></Button>
          <PrintButton type="credit-note" id={note.id} />
          {note.status !== 'Draft' && <SendEmailButton type="credit-note" id={note.id} />}
          {available > 0 && can('Sales.ValidateCreditNote') && <Button variant="outline" size="sm" onClick={() => setAllocating(true)}><Link2 className="size-4" />{t('creditNotes.allocate')}</Button>}
          {available > 0 && can('Payments.Disburse') && <Button variant="outline" size="sm" onClick={() => setRefunding(true)}><Banknote className="size-4" />{t('creditNotes.refund')}</Button>}
          {note.status === 'Draft' && can('Sales.ValidateCreditNote') && <Button size="sm" disabled={busy} onClick={issue}><FileText className="size-4" />{t('creditNotes.issue')}</Button>}
        </>
      } />
      <Card className="mb-4">
        <CardContent className="grid gap-4 text-sm sm:grid-cols-2 lg:grid-cols-4">
          <Info label={t('invoice')}><Link href={`/sales/invoices/${note.sourceId}`} className="text-primary font-mono underline-offset-4 hover:underline" dir="ltr">{note.sourceNumber}</Link></Info>
          <Info label={td('date')}>{fmt.date(note.documentDate)}</Info>
          <Info label={t('creditNotes.restockLabel')}>{note.restock ? tc('yes') : tc('no')}</Info>
          {note.status !== 'Draft' && (
            <>
              <Info label={t('creditNotes.allocatedAmount')}><span className="tabular">{fmt.money(note.creditedAmount)}</span></Info>
              <Info label={t('creditNotes.refundedAmount')}><span className="tabular">{fmt.money(note.paidAmount)}</span></Info>
              <Info label={t('creditNotes.available')}><span className="tabular font-semibold">{fmt.money(note.balance)}</span></Info>
            </>
          )}
          <div className="sm:col-span-2 lg:col-span-4"><Info label={t('creditNotes.reason')}>{note.reason}</Info></div>
        </CardContent>
      </Card>
      {note.status === 'Draft' && !can('Sales.ValidateCreditNote') && <p className="text-muted-foreground mb-4 text-sm">{t('creditNotes.awaitingValidation')}</p>}
      <LinesEditor lines={note.lines} onChange={() => undefined} readOnly priceFor={() => 0} />
      {!!note.allocations?.length && (
        <Card className="mt-4">
          <CardHeader><CardTitle className="text-base">{t('creditNotes.allocations')}</CardTitle></CardHeader>
          <CardContent>
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead>{td('date')}</TableHead>
                  <TableHead>{td('number')}</TableHead>
                  <TableHead>{t('creditNotes.usage')}</TableHead>
                  <TableHead className="text-end">{tp('amount')}</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {note.allocations.map((a) => (
                  <TableRow key={a.id}>
                    <TableCell>{fmt.date(a.date)}</TableCell>
                    <TableCell>
                      {a.kind === 'Invoice'
                        ? <Link href={`/sales/invoices/${a.documentId}`} className="text-primary font-mono underline-offset-4 hover:underline" dir="ltr">{a.number}</Link>
                        : <span className="font-mono" dir="ltr">{a.number}</span>}
                    </TableCell>
                    <TableCell>{t(`creditNotes.usages.${a.kind}`)}</TableCell>
                    <TableCell className="tabular text-end">{fmt.money(a.amount)}</TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </CardContent>
        </Card>
      )}
      <EmailHistory type="credit-note" id={note.id} />
      {allocating && (
        <AllocateDialog title={t('creditNotes.allocateTitle', { number: note.number })} hint={t('creditNotes.allocateHint')} available={available}
          partner={{ customerId: note.customerId }} onSubmit={allocate} onClose={() => setAllocating(false)} />
      )}
      {refunding && <RefundDialog customerId={note.customerId} creditNoteId={note.id} available={available} onClose={() => { setRefunding(false); void refresh(); }} />}
    </>
  );
}

function Info({ label, children }: { label: string; children: React.ReactNode }) {
  return <div className="flex flex-col gap-1"><span className="text-muted-foreground text-xs">{label}</span><span>{children}</span></div>;
}
