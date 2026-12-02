'use client';

import { useQuery } from '@tanstack/react-query';
import { AlertTriangle, CalendarClock, PackageX } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { StatusBadge } from '@/components/data/status-badge';
import { PageHeader } from '@/components/layout/page-header';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import { api } from '@/lib/api-client';
import { useFormat } from '@/lib/format';

type StockRow = { variantId: string; sku: string; name: string; available: number; minStock: number };
type Expiry = { lotId: string; sku: string; name: string; lotNumber: string; expiryDate: string; daysLeft: number; onHand: number };
export type Alerts = { outOfStock: StockRow[]; lowStock: StockRow[]; expiring: Expiry[] };

/** Expiry buckets J-90 / J-30 / J-0 as required by the medical traceability rules. */
export const expiryTone = (days: number) => (days < 0 ? 'danger' : days <= 30 ? 'warning' : 'info') as 'danger' | 'warning' | 'info';

export default function AlertsPage() {
  const t = useTranslations('stock');
  const fmt = useFormat();
  const { data } = useQuery({ queryKey: ['/stock/alerts'], queryFn: () => api.get<Alerts>('/stock/alerts', { days: 90 }) });

  const stockTable = (rows: StockRow[]) => (
    <Table>
      <TableHeader><TableRow><TableHead>{t('product')}</TableHead><TableHead className="text-end">{t('available')}</TableHead><TableHead className="text-end">{t('min')}</TableHead></TableRow></TableHeader>
      <TableBody>
        {rows.map((r) => (
          <TableRow key={r.variantId}>
            <TableCell><div>{r.name}</div><div className="text-muted-foreground font-mono text-xs" dir="ltr">{r.sku}</div></TableCell>
            <TableCell className="tabular text-end font-medium">{fmt.qty(r.available)}</TableCell>
            <TableCell className="tabular text-end">{fmt.qty(r.minStock)}</TableCell>
          </TableRow>
        ))}
        {rows.length === 0 && <TableRow><TableCell colSpan={3} className="text-muted-foreground text-center">{t('nothing')}</TableCell></TableRow>}
      </TableBody>
    </Table>
  );

  return (
    <>
      <PageHeader title={t('alertsTitle')} description={t('alertsHint')} />
      <div className="grid gap-4 xl:grid-cols-2">
        <Card className="xl:col-span-2">
          <CardHeader><CardTitle className="flex items-center gap-2 text-base"><CalendarClock className="text-warning size-4" />{t('expiringTitle')}</CardTitle></CardHeader>
          <CardContent>
            <Table>
              <TableHeader><TableRow>
                <TableHead>{t('product')}</TableHead><TableHead>{t('lot')}</TableHead><TableHead>{t('expiry')}</TableHead><TableHead>{t('deadline')}</TableHead><TableHead className="text-end">{t('onHand')}</TableHead>
              </TableRow></TableHeader>
              <TableBody>
                {(data?.expiring ?? []).map((e) => (
                  <TableRow key={e.lotId}>
                    <TableCell><div>{e.name}</div><div className="text-muted-foreground font-mono text-xs" dir="ltr">{e.sku}</div></TableCell>
                    <TableCell className="font-mono text-xs" dir="ltr">{e.lotNumber}</TableCell>
                    <TableCell>{fmt.date(e.expiryDate)}</TableCell>
                    <TableCell><StatusBadge tone={expiryTone(e.daysLeft)}>{e.daysLeft < 0 ? t('expired') : t('daysLeft', { count: e.daysLeft })}</StatusBadge></TableCell>
                    <TableCell className="tabular text-end">{fmt.qty(e.onHand)}</TableCell>
                  </TableRow>
                ))}
                {data?.expiring.length === 0 && <TableRow><TableCell colSpan={5} className="text-muted-foreground text-center">{t('nothing')}</TableCell></TableRow>}
              </TableBody>
            </Table>
          </CardContent>
        </Card>
        <Card>
          <CardHeader><CardTitle className="flex items-center gap-2 text-base"><PackageX className="text-destructive size-4" />{t('outOfStock')}</CardTitle></CardHeader>
          <CardContent>{stockTable(data?.outOfStock ?? [])}</CardContent>
        </Card>
        <Card>
          <CardHeader><CardTitle className="flex items-center gap-2 text-base"><AlertTriangle className="text-warning size-4" />{t('lowStock')}</CardTitle></CardHeader>
          <CardContent>{stockTable(data?.lowStock ?? [])}</CardContent>
        </Card>
      </div>
    </>
  );
}
