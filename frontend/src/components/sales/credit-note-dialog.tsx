'use client';

import { useQueryClient } from '@tanstack/react-query';
import { useTranslations } from 'next-intl';
import { useState } from 'react';
import { Button } from '@/components/ui/button';
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Switch } from '@/components/ui/switch';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import { useRouter } from '@/i18n/navigation';
import { api } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';
import { useFormat } from '@/lib/format';
import type { SalesDoc } from './types';

/**
 * Credit note from an issued invoice: quantity per line (up to what is not credited yet), a reason,
 * and whether the goods come back into stock (customer return).
 */
export function CreditNoteDialog({ invoice, onClose }: { invoice: SalesDoc; onClose: () => void }) {
  const t = useTranslations('sales');
  const tc = useTranslations('common');
  const td = useTranslations('documents');
  const fmt = useFormat();
  const router = useRouter();
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const lines = invoice.lines.map((l) => ({ ...l, max: Math.max(0, l.quantity - l.processed) })).filter((l) => l.max > 0);
  const [qty, setQty] = useState<Record<string, number>>({});
  const [reason, setReason] = useState('');
  const [restock, setRestock] = useState(true);
  const [busy, setBusy] = useState(false);
  const chosen = lines.filter((l) => (qty[l.id] ?? 0) > 0);

  const create = async () => {
    setBusy(true);
    try {
      const note = await api.post<{ id: string }>('/sales/credit-notes', { invoiceId: invoice.id, reason, restock, lines: chosen.map((l) => ({ invoiceLineId: l.id, quantity: qty[l.id] })) });
      await queryClient.invalidateQueries({ queryKey: ['/sales/credit-notes'] });
      router.push(`/sales/credit-notes/${note.id}`);
    } catch (e) {
      onError(e);
      setBusy(false);
    }
  };

  return (
    <Dialog open onOpenChange={(open) => !open && onClose()}>
      <DialogContent className="max-h-[90dvh] overflow-y-auto sm:max-w-2xl">
        <DialogHeader>
          <DialogTitle>{t('creditNotes.newFrom', { number: invoice.number })}</DialogTitle>
          <DialogDescription>{t('creditNotes.hint')}</DialogDescription>
        </DialogHeader>
        {lines.length === 0 ? (
          <p className="text-muted-foreground py-6 text-center text-sm">{t('creditNotes.nothingLeft')}</p>
        ) : (
          <div className="max-h-80 overflow-y-auto rounded-md border">
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead>{td('product')}</TableHead>
                  <TableHead className="text-end">{t('creditNotes.creditable')}</TableHead>
                  <TableHead className="w-28 text-end">{td('quantity')}</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {lines.map((l) => (
                  <TableRow key={l.id}>
                    <TableCell><div>{l.description}</div><div className="text-muted-foreground font-mono text-xs" dir="ltr">{l.sku}</div></TableCell>
                    <TableCell className="tabular text-end">{fmt.qty(l.max)}</TableCell>
                    <TableCell>
                      <div className="flex items-center gap-1">
                        <Input className="tabular h-8 text-end" dir="ltr" inputMode="decimal" value={qty[l.id] ?? ''} placeholder="0"
                          onChange={(e) => setQty({ ...qty, [l.id]: Math.min(l.max, Number(e.target.value.replace(',', '.')) || 0) })} />
                        <Button type="button" variant="ghost" size="sm" className="h-8 px-2 text-xs" onClick={() => setQty({ ...qty, [l.id]: l.max })}>{tc('all')}</Button>
                      </div>
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </div>
        )}
        <div className="flex flex-col gap-2"><Label htmlFor="cn-reason">{t('creditNotes.reason')}</Label><Input id="cn-reason" value={reason} onChange={(e) => setReason(e.target.value)} maxLength={300} /></div>
        <label className="flex items-center gap-3 text-sm"><Switch checked={restock} onCheckedChange={setRestock} />{t('creditNotes.restock')}</label>
        <DialogFooter>
          <Button variant="outline" onClick={onClose}>{tc('cancel')}</Button>
          <Button disabled={busy || chosen.length === 0 || !reason.trim()} onClick={create}>{tc('create')}</Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
