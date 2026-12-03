'use client';

import { useQuery, useQueryClient } from '@tanstack/react-query';
import { Ban, Download, ShieldCheck } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useState } from 'react';
import { toast } from 'sonner';
import { useConfirm } from '@/components/data/confirm';
import { StatusBadge } from '@/components/data/status-badge';
import { PageHeader } from '@/components/layout/page-header';
import { ScanInput } from '@/components/scan/scan-input';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import { Link } from '@/i18n/navigation';
import { api } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';
import { useFormat } from '@/lib/format';

type Result = {
  lotId: string; lotNumber: string; expiryDate: string | null; status: 'Active' | 'Blocked'; sku: string; product: string; manufacturer: string | null;
  receipts: { at: string; documentNumber: string | null; supplier: string | null; quantity: number }[];
  remaining: { warehouse: string; location: string; onHand: number }[];
  deliveries: { at: string; type: string; documentNumber: string | null; customerId: string | null; customer: string | null; quantity: number; serial: string | null }[];
};

/** Lot / serial recall: supplier and receipts, stock still on hand, every customer delivered — exportable. */
export default function RecallPage() {
  const t = useTranslations('stock');
  const fmt = useFormat();
  const confirm = useConfirm();
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const [code, setCode] = useState('');
  const { data = [], isFetched } = useQuery({ queryKey: ['/stock/recall', code], queryFn: () => api.get<Result[]>('/stock/recall', { code }), enabled: code.length > 0 });

  const exportCsv = (r: Result) => {
    // UTF-8 BOM + semicolons: opens cleanly in a French-locale Excel.
    const rows = [
      (['lot', 'product', 'sku', 'expiry', 'type', 'date', 'document', 'partner', 'quantity', 'serial'] as const).map((k) => t(`recallCsv.${k}`)),
      ...r.receipts.map((x) => [r.lotNumber, r.product, r.sku, r.expiryDate ?? '', t('recallCsv.receipt'), x.at.slice(0, 10), x.documentNumber ?? '', x.supplier ?? '', String(x.quantity), '']),
      ...r.deliveries.map((x) => [r.lotNumber, r.product, r.sku, r.expiryDate ?? '', t.has(`movementTypes.${x.type}`) ? t(`movementTypes.${x.type}`) : x.type, x.at.slice(0, 10), x.documentNumber ?? '', x.customer ?? '', String(x.quantity), x.serial ?? '']),
      ...r.remaining.map((x) => [r.lotNumber, r.product, r.sku, r.expiryDate ?? '', t('recallCsv.stock'), '', '', `${x.warehouse} ${x.location}`, String(x.onHand), '']),
    ];
    const csv = '﻿' + rows.map((row) => row.map((c) => `"${c.replaceAll('"', '""')}"`).join(';')).join('\r\n');
    const url = URL.createObjectURL(new Blob([csv], { type: 'text/csv;charset=utf-8' }));
    const a = document.createElement('a');
    a.href = url;
    a.download = `${t('recallCsv.fileName')}-${r.lotNumber}.csv`;
    a.click();
    URL.revokeObjectURL(url);
  };

  const toggleBlock = async (r: Result) => {
    const block = r.status === 'Active';
    if (block && !(await confirm({ title: t('confirmBlock', { lot: r.lotNumber }), description: t('blockHint'), destructive: true }))) return;
    try {
      await api.put(`/stock/lots/${r.lotId}/status`, { status: block ? 'Blocked' : 'Active' });
      await queryClient.invalidateQueries({ queryKey: ['/stock/recall', code] });
      toast.success(block ? t('lotBlocked') : t('lotUnblocked'));
    } catch (e) {
      onError(e);
    }
  };

  return (
    <>
      <PageHeader title={t('recallTitle')} description={t('recallHint')} />
      <ScanInput className="mb-4" placeholder={t('recallPlaceholder')} onScan={({ gs1, raw }) => { setCode((gs1?.lot ?? gs1?.serial ?? raw).trim()); return true; }} />
      {isFetched && data.length === 0 && <p className="text-muted-foreground py-8 text-center">{t('recallNone', { code })}</p>}
      {data.map((r) => (
        <Card key={r.lotId} className="mb-4">
          <CardHeader className="flex flex-row flex-wrap items-start justify-between gap-2">
            <div>
              <CardTitle className="text-base">{r.product}</CardTitle>
              <p className="text-muted-foreground mt-1 font-mono text-xs" dir="ltr">{r.sku} · {t('lot')} {r.lotNumber}{r.expiryDate && ` · ${t('expiry')} ${r.expiryDate}`}</p>
              {r.manufacturer && <p className="text-muted-foreground text-xs">{r.manufacturer}</p>}
            </div>
            <div className="flex items-center gap-2">
              <StatusBadge tone={r.status === 'Blocked' ? 'danger' : 'success'}>{t(`lotStatuses.${r.status}`)}</StatusBadge>
              <Button variant="outline" size="sm" onClick={() => toggleBlock(r)}>{r.status === 'Active' ? <><Ban className="size-4" />{t('block')}</> : <><ShieldCheck className="size-4" />{t('unblock')}</>}</Button>
              <Button variant="outline" size="sm" onClick={() => exportCsv(r)}><Download className="size-4" />{t('exportCsv')}</Button>
            </div>
          </CardHeader>
          <CardContent className="grid gap-4 lg:grid-cols-3">
            <Section title={t('recallReceipts')} empty={t('nothing')} rows={r.receipts.map((x) => [fmt.date(x.at), x.documentNumber ?? '—', x.supplier ?? '—', fmt.qty(x.quantity)])} />
            <Section title={t('recallRemaining')} empty={t('nothing')} rows={r.remaining.map((x) => [x.warehouse, x.location, '', fmt.qty(x.onHand)])} />
            <div>
              <div className="mb-2 text-sm font-semibold">{t('recallCustomers')}</div>
              <Table>
                <TableBody>
                  {r.deliveries.map((x, i) => (
                    <TableRow key={i}>
                      <TableCell className="text-xs">{fmt.date(x.at)}</TableCell>
                      <TableCell className="text-sm">{x.customerId ? <Link className="hover:text-primary" href={`/partners/customers/${x.customerId}`}>{x.customer}</Link> : x.customer ?? '—'}</TableCell>
                      <TableCell className="font-mono text-xs" dir="ltr">{x.documentNumber}{x.serial && ` · ${x.serial}`}</TableCell>
                      <TableCell className="tabular text-end">{fmt.qty(x.quantity)}</TableCell>
                    </TableRow>
                  ))}
                  {r.deliveries.length === 0 && <TableRow><TableCell className="text-muted-foreground">{t('nothing')}</TableCell></TableRow>}
                </TableBody>
              </Table>
            </div>
          </CardContent>
        </Card>
      ))}
    </>
  );
}

function Section({ title, rows, empty }: { title: string; rows: string[][]; empty: string }) {
  return (
    <div>
      <div className="mb-2 text-sm font-semibold">{title}</div>
      <Table>
        <TableHeader className="sr-only"><TableRow><TableHead /></TableRow></TableHeader>
        <TableBody>
          {rows.map((row, i) => (
            <TableRow key={i}>{row.map((c, j) => <TableCell key={j} className={j === row.length - 1 ? 'tabular text-end' : 'text-sm'}>{c}</TableCell>)}</TableRow>
          ))}
          {rows.length === 0 && <TableRow><TableCell className="text-muted-foreground">{empty}</TableCell></TableRow>}
        </TableBody>
      </Table>
    </div>
  );
}
