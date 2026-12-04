'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { ArrowLeft, Barcode as BarcodeIcon, Loader2, Plus, Printer, Trash2, X } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { use, useEffect, useState } from 'react';
import { useFieldArray, useForm, useWatch, type Control } from 'react-hook-form';
import { toast } from 'sonner';
import { z } from 'zod';
import { useConfirm } from '@/components/data/confirm';
import { StatusBadge } from '@/components/data/status-badge';
import { RemoteSelectField, SelectField, SwitchField, TextareaField, TextField } from '@/components/forms/fields';
import { PageHeader } from '@/components/layout/page-header';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Form, FormControl, FormField, FormItem } from '@/components/ui/form';
import { Input } from '@/components/ui/input';
import { Switch } from '@/components/ui/switch';
import { Link, useRouter } from '@/i18n/navigation';
import { api } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';
import { useCan } from '@/lib/session';
import type { ProductDto } from '@/lib/types';
import { ProductSiteCard } from './site-card';
import { VariantAttributes, VariantGridDialog } from './variant-attributes';

const num = z.number({ error: 'number' }).min(0, 'positive');
const schema = z.object({
  name: z.string().trim().min(1, 'required'),
  nameAr: z.string().nullable().optional(),
  description: z.string().nullable().optional(),
  categoryId: z.string({ error: 'required' }).min(1, 'required'),
  brandId: z.string().nullable().optional(),
  unitId: z.string({ error: 'required' }).min(1, 'required'),
  taxRateId: z.string({ error: 'required' }).min(1, 'required'),
  manufacturer: z.string().nullable().optional(),
  manufacturerRef: z.string().nullable().optional(),
  deviceClass: z.enum(['I', 'IIa', 'IIb', 'III']).nullable().optional(),
  registrationNumber: z.string().nullable().optional(),
  trackLots: z.boolean(), trackExpiry: z.boolean(), trackSerials: z.boolean(), isActive: z.boolean(),
  variants: z.array(z.object({
    id: z.string().nullable().optional(),
    sku: z.string().trim().min(1, 'required').regex(/^[A-Za-z0-9._/-]+$/, 'invalid'),
    name: z.string().nullable().optional(),
    attributes: z.record(z.string(), z.string()).nullable().optional(),
    purchasePrice: num, salePrice: num, minStock: num, maxStock: num, isActive: z.boolean(),
    barcodes: z.array(z.object({ code: z.string(), source: z.enum(['Supplier', 'Internal']), isPrimary: z.boolean() })),
  })).min(1),
});
type Values = z.infer<typeof schema>;

const emptyVariant = (): Values['variants'][number] => ({ sku: '', name: '', attributes: null, purchasePrice: 0, salePrice: 0, minStock: 0, maxStock: 0, isActive: true, barcodes: [] });

