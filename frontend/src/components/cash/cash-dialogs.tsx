'use client';

import { useQueryClient } from '@tanstack/react-query';
import { useTranslations } from 'next-intl';
import { useState } from 'react';
import { toast } from 'sonner';
import { WarehouseSelect } from '@/components/stock/selects';
import { useWarehouses } from '@/components/stock/use-warehouses';
import { Button } from '@/components/ui/button';
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Switch } from '@/components/ui/switch';
import { Textarea } from '@/components/ui/textarea';
import { api } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';
import { useFormat } from '@/lib/format';

export type CashRegister = { id: string; code: string; name: string; warehouseId: string; isActive: boolean; openSessionId: string | null };

export type CashSession = {
  id: string; number: string; cashRegisterId: string; registerName: string; warehouseId: string; openedByName: string; openedAt: string; openingFloat: number;
  closedAt: string | null; expectedAmount: number; countedAmount: number | null; difference: number | null; status: 'Open' | 'Closed';
  totalsByMethod: Record<string, number>; movements: { id: string; type: string; amount: number; reason: string | null; at: string; userName: string | null }[];
};

const parse = (v: string) => Number(v.replace(',', '.')) || 0;

const invalidateCash = (queryClient: ReturnType<typeof useQueryClient>) =>
  Promise.all([queryClient.invalidateQueries({ queryKey: ['/cash/registers'] }), queryClient.invalidateQueries({ queryKey: ['/cash/sessions'] })]);

export function Difference({ value }: { value: number | null }) {
  const fmt = useFormat();
  if (value == null) return <span className="text-muted-foreground">—</span>;
  return <span className={value === 0 ? 'text-success' : value < 0 ? 'text-destructive font-medium' : 'text-warning font-medium'}>{value > 0 ? '+' : ''}{fmt.amount(value)}</span>;
}

