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
import { NumberField, SwitchField, TextField } from '@/components/forms/fields';
import { FormDialog } from '@/components/forms/form-dialog';
import { PageHeader } from '@/components/layout/page-header';
import { Button } from '@/components/ui/button';
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { useCrud } from '@/hooks/use-crud';
import { api } from '@/lib/api-client';
import { useFormat } from '@/lib/format';
import { useCan } from '@/lib/session';

type TaxRate = { id: string; code: string; name: string; rate: number; isDefault: boolean; isActive: boolean };
type Term = { id: string; name: string; days: number; endOfMonth: boolean };
type Sequence = { id: string; documentType: string; year: number; prefix: string; nextNumber: number; padding: number; preview: string };

export default function TaxesPage() {
  const t = useTranslations('settings.taxes');
  return (
    <>
      <PageHeader title={t('title')} description={t('hint')} />
      <Tabs defaultValue="vat">
        <TabsList>
          <TabsTrigger value="vat">{t('tabs.vat')}</TabsTrigger>
          <TabsTrigger value="terms">{t('tabs.terms')}</TabsTrigger>
          <TabsTrigger value="sequences">{t('tabs.sequences')}</TabsTrigger>
        </TabsList>
        <TabsContent value="vat"><TaxRates /></TabsContent>
        <TabsContent value="terms"><Terms /></TabsContent>
        <TabsContent value="sequences"><Sequences /></TabsContent>
      </Tabs>
    </>
  );
}

function RowActions({ onEdit, onDelete }: { onEdit: () => void; onDelete?: () => void }) {
  const tc = useTranslations('common');
  return (
    <div className="flex justify-end gap-1">
      <Button variant="ghost" size="icon" className="size-8" onClick={onEdit} aria-label={tc('edit')}><Pencil className="size-4" /></Button>
      {onDelete && <Button variant="ghost" size="icon" className="text-destructive size-8" onClick={onDelete} aria-label={tc('delete')}><Trash2 className="size-4" /></Button>}
    </div>
  );
}

const taxSchema = z.object({ code: z.string().min(1, 'required'), name: z.string().min(1, 'required'), rate: z.number({ error: 'number' }).min(0, 'percent').max(100, 'percent'), isDefault: z.boolean(), isActive: z.boolean() });

function TaxRates() {
  const t = useTranslations('settings.taxes');
  const tc = useTranslations('common');
  const fmt = useFormat();
  const manage = useCan()('Settings.Manage');
  const confirm = useConfirm();
  const { data, isLoading } = useQuery({ queryKey: ['/settings/tax-rates'], queryFn: () => api.get<TaxRate[]>('/settings/tax-rates') });
  const { save, remove, onError } = useCrud<z.infer<typeof taxSchema>>('/settings/tax-rates');
  const [editing, setEditing] = useState<TaxRate | null | undefined>(undefined);
  const form = useForm({ resolver: zodResolver(taxSchema) });
  const open = (row: TaxRate | null) => { form.reset(row ?? { code: '', name: '', rate: 20, isDefault: false, isActive: true }); setEditing(row); };

  const columns: ColumnDef<TaxRate, unknown>[] = [
    { accessorKey: 'code', header: tc('code'), cell: ({ row }) => <span className="font-mono text-xs" dir="ltr">{row.original.code}</span> },
    { accessorKey: 'name', header: tc('name') },
    { accessorKey: 'rate', header: t('rate'), meta: { align: 'end' }, cell: ({ row }) => fmt.percent(row.original.rate) },
    { id: 'flags', header: tc('status'), cell: ({ row }) => (
      <div className="flex gap-1">
        {row.original.isDefault && <StatusBadge tone="info">{t('default')}</StatusBadge>}
        <StatusBadge tone={row.original.isActive ? 'success' : 'neutral'}>{row.original.isActive ? tc('active') : tc('inactive')}</StatusBadge>
      </div>
    ) },
    { id: 'a', header: '', cell: ({ row }) => manage && <RowActions onEdit={() => open(row.original)}
      onDelete={async () => { if (await confirm({ title: tc('confirmDelete'), destructive: true })) remove.mutate(row.original.id); }} /> },
  ];

  return (
    <>
      <DataTable columns={columns} data={data} loading={isLoading} toolbar={manage && <Button size="sm" className="ms-auto" onClick={() => open(null)}><Plus className="size-4" />{tc('add')}</Button>} />
      <FormDialog open={editing !== undefined} onOpenChange={(o) => !o && setEditing(undefined)} title={t('vatRate')} form={form}
        onSubmit={async (v) => { try { await save.mutateAsync({ id: editing?.id, body: v }); setEditing(undefined); } catch (e) { onError(e, form); } }}>
        <div className="grid grid-cols-2 gap-4">
          <TextField control={form.control} name="code" required label={tc('code')} ltr />
          <NumberField control={form.control} name="rate" required label={t('rate')} />
        </div>
        <TextField control={form.control} name="name" required label={tc('name')} />
        <SwitchField control={form.control} name="isDefault" label={t('default')} />
        <SwitchField control={form.control} name="isActive" label={tc('active')} />
      </FormDialog>
    </>
  );
}

