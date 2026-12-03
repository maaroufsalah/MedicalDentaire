'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { Pencil, Plus, Tag, Trash2, Warehouse } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useState } from 'react';
import { useFieldArray, useForm } from 'react-hook-form';
import { z } from 'zod';
import { StatusBadge } from '@/components/data/status-badge';
import { SelectField, SwitchField, TextField } from '@/components/forms/fields';
import { FormDialog } from '@/components/forms/form-dialog';
import { PageHeader } from '@/components/layout/page-header';
import { useWarehouses, type WarehouseDto } from '@/components/stock/use-warehouses';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Checkbox } from '@/components/ui/checkbox';
import { Dialog, DialogContent, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { Label } from '@/components/ui/label';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { useCrud } from '@/hooks/use-crud';
import { api } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';
import { useCan } from '@/lib/session';

const KINDS = ['Storage', 'Receiving', 'Quarantine', 'Shipping'] as const;
const schema = z.object({
  code: z.string().min(1, 'required'), name: z.string().min(1, 'required'), address: z.string().nullable().optional(), isDefault: z.boolean(),
  locations: z.array(z.object({ id: z.string().nullable().optional(), code: z.string().regex(/^[A-Za-z0-9._-]+$/, 'invalid'), name: z.string().nullable().optional(), kind: z.enum(KINDS), isDefault: z.boolean() })),
});
type Values = z.infer<typeof schema>;

export default function WarehousesPage() {
  const t = useTranslations('stock');
  const tc = useTranslations('common');
  const manage = useCan()('Stock.ManageWarehouses');
  const { warehouses } = useWarehouses();
  const { save, onError } = useCrud<Values>('/stock/warehouses');
  const [editing, setEditing] = useState<WarehouseDto | null | undefined>(undefined);
  const [labelling, setLabelling] = useState<WarehouseDto | null>(null);
  const form = useForm<Values>({ resolver: zodResolver(schema) });
  const locations = useFieldArray({ control: form.control, name: 'locations' });

  const open = (w: WarehouseDto | null) => {
    form.reset(w ?? { code: '', name: '', address: '', isDefault: false, locations: [{ code: 'STOCK', name: '', kind: 'Storage', isDefault: true }] });
    setEditing(w);
  };

  return (
    <>
      <PageHeader title={t('warehousesTitle')} description={t('warehousesHint')} actions={manage && <Button size="sm" onClick={() => open(null)}><Plus className="size-4" />{t('newWarehouse')}</Button>} />
      <div className="grid gap-4 md:grid-cols-2 xl:grid-cols-3">
        {warehouses.map((w) => (
          <Card key={w.id}>
            <CardHeader className="flex flex-row items-start justify-between gap-2">
              <div>
                <CardTitle className="flex items-center gap-2 text-base"><Warehouse className="text-brand size-4" />{w.name}</CardTitle>
                <p className="text-muted-foreground mt-1 text-xs">{w.code}{w.address && ` · ${w.address}`}</p>
              </div>
              <div className="flex items-center gap-1">
                {w.isDefault && <StatusBadge tone="info">{t('default')}</StatusBadge>}
                <Button variant="ghost" size="icon" className="size-8" onClick={() => setLabelling(w)} aria-label={t('locationLabels')} title={t('locationLabels')}><Tag className="size-4" /></Button>
                {manage && <Button variant="ghost" size="icon" className="size-8" onClick={() => open(w)} aria-label={tc('edit')}><Pencil className="size-4" /></Button>}
              </div>
            </CardHeader>
            <CardContent className="flex flex-wrap gap-1.5">
              {w.locations.map((l) => (
                <span key={l.id} className="bg-muted inline-flex items-center gap-1 rounded-md px-2 py-1 text-xs">
                  <span className="font-mono" dir="ltr">{l.code}</span>
                  {l.kind !== 'Storage' && <span className="text-muted-foreground">· {t(`kinds.${l.kind}`)}</span>}
                </span>
              ))}
            </CardContent>
          </Card>
        ))}
      </div>
      <FormDialog wide open={editing !== undefined} onOpenChange={(o) => !o && setEditing(undefined)} title={editing?.name ?? t('newWarehouse')} form={form}
        onSubmit={async (v) => { try { await save.mutateAsync({ id: editing?.id, body: v }); setEditing(undefined); } catch (e) { onError(e, form); } }}>
        <div className="grid gap-4 sm:grid-cols-3">
          <TextField control={form.control} name="code" required label={tc('code')} ltr />
          <TextField control={form.control} name="name" required label={tc('name')} className="sm:col-span-2" />
        </div>
        <TextField control={form.control} name="address" label={t('address')} />
        <SwitchField control={form.control} name="isDefault" label={t('defaultWarehouse')} />
        <div className="flex items-center justify-between">
          <span className="text-sm font-semibold">{t('locations')}</span>
          <Button type="button" variant="outline" size="sm" onClick={() => locations.append({ code: '', name: '', kind: 'Storage', isDefault: false })}><Plus className="size-4" />{tc('add')}</Button>
        </div>
        <div className="flex flex-col gap-2">
          {locations.fields.map((f, i) => (
            <div key={f.id} className="flex flex-wrap items-end gap-2 rounded-lg border p-2">
              <TextField control={form.control} name={`locations.${i}.code`} required label={tc('code')} ltr className="w-32" />
              <TextField control={form.control} name={`locations.${i}.name`} label={tc('name')} className="min-w-40 flex-1" />
              <SelectField control={form.control} name={`locations.${i}.kind`} label={t('kind')} className="w-40" options={KINDS.map((k) => ({ value: k, label: t(`kinds.${k}`) }))} />
              <Button type="button" variant="ghost" size="icon" className="text-destructive size-9" onClick={() => locations.remove(i)} aria-label={tc('delete')}><Trash2 className="size-4" /></Button>
            </div>
          ))}
        </div>
      </FormDialog>
      {labelling && <LocationLabelsDialog warehouse={labelling} onClose={() => setLabelling(null)} />}
    </>
  );
}

const FORMATS = ['A4Sheet24', 'Thermal50x30', 'Thermal40x25'] as const;

/** Shelf labels (Code-128 of the location code): scanning one in the count or receipt screen selects that location. */
function LocationLabelsDialog({ warehouse, onClose }: { warehouse: WarehouseDto; onClose: () => void }) {
  const t = useTranslations('stock');
  const tl = useTranslations('labels');
  const tc = useTranslations('common');
  const onError = useApiErrorHandler();
  const [selected, setSelected] = useState<string[]>(warehouse.locations.map((l) => l.id));
  const [format, setFormat] = useState<(typeof FORMATS)[number]>('A4Sheet24');
  const [busy, setBusy] = useState(false);
  const all = selected.length === warehouse.locations.length;
  const toggle = (id: string, on: boolean) => setSelected((s) => (on ? [...s, id] : s.filter((x) => x !== id)));

  const generate = async () => {
    const tab = window.open('', '_blank');
    setBusy(true);
    try {
      const blob = await api.post<Blob>(`/stock/warehouses/${warehouse.id}/location-labels`, { locationIds: selected, format });
      const url = URL.createObjectURL(blob);
      if (tab) tab.location.href = url;
      else window.location.assign(url);
      setTimeout(() => URL.revokeObjectURL(url), 60_000);
    } catch (e) {
      tab?.close();
      onError(e);
    } finally {
      setBusy(false);
    }
  };

  return (
    <Dialog open onOpenChange={(o) => !o && onClose()}>
      <DialogContent className="sm:max-w-md">
        <DialogHeader><DialogTitle>{t('locationLabels')} · {warehouse.name}</DialogTitle></DialogHeader>
        <p className="text-muted-foreground text-sm">{t('locationLabelsHint')}</p>
        <label className="flex items-center gap-2 text-sm font-medium">
          <Checkbox checked={all} onCheckedChange={(v) => setSelected(v === true ? warehouse.locations.map((l) => l.id) : [])} />{tc('all')}
        </label>
        <div className="flex max-h-64 flex-col gap-1.5 overflow-y-auto rounded-lg border p-2">
          {warehouse.locations.map((l) => (
            <label key={l.id} className="flex items-center gap-2 text-sm">
              <Checkbox checked={selected.includes(l.id)} onCheckedChange={(v) => toggle(l.id, v === true)} />
              <span className="font-mono" dir="ltr">{l.code}</span>
              {l.name && <span className="text-muted-foreground">· {l.name}</span>}
            </label>
          ))}
        </div>
        <div className="flex flex-col gap-1.5">
          <Label>{tl('format')}</Label>
          <Select value={format} onValueChange={(v) => setFormat(v as typeof format)}>
            <SelectTrigger><SelectValue /></SelectTrigger>
            <SelectContent>{FORMATS.map((f) => <SelectItem key={f} value={f}>{tl(`formats.${f}`)}</SelectItem>)}</SelectContent>
          </Select>
        </div>
        <DialogFooter>
          <Button variant="outline" onClick={onClose}>{tc('close')}</Button>
          <Button disabled={busy || selected.length === 0} onClick={() => void generate()}><Tag className="size-4" />{tl('pdf')}</Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
