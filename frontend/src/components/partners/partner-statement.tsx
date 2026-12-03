'use client';

import { useQuery } from '@tanstack/react-query';
import { ArrowLeft, Download } from 'lucide-react';
import { useLocale, useTranslations } from 'next-intl';
import { useState } from 'react';
import { StateMessage } from '@/components/data/query-state';
import { PrintButton } from '@/components/documents/print-button';
import { PageHeader } from '@/components/layout/page-header';
import { EmailHistory } from '@/components/mail/email-history';
import { SendEmailButton } from '@/components/mail/send-email';
import { PermissionGate } from '@/components/layout/permission-gate';
import { Button } from '@/components/ui/button';
import { Card, CardContent } from '@/components/ui/card';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Skeleton } from '@/components/ui/skeleton';
import { Table, TableBody, TableCell, TableFooter, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import { Link } from '@/i18n/navigation';
import { api } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';
import { todayIso, useFormat } from '@/lib/format';
import { cn } from '@/lib/utils';

type EntryKind = 'Invoice' | 'CreditNote' | 'Payment' | 'PaymentCancellation' | 'SupplierInvoice' | 'SupplierCreditNote' | 'Refund' | 'RefundCancellation';

type Entry = {
  date: string; kind: EntryKind; documentId: string; number: string; reference: string | null; method: string | null;
  debit: number; credit: number; balance: number;
};

type Statement = {
  partnerCode: string; partnerName: string; from: string; to: string; openingBalance: number; entries: Entry[];
  totalDebit: number; totalCredit: number; closingBalance: number;
};

/** Where each movement opens; payments have no detail page, the list is filtered by number. */
function hrefOf(e: Entry): string {
  switch (e.kind) {
    case 'Invoice': return `/sales/invoices/${e.documentId}`;
    case 'CreditNote': return `/sales/credit-notes/${e.documentId}`;
    case 'SupplierInvoice': return `/purchasing/invoices/${e.documentId}`;
    case 'SupplierCreditNote': return `/purchasing/credit-notes/${e.documentId}`;
    default: return `/cash/payments?q=${encodeURIComponent(e.number)}`;
  }
}

/** Account statement ("Relevé de compte"): opening balance, movements with running balance, totals, Excel and PDF. */
export function PartnerStatement({ kind, id }: { kind: 'customers' | 'suppliers'; id: string }) {
  const t = useTranslations('partners.statement');
  const tp = useTranslations('payments');
  const tc = useTranslations('common');
  const fmt = useFormat();
  const locale = useLocale();
  const onError = useApiErrorHandler();
  const today = todayIso();
  const [from, setFrom] = useState(`${today.slice(0, 4)}-01-01`);
  const [to, setTo] = useState(today);
  const valid = Boolean(from && to && from <= to);
  const endpoint = `/partners/${kind}/${id}`;

  const { data, isLoading, isError } = useQuery({
    queryKey: [endpoint, 'statement', from, to],
    queryFn: () => api.get<Statement>(`${endpoint}/statement`, { from, to }),
    enabled: valid,
  });

  async function exportExcel() {
    try {
      const lang = locale === 'ar' ? 'ar' : 'fr';
      await api.download(`${endpoint}/statement/xlsx?from=${from}&to=${to}&lang=${lang}`, `releve-${data?.partnerCode ?? id}-${from}-${to}.xlsx`);
    } catch (e) {
      onError(e);
    }
  }

  const money = (v: number) => (v === 0 ? '' : fmt.amount(v));

  return (
    <PermissionGate permission="Payments.View">
      <PageHeader
        title={t('title')}
        description={data ? `${data.partnerCode} · ${data.partnerName}` : undefined}
        actions={
          <>
            <Button variant="outline" size="sm" asChild><Link href={endpoint}><ArrowLeft className="size-4 rtl:-scale-x-100" />{tc('back')}</Link></Button>
            <Button variant="outline" size="sm" disabled={!valid} onClick={() => void exportExcel()}><Download className="size-4" />{t('exportExcel')}</Button>
            {valid && <PrintButton type={kind === 'customers' ? 'customer-statement' : 'supplier-statement'} id={id} params={{ from, to }} />}
            {valid && kind === 'customers' && <SendEmailButton type="customer-statement" id={id} period={{ from, to }} />}
          </>
        }
      />
      <Card className="mb-4">
        <CardContent className="flex flex-wrap items-end gap-3 pt-6">
          <div className="flex flex-col gap-2">
            <Label htmlFor="statement-from">{t('from')}</Label>
            <Input id="statement-from" type="date" className="h-9 w-40" value={from} max={to} onChange={(e) => setFrom(e.target.value)} />
          </div>
          <div className="flex flex-col gap-2">
            <Label htmlFor="statement-to">{t('to')}</Label>
            <Input id="statement-to" type="date" className="h-9 w-40" value={to} min={from} onChange={(e) => setTo(e.target.value)} />
          </div>
          {!valid && <p className="text-destructive text-sm">{t('invalidPeriod')}</p>}
          <p className="text-muted-foreground ms-auto max-w-md text-xs">{kind === 'customers' ? t('hintCustomer') : t('hintSupplier')}</p>
        </CardContent>
      </Card>

      {isError ? (
        <StateMessage title={tc('error')} />
      ) : isLoading || !data ? (
        <Skeleton className="h-64 w-full" />
      ) : (
        <Card>
          <CardContent className="p-0">
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead>{t('date')}</TableHead>
                  <TableHead>{t('movement')}</TableHead>
                  <TableHead>{t('number')}</TableHead>
                  <TableHead>{t('reference')}</TableHead>
                  <TableHead className="text-end">{t('debit')}</TableHead>
                  <TableHead className="text-end">{t('credit')}</TableHead>
                  <TableHead className="text-end">{t('balance')}</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                <TableRow className="bg-muted/50 font-medium">
                  <TableCell colSpan={6}>{t('opening', { date: fmt.date(data.from) })}</TableCell>
                  <TableCell className="text-end tabular-nums" dir="ltr">{fmt.amount(data.openingBalance)}</TableCell>
                </TableRow>
                {data.entries.length === 0 && (
                  <TableRow><TableCell colSpan={7} className="text-muted-foreground py-6 text-center">{t('empty')}</TableCell></TableRow>
                )}
                {data.entries.map((e) => (
                  <TableRow key={`${e.kind}-${e.documentId}`} className={cn((e.kind === 'PaymentCancellation' || e.kind === 'RefundCancellation') && 'text-muted-foreground')}>
                    <TableCell className="whitespace-nowrap">{fmt.date(e.date)}</TableCell>
                    <TableCell>{t(`kinds.${e.kind}`)}</TableCell>
                    <TableCell><Link href={hrefOf(e)} className="font-mono text-xs underline-offset-4 hover:underline" dir="ltr">{e.number}</Link></TableCell>
                    <TableCell className="text-muted-foreground text-xs">
                      {[e.method ? tp(`methods.${e.method}`) : null, e.reference].filter(Boolean).join(' · ')}
                    </TableCell>
                    <TableCell className="text-end tabular-nums" dir="ltr">{money(e.debit)}</TableCell>
                    <TableCell className="text-end tabular-nums" dir="ltr">{money(e.credit)}</TableCell>
                    <TableCell className={cn('text-end font-medium tabular-nums', e.balance < 0 && 'text-success')} dir="ltr">{fmt.amount(e.balance)}</TableCell>
                  </TableRow>
                ))}
              </TableBody>
              <TableFooter>
                <TableRow>
                  <TableCell colSpan={4}>{t('totals')}</TableCell>
                  <TableCell className="text-end tabular-nums" dir="ltr">{fmt.amount(data.totalDebit)}</TableCell>
                  <TableCell className="text-end tabular-nums" dir="ltr">{fmt.amount(data.totalCredit)}</TableCell>
                  <TableCell />
                </TableRow>
                <TableRow>
                  <TableCell colSpan={6} className="font-semibold">{t('closing', { date: fmt.date(data.to) })}</TableCell>
                  <TableCell className="text-end text-base font-semibold tabular-nums" dir="ltr">{fmt.money(data.closingBalance)}</TableCell>
                </TableRow>
              </TableFooter>
            </Table>
          </CardContent>
        </Card>
      )}
      {kind === 'customers' && <EmailHistory type="customer-statement" id={id} />}
    </PermissionGate>
  );
}
