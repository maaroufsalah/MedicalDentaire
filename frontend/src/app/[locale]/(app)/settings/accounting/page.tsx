'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import type { ColumnDef } from '@tanstack/react-table';
import { Loader2, Lock, LockOpen, RotateCcw, TriangleAlert } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useEffect, useState } from 'react';
import { useForm, useWatch } from 'react-hook-form';
import { toast } from 'sonner';
import { z } from 'zod';
import { DataTable } from '@/components/data/data-table';
import { StatusBadge } from '@/components/data/status-badge';
import { NumberField, SelectField, SwitchField, TextField } from '@/components/forms/fields';
import { PageHeader } from '@/components/layout/page-header';
import { PermissionGate } from '@/components/layout/permission-gate';
import { computeStampDuty } from '@/components/payments/stamp-duty';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Dialog, DialogContent, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { Form } from '@/components/ui/form';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { Textarea } from '@/components/ui/textarea';
import { api } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';
import { todayIso, useFormat } from '@/lib/format';
import { useCan } from '@/lib/session';

type Settings = {
  stampDutyEnabled: boolean; stampDutyRate: number; stampDutyRounding: 'Cent' | 'DirhamUp' | 'DirhamNearest'; stampDutyMinimum: number | null;
  stampDutyChargedToCustomer: boolean; defaultPaymentDays: number; agingBuckets: number[]; lateFineFirstMonthRate: number; lateFineNextMonthRate: number;
  vatRegime: 'Debits' | 'Encaissements'; deductibleVatOnPayment: boolean; lockDate: string | null;
};
type Mapping = { key: string; group: string; rate: number | null; account: string; defaultAccount: string };
type Closure = { id: string; action: 'Close' | 'Reopen'; previousLockDate: string | null; lockDate: string | null; reason: string | null; userName: string | null; at: string };
type PeriodStatus = { lockDate: string | null; history: Closure[] };

const rate = z.number({ error: 'number' }).min(0, 'nonNegative').max(100, 'percent');
const schema = z.object({
  stampDutyEnabled: z.boolean(),
  stampDutyRate: z.number({ error: 'number' }).min(0, 'nonNegative').max(10, 'invalid'),
  stampDutyRounding: z.enum(['Cent', 'DirhamUp', 'DirhamNearest']),
  stampDutyMinimum: z.number({ error: 'number' }).min(0, 'nonNegative').nullable().optional(),
  stampDutyChargedToCustomer: z.boolean(),
  defaultPaymentDays: z.number({ error: 'number' }).int('invalid').min(0, 'nonNegative').max(365, 'invalid'),
  agingBuckets: z.string().trim().regex(/^\d+(\s*[,;]\s*\d+)*$/, 'invalid'),
  lateFineFirstMonthRate: rate,
  lateFineNextMonthRate: rate,
  vatRegime: z.enum(['Debits', 'Encaissements']),
  deductibleVatOnPayment: z.boolean(),
});
type Values = z.infer<typeof schema>;

/** Paramètres → Comptabilité & conformité: Moroccan compliance settings, CGNC accounts and period close. Every value is to be validated by the accountant. */
export default function AccountingSettingsPage() {
  const t = useTranslations('accountingSettings');
  return (
    <PermissionGate permission="Settings.View">
      <PageHeader title={t('title')} description={t('hint')} />
      <p className="bg-warning-subtle text-warning mb-4 flex items-center gap-2 rounded-md px-3 py-2 text-sm" role="note">
        <TriangleAlert className="size-4 shrink-0" />{t('toValidate')}
      </p>
      <Tabs defaultValue="compliance">
        <TabsList>
          <TabsTrigger value="compliance">{t('tabs.compliance')}</TabsTrigger>
          <TabsTrigger value="accounts">{t('tabs.accounts')}</TabsTrigger>
          <TabsTrigger value="period">{t('tabs.period')}</TabsTrigger>
        </TabsList>
        <TabsContent value="compliance"><ComplianceForm /></TabsContent>
        <TabsContent value="accounts"><Accounts /></TabsContent>
        <TabsContent value="period"><PeriodClose /></TabsContent>
      </Tabs>
    </PermissionGate>
  );
}

