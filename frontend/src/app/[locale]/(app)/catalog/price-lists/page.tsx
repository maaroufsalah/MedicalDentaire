'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useQuery } from '@tanstack/react-query';
import type { ColumnDef } from '@tanstack/react-table';
import { Pencil, Plus, Trash2 } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { z } from 'zod';
import { useConfirm } from '@/components/data/confirm';
import { DataTable } from '@/components/data/data-table';
import { StatusBadge } from '@/components/data/status-badge';
import { NumberField, RemoteSelectField, SwitchField, TextField } from '@/components/forms/fields';
import { FormDialog } from '@/components/forms/form-dialog';
import { PageHeader } from '@/components/layout/page-header';
import { Button } from '@/components/ui/button';
import { useCrud } from '@/hooks/use-crud';
import { useListParams } from '@/hooks/use-list-params';
import { api, type Paged } from '@/lib/api-client';
import { useFormat } from '@/lib/format';
import { useCan } from '@/lib/session';
import { cn } from '@/lib/utils';

type PriceList = { id: string; code: string; name: string; isDefault: boolean; itemCount: number };
type Item = { id: string; variantId: string; sku: string; variantName: string; priceHt: number; minQuantity: number; baseSalePrice: number };

const listSchema = z.object({ code: z.string().min(1, 'required'), name: z.string().min(1, 'required'), isDefault: z.boolean() });
const itemSchema = z.object({ variantId: z.string({ error: 'required' }).min(1, 'required'), priceHt: z.number({ error: 'number' }).min(0, 'nonNegative'), minQuantity: z.number({ error: 'number' }).positive('positive') });