const termSchema = z.object({ name: z.string().min(1, 'required'), days: z.number({ error: "number" }).int().min(0).max(365), endOfMonth: z.boolean() });

function Terms() {
  const t = useTranslations('settings.taxes');
  const tc = useTranslations('common');
  const manage = useCan()('Settings.Manage');
  const confirm = useConfirm();
  const { data, isLoading } = useQuery({ queryKey: ['/settings/payment-terms'], queryFn: () => api.get<Term[]>('/settings/payment-terms') });
  const { save, remove, onError } = useCrud<z.infer<typeof termSchema>>('/settings/payment-terms');
  const [editing, setEditing] = useState<Term | null | undefined>(undefined);
  const form = useForm({ resolver: zodResolver(termSchema) });
  const open = (row: Term | null) => { form.reset(row ?? { name: '', days: 30, endOfMonth: false }); setEditing(row); };

  const columns: ColumnDef<Term, unknown>[] = [
    { accessorKey: 'name', header: tc('name') },
    { accessorKey: 'days', header: t('days'), meta: { align: 'end' } },
    { accessorKey: 'endOfMonth', header: t('endOfMonth'), cell: ({ row }) => (row.original.endOfMonth ? tc('yes') : tc('no')) },
    { id: 'a', header: '', cell: ({ row }) => manage && <RowActions onEdit={() => open(row.original)}
      onDelete={async () => { if (await confirm({ title: tc('confirmDelete'), destructive: true })) remove.mutate(row.original.id); }} /> },
  ];

  return (
    <>
      <DataTable columns={columns} data={data} loading={isLoading} toolbar={manage && <Button size="sm" className="ms-auto" onClick={() => open(null)}><Plus className="size-4" />{tc('add')}</Button>} />
      <FormDialog open={editing !== undefined} onOpenChange={(o) => !o && setEditing(undefined)} title={t('term')} form={form}
        onSubmit={async (v) => { try { await save.mutateAsync({ id: editing?.id, body: v }); setEditing(undefined); } catch (e) { onError(e, form); } }}>
        <TextField control={form.control} name="name" required label={tc('name')} />
        <NumberField control={form.control} name="days" required label={t('days')} />
        <SwitchField control={form.control} name="endOfMonth" label={t('endOfMonth')} />
      </FormDialog>
    </>
  );
}

const seqSchema = z.object({ prefix: z.string().regex(/^[A-Z0-9]{1,10}$/, 'invalid'), padding: z.number({ error: "number" }).int().min(3).max(10) });

function Sequences() {
  const t = useTranslations('settings.taxes');
  const td = useTranslations('documentTypes');
  const manage = useCan()('Settings.Manage');
  const { data, isLoading } = useQuery({ queryKey: ['/settings/sequences'], queryFn: () => api.get<Sequence[]>('/settings/sequences') });
  const { save, onError } = useCrud<z.infer<typeof seqSchema>>('/settings/sequences');
  const [editing, setEditing] = useState<Sequence | undefined>(undefined);
  const form = useForm({ resolver: zodResolver(seqSchema) });

  const columns: ColumnDef<Sequence, unknown>[] = [
    { accessorKey: 'documentType', header: t('documentType'), cell: ({ row }) => td(row.original.documentType) },
    { accessorKey: 'year', header: t('year') },
    { accessorKey: 'preview', header: t('next'), cell: ({ row }) => <span className="font-mono text-xs" dir="ltr">{row.original.preview}</span> },
    { id: 'a', header: '', cell: ({ row }) => manage && <RowActions onEdit={() => { form.reset(row.original); setEditing(row.original); }} /> },
  ];

  return (
    <>
      <p className="text-muted-foreground mb-2 text-sm">{t('sequencesHint')}</p>
      <DataTable columns={columns} data={data} loading={isLoading} />
      <FormDialog open={!!editing} onOpenChange={(o) => !o && setEditing(undefined)} title={editing ? td(editing.documentType) : ''} form={form}
        onSubmit={async (v) => { try { await save.mutateAsync({ id: editing?.id, body: v }); setEditing(undefined); } catch (e) { onError(e, form); } }}>
        <TextField control={form.control} name="prefix" required label={t('prefix')} ltr />
        <NumberField control={form.control} name="padding" required label={t('padding')} />
      </FormDialog>
    </>
  );
}
