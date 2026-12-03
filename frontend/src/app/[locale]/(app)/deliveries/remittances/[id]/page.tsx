'use client';

import { useQuery, useQueryClient } from '@tanstack/react-query';
import { ArrowLeft, Ban, CheckCircle2, Save } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { use, useState } from 'react';
import { toast } from 'sonner';
import { useConfirm } from '@/components/data/confirm';
import { QueryState } from '@/components/data/query-state';
import { StatusBadge } from '@/components/data/status-badge';
import { FieldLabel, parseAmount } from '@/components/deliveries/shared';
import { type Option, type Remittance, remittanceTone } from '@/components/deliveries/types';
import { PageHeader } from '@/components/layout/page-header';
import { PermissionGate } from '@/components/layout/permission-gate';
import { Button } from '@/components/ui/button';
import { Card, CardContent } from '@/components/ui/card';
import { Input } from '@/components/ui/input';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Table, TableBody, TableCell, TableFooter, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import { Textarea } from '@/components/ui/textarea';
import { Link } from '@/i18n/navigation';
import { api } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';
import { useFormat } from '@/lib/format';
import { invalidateAreas, invalidateBalances } from '@/lib/query';
import { useCan } from '@/lib/session';
import { cn } from '@/lib/utils';

export default function RemittancePage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  const query = useQuery({ queryKey: ['/deliveries/remittances', id], queryFn: () => api.get<Remittance>(`/deliveries/remittances/${id}`) });
  return (
    <PermissionGate permission="Deliveries.View">
      <QueryState query={query}>{(r) => <RemittanceView key={`${r.id}-${r.status}`} remittance={r} />}</QueryState>
    </PermissionGate>
  );
}

type LineState = { shipmentId: string; carrierFee: string; remitted: string; reason: string };
const round2 = (n: number) => Math.round((n + Number.EPSILON) * 100) / 100;
const NO_SESSION = '__none';

/**
 * Reconciliation of the money a driver or carrier hands back: per shipment, what was expected,
 * the carrier's fee and what was actually remitted. Validation creates the customer payments.
 */