function ComplianceForm() {
  const t = useTranslations('accountingSettings');
  const tc = useTranslations('common');
  const fmt = useFormat();
  const can = useCan();
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const readOnly = !can('Settings.Manage');
  const { data } = useQuery({ queryKey: ['/accounting/settings'], queryFn: () => api.get<Settings>('/accounting/settings') });
  const form = useForm<Values>({ resolver: zodResolver(schema) });
  useEffect(() => { if (data) form.reset({ ...data, agingBuckets: data.agingBuckets.join(', ') }); }, [data, form]);

  const submit = form.handleSubmit(async (v) => {
    try {
      const agingBuckets = v.agingBuckets.split(/[,;]/).map((x) => Number(x.trim())).filter((x) => x > 0);
      await api.put('/accounting/settings', { ...v, stampDutyMinimum: v.stampDutyMinimum ?? null, agingBuckets });
      await Promise.all(['/accounting/settings', '/accounting/stamp-duty-rule'].map((k) => queryClient.invalidateQueries({ queryKey: [k] })));
      toast.success(tc('saved'));
    } catch (e) {
      onError(e, form);
    }
  });

  const [dutyRate, dutyRounding, dutyMinimum] = useWatch({ control: form.control, name: ['stampDutyRate', 'stampDutyRounding', 'stampDutyMinimum'] });
  // Worked example shown next to the settings: the duty on a 1 230,00 MAD cash collection.
  const example = computeStampDuty({ enabled: true, rate: Number(dutyRate) || 0, rounding: dutyRounding ?? 'Cent', minimum: dutyMinimum ?? null, chargedToCustomer: true }, 1230);

  return (
    <Form {...form}>
      <form onSubmit={submit} className="grid gap-4 lg:grid-cols-2" noValidate>
        <Card>
          <CardHeader><CardTitle className="text-base">{t('stampDuty.title')}</CardTitle></CardHeader>
          <CardContent className="grid gap-4 sm:grid-cols-2">
            <SwitchField control={form.control} name="stampDutyEnabled" label={t('stampDuty.enabled')} description={t('stampDuty.enabledHint')} disabled={readOnly} className="sm:col-span-2" />
            <NumberField control={form.control} name="stampDutyRate" label={t('stampDuty.rate')} disabled={readOnly} />
            <NumberField control={form.control} name="stampDutyMinimum" label={t('stampDuty.minimum')} description={t('stampDuty.minimumHint')} disabled={readOnly} />
            <SelectField control={form.control} name="stampDutyRounding" label={t('stampDuty.rounding')} disabled={readOnly}
              options={(['Cent', 'DirhamUp', 'DirhamNearest'] as const).map((r) => ({ value: r, label: t(`stampDuty.roundings.${r}`) }))} />
            <SwitchField control={form.control} name="stampDutyChargedToCustomer" label={t('stampDuty.chargedToCustomer')} description={t('stampDuty.chargedToCustomerHint')} disabled={readOnly} />
            <p className="text-muted-foreground text-sm sm:col-span-2">{t('stampDuty.example', { duty: fmt.amount(example) })}</p>
          </CardContent>
        </Card>
        <Card>
          <CardHeader><CardTitle className="text-base">{t('terms.title')}</CardTitle></CardHeader>
          <CardContent className="grid gap-4 sm:grid-cols-2">
            <NumberField control={form.control} name="defaultPaymentDays" label={t('terms.defaultDays')} description={t('terms.defaultDaysHint')} disabled={readOnly} />
            <TextField control={form.control} name="agingBuckets" label={t('terms.buckets')} description={t('terms.bucketsHint')} disabled={readOnly} ltr />
            <NumberField control={form.control} name="lateFineFirstMonthRate" label={t('terms.fineFirst')} disabled={readOnly} />
            <NumberField control={form.control} name="lateFineNextMonthRate" label={t('terms.fineNext')} description={t('terms.fineHint')} disabled={readOnly} />
          </CardContent>
        </Card>
        <Card>
          <CardHeader><CardTitle className="text-base">{t('vat.title')}</CardTitle></CardHeader>
          <CardContent className="grid gap-4 sm:grid-cols-2">
            <SelectField control={form.control} name="vatRegime" label={t('vat.regime')} disabled={readOnly}
              options={(['Debits', 'Encaissements'] as const).map((r) => ({ value: r, label: t(`vat.regimes.${r}`) }))} />
            <SwitchField control={form.control} name="deductibleVatOnPayment" label={t('vat.deductionOnPayment')} description={t('vat.deductionOnPaymentHint')} disabled={readOnly} />
          </CardContent>
        </Card>
        {!readOnly && (
          <div className="flex justify-end lg:col-span-2">
            <Button type="submit" disabled={form.formState.isSubmitting}>
              {form.formState.isSubmitting && <Loader2 className="size-4 animate-spin" />}{tc('save')}
            </Button>
          </div>
        )}
      </form>
    </Form>
  );
}