export default function PriceListsPage() {
  const t = useTranslations('priceLists');
  const tc = useTranslations('common');
  const fmt = useFormat();
  const manage = useCan()('Catalog.ManagePrices');
  const confirm = useConfirm();
  const { data: lists = [] } = useQuery({ queryKey: ['/catalog/price-lists'], queryFn: () => api.get<PriceList[]>('/catalog/price-lists') });
  const [selected, setSelected] = useState<string | null>(null);
  const current = lists.find((l) => l.id === selected) ?? lists[0];
  const listCrud = useCrud<z.infer<typeof listSchema>>('/catalog/price-lists');
  const [editingList, setEditingList] = useState<PriceList | null | undefined>(undefined);
  const listForm = useForm({ resolver: zodResolver(listSchema) });

  const itemsEndpoint = current ? `/catalog/price-lists/${current.id}/items` : '';
  const [params, setParams] = useListParams();
  const { data: items, isLoading } = useQuery({ queryKey: [itemsEndpoint, params], queryFn: () => api.get<Paged<Item>>(itemsEndpoint, params), enabled: !!current });
  const itemCrud = useCrud<z.infer<typeof itemSchema>>(itemsEndpoint, [itemsEndpoint, '/catalog/price-lists']);
  const [editingItem, setEditingItem] = useState<Item | null | undefined>(undefined);
  const itemForm = useForm({ resolver: zodResolver(itemSchema) });

  const columns: ColumnDef<Item, unknown>[] = [
    { accessorKey: 'variantName', header: t('product'), cell: ({ row }) => (
      <div><div>{row.original.variantName}</div><div className="text-muted-foreground font-mono text-xs" dir="ltr">{row.original.sku}</div></div>
    ) },
    { accessorKey: 'minQuantity', header: t('fromQty'), meta: { align: 'end' }, cell: ({ row }) => fmt.qty(row.original.minQuantity) },
    { accessorKey: 'baseSalePrice', header: t('basePrice'), meta: { align: 'end' }, cell: ({ row }) => fmt.amount(row.original.baseSalePrice) },
    { accessorKey: 'priceHt', header: t('priceHt'), meta: { align: 'end' }, cell: ({ row }) => <span className="font-medium">{fmt.amount(row.original.priceHt)}</span> },
    { id: 'disc', header: t('discount'), meta: { align: 'end' }, cell: ({ row }) => row.original.baseSalePrice > 0
      ? fmt.percent((1 - row.original.priceHt / row.original.baseSalePrice) * 100) : '—' },
    { id: 'a', header: '', cell: ({ row }) => manage && (
      <div className="flex justify-end gap-1">
        <Button variant="ghost" size="icon" className="size-8" onClick={() => { itemForm.reset(row.original); setEditingItem(row.original); }} aria-label={tc('edit')}><Pencil className="size-4" /></Button>
        <Button variant="ghost" size="icon" className="text-destructive size-8" aria-label={tc('delete')}
          onClick={async () => { if (await confirm({ title: tc('confirmDelete'), destructive: true })) itemCrud.remove.mutate(row.original.id); }}><Trash2 className="size-4" /></Button>
      </div>
    ) },
  ];

  return (
    <>
      <PageHeader title={t('title')} description={t('hint')} actions={manage && (
        <Button size="sm" variant="outline" onClick={() => { listForm.reset({ code: '', name: '', isDefault: false }); setEditingList(null); }}><Plus className="size-4" />{t('newList')}</Button>
      )} />
      <div className="grid gap-4 lg:grid-cols-[260px_1fr]">
        <div className="bg-card flex flex-col gap-1 rounded-xl border p-2">
          {lists.map((l) => (
            <div key={l.id} className={cn('group flex items-center justify-between gap-2 rounded-md px-3 py-2 text-sm', current?.id === l.id ? 'bg-primary-subtle text-accent-foreground' : 'hover:bg-muted')}>
              <button type="button" className="flex-1 text-start" onClick={() => setSelected(l.id)}>
                <div className="font-medium">{l.name}</div>
                <div className="text-muted-foreground text-xs">{l.code} · {t('items', { count: l.itemCount })}</div>
              </button>
              {l.isDefault && <StatusBadge tone="info">{t('default')}</StatusBadge>}
              {manage && <Button variant="ghost" size="icon" className="size-7 opacity-0 group-hover:opacity-100" onClick={() => { listForm.reset(l); setEditingList(l); }} aria-label={tc('edit')}><Pencil className="size-3.5" /></Button>}
            </div>
          ))}
        </div>
        {current && (
          <DataTable columns={columns} data={items} loading={isLoading} params={params} onParams={setParams}
            toolbar={manage && <Button size="sm" className="ms-auto" onClick={() => { itemForm.reset({ variantId: '', priceHt: 0, minQuantity: 1 }); setEditingItem(null); }}><Plus className="size-4" />{t('addPrice')}</Button>} />
        )}
      </div>
      <FormDialog open={editingList !== undefined} onOpenChange={(o) => !o && setEditingList(undefined)} title={editingList?.name ?? t('newList')} form={listForm}
        onSubmit={async (v) => { try { await listCrud.save.mutateAsync({ id: editingList?.id, body: v }); setEditingList(undefined); } catch (e) { listCrud.onError(e, listForm); } }}>
        <TextField control={listForm.control} name="code" required label={tc('code')} ltr />
        <TextField control={listForm.control} name="name" required label={tc('name')} />
        <SwitchField control={listForm.control} name="isDefault" label={t('default')} />
      </FormDialog>
      <FormDialog open={editingItem !== undefined} onOpenChange={(o) => !o && setEditingItem(undefined)} title={t('addPrice')} form={itemForm}
        onSubmit={async (v) => { try { await itemCrud.save.mutateAsync({ id: editingItem?.id, body: v }); setEditingItem(undefined); } catch (e) { itemCrud.onError(e, itemForm); } }}>
        <RemoteSelectField control={itemForm.control} name="variantId" required label={t('product')} endpoint="/catalog/variants" initialLabel={editingItem?.variantName}
          toLabel={(r) => `${r.name} · ${r.sku}`} />
        <div className="grid grid-cols-2 gap-4">
          <NumberField control={itemForm.control} name="priceHt" required label={t('priceHt')} />
          <NumberField control={itemForm.control} name="minQuantity" label={t('fromQty')} />
        </div>
      </FormDialog>
    </>
  );
}
