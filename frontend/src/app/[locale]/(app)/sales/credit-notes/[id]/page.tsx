'use client';

import { useQuery, useQueryClient } from '@tanstack/react-query';
import { ArrowLeft, FileText } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { use, useState } from 'react';
import { toast } from 'sonner';
import { useConfirm } from '@/components/data/confirm';
import { QueryState } from '@/components/data/query-state';
import { StatusBadge, statusTone } from '@/components/data/status-badge';
import { LinesEditor } from '@/components/documents/lines-editor';
import { PrintButton } from '@/components/documents/print-button';
import { PageHeader } from '@/components/layout/page-header';
import { PermissionGate } from '@/components/layout/permission-gate';
import type { SalesDoc } from '@/components/sales/types';
import { Button } from '@/components/ui/button';
import { Card, CardContent } from '@/components/ui/card';
import { Link } from '@/i18n/navigation';
import { api } from '@/lib/api-client';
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
  const fmt = useFormat();
  const can = useCan();
  const confirm = useConfirm();
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const [busy, setBusy] = useState(false);

  const issue = async () => {
    if (!(await confirm({ title: t('creditNotes.confirmIssue'), description: note.restock ? t('creditNotes.issueRestockHint') : t('creditNotes.issueHint') }))) return;
    setBusy(true);
    try {
      queryClient.setQueryData(['/sales/credit-notes', note.id], await api.post<SalesDoc>(`/sales/credit-notes/${note.id}/issue`));
      await queryClient.invalidateQueries({ queryKey: ['/sales/credit-notes'] });
      await queryClient.invalidateQueries({ queryKey: ['/sales/invoices'] });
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
          {note.status === 'Draft' && can('Sales.CreditNote') && <Button size="sm" disabled={busy} onClick={issue}><FileText className="size-4" />{t('creditNotes.issue')}</Button>}
        </>
      } />
      <Card className="mb-4">
        <CardContent className="grid gap-4 text-sm sm:grid-cols-2 lg:grid-cols-4">
          <Info label={t('invoice')}><Link href={`/sales/invoices/${note.sourceId}`} className="text-primary font-mono underline-offset-4 hover:underline" dir="ltr">{note.sourceNumber}</Link></Info>
          <Info label={td('date')}>{fmt.date(note.documentDate)}</Info>
          <Info label={t('creditNotes.restockLabel')}>{note.restock ? tc('yes') : tc('no')}</Info>
          {note.status !== 'Draft' && <Info label={t('creditNotes.toRefund')}><span className="tabular font-semibold">{fmt.money(note.balance)}</span></Info>}
          <div className="sm:col-span-2 lg:col-span-4"><Info label={t('creditNotes.reason')}>{note.reason}</Info></div>
        </CardContent>
      </Card>
      <LinesEditor lines={note.lines} onChange={() => undefined} readOnly priceFor={() => 0} />
    </>
  );
}

function Info({ label, children }: { label: string; children: React.ReactNode }) {
  return <div className="flex flex-col gap-1"><span className="text-muted-foreground text-xs">{label}</span><span>{children}</span></div>;
}