export default function ProductPage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  const isNew = id === 'new';
  const t = useTranslations('products');
  const tc = useTranslations('common');
  const can = useCan();
  const router = useRouter();
  const confirm = useConfirm();
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const readOnly = !can('Catalog.Manage');
  const { data: product } = useQuery({ queryKey: ['/catalog/products', id], queryFn: () => api.get<ProductDto>(`/catalog/products/${id}`), enabled: !isNew });
  const { data: taxes = [] } = useQuery({ queryKey: ['/settings/tax-rates'], queryFn: () => api.get<{ id: string; name: string; isDefault: boolean }[]>('/settings/tax-rates') });

  const form = useForm<Values>({
    resolver: zodResolver(schema),
    defaultValues: { name: '', trackLots: true, trackExpiry: true, trackSerials: false, isActive: true, variants: [emptyVariant()] },
  });
  const variants = useFieldArray({ control: form.control, name: 'variants' });

  useEffect(() => {
    if (product) form.reset({ ...product, variants: product.variants.map((v) => ({ ...v, barcodes: v.barcodes.map((b) => ({ code: b.code, source: b.source, isPrimary: b.isPrimary })) })) });
  }, [product, form]);
  useEffect(() => {
    const def = taxes.find((x) => x.isDefault);
    if (isNew && def && !form.getValues('taxRateId')) form.setValue('taxRateId', def.id);
  }, [taxes, isNew, form]);

  const submit = form.handleSubmit(async (values) => {
    try {
      const body = { ...values, id: isNew ? null : id, taxRate: 0, variants: values.variants.map((v) => ({ ...v, attributes: v.attributes ?? null, averageCost: 0, barcodes: v.barcodes.map((b) => ({ ...b, symbology: 'Ean13' })) })) };
      const saved = isNew ? await api.post<ProductDto>('/catalog/products', body) : await api.put<ProductDto>(`/catalog/products/${id}`, body);
      await queryClient.invalidateQueries({ queryKey: ['/catalog/products'] });
      toast.success(tc('saved'));
      if (isNew) router.replace(`/catalog/products/${saved.id}`);
    } catch (e) {
      onError(e, form);
    }
  });

  return (
    <Form {...form}>
      <form onSubmit={submit} noValidate>
        <PageHeader title={isNew ? t('new') : (product?.name ?? '…')} actions={
          <>
            <Button variant="outline" size="sm" asChild><Link href="/catalog/products"><ArrowLeft className="size-4 rtl:-scale-x-100" />{tc('back')}</Link></Button>
            {!isNew && can('Catalog.Manage') && (
              <Button type="button" variant="outline" size="sm" className="text-destructive" onClick={async () => {
                if (!(await confirm({ title: tc('confirmDelete'), destructive: true }))) return;
                try { await api.delete(`/catalog/products/${id}`); await queryClient.invalidateQueries({ queryKey: ['/catalog/products'] }); router.push('/catalog/products'); } catch (e) { onError(e); }
              }}><Trash2 className="size-4" />{tc('delete')}</Button>
            )}
            {!readOnly && <Button type="submit" size="sm" disabled={form.formState.isSubmitting}>{form.formState.isSubmitting && <Loader2 className="size-4 animate-spin" />}{tc('save')}</Button>}
          </>
        } />
        <fieldset disabled={readOnly} className="grid gap-4 xl:grid-cols-3">
          <Card className="xl:col-span-2">
            <CardHeader><CardTitle className="text-base">{t('general')}</CardTitle></CardHeader>
            <CardContent className="grid gap-4 sm:grid-cols-2">
              <TextField control={form.control} name="name" required label={tc('name')} className="sm:col-span-2" />
              <TextField control={form.control} name="nameAr" label={t('nameAr')} className="sm:col-span-2" />
              <RemoteSelectField control={form.control} name="categoryId" required label={t('category')} endpoint="/catalog/categories" toLabel={(r) => String(r.name)} initialLabel={product?.categoryName} />
              <RemoteSelectField control={form.control} name="brandId" label={t('brand')} endpoint="/catalog/brands" toLabel={(r) => String(r.name)} initialLabel={product?.brandName} />
              <RemoteSelectField control={form.control} name="unitId" label={t('unit')} endpoint="/catalog/units" toLabel={(r) => `${r.name} (${r.code})`} initialLabel={product?.unitName} />
              <SelectField control={form.control} name="taxRateId" required label={t('vat')} options={taxes.map((x) => ({ value: x.id, label: x.name }))} />
              <TextareaField control={form.control} name="description" label={t('description')} className="sm:col-span-2" />
            </CardContent>
          </Card>
          <div className="flex flex-col gap-4">
            <Card>
              <CardHeader><CardTitle className="text-base">{t('traceability')}</CardTitle></CardHeader>
              <CardContent className="flex flex-col gap-2">
                <SwitchField control={form.control} name="trackLots" label={t('trackLots')} />
                <SwitchField control={form.control} name="trackExpiry" label={t('trackExpiry')} />
                <SwitchField control={form.control} name="trackSerials" label={t('trackSerials')} />
                <SwitchField control={form.control} name="isActive" label={tc('active')} />
              </CardContent>
            </Card>
            <Card>
              <CardHeader><CardTitle className="text-base">{t('medical')}</CardTitle></CardHeader>
              <CardContent className="grid gap-4">
                <TextField control={form.control} name="manufacturer" label={t('manufacturer')} />
                <TextField control={form.control} name="manufacturerRef" label={t('manufacturerRef')} ltr />
                <SelectField control={form.control} name="deviceClass" label={t('deviceClass')} allowEmpty options={['I', 'IIa', 'IIb', 'III'].map((c) => ({ value: c, label: `${t('class')} ${c}` }))} />
                <TextField control={form.control} name="registrationNumber" label={t('registrationNumber')} ltr />
              </CardContent>
            </Card>
            {!readOnly && product?.id && (
              <ProductSiteCard key={product.id} productId={product.id} featured={product.isFeaturedOnSite ?? false} imageFileId={product.imageFileId ?? null} />
            )}
          </div>
          <Card className="xl:col-span-3">
            <CardHeader className="flex flex-row items-center justify-between">
              <CardTitle className="text-base">{t('variants')}</CardTitle>
              {!readOnly && (
                <div className="flex flex-wrap gap-2">
                  <VariantGridDialog baseSku={() => form.getValues('variants.0.sku')} onGenerate={(grid) => {
                    // Keep the prices of the first variant; skip combinations that already exist.
                    const current = form.getValues('variants');
                    const template = current[0] ?? emptyVariant();
                    const key = (a: Record<string, string> | null | undefined) => JSON.stringify(Object.entries(a ?? {}).sort());
                    const known = new Set(current.map((v) => key(v.attributes)));
                    const fresh = grid.filter((g) => !known.has(key(g.attributes)))
                      .map((g) => ({ ...emptyVariant(), purchasePrice: template.purchasePrice, salePrice: template.salePrice, ...g }));
                    // A lone blank first variant is replaced by the grid instead of staying as an empty line.
                    if (current.length === 1 && !current[0]!.attributes && !current[0]!.id && fresh.length) variants.replace(fresh);
                    else variants.append(fresh);
                  }} />
                  <Button type="button" variant="outline" size="sm" onClick={() => variants.append(emptyVariant())}><Plus className="size-4" />{t('addVariant')}</Button>
                </div>
              )}
            </CardHeader>
            <CardContent className="flex flex-col gap-3">
              <p className="text-muted-foreground text-xs">{t('barcodeHint')}</p>
              {variants.fields.map((field, index) => (
                <div key={field.id} className="flex flex-wrap items-end gap-3 rounded-lg border p-3">
                  <TextField control={form.control} name={`variants.${index}.sku`} required label={t('sku')} ltr className="w-40" />
                  <TextField control={form.control} name={`variants.${index}.name`} label={t('variantName')} className="min-w-48 flex-1" />
                  <MoneyCell control={form.control} name={`variants.${index}.purchasePrice`} label={t('purchasePrice')} />
                  <MoneyCell control={form.control} name={`variants.${index}.salePrice`} label={t('salePriceShort')} />
                  <MoneyCell control={form.control} name={`variants.${index}.minStock`} label={t('minStock')} />
                  <MoneyCell control={form.control} name={`variants.${index}.maxStock`} label={t('maxStock')} />
                  <div className="flex h-9 items-center gap-1">
                    <FormField control={form.control} name={`variants.${index}.isActive`} render={({ field: f }) => (
                      <FormItem><FormControl><Switch checked={f.value} onCheckedChange={f.onChange} aria-label={tc('active')} /></FormControl></FormItem>
                    )} />
                    {!readOnly && variants.fields.length > 1 && (
                      <Button type="button" variant="ghost" size="icon" className="text-destructive size-8" onClick={() => variants.remove(index)} aria-label={tc('delete')}><Trash2 className="size-4" /></Button>
                    )}
                  </div>
                  <FormField control={form.control} name={`variants.${index}.attributes`} render={({ field: f }) => (
                    <VariantAttributes value={f.value} onChange={f.onChange} readOnly={readOnly} />
                  )} />
                  <Barcodes control={form.control} index={index} readOnly={readOnly} variantId={product?.variants[index]?.id ?? null} />
                </div>
              ))}
            </CardContent>
          </Card>
        </fieldset>
      </form>
    </Form>
  );
}

