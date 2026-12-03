'use client';

import { Loader2 } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useState } from 'react';
import { Button } from '@/components/ui/button';
import { Checkbox } from '@/components/ui/checkbox';
import { Input } from '@/components/ui/input';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Textarea } from '@/components/ui/textarea';
import { useFormat } from '@/lib/format';
import { FieldLabel, parseAmount, useCarriers, useDrivers } from './shared';
import { DELIVERY_MODES, type DeliveryMode, type ShipmentInput, TIME_SLOTS, type TimeSlot } from './types';

/** Form values: numbers are kept as typed text so "12,5" (decimal comma) works. */
type Values = Omit<ShipmentInput, 'parcels' | 'weightKg' | 'deliveryFee' | 'codAmount'> & { parcels: string; weightKg: string; deliveryFee: string; codAmount: string };

const toText = (n: number | null | undefined) => (n == null ? '' : String(n));
const orNull = (s: string | null) => (s && s.trim() ? s.trim() : null);

/** Planning fields of a shipment (creation and edition). */
export function ShipmentForm({ initial, suggestedCod, submitLabel, onSubmit, onCancel }: {
  initial: ShipmentInput; suggestedCod?: number; submitLabel: string; onSubmit: (input: ShipmentInput) => Promise<void>; onCancel?: () => void;
}) {
  const t = useTranslations('deliveries.form');
  const td = useTranslations('deliveries');
  const tc = useTranslations('common');
  const fmt = useFormat();
  const drivers = useDrivers();
  const carriers = useCarriers(true);
  const [v, setV] = useState<Values>({
    ...initial, parcels: String(initial.parcels), weightKg: toText(initial.weightKg), deliveryFee: toText(initial.deliveryFee), codAmount: toText(initial.codAmount),
  });
  const [busy, setBusy] = useState(false);
  const set = (patch: Partial<Values>) => setV((x) => ({ ...x, ...patch }));

  const parcels = Number(v.parcels);
  const weight = v.weightKg.trim() === '' ? null : parseAmount(v.weightKg);
  const fee = v.deliveryFee.trim() === '' ? 0 : parseAmount(v.deliveryFee);
  const cod = v.codAmount.trim() === '' ? null : parseAmount(v.codAmount);
  const valid = v.addressLine1.trim() !== '' && v.city.trim() !== '' && v.scheduledDate !== '' && Number.isInteger(parcels) && parcels >= 0
    && (weight === null || weight >= 0) && fee >= 0 && (cod === null || cod >= 0);

  const submit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!valid) return;
    setBusy(true);
    try {
      await onSubmit({
        mode: v.mode, driverId: v.mode === 'Driver' ? v.driverId : null, carrierId: v.mode === 'Carrier' ? v.carrierId : null,
        trackingNumber: v.mode === 'Carrier' ? orNull(v.trackingNumber) : null, addressLine1: v.addressLine1.trim(), addressLine2: orNull(v.addressLine2), city: v.city.trim(),
        postalCode: orNull(v.postalCode), contactName: orNull(v.contactName), contactPhone: orNull(v.contactPhone), scheduledDate: v.scheduledDate, timeSlot: v.timeSlot,
        parcels, weightKg: weight, deliveryFee: fee, feeBillable: v.feeBillable, codAmount: cod, notes: orNull(v.notes),
      });
    } finally {
      setBusy(false);
    }
  };

  const text = (key: keyof Values, label: string, opts: { required?: boolean; ltr?: boolean; type?: string; className?: string; max?: number } = {}) => (
    <div className={`flex flex-col gap-2 ${opts.className ?? ''}`}>
      <FieldLabel htmlFor={`sh-${key}`} required={opts.required}>{label}</FieldLabel>
      <Input id={`sh-${key}`} type={opts.type} dir={opts.ltr ? 'ltr' : undefined} maxLength={opts.max} value={(v[key] as string | null) ?? ''}
        onChange={(e) => set({ [key]: e.target.value } as Partial<Values>)} aria-required={opts.required} />
    </div>
  );
  const number = (key: 'parcels' | 'weightKg' | 'deliveryFee' | 'codAmount', label: string, hint?: string) => (
    <div className="flex flex-col gap-2">
      <FieldLabel htmlFor={`sh-${key}`}>{label}</FieldLabel>
      <Input id={`sh-${key}`} className="tabular text-end" dir="ltr" inputMode="decimal" value={v[key]} onChange={(e) => set({ [key]: e.target.value } as Partial<Values>)} />
      {hint && <span className="text-muted-foreground text-xs">{hint}</span>}
    </div>
  );

  return (
    <form onSubmit={submit} className="flex flex-col gap-4" noValidate>
      <div className="grid gap-4 sm:grid-cols-2">
        {text('addressLine1', t('address'), { required: true, className: 'sm:col-span-2', max: 200 })}
        {text('addressLine2', t('address2'), { className: 'sm:col-span-2', max: 200 })}
        {text('city', t('city'), { required: true, max: 100 })}
        {text('postalCode', t('postalCode'), { ltr: true, max: 20 })}
        {text('contactName', t('contact'), { max: 120 })}
        {text('contactPhone', t('phone'), { ltr: true, type: 'tel', max: 40 })}
        {text('scheduledDate', t('scheduledDate'), { required: true, type: 'date', ltr: true })}
        <div className="flex flex-col gap-2">
          <FieldLabel>{t('slot')}</FieldLabel>
          <Select value={v.timeSlot} onValueChange={(s) => set({ timeSlot: s as TimeSlot })}>
            <SelectTrigger className="w-full"><SelectValue /></SelectTrigger>
            <SelectContent>{TIME_SLOTS.map((s) => <SelectItem key={s} value={s}>{td(`slots.${s}`)}</SelectItem>)}</SelectContent>
          </Select>
        </div>
        <div className="flex flex-col gap-2">
          <FieldLabel>{t('mode')}</FieldLabel>
          <Select value={v.mode} onValueChange={(m) => set({ mode: m as DeliveryMode })}>
            <SelectTrigger className="w-full"><SelectValue /></SelectTrigger>
            <SelectContent>{DELIVERY_MODES.map((m) => <SelectItem key={m} value={m}>{td(`modes.${m}`)}</SelectItem>)}</SelectContent>
          </Select>
        </div>
        {v.mode === 'Driver' ? (
          <div className="flex flex-col gap-2">
            <FieldLabel>{t('driver')}</FieldLabel>
            <Select value={v.driverId ?? '__none'} onValueChange={(id) => set({ driverId: id === '__none' ? null : id })}>
              <SelectTrigger className="w-full"><SelectValue /></SelectTrigger>
              <SelectContent>
                <SelectItem value="__none">— {tc('none')} —</SelectItem>
                {(drivers.data ?? []).map((d) => <SelectItem key={d.id} value={d.id}>{d.label}</SelectItem>)}
              </SelectContent>
            </Select>
          </div>
        ) : (
          <>
            <div className="flex flex-col gap-2">
              <FieldLabel>{t('carrier')}</FieldLabel>
              <Select value={v.carrierId ?? '__none'} onValueChange={(id) => {
                const carrier = carriers.data?.items.find((c) => c.id === id);
                // The carrier's default fee is proposed; it stays editable.
                set({ carrierId: id === '__none' ? null : id, ...(carrier ? { deliveryFee: String(carrier.defaultFee) } : {}) });
              }}>
                <SelectTrigger className="w-full"><SelectValue /></SelectTrigger>
                <SelectContent>
                  <SelectItem value="__none">— {tc('none')} —</SelectItem>
                  {(carriers.data?.items ?? []).map((c) => <SelectItem key={c.id} value={c.id}>{c.name}</SelectItem>)}
                </SelectContent>
              </Select>
            </div>
            {text('trackingNumber', t('tracking'), { ltr: true, max: 80 })}
          </>
        )}
        {number('parcels', t('parcels'))}
        {number('weightKg', t('weight'))}
        {number('deliveryFee', t('fee'))}
        <label className="flex items-center gap-3 self-end pb-2 text-sm">
          <Checkbox checked={v.feeBillable} onCheckedChange={(c) => set({ feeBillable: c === true })} />
          {t('feeBillable')}
        </label>
        {number('codAmount', t('cod'), suggestedCod != null ? t('suggested', { amount: fmt.amount(suggestedCod) }) : undefined)}
        <div className="flex flex-col gap-2 sm:col-span-2">
          <FieldLabel htmlFor="sh-notes">{t('notes')}</FieldLabel>
          <Textarea id="sh-notes" rows={3} maxLength={1000} value={v.notes ?? ''} onChange={(e) => set({ notes: e.target.value })} />
        </div>
      </div>
      <div className="flex flex-wrap justify-end gap-2">
        {onCancel && <Button type="button" variant="outline" onClick={onCancel}>{tc('cancel')}</Button>}
        <Button type="submit" disabled={busy || !valid}>{busy && <Loader2 className="size-4 animate-spin" />}{submitLabel}</Button>
      </div>
    </form>
  );
}
