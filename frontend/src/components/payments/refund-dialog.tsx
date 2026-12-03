'use client';

import { useQueryClient } from '@tanstack/react-query';
import { useTranslations } from 'next-intl';
import { useState } from 'react';
import { toast } from 'sonner';
import { Button } from '@/components/ui/button';
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Textarea } from '@/components/ui/textarea';
import { api } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';
import { todayIso, useFormat } from '@/lib/format';

const METHODS = ['Cash', 'Cheque', 'Transfer'] as const;

/**
 * « Rembourser »: pays customer credit back (credit note excess). From one credit note, or from the customer's
 * credit (available credit notes, oldest first). Cash needs the user's open cash session (cash out of the drawer).
 */
export function RefundDialog({ customerId, creditNoteId, available, onClose }: {
  customerId: string; creditNoteId?: string; available: number; onClose: () => void;
}) {
  const t = useTranslations('refunds');
  const tp = useTranslations('payments');
  const tc = useTranslations('common');
  const td = useTranslations('documents');
  const fmt = useFormat();
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const [amount, setAmount] = useState(String(available));
  const [method, setMethod] = useState<string>('Transfer');
  const [date, setDate] = useState(todayIso());
  const [reference, setReference] = useState('');
  const [notes, setNotes] = useState('');
  const [busy, setBusy] = useState(false);
  const value = Number(amount.replace(',', '.')) || 0;
  const needsReference = method === 'Cheque' || method === 'Transfer';
  const tooMuch = value > available + 0.001;
  const valid = value > 0 && !tooMuch && (!needsReference || reference.trim().length > 0);

  const submit = async () => {
    setBusy(true);
    try {
      const created = await api.post<{ number: string }>('/payments/refunds', {
        customerId, creditNoteId: creditNoteId ?? null, amount: value, method, paymentDate: date, reference: reference || null, notes: notes || null,
      });
      await Promise.all(['/payments', '/sales/credit-notes', '/sales/customers', '/partners/customers', '/cash/sessions'].map((k) => queryClient.invalidateQueries({ queryKey: [k] })));
      toast.success(t('done', { number: created.number }));
      onClose();
    } catch (e) {
      onError(e);
    } finally {
      setBusy(false);
    }
  };

  return (
    <Dialog open onOpenChange={(o) => !o && onClose()}>
      <DialogContent className="sm:max-w-lg">
        <DialogHeader>
          <DialogTitle>{t('title')}</DialogTitle>
          <DialogDescription>{t('hint', { amount: fmt.money(available) })}</DialogDescription>
        </DialogHeader>
        <div className="grid gap-4 sm:grid-cols-2">
          <div className="flex flex-col gap-2">
            <Label htmlFor="refund-amount">{tp('amount')}<span aria-hidden className="text-destructive -ms-1">*</span></Label>
            <Input id="refund-amount" className="tabular text-end" dir="ltr" inputMode="decimal" value={amount} aria-invalid={tooMuch} onChange={(e) => setAmount(e.target.value)} />
            {tooMuch && <p className="text-destructive text-sm">{t('tooMuch', { amount: fmt.money(available) })}</p>}
          </div>
          <div className="flex flex-col gap-2">
            <Label>{tp('method')}</Label>
            <Select value={method} onValueChange={setMethod}>
              <SelectTrigger><SelectValue /></SelectTrigger>
              <SelectContent>{METHODS.map((m) => <SelectItem key={m} value={m}>{tp(`methods.${m}`)}</SelectItem>)}</SelectContent>
            </Select>
          </div>
          <div className="flex flex-col gap-2"><Label htmlFor="refund-date">{td('date')}</Label><Input id="refund-date" type="date" value={date} onChange={(e) => setDate(e.target.value)} /></div>
          <div className="flex flex-col gap-2">
            <Label htmlFor="refund-ref">{method === 'Cheque' ? tp('chequeNumber') : tp('reference')}{needsReference && <span aria-hidden className="text-destructive -ms-1">*</span>}</Label>
            <Input id="refund-ref" dir="ltr" value={reference} onChange={(e) => setReference(e.target.value)} />
          </div>
          {method === 'Cash' && <p className="text-muted-foreground text-sm sm:col-span-2">{t('cashHint')}</p>}
          <div className="flex flex-col gap-2 sm:col-span-2"><Label htmlFor="refund-notes">{tc('notes')}</Label><Textarea id="refund-notes" rows={2} value={notes} onChange={(e) => setNotes(e.target.value)} /></div>
        </div>
        <DialogFooter>
          <Button variant="outline" onClick={onClose}>{tc('cancel')}</Button>
          <Button disabled={busy || !valid} onClick={submit}>{t('submit')}</Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