function Accounts() {
  const t = useTranslations('accountingSettings');
  const tc = useTranslations('common');
  const tp = useTranslations('payments');
  const can = useCan();
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const readOnly = !can('Settings.Manage');
  const { data, isLoading } = useQuery({ queryKey: ['/accounting/accounts'], queryFn: () => api.get<Mapping[]>('/accounting/accounts') });
  const [edits, setEdits] = useState<Record<string, string>>({});
  const [busy, setBusy] = useState(false);

  const label = (m: Mapping) => {
    if (m.key.startsWith('vat.collected.')) return t('accounts.keys.vatCollected', { rate: String(m.rate) });
    if (m.key.startsWith('vat.deductible.')) return t('accounts.keys.vatDeductible', { rate: String(m.rate) });
    if (m.key.startsWith('payment.')) return t('accounts.keys.payment', { method: tp(`methods.${m.key.slice(8)}`) });
    return t(`accounts.keys.${m.key.replace('.', '_')}`);
  };

  const columns: ColumnDef<Mapping, unknown>[] = [
    { accessorKey: 'group', header: t('accounts.group'), cell: ({ row }) => <span className="text-muted-foreground text-xs">{t(`accounts.groups.${row.original.group}`)}</span> },
    { accessorKey: 'key', header: t('accounts.usage'), cell: ({ row }) => label(row.original) },
    { accessorKey: 'account', header: t('accounts.account'), cell: ({ row }) => {
      const m = row.original;
      const value = edits[m.key] ?? m.account;
      return (
        <div className="flex items-center gap-2">
          <Input className="h-8 w-32 font-mono" dir="ltr" aria-label={label(m)} value={value} disabled={readOnly}
            onChange={(e) => setEdits({ ...edits, [m.key]: e.target.value.toUpperCase() })} />
          {value !== m.defaultAccount && <StatusBadge tone="info">{t('accounts.changed')}</StatusBadge>}
        </div>
      );
    } },
    { accessorKey: 'defaultAccount', header: t('accounts.default'), cell: ({ row }) => <span className="text-muted-foreground font-mono text-xs" dir="ltr">{row.original.defaultAccount}</span> },
  ];

  const save = async () => {
    setBusy(true);
    try {
      await api.put('/accounting/accounts', { items: Object.entries(edits).map(([key, account]) => ({ key, account })) });
      setEdits({});
      await queryClient.invalidateQueries({ queryKey: ['/accounting/accounts'] });
      toast.success(tc('saved'));
    } catch (e) {
      onError(e);
    } finally {
      setBusy(false);
    }
  };

  return (
    <>
      <p className="text-muted-foreground mb-2 text-sm">{t('accounts.hint')}</p>
      <DataTable columns={columns} data={data} loading={isLoading} searchable={false}
        toolbar={!readOnly && (
          <div className="ms-auto flex gap-2">
            <Button size="sm" variant="outline" disabled={!data} onClick={() => setEdits(Object.fromEntries((data ?? []).map((m) => [m.key, m.defaultAccount])))}>
              <RotateCcw className="size-4" />{t('accounts.resetDefaults')}
            </Button>
            <Button size="sm" disabled={busy || Object.keys(edits).length === 0} onClick={() => void save()}>{tc('save')}</Button>
          </div>
        )} />
    </>
  );
}

