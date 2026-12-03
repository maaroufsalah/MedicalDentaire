'use client';

import { useQuery, useQueryClient } from '@tanstack/react-query';
import type { ColumnDef } from '@tanstack/react-table';
import { Loader2, Pencil, Plus, Save, Trash2 } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useState } from 'react';
import { toast } from 'sonner';
import { useConfirm } from '@/components/data/confirm';
import { DataTable } from '@/components/data/data-table';
import { StatusBadge } from '@/components/data/status-badge';
import { FieldLabel, parseAmount } from '@/components/deliveries/shared';
import type { Carrier, DeliverySettings } from '@/components/deliveries/types';
import { RemoteSelect } from '@/components/forms/fields';
import { PageHeader } from '@/components/layout/page-header';
import { PermissionGate } from '@/components/layout/permission-gate';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Dialog, DialogContent, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Skeleton } from '@/components/ui/skeleton';
import { Switch } from '@/components/ui/switch';
import { useListParams } from '@/hooks/use-list-params';
import { api, type Paged } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';
import { useFormat } from '@/lib/format';
import { useCan } from '@/lib/session';

export default function CarriersPage() {
  return (
    <PermissionGate permission="Deliveries.View">
      <Carriers />
      <SettingsCard />
    </PermissionGate>
  );
}

function Carriers() {
  const t = useTranslations('deliveries.carriers');
  const tc = useTranslations('common');
  const fmt = useFormat();
  const manage = useCan()('Deliveries.Manage');
  const confirm = useConfirm();
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const [params, setParams] = useListParams();
  const [editing, setEditing] = useState<Carrier | null | undefined>(undefined);
  const { data, isLoading, isError, refetch } = useQuery({
    queryKey: ['/deliveries/carriers', params],
    queryFn: () => api.get<Paged<Carrier>>('/deliveries/carriers', params),
  });

  const remove = async (c: Carrier) => {
    if (!(await confirm({ title: t('confirmDelete'), description: c.name, destructive: true, confirmLabel: tc('delete') }))) return;
    try {
      await api.delete(`/deliveries/carriers/${c.id}`);
      await queryClient.invalidateQueries({ queryKey: ['/deliveries/carriers'] });
      toast.success(tc('deleted'));
    } catch (e) {
      onError(e);
    }
  };

  const columns: ColumnDef<Carrier, unknown>[] = [
    { accessorKey: 'name', header: t('name'), cell: ({ row }) => <span className="font-medium">{row.original.name}</span> },
    { accessorKey: 'phone', header: t('phone'), cell: ({ row }) => <span dir="ltr">{row.original.phone ?? '—'}</span> },
    { accessorKey: 'defaultFee', header: t('defaultFee'), meta: { align: 'end' }, cell: ({ row }) => fmt.amount(row.original.defaultFee) },
    {
      id: 'cod', header: t('cod'),
      cell: ({ row }) => {
        const c = row.original;
        return (
          <span className="tabular text-sm" dir="ltr">
            {fmt.percent(c.codCommissionPercent)} + {fmt.amount(c.codCommissionFixed)} · min {fmt.amount(c.codCommissionMin)}
          </span>
        );
      },
    },
    { accessorKey: 'adapterKey', header: t('adapter'), cell: ({ row }) => <AdapterLabel adapterKey={row.original.adapterKey} /> },
    { accessorKey: 'isActive', header: tc('status'), cell: ({ row }) => <StatusBadge tone={row.original.isActive ? 'success' : 'neutral'}>{row.original.isActive ? tc('active') : tc('inactive')}</StatusBadge> },
    ...(manage ? [{
      id: 'actions', header: '', meta: { align: 'end' },
      cell: ({ row }) => (
        <div className="flex justify-end gap-1">
          <Button variant="ghost" size="icon-sm" onClick={(e) => { e.stopPropagation(); setEditing(row.original); }} aria-label={tc('edit')}><Pencil className="size-4" /></Button>
          <Button variant="ghost" size="icon-sm" className="text-destructive" onClick={(e) => { e.stopPropagation(); void remove(row.original); }} aria-label={tc('delete')}><Trash2 className="size-4" /></Button>
        </div>
      ),
    } as ColumnDef<Carrier, unknown>] : []),
  ];

  return (
    <>
      <PageHeader title={t('title')} description={t('hint')} actions={manage && <Button size="sm" onClick={() => setEditing(null)}><Plus className="size-4" />{t('new')}</Button>} />
      <DataTable columns={columns} data={data} loading={isLoading} error={isError} onRetry={() => void refetch()} empty={t('empty')} params={params} onParams={setParams}
        onRowClick={manage ? (c) => setEditing(c) : undefined} />
      {editing !== undefined && <CarrierDialog carrier={editing} onClose={() => setEditing(undefined)} />}
    </>
  );
}