function RemittanceView({ remittance: r }: { remittance: Remittance }) {
  const t = useTranslations('deliveries');
  const tc = useTranslations('common');
  const tp = useTranslations('payments.methods');
  const fmt = useFormat();
  const can = useCan();
  const confirm = useConfirm();
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const editable = r.status === 'Draft' && can('Deliveries.Remit');
  const carrier = r.mode === 'Carrier';
  const [date, setDate] = useState(r.documentDate);
  const [session, setSession] = useState(r.cashSessionId ?? NO_SESSION);
  const [reference, setReference] = useState(r.reference ?? '');
  const [notes, setNotes] = useState(r.notes ?? '');
  const [lines, setLines] = useState<LineState[]>(() => r.lines.map((l) => ({
    shipmentId: l.shipmentId, carrierFee: String(l.carrierFee), remitted: String(l.remitted), reason: l.differenceReason ?? '',
  })));
  const [busy, setBusy] = useState(false);
  const sessions = useQuery({
    queryKey: ['/deliveries/cash-sessions'],
    queryFn: () => api.get<Option[]>('/deliveries/cash-sessions'),
    enabled: editable,
  });

  const computed = r.lines.map((l, i) => {
    const s = lines[i]!;
    const fee = editable ? parseAmount(s.carrierFee || '0') : l.carrierFee;
    const remitted = editable ? parseAmount(s.remitted || '0') : l.remitted;
    const difference = editable ? round2(remitted + fee - l.expected) : l.difference;
    const valid = Number.isFinite(fee) && fee >= 0 && Number.isFinite(remitted) && remitted >= 0;
    return { line: l, state: s, fee, remitted, difference, valid, reasonMissing: difference !== 0 && !s.reason.trim() };
  });
  const totals = computed.reduce((a, c) => ({
    expected: a.expected + c.line.expected, fees: a.fees + (c.valid ? c.fee : 0), remitted: a.remitted + (c.valid ? c.remitted : 0), difference: a.difference + (c.valid ? c.difference : 0),
  }), { expected: 0, fees: 0, remitted: 0, difference: 0 });
  const allValid = computed.every((c) => c.valid);
  const canValidate = allValid && computed.every((c) => !c.reasonMissing);

  const setLine = (i: number, patch: Partial<LineState>) => setLines((ls) => ls.map((l, j) => (j === i ? { ...l, ...patch } : l)));
  const set = (updated: Remittance) => queryClient.setQueryData(['/deliveries/remittances', r.id], updated);

  const body = () => ({
    documentDate: date, cashSessionId: session === NO_SESSION ? null : session, reference: reference.trim() || null, notes: notes.trim() || null,
    lines: computed.map((c) => ({ shipmentId: c.line.shipmentId, carrierFee: c.fee, remitted: c.remitted, differenceReason: c.state.reason.trim() || null })),
  });

  const save = async (quiet = false) => {
    const updated = await api.put<Remittance>(`/deliveries/remittances/${r.id}`, body());
    if (!quiet) {
      set(updated);
      toast.success(tc('saved'));
    }
    return updated;
  };

  const act = async (fn: () => Promise<unknown>) => {
    setBusy(true);
    try {
      await fn();
      await invalidateAreas(queryClient, '/deliveries/remittances');
    } catch (e) {
      onError(e);
    } finally {
      setBusy(false);
    }
  };

  const validate = async () => {
    if (!(await confirm({ title: t('remittances.confirmValidate'), description: t('remittances.validateHint'), confirmLabel: t('remittances.validate') }))) return;
    await act(async () => {
      await save(true);
      set(await api.post<Remittance>(`/deliveries/remittances/${r.id}/validate`));
      // The remittance pays the invoices the drivers collected for: their balances change.
      await invalidateBalances(queryClient, '/deliveries');
      toast.success(t('remittances.validated'));
    });
  };

  const cancel = async () => {
    if (!(await confirm({ title: t('remittances.confirmCancel'), destructive: true, confirmLabel: t('remittances.cancel') }))) return;
    await act(async () => set(await api.post<Remittance>(`/deliveries/remittances/${r.id}/cancel`)));
  };

  const by = (carrier ? r.carrierName : r.driverName) ?? '—';

  return (
    <>
      <PageHeader title={r.number} description={`${by} · ${t(`modes.${r.mode}`)}`} actions={
        <>
          <StatusBadge tone={remittanceTone[r.status]}>{t(`remittanceStatuses.${r.status}`)}</StatusBadge>
          <Button variant="outline" size="sm" asChild><Link href="/deliveries/remittances"><ArrowLeft className="size-4 rtl:-scale-x-100" />{tc('back')}</Link></Button>
          {editable && (
            <>
              <Button variant="outline" size="sm" className="text-destructive" disabled={busy} onClick={() => void cancel()}><Ban className="size-4" />{t('remittances.cancel')}</Button>
              <Button variant="outline" size="sm" disabled={busy || !allValid} onClick={() => void act(() => save())}><Save className="size-4" />{t('remittances.save')}</Button>
              {can('Payments.Collect') && (
                <Button size="sm" disabled={busy || !canValidate} onClick={() => void validate()}><CheckCircle2 className="size-4" />{t('remittances.validate')}</Button>
              )}
            </>
          )}
        </>
      } />

      <Card className="mb-4">
        <CardContent className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
          <div className="flex flex-col gap-2">
            <FieldLabel htmlFor="rem-date">{t('remittances.date')}</FieldLabel>
            {editable ? <Input id="rem-date" type="date" dir="ltr" value={date} onChange={(e) => setDate(e.target.value)} /> : <span className="text-sm">{fmt.date(r.documentDate)}</span>}
          </div>
          <div className="flex flex-col gap-2">
            <FieldLabel>{t('remittances.cashSession')}</FieldLabel>
            {editable ? (
              <Select value={session} onValueChange={setSession}>
                <SelectTrigger className="w-full"><SelectValue /></SelectTrigger>
                <SelectContent>
                  <SelectItem value={NO_SESSION}>{t('remittances.noCashSession')}</SelectItem>
                  {(sessions.data ?? []).map((s) => <SelectItem key={s.id} value={s.id}>{s.label}</SelectItem>)}
                </SelectContent>
              </Select>
            ) : <span className="font-mono text-sm" dir="ltr">{r.cashSessionNumber ?? t('remittances.noCashSession')}</span>}
          </div>
          {carrier && (
            <div className="flex flex-col gap-2">
              <FieldLabel htmlFor="rem-ref">{t('remittances.reference')}</FieldLabel>
              {editable ? <Input id="rem-ref" dir="ltr" maxLength={100} value={reference} onChange={(e) => setReference(e.target.value)} />
                : <span className="font-mono text-sm" dir="ltr">{r.reference ?? '—'}</span>}
            </div>
          )}
          {r.validatedAt && (
            <div className="flex flex-col gap-2">
              <FieldLabel>{t('remittances.validatedAt')}</FieldLabel>
              <span className="text-sm">{fmt.dateTime(r.validatedAt)}</span>
            </div>
          )}
          <div className="flex flex-col gap-2 sm:col-span-2 lg:col-span-4">
            <FieldLabel htmlFor="rem-notes">{t('remittances.notes')}</FieldLabel>
            {editable ? <Textarea id="rem-notes" rows={2} maxLength={1000} value={notes} onChange={(e) => setNotes(e.target.value)} />
              : <span className="text-sm whitespace-pre-line">{r.notes ?? '—'}</span>}
          </div>
        </CardContent>
      </Card>

      <div className="bg-card overflow-x-auto rounded-xl border">
        <Table>
          <TableHeader>
            <TableRow className="bg-muted/50">
              <TableHead>{t('remittances.shipment')}</TableHead>
              <TableHead>{t('remittances.customer')}</TableHead>
              <TableHead>{t('remittances.method')}</TableHead>
              <TableHead className="text-end">{t('remittances.expected')}</TableHead>
              <TableHead className="w-32 text-end">{t('remittances.carrierFee')}</TableHead>
              <TableHead className="w-32 text-end">{t('remittances.remitted')}</TableHead>
              <TableHead className="text-end">{t('remittances.difference')}</TableHead>
              <TableHead className="min-w-48">{t('remittances.reason')}</TableHead>
              {!editable && <TableHead>{t('remittances.payment')}</TableHead>}
            </TableRow>
          </TableHeader>
          <TableBody>
            {computed.map((c, i) => (
              <TableRow key={c.line.id}>
                <TableCell>
                  <Link href={`/deliveries/shipments/${c.line.shipmentId}`} className="text-primary font-mono text-sm hover:underline" dir="ltr">{c.line.shipmentNumber}</Link>
                  <div className="text-muted-foreground text-xs">{fmt.date(c.line.scheduledDate)}</div>
                </TableCell>
                <TableCell>{c.line.customerName}</TableCell>
                <TableCell>
                  {c.line.method ? tp(c.line.method) : '—'}
                  {c.line.collectedReference && <div className="text-muted-foreground font-mono text-xs" dir="ltr">{c.line.collectedReference}</div>}
                </TableCell>
                <TableCell className="tabular text-end">{fmt.amount(c.line.expected)}</TableCell>
                <TableCell className="text-end">
                  {editable && carrier ? (
                    <Input className="tabular h-8 text-end" dir="ltr" inputMode="decimal" value={c.state.carrierFee} aria-label={t('remittances.carrierFee')}
                      aria-invalid={!c.valid} onChange={(e) => setLine(i, { carrierFee: e.target.value })} />
                  ) : <span className="tabular">{fmt.amount(c.fee)}</span>}
                </TableCell>
                <TableCell className="text-end">
                  {editable ? (
                    <Input className="tabular h-8 text-end" dir="ltr" inputMode="decimal" value={c.state.remitted} aria-label={t('remittances.remitted')}
                      aria-invalid={!c.valid} onChange={(e) => setLine(i, { remitted: e.target.value })} />
                  ) : <span className="tabular">{fmt.amount(c.remitted)}</span>}
                </TableCell>
                <TableCell className={cn('tabular text-end font-medium', c.difference < 0 && 'text-destructive', c.difference > 0 && 'text-warning')}>
                  {c.valid ? fmt.amount(c.difference) : '—'}
                </TableCell>
                <TableCell>
                  {editable ? (
                    <Input className="h-8" maxLength={300} value={c.state.reason} aria-label={t('remittances.reason')} aria-invalid={c.reasonMissing}
                      placeholder={c.difference !== 0 ? t('remittances.reasonRequired') : undefined} onChange={(e) => setLine(i, { reason: e.target.value })} />
                  ) : <span className="text-sm">{c.line.differenceReason ?? ''}</span>}
                </TableCell>
                {!editable && (
                  <TableCell>
                    {c.line.paymentNumber
                      ? <Link href={`/cash/payments?q=${encodeURIComponent(c.line.paymentNumber)}`} className="text-primary font-mono text-sm hover:underline" dir="ltr">{c.line.paymentNumber}</Link>
                      : '—'}
                  </TableCell>
                )}
              </TableRow>
            ))}
            {r.lines.length === 0 && <TableRow><TableCell colSpan={9} className="text-muted-foreground h-20 text-center">{tc('noData')}</TableCell></TableRow>}
          </TableBody>
          <TableFooter>
            <TableRow>
              <TableCell colSpan={3} className="font-medium">{t('remittances.totals')}</TableCell>
              <TableCell className="tabular text-end font-medium">{fmt.amount(totals.expected)}</TableCell>
              <TableCell className="tabular text-end font-medium">{fmt.amount(totals.fees)}</TableCell>
              <TableCell className="tabular text-end font-medium">{fmt.amount(totals.remitted)}</TableCell>
              <TableCell className={cn('tabular text-end font-semibold', round2(totals.difference) < 0 && 'text-destructive')}>{fmt.amount(round2(totals.difference))}</TableCell>
              <TableCell colSpan={editable ? 1 : 2} />
            </TableRow>
          </TableFooter>
        </Table>
      </div>
    </>
  );
}
