'use client';

import { useQuery, useQueryClient } from '@tanstack/react-query';
import { ArrowLeft, CheckCircle2 } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { use } from 'react';
import { toast } from 'sonner';
import { useConfirm } from '@/components/data/confirm';
import { StatusBadge, statusTone } from '@/components/data/status-badge';
import { PageHeader } from '@/components/layout/page-header';
import { Button } from '@/components/ui/button';
import { Card, CardContent } from '@/components/ui/card';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import { Link } from '@/i18n/navigation';
import { api } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';
import { useFormat } from '@/lib/format';

type Return = { id: string; number: string; goodsReceiptId: string; receiptNumber: string; supplierName: string; returnDate: string; reason: string; status: string;
  lines: { id: string; sku: string; name: string; lotNumber: string | null; quantity: number; serials: string[] }[] };

export default function SupplierReturnPage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  const t = useTranslations('purchasing');
  const tc = useTranslations('common');
  const td = useTranslations('documents');
  const fmt = useFormat();
  const confirm = useConfirm();
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const { data: ret } = useQuery({ queryKey: ['/purchasing/returns', id], queryFn: () => api.get<Return>(`/purchasing/returns/${id}`) });
  if (!ret) return null;

  const validate = async () => {
    if (!(await confirm({ title: t('returns.confirmValidate') }))) return;
    try {
      await api.post(`/purchasing/returns/${id}/validate`);
      await queryClient.invalidateQueries({ queryKey: ['/purchasing/returns'] });
      await queryClient.invalidateQueries({ queryKey: ['/stock'] });
      toast.success(td('statuses.Validated'));
    } catch (e) {
      onError(e);
    }
  };

  return (
    <>
      <PageHeader title={ret.number} description={`${ret.supplierName} · ${ret.receiptNumber}`} actions={
        <>
          <StatusBadge tone={statusTone[ret.status]}>{td(`statuses.${ret.status}`)}</StatusBadge>
          <Button variant="outline" size="sm" asChild><Link href="/purchasing/returns"><ArrowLeft className="size-4 rtl:-scale-x-100" />{tc('back')}</Link></Button>
          <Button variant="outline" size="sm" asChild><Link href={`/purchasing/receipts/${ret.goodsReceiptId}`}>{ret.receiptNumber}</Link></Button>
          {ret.status === 'Draft' && <Button size="sm" onClick={validate}><CheckCircle2 className="size-4" />{tc('validate')}</Button>}
        </>
      } />
      <Card className="mb-4"><CardContent className="pt-6 text-sm">{t('receipts.reason')}: <span className="font-medium">{ret.reason}</span> · {fmt.date(ret.returnDate)}</CardContent></Card>
      <div className="bg-card rounded-xl border">
        <Table>
          <TableHeader><TableRow><TableHead>{td('product')}</TableHead><TableHead>{td('lot')}</TableHead><TableHead className="text-end">{td('quantity')}</TableHead></TableRow></TableHeader>
          <TableBody>
            {ret.lines.map((l) => (
              <TableRow key={l.id}>
                <TableCell><div>{l.name}</div><div className="text-muted-foreground font-mono text-xs" dir="ltr">{l.sku}</div></TableCell>
                <TableCell className="font-mono text-xs" dir="ltr">{l.lotNumber ?? '—'}{l.serials.length > 0 && ` · ${l.serials.join(', ')}`}</TableCell>
                <TableCell className="tabular text-end">{fmt.qty(l.quantity)}</TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </div>
    </>
  );
}
