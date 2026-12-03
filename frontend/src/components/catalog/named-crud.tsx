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
import { RemoteSelectField, TextField } from '@/components/forms/fields';
import { FormDialog } from '@/components/forms/form-dialog';
import { Button } from '@/components/ui/button';
import { useCrud } from '@/hooks/use-crud';
import { useListParams } from '@/hooks/use-list-params';
import { api, type Paged } from '@/lib/api-client';
import { useCan } from '@/lib/session';

export type NamedRow = { id: string; name: string; code?: string | null; nameAr?: string | null; parentId?: string | null; parentName?: string | null };

const schema = z.object({
  name: z.string().trim().min(1, 'required'),
  code: z.string().trim().optional().nullable(),
  nameAr: z.string().trim().optional().nullable(),
  parentId: z.string().optional().nullable(),
});
type Values = z.infer<typeof schema>;

/** List + create/edit dialog shared by units, brands and categories. */
export function NamedCrud({ kind }: { kind: 'units' | 'brands' | 'categories' }) {
  const t = useTranslations('catalog');
  const tc = useTranslations('common');
  const can = useCan();
  const confirm = useConfirm();
  const endpoint = `/catalog/${kind}`;
  const [params, setParams] = useListParams();
  const { data, isLoading } = useQuery({ queryKey: [endpoint, params], queryFn: () => api.get<Paged<NamedRow>>(endpoint, params) });
  const { save, remove, onError } = useCrud<Values>(endpoint);
  const [editing, setEditing] = useState<NamedRow | null | undefined>(undefined);
  const form = useForm<Values>({ resolver: zodResolver(schema) });
  const manage = can('Catalog.Manage');

  const open = (row: NamedRow | null) => {
    form.reset({ name: row?.name ?? '', code: row?.code ?? '', nameAr: row?.nameAr ?? '', parentId: row?.parentId ?? null });
    setEditing(row);
  };

  const columns: ColumnDef<NamedRow, unknown>[] = [
    ...(kind === 'units' ? [{ accessorKey: 'code', header: tc('code'), cell: ({ row }) => <span className="font-mono text-xs" dir="ltr">{row.original.code}</span> } as ColumnDef<NamedRow, unknown>] : []),
    { accessorKey: 'name', header: tc('name'), meta: { sortKey: 'name' } },
    ...(kind === 'categories'
      ? [
          { accessorKey: 'nameAr', header: t('nameAr'), cell: ({ row }) => <span lang="ar">{row.original.nameAr}</span> },
          { accessorKey: 'parentName', header: t('parent') },
        ] as ColumnDef<NamedRow, unknown>[]
      : []),
    {
      id: 'actions',
      header: '',
      meta: { align: 'end' },
      cell: ({ row }) => manage && (
        <div className="flex justify-end gap-1">
          <Button variant="ghost" size="icon" className="size-8" onClick={() => open(row.original)} aria-label={tc('edit')}><Pencil className="size-4" /></Button>
          <Button variant="ghost" size="icon" className="text-destructive size-8" aria-label={tc('delete')}
            onClick={async () => { if (await confirm({ title: tc('confirmDelete'), destructive: true, confirmLabel: tc('delete') })) remove.mutate(row.original.id); }}>
            <Trash2 className="size-4" />
          </Button>
        </div>
      ),
    },
  ];

  return (
    <>
      <DataTable columns={columns} data={data} loading={isLoading} params={params} onParams={setParams}
        toolbar={manage && <Button size="sm" className="ms-auto" onClick={() => open(null)}><Plus className="size-4" />{tc('add')}</Button>} />
      <FormDialog open={editing !== undefined} onOpenChange={(o) => !o && setEditing(undefined)} title={editing ? tc('edit') : t(`new.${kind}`)} form={form}
        onSubmit={async (values) => {
          try {
            await save.mutateAsync({ id: editing?.id, body: values });
            setEditing(undefined);
          } catch (e) {
            onError(e, form);
          }
        }}>
        {kind === 'units' && <TextField control={form.control} name="code" label={tc('code')} ltr autoFocus />}
        <TextField control={form.control} name="name" required label={tc('name')} autoFocus={kind !== 'units'} />
        {kind === 'categories' && (
          <>
            <TextField control={form.control} name="nameAr" label={t('nameAr')} />
            <RemoteSelectField control={form.control} name="parentId" label={t('parent')} endpoint="/catalog/categories"
              toLabel={(r) => String(r.name)} initialLabel={editing?.parentName} />
          </>
        )}
      </FormDialog>
    </>
  );
}
