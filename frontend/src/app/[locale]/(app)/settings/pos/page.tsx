'use client';

import { useQuery, useQueryClient } from '@tanstack/react-query';
import { Loader2 } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useState } from 'react';
import { toast } from 'sonner';
import { StateMessage } from '@/components/data/query-state';
import { PageHeader } from '@/components/layout/page-header';
import { PermissionGate } from '@/components/layout/permission-gate';
import { ALL_METHODS, parseAmount, type PayMethod, type PosSettings, type TicketWidth } from '@/components/pos/types';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Checkbox } from '@/components/ui/checkbox';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Skeleton } from '@/components/ui/skeleton';
import { Switch } from '@/components/ui/switch';
import { Textarea } from '@/components/ui/textarea';
import { api, type Paged } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';
import { useCan } from '@/lib/session';

type Category = { id: string; name: string };
const MAX_QUICK = 8;

/** Paramètres → Caisse: payment modes, quick amounts, categories shown on the till, ticket printing. */
export default function PosSettingsPage() {
  const t = useTranslations('posSettings');
  return (
    <PermissionGate permission="Settings.View">
      <PageHeader title={t('title')} description={t('hint')} />
      <PosSettingsForm />
    </PermissionGate>
  );
}

function PosSettingsForm() {
  const tc = useTranslations('common');
  const query = useQuery({ queryKey: ['/settings/pos'], queryFn: () => api.get<PosSettings>('/settings/pos') });
  if (query.isLoading) return <Skeleton className="h-96 w-full" />;
  if (query.isError || !query.data) return <StateMessage title={tc('loadError')} onRetry={() => void query.refetch()} />;
  return <PosSettingsEditor initial={query.data} />;
}