function MoneyCell({ control, name, label }: { control: Control<Values>; name: `variants.${number}.${'purchasePrice' | 'salePrice' | 'minStock' | 'maxStock'}`; label: string }) {
  return (
    <FormField control={control} name={name} render={({ field }) => (
      <FormItem className="w-28">
        <label className="text-sm font-medium">{label}</label>
        <FormControl>
          <Input inputMode="decimal" dir="ltr" className="tabular text-end" value={field.value ?? ''}
            onChange={(e) => { const v = e.target.value.replace(',', '.'); field.onChange(v === '' ? 0 : Number.isNaN(Number(v)) ? field.value : Number(v)); }} />
        </FormControl>
      </FormItem>
    )} />
  );
}

function Barcodes({ control, index, readOnly, variantId }: { control: Control<Values>; index: number; readOnly: boolean; variantId: string | null }) {
  const t = useTranslations('products');
  const codes = useFieldArray({ control, name: `variants.${index}.barcodes` });
  const current = useWatch({ control, name: `variants.${index}.barcodes` });
  const [draft, setDraft] = useState('');
  const add = () => {
    const code = draft.trim();
    if (!code || current.some((c) => c.code === code)) return;
    codes.append({ code, source: 'Supplier', isPrimary: current.length === 0 });
    setDraft('');
  };
  return (
    <div className="flex w-full flex-wrap items-center gap-2">
      <BarcodeIcon className="text-muted-foreground size-4" />
      {codes.fields.map((c, i) => (
        <span key={c.id} className="bg-muted inline-flex items-center gap-1 rounded-md px-2 py-1 font-mono text-xs" dir="ltr">
          {current[i]?.code}
          {current[i]?.source === 'Internal' && <StatusBadge tone="info" className="px-1 py-0">{t('internal')}</StatusBadge>}
          {!readOnly && <button type="button" onClick={() => codes.remove(i)} aria-label={t('removeBarcode')}><X className="size-3" /></button>}
        </span>
      ))}
      {!readOnly && (
        <Input value={draft} onChange={(e) => setDraft(e.target.value)} data-scan-target placeholder={t('addBarcode')} dir="ltr" className="h-8 w-48 font-mono text-xs"
          onKeyDown={(e) => { if (e.key === 'Enter') { e.preventDefault(); add(); } }} />
      )}
      {variantId && (
        <Button type="button" variant="ghost" size="sm" asChild className="ms-auto">
          <Link href={`/catalog/labels?variant=${variantId}`}><Printer className="size-4" />{t('printLabels')}</Link>
        </Button>
      )}
    </div>
  );
}