function AdapterLabel({ adapterKey }: { adapterKey: string }) {
  const t = useTranslations('deliveries.carriers.adapters');
  return <>{t.has(adapterKey) ? t(adapterKey) : adapterKey}</>;
}

function CarrierDialog({ carrier, onClose }: { carrier: Carrier | null; onClose: () => void }) {
  const t = useTranslations('deliveries.carriers');
  const tc = useTranslations('common');
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const adapters = useQuery({ queryKey: ['/deliveries/carrier-adapters'], queryFn: () => api.get<string[]>('/deliveries/carrier-adapters'), staleTime: 5 * 60_000 });
  const [v, setV] = useState({
    name: carrier?.name ?? '', phone: carrier?.phone ?? '', trackingUrlTemplate: carrier?.trackingUrlTemplate ?? '', defaultFee: String(carrier?.defaultFee ?? 0),
    codCommissionPercent: String(carrier?.codCommissionPercent ?? 0), codCommissionFixed: String(carrier?.codCommissionFixed ?? 0),
    codCommissionMin: String(carrier?.codCommissionMin ?? 0), adapterKey: carrier?.adapterKey ?? 'manual', isActive: carrier?.isActive ?? true,
  });
  const [busy, setBusy] = useState(false);
  const set = (patch: Partial<typeof v>) => setV((x) => ({ ...x, ...patch }));
  const num = (s: string) => (s.trim() === '' ? 0 : parseAmount(s));
  const numbers = { defaultFee: num(v.defaultFee), codCommissionPercent: num(v.codCommissionPercent), codCommissionFixed: num(v.codCommissionFixed), codCommissionMin: num(v.codCommissionMin) };
  const valid = v.name.trim() !== '' && Object.values(numbers).every((n) => Number.isFinite(n) && n >= 0) && numbers.codCommissionPercent <= 100;

  const save = async () => {
    setBusy(true);
    try {
      const body = { name: v.name.trim(), phone: v.phone.trim() || null, trackingUrlTemplate: v.trackingUrlTemplate.trim() || null, ...numbers, adapterKey: v.adapterKey, isActive: v.isActive };
      if (carrier) await api.put(`/deliveries/carriers/${carrier.id}`, body);
      else await api.post('/deliveries/carriers', body);
      await queryClient.invalidateQueries({ queryKey: ['/deliveries/carriers'] });
      toast.success(tc('saved'));
      onClose();
    } catch (e) {
      onError(e);
      setBusy(false);
    }
  };

  const numberInput = (key: 'defaultFee' | 'codCommissionPercent' | 'codCommissionFixed' | 'codCommissionMin', label: string) => (
    <div className="flex flex-col gap-2">
      <FieldLabel htmlFor={`car-${key}`}>{label}</FieldLabel>
      <Input id={`car-${key}`} className="tabular text-end" dir="ltr" inputMode="decimal" value={v[key]} onChange={(e) => set({ [key]: e.target.value })} />
    </div>
  );

  return (
    <Dialog open onOpenChange={(o) => !o && onClose()}>
      <DialogContent className="max-h-[90dvh] overflow-y-auto sm:max-w-lg">
        <DialogHeader><DialogTitle>{carrier ? carrier.name : t('new')}</DialogTitle></DialogHeader>
        <div className="grid gap-4 sm:grid-cols-2">
          <div className="flex flex-col gap-2">
            <FieldLabel htmlFor="car-name" required>{t('name')}</FieldLabel>
            <Input id="car-name" maxLength={120} value={v.name} onChange={(e) => set({ name: e.target.value })} autoFocus />
          </div>
          <div className="flex flex-col gap-2">
            <FieldLabel htmlFor="car-phone">{t('phone')}</FieldLabel>
            <Input id="car-phone" type="tel" dir="ltr" maxLength={40} value={v.phone} onChange={(e) => set({ phone: e.target.value })} />
          </div>
          <div className="flex flex-col gap-2 sm:col-span-2">
            <FieldLabel htmlFor="car-url">{t('trackingUrl')}</FieldLabel>
            <Input id="car-url" dir="ltr" maxLength={300} placeholder="https://…/{tracking}" value={v.trackingUrlTemplate} onChange={(e) => set({ trackingUrlTemplate: e.target.value })} />
            <span className="text-muted-foreground text-xs">{t('trackingUrlHint', { token: '{tracking}' })}</span>
          </div>
          {numberInput('defaultFee', t('defaultFee'))}
          <div className="flex flex-col gap-2">
            <FieldLabel>{t('adapter')}</FieldLabel>
            <Select value={v.adapterKey} onValueChange={(k) => set({ adapterKey: k })}>
              <SelectTrigger className="w-full"><SelectValue /></SelectTrigger>
              <SelectContent>
                {(adapters.data ?? [v.adapterKey]).map((k) => <SelectItem key={k} value={k}><AdapterLabel adapterKey={k} /></SelectItem>)}
              </SelectContent>
            </Select>
          </div>
          <fieldset className="grid gap-4 rounded-lg border p-3 sm:col-span-2 sm:grid-cols-3">
            <legend className="px-1 text-sm font-medium">{t('cod')}</legend>
            {numberInput('codCommissionPercent', t('codPercent'))}
            {numberInput('codCommissionFixed', t('codFixed'))}
            {numberInput('codCommissionMin', t('codMin'))}
          </fieldset>
          <label className="flex items-center gap-3 text-sm sm:col-span-2"><Switch checked={v.isActive} onCheckedChange={(c) => set({ isActive: c })} />{t('active')}</label>
        </div>
        <DialogFooter>
          <Button variant="outline" onClick={onClose}>{tc('cancel')}</Button>
          <Button disabled={busy || !valid} onClick={() => void save()}>{busy && <Loader2 className="size-4 animate-spin" />}{tc('save')}</Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}

/** The catalogue item put on invoices when a delivery fee is billed to the customer. */
function SettingsCard() {
  const t = useTranslations('deliveries.carriers');
  const tc = useTranslations('common');
  const manage = useCan()('Deliveries.Manage');
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const query = useQuery({ queryKey: ['/deliveries/settings'], queryFn: () => api.get<DeliverySettings>('/deliveries/settings') });
  const [variantId, setVariantId] = useState<string | null | undefined>(undefined);
  const [busy, setBusy] = useState(false);
  const current = variantId === undefined ? (query.data?.feeVariantId ?? null) : variantId;

  const save = async () => {
    setBusy(true);
    try {
      queryClient.setQueryData(['/deliveries/settings'], await api.put<DeliverySettings>('/deliveries/settings', { feeVariantId: current }));
      setVariantId(undefined);
      toast.success(tc('saved'));
    } catch (e) {
      onError(e);
    } finally {
      setBusy(false);
    }
  };

  return (
    <Card className="mt-4">
      <CardHeader>
        <CardTitle className="text-base">{t('settings')}</CardTitle>
        <CardDescription>{t('feeItemHint')}</CardDescription>
      </CardHeader>
      <CardContent>
        {query.isError ? (
          <div className="text-sm" role="alert"><span className="text-destructive">{tc('loadError')}</span><Button variant="link" size="sm" onClick={() => void query.refetch()}>{tc('retry')}</Button></div>
        ) : !query.data ? <Skeleton className="h-9 w-80" /> : (
          <div className="flex flex-wrap items-end gap-3">
            <div className="flex w-full max-w-md flex-col gap-2">
              <FieldLabel>{t('feeItem')}</FieldLabel>
              <RemoteSelect endpoint="/catalog/variants" value={current} disabled={!manage} toLabel={(r) => `${r.name} · ${r.sku}`}
                initialLabel={query.data.feeVariantName ? `${query.data.feeVariantName} · ${query.data.feeVariantSku}` : null} onChange={(id) => setVariantId(id)} />
            </div>
            {manage && <Button disabled={busy || variantId === undefined} onClick={() => void save()}><Save className="size-4" />{tc('save')}</Button>}
          </div>
        )}
      </CardContent>
    </Card>
  );
}