function PosSettingsEditor({ initial }: { initial: PosSettings }) {
  const t = useTranslations('posSettings');
  const tc = useTranslations('common');
  const tp = useTranslations('payments');
  const can = useCan();
  const readOnly = !can('Settings.Manage');
  const onError = useApiErrorHandler();
  const queryClient = useQueryClient();
  const categories = useQuery({
    queryKey: ['/catalog/categories', 'pos-settings'],
    queryFn: () => api.get<Paged<Category>>('/catalog/categories', { page: 1, pageSize: 200 }),
    enabled: can('Catalog.View'),
  });
  const [value, setValue] = useState<PosSettings>(initial);
  const [amounts, setAmounts] = useState(() => initial.quickAmounts.join(' ; '));
  const [busy, setBusy] = useState(false);

  const parsedAmounts = amounts.split(/[;\s]+/).map((a) => a.trim()).filter(Boolean).map(parseAmount);
  const amountsValid = parsedAmounts.length <= MAX_QUICK && parsedAmounts.every((a) => a > 0 && a <= 1_000_000);
  const canSave = !readOnly && !busy && value.paymentMethods.length > 0 && amountsValid;

  const toggleMethod = (m: PayMethod, on: boolean) =>
    setValue({ ...value, paymentMethods: on ? ALL_METHODS.filter((x) => x === m || value.paymentMethods.includes(x)) : value.paymentMethods.filter((x) => x !== m) });
  const toggleCategory = (id: string, on: boolean) =>
    setValue({ ...value, categoryIds: on ? [...value.categoryIds, id] : value.categoryIds.filter((x) => x !== id) });

  const save = async () => {
    if (!canSave) return;
    setBusy(true);
    try {
      const saved = await api.put<PosSettings>('/settings/pos', { ...value, quickAmounts: parsedAmounts, ticketFooter: value.ticketFooter?.trim() || null });
      queryClient.setQueryData(['/settings/pos'], saved);
      await queryClient.invalidateQueries({ queryKey: ['/cash/pos'] });
      toast.success(tc('saved'));
    } catch (e) {
      onError(e);
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="grid gap-4 lg:grid-cols-2">
      <Card>
        <CardHeader><CardTitle className="text-base">{t('payment.title')}</CardTitle></CardHeader>
        <CardContent className="flex flex-col gap-4">
          <fieldset className="flex flex-col gap-2">
            <legend className="mb-2 text-sm font-medium">{t('payment.methods')}</legend>
            {ALL_METHODS.map((m) => (
              <label key={m} className="flex items-center gap-2 text-sm">
                <Checkbox checked={value.paymentMethods.includes(m)} disabled={readOnly} onCheckedChange={(c) => toggleMethod(m, c === true)} />
                {tp(`methods.${m}`)}
              </label>
            ))}
            {value.paymentMethods.length === 0 && <p className="text-destructive text-xs">{t('payment.methodsRequired')}</p>}
          </fieldset>
          <div className="flex flex-col gap-1.5">
            <Label htmlFor="pos-quick">{t('payment.quickAmounts')}</Label>
            <Input id="pos-quick" dir="ltr" inputMode="decimal" disabled={readOnly} value={amounts} onChange={(e) => setAmounts(e.target.value)} aria-invalid={!amountsValid} />
            <p className={amountsValid ? 'text-muted-foreground text-xs' : 'text-destructive text-xs'}>{t('payment.quickAmountsHint', { max: MAX_QUICK })}</p>
          </div>
        </CardContent>
      </Card>

      <Card>
        <CardHeader><CardTitle className="text-base">{t('printing.title')}</CardTitle></CardHeader>
        <CardContent className="flex flex-col gap-4">
          <div className="flex items-center gap-3">
            <Switch id="pos-autoprint" checked={value.autoPrint} disabled={readOnly} onCheckedChange={(c) => setValue({ ...value, autoPrint: c })} />
            <Label htmlFor="pos-autoprint" className="flex flex-col items-start gap-0.5">
              <span>{t('printing.autoPrint')}</span><span className="text-muted-foreground text-xs font-normal">{t('printing.autoPrintHint')}</span>
            </Label>
          </div>
          <fieldset className="flex flex-col gap-2">
            <legend className="mb-2 text-sm font-medium">{t('printing.width')}</legend>
            <div className="flex gap-2" role="radiogroup" aria-label={t('printing.width')}>
              {(['Mm80', 'Mm58'] as TicketWidth[]).map((w) => (
                <Button key={w} type="button" role="radio" aria-checked={value.ticketWidth === w} variant={value.ticketWidth === w ? 'default' : 'outline'} disabled={readOnly}
                  onClick={() => setValue({ ...value, ticketWidth: w })}>{t(`printing.widths.${w}`)}</Button>
              ))}
            </div>
          </fieldset>
          <div className="flex flex-col gap-1.5">
            <Label htmlFor="pos-footer">{t('printing.footer')}</Label>
            <Textarea id="pos-footer" rows={3} maxLength={300} disabled={readOnly} value={value.ticketFooter ?? ''} onChange={(e) => setValue({ ...value, ticketFooter: e.target.value })} />
            <p className="text-muted-foreground text-xs">{t('printing.footerHint')}</p>
          </div>
        </CardContent>
      </Card>

      <Card className="lg:col-span-2">
        <CardHeader><CardTitle className="text-base">{t('categories.title')}</CardTitle></CardHeader>
        <CardContent className="flex flex-col gap-3">
          <p className="text-muted-foreground text-sm">{t('categories.hint')}</p>
          {categories.isLoading ? <Skeleton className="h-24 w-full" /> : (
            <div className="grid gap-2 sm:grid-cols-2 lg:grid-cols-4">
              {(categories.data?.items ?? []).map((c) => (
                <label key={c.id} className="flex items-center gap-2 text-sm">
                  <Checkbox checked={value.categoryIds.includes(c.id)} disabled={readOnly} onCheckedChange={(on) => toggleCategory(c.id, on === true)} />
                  <bdi>{c.name}</bdi>
                </label>
              ))}
            </div>
          )}
        </CardContent>
      </Card>

      {!readOnly && (
        <div className="flex justify-end lg:col-span-2">
          <Button disabled={!canSave} onClick={() => void save()}>{busy && <Loader2 className="size-4 animate-spin" />}{tc('save')}</Button>
        </div>
      )}
    </div>
  );
}