export function OpenSessionDialog({ register, onClose, onOpened }: { register: Pick<CashRegister, 'id' | 'name'>; onClose: () => void; onOpened: (sessionId: string) => void }) {
  const t = useTranslations('cash');
  const tc = useTranslations('common');
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const [float, setFloat] = useState('0');
  const [busy, setBusy] = useState(false);

  const open = async () => {
    setBusy(true);
    try {
      const session = await api.post<CashSession>('/cash/sessions', { cashRegisterId: register.id, openingFloat: parse(float) });
      await invalidateCash(queryClient);
      toast.success(t('sessions.opened', { number: session.number }));
      onOpened(session.id);
    } catch (e) {
      onError(e);
      setBusy(false);
    }
  };

  return (
    <Dialog open onOpenChange={(o) => !o && onClose()}>
      <DialogContent className="sm:max-w-sm">
        <DialogHeader>
          <DialogTitle>{t('registers.openSession')} · {register.name}</DialogTitle>
          <DialogDescription>{t('sessions.openHint')}</DialogDescription>
        </DialogHeader>
        <div className="flex flex-col gap-2">
          <Label htmlFor="opening-float">{t('openingFloat')}</Label>
          <Input id="opening-float" className="tabular text-end text-lg" dir="ltr" inputMode="decimal" value={float} onChange={(e) => setFloat(e.target.value)} autoFocus
            onKeyDown={(e) => e.key === 'Enter' && void open()} />
        </div>
        <DialogFooter>
          <Button variant="outline" onClick={onClose}>{tc('cancel')}</Button>
          <Button disabled={busy || parse(float) < 0} onClick={open}>{t('registers.openSession')}</Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}

export function RegisterDialog({ register, onClose }: { register: CashRegister | null; onClose: () => void }) {
  const t = useTranslations('cash');
  const tc = useTranslations('common');
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const { defaultWarehouse } = useWarehouses();
  const [code, setCode] = useState(register?.code ?? '');
  const [name, setName] = useState(register?.name ?? '');
  const [warehouse, setWarehouse] = useState<string | null>(register?.warehouseId ?? null);
  const [active, setActive] = useState(register?.isActive ?? true);
  const warehouseId = warehouse ?? defaultWarehouse?.id ?? null;

  const save = async () => {
    try {
      const body = { id: register?.id ?? null, code, name, warehouseId, isActive: active, openSessionId: null };
      if (register) await api.put(`/cash/registers/${register.id}`, body);
      else await api.post('/cash/registers', body);
      await invalidateCash(queryClient);
      toast.success(tc('saved'));
      onClose();
    } catch (e) {
      onError(e);
    }
  };

  return (
    <Dialog open onOpenChange={(o) => !o && onClose()}>
      <DialogContent className="sm:max-w-md">
        <DialogHeader><DialogTitle>{register ? register.name : t('registers.new')}</DialogTitle></DialogHeader>
        <div className="grid gap-4 sm:grid-cols-2">
          <div className="flex flex-col gap-2"><Label htmlFor="reg-code">{tc('code')}</Label><Input id="reg-code" dir="ltr" value={code} onChange={(e) => setCode(e.target.value.toUpperCase())} /></div>
          <div className="flex flex-col gap-2"><Label htmlFor="reg-name">{tc('name')}</Label><Input id="reg-name" value={name} onChange={(e) => setName(e.target.value)} /></div>
          <div className="flex flex-col gap-2 sm:col-span-2"><Label>{t('warehouse')}</Label><WarehouseSelect value={warehouseId} onChange={setWarehouse} className="w-full" /></div>
          <label className="flex items-center gap-3 text-sm sm:col-span-2"><Switch checked={active} onCheckedChange={setActive} />{tc('active')}</label>
        </div>
        <DialogFooter>
          <Button variant="outline" onClick={onClose}>{tc('cancel')}</Button>
          <Button disabled={!code.trim() || !name.trim() || !warehouseId} onClick={save}>{tc('save')}</Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}

const MANUAL_TYPES = ['CashIn', 'CashOut', 'Expense'] as const;

export function CashMovementDialog({ session, onClose }: { session: CashSession; onClose: () => void }) {
  const t = useTranslations('cash');
  const tc = useTranslations('common');
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const [type, setType] = useState<string>('Expense');
  const [amount, setAmount] = useState('');
  const [reason, setReason] = useState('');

  const save = async () => {
    try {
      queryClient.setQueryData(['/cash/sessions', session.id], await api.post<CashSession>(`/cash/sessions/${session.id}/movements`, { type, amount: parse(amount), reason }));
      await invalidateCash(queryClient);
      toast.success(tc('saved'));
      onClose();
    } catch (e) {
      onError(e);
    }
  };

  return (
    <Dialog open onOpenChange={(o) => !o && onClose()}>
      <DialogContent className="sm:max-w-sm">
        <DialogHeader>
          <DialogTitle>{t('movements.add')}</DialogTitle>
          <DialogDescription>{t('movements.hint')}</DialogDescription>
        </DialogHeader>
        <div className="flex flex-col gap-4">
          <div className="flex flex-col gap-2">
            <Label>{t('movements.type')}</Label>
            <Select value={type} onValueChange={setType}>
              <SelectTrigger><SelectValue /></SelectTrigger>
              <SelectContent>{MANUAL_TYPES.map((m) => <SelectItem key={m} value={m}>{t(`movementTypes.${m}`)}</SelectItem>)}</SelectContent>
            </Select>
          </div>
          <div className="flex flex-col gap-2"><Label htmlFor="mv-amount">{t('amount')}</Label><Input id="mv-amount" className="tabular text-end" dir="ltr" inputMode="decimal" value={amount} onChange={(e) => setAmount(e.target.value)} /></div>
          <div className="flex flex-col gap-2"><Label htmlFor="mv-reason">{t('movements.reason')}</Label><Input id="mv-reason" value={reason} onChange={(e) => setReason(e.target.value)} /></div>
        </div>
        <DialogFooter>
          <Button variant="outline" onClick={onClose}>{tc('cancel')}</Button>
          <Button disabled={parse(amount) <= 0 || !reason.trim()} onClick={save}>{tc('save')}</Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}

export function CloseSessionDialog({ session, onClose }: { session: CashSession; onClose: () => void }) {
  const t = useTranslations('cash');
  const tc = useTranslations('common');
  const fmt = useFormat();
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const [counted, setCounted] = useState('');
  const [notes, setNotes] = useState('');
  // While open, the server reports the live expected cash (opening float + signed cash movements).
  const expected = session.expectedAmount;
  const difference = counted === '' ? null : Math.round((parse(counted) - expected) * 100) / 100;

  const close = async () => {
    try {
      queryClient.setQueryData(['/cash/sessions', session.id], await api.post<CashSession>(`/cash/sessions/${session.id}/close`, { countedAmount: parse(counted), notes: notes || null }));
      await invalidateCash(queryClient);
      toast.success(t('sessions.closedToast'));
      onClose();
    } catch (e) {
      onError(e);
    }
  };

  return (
    <Dialog open onOpenChange={(o) => !o && onClose()}>
      <DialogContent className="sm:max-w-sm">
        <DialogHeader>
          <DialogTitle>{t('sessions.close')}</DialogTitle>
          <DialogDescription>{t('sessions.closeHint')}</DialogDescription>
        </DialogHeader>
        <div className="flex flex-col gap-4">
          <div className="flex items-center justify-between text-sm"><span className="text-muted-foreground">{t('expected')}</span><span className="tabular text-base font-semibold">{fmt.money(expected)}</span></div>
          <div className="flex flex-col gap-2"><Label htmlFor="counted">{t('counted')}</Label><Input id="counted" className="tabular text-end text-lg" dir="ltr" inputMode="decimal" value={counted} onChange={(e) => setCounted(e.target.value)} autoFocus /></div>
          <div className="flex items-center justify-between text-sm"><span className="text-muted-foreground">{t('difference')}</span><Difference value={difference} /></div>
          <div className="flex flex-col gap-2"><Label htmlFor="close-notes">{tc('notes')}</Label><Textarea id="close-notes" rows={2} value={notes} onChange={(e) => setNotes(e.target.value)} /></div>
        </div>
        <DialogFooter>
          <Button variant="outline" onClick={onClose}>{tc('cancel')}</Button>
          <Button disabled={counted === '' || parse(counted) < 0} onClick={close}>{t('sessions.close')}</Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
