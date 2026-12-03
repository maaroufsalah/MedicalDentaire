'use client';

import { useQuery } from '@tanstack/react-query';
import { useTranslations } from 'next-intl';
import { useState } from 'react';
import { Button } from '@/components/ui/button';
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { Skeleton } from '@/components/ui/skeleton';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import { api } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';
import { todayIso, useFormat } from '@/lib/format';
import { cn } from '@/lib/utils';

export type OpenDocument = { id: string; number: string; date: string; dueDate: string | null; totalTtc: number; balance: number };
/** The partner comes with its open documents: no /partners call (Partners.View) is needed to show who pays. */
export type OpenDocuments = { partnerId: string; partnerCode: string; partnerName: string; documents: OpenDocument[] };

export const round2 = (n: number) => Math.round((n + Number.EPSILON) * 100) / 100;

/** Spreads an amount over open documents, oldest first (the list comes sorted by due date). */
export function allocateOldestFirst(docs: OpenDocument[], total: number) {
  let left = total;
  const next: Record<string, number> = {};
  for (const d of docs) {
    const take = round2(Math.min(left, d.balance));
    if (take > 0) next[d.id] = take;
    left = round2(left - take);
  }
  return next;
}

/** Open documents of a partner with an editable amount per document. */
export function AllocationTable({ docs, loading, allocations, onChange }: {
  docs: OpenDocument[]; loading: boolean; allocations: Record<string, number>; onChange: (next: Record<string, number>) => void;
}) {
  const t = useTranslations('payments');
  const td = useTranslations('documents');
  const fmt = useFormat();
  return (
    <div className="max-h-56 overflow-y-auto rounded-md border">
      <Table>
        <TableHeader>
          <TableRow>
            <TableHead>{td('number')}</TableHead>
            <TableHead>{td('dueDate')}</TableHead>
            <TableHead className="text-end">{td('balance')}</TableHead>
            <TableHead className="w-32 text-end">{t('allocated')}</TableHead>
          </TableRow>
        </TableHeader>
        <TableBody>
          {loading && <TableRow><TableCell colSpan={4}><Skeleton className="h-4 w-full" /></TableCell></TableRow>}
          {docs.map((d) => (
            <TableRow key={d.id}>
              <TableCell className="font-mono text-sm" dir="ltr">{d.number}</TableCell>
              <TableCell className={cn(d.dueDate && d.dueDate < todayIso() && 'text-destructive')}>{fmt.date(d.dueDate ?? d.date)}</TableCell>
              <TableCell className="tabular text-end">{fmt.amount(d.balance)}</TableCell>
              <TableCell>
                <Input className="tabular h-8 text-end" dir="ltr" inputMode="decimal" aria-label={t('allocated')} value={allocations[d.id] ?? ''} placeholder="0"
                  onChange={(e) => onChange({ ...allocations, [d.id]: Math.min(d.balance, Number(e.target.value.replace(',', '.')) || 0) })} />
              </TableCell>
            </TableRow>
          ))}
          {!loading && docs.length === 0 && <TableRow><TableCell colSpan={4} className="text-muted-foreground h-14 text-center">{t('noOpenDocuments')}</TableCell></TableRow>}
        </TableBody>
      </Table>
    </div>
  );
}

/**
 * "Affecter": spreads an available amount (advance, credit note excess) over the partner's open invoices, oldest first by
 * default and editable per invoice. Shared by payments and customer / supplier credit notes.
 */
export function AllocateDialog({ title, hint, available, partner, onSubmit, onClose }: {
  title: string; hint: string; available: number; partner: { customerId: string } | { supplierId: string };
  onSubmit: (allocations: { documentId: string; amount: number }[]) => Promise<void>; onClose: () => void;
}) {
  const t = useTranslations('payments');
  const tc = useTranslations('common');
  const fmt = useFormat();
  const onError = useApiErrorHandler();
  const [alloc, setAlloc] = useState<Record<string, number> | null>(null);
  const [busy, setBusy] = useState(false);
  const open = useQuery({
    queryKey: ['/payments/open-documents', 'customerId' in partner ? 'In' : 'Out', 'customerId' in partner ? partner.customerId : partner.supplierId],
    queryFn: () => api.get<OpenDocuments>('/payments/open-documents', partner),
  });
  const docs = open.data?.documents ?? [];
  if (alloc === null && open.data) setAlloc(allocateOldestFirst(open.data.documents, available));
  const allocations = alloc ?? {};
  const allocated = round2(Object.values(allocations).reduce((s, v) => s + v, 0));
  const left = round2(available - allocated);

  const submit = async () => {
    setBusy(true);
    try {
      await onSubmit(Object.entries(allocations).filter(([, v]) => v > 0).map(([documentId, amount]) => ({ documentId, amount })));
      onClose();
    } catch (e) {
      onError(e);
    } finally {
      setBusy(false);
    }
  };

  return (
    <Dialog open onOpenChange={(o) => !o && onClose()}>
      <DialogContent className="max-h-[90dvh] overflow-y-auto sm:max-w-2xl">
        <DialogHeader>
          <DialogTitle>{title}</DialogTitle>
          <DialogDescription>{hint}</DialogDescription>
        </DialogHeader>
        <AllocationTable docs={docs} loading={open.isLoading} allocations={allocations} onChange={setAlloc} />
        <div className="flex flex-wrap justify-end gap-x-6 text-sm">
          <span>{t('allocated')}: <span className="tabular font-medium">{fmt.amount(allocated)}</span></span>
          <span className={left < 0 ? 'text-destructive' : left > 0 ? 'text-warning' : ''}>{left < 0 ? t('overAllocated') : t('remaining')}: <span className="tabular font-medium">{fmt.amount(Math.abs(left))}</span></span>
        </div>
        <DialogFooter>
          <Button variant="outline" onClick={onClose}>{tc('cancel')}</Button>
          <Button disabled={busy || allocated <= 0 || left < 0} onClick={submit}>{t('allocate')}</Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