function PeriodClose() {
  const t = useTranslations('accountingSettings');
  const tc = useTranslations('common');
  const fmt = useFormat();
  const can = useCan();
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const { data, isLoading } = useQuery({ queryKey: ['/accounting/period'], queryFn: () => api.get<PeriodStatus>('/accounting/period') });
  const [dialog, setDialog] = useState<'close' | 'reopen' | null>(null);
  const [date, setDate] = useState('');
  const [reason, setReason] = useState('');
  const [busy, setBusy] = useState(false);

  // Default close date: the last day of the previous month.
  const lastMonthEnd = () => { const d = new Date(); d.setUTCDate(0); return d.toISOString().slice(0, 10); };
  const open = (kind: 'close' | 'reopen') => {
    setDate(kind === 'close' ? lastMonthEnd() : (data?.lockDate ? `${data.lockDate.slice(0, 7)}-01` : ''));
    setReason('');
    setDialog(kind);
  };

  const submit = async () => {
    setBusy(true);
    try {
      await (dialog === 'close' ? api.post('/accounting/period/close', { through: date, reason: reason || null }) : api.post('/accounting/period/reopen', { from: date, reason }));
      await Promise.all(['/accounting/period', '/accounting/settings'].map((k) => queryClient.invalidateQueries({ queryKey: [k] })));
      toast.success(dialog === 'close' ? t('period.closed') : t('period.reopened'));
      setDialog(null);
    } catch (e) {
      onError(e);
    } finally {
      setBusy(false);
    }
  };

  const columns: ColumnDef<Closure, unknown>[] = [
    { accessorKey: 'at', header: t('period.at'), cell: ({ row }) => <span className="whitespace-nowrap">{fmt.dateTime(row.original.at)}</span> },
    { accessorKey: 'action', header: t('period.action'), cell: ({ row }) => (
      <StatusBadge tone={row.original.action === 'Close' ? 'info' : 'warning'}>{t(`period.actions.${row.original.action}`)}</StatusBadge>
    ) },
    { id: 'dates', header: t('period.lockDate'), cell: ({ row }) => (
      <span className="tabular whitespace-nowrap" dir="ltr">{fmt.date(row.original.previousLockDate)} → {fmt.date(row.original.lockDate)}</span>
    ) },
    { accessorKey: 'userName', header: t('period.user'), cell: ({ row }) => row.original.userName ?? '—' },
    { accessorKey: 'reason', header: t('period.reason'), cell: ({ row }) => row.original.reason ?? '—' },
  ];

  return (
    <div className="flex flex-col gap-4">
      <Card>
        <CardHeader><CardTitle className="text-base">{t('period.title')}</CardTitle></CardHeader>
        <CardContent className="flex flex-col gap-3">
          <p className="text-muted-foreground text-sm">{t('period.hint')}</p>
          <div className="flex flex-wrap items-center gap-3">
            {data?.lockDate
              ? <StatusBadge tone="info"><Lock className="size-3" />{t('period.lockedUntil', { date: fmt.date(data.lockDate) })}</StatusBadge>
              : <StatusBadge tone="neutral"><LockOpen className="size-3" />{t('period.noLock')}</StatusBadge>}
            {can('Accounting.ClosePeriod') && <Button size="sm" onClick={() => open('close')}><Lock className="size-4" />{t('period.close')}</Button>}
            {can('Settings.ReopenPeriod') && data?.lockDate && <Button size="sm" variant="outline" onClick={() => open('reopen')}><LockOpen className="size-4" />{t('period.reopen')}</Button>}
          </div>
        </CardContent>
      </Card>
      <DataTable columns={columns} data={data?.history} loading={isLoading} searchable={false} empty={t('period.noHistory')} />

      <Dialog open={dialog !== null} onOpenChange={(o) => !o && setDialog(null)}>
        <DialogContent className="sm:max-w-md">
          <DialogHeader><DialogTitle>{dialog === 'close' ? t('period.closeTitle') : t('period.reopenTitle')}</DialogTitle></DialogHeader>
          <div className="flex flex-col gap-3">
            <p className="text-muted-foreground text-sm">{dialog === 'close' ? t('period.closeHint') : t('period.reopenHint')}</p>
            <div className="flex flex-col gap-2">
              <Label htmlFor="period-date">{dialog === 'close' ? t('period.through') : t('period.from')}</Label>
              <Input id="period-date" type="date" value={date} max={todayIso()} onChange={(e) => setDate(e.target.value)} />
            </div>
            <div className="flex flex-col gap-2">
              <Label htmlFor="period-reason">{t('period.reason')}{dialog === 'reopen' && <span aria-hidden className="text-destructive ms-0.5">*</span>}</Label>
              <Textarea id="period-reason" rows={2} value={reason} onChange={(e) => setReason(e.target.value)} />
            </div>
          </div>
          <DialogFooter>
            <Button variant="outline" onClick={() => setDialog(null)}>{tc('cancel')}</Button>
            <Button disabled={busy || !date || (dialog === 'reopen' && !reason.trim())} onClick={() => void submit()}>
              {busy && <Loader2 className="size-4 animate-spin" />}{dialog === 'close' ? t('period.close') : t('period.reopen')}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </div>
  );
}
