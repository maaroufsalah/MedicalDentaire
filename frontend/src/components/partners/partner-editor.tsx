'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { ArrowLeft, Banknote, FileText, Loader2, Plus, Trash2 } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useEffect, useState } from 'react';
import { useFieldArray, useForm } from 'react-hook-form';
import { toast } from 'sonner';
import { z } from 'zod';
import { useConfirm } from '@/components/data/confirm';
import { NumberField, SelectField, SwitchField, TextareaField, TextField } from '@/components/forms/fields';
import { PageHeader } from '@/components/layout/page-header';
import { RefundDialog } from '@/components/payments/refund-dialog';
import { CustomerCreditSummary, useCustomerCredit } from '@/components/sales/credit-limit';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Form } from '@/components/ui/form';
import { Link, useRouter } from '@/i18n/navigation';
import { api } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';
import { useCan } from '@/lib/session';
import { iceSchema, nonNegative, optionalEmailSchema, phoneSchema } from '@/lib/validation';
import { CUSTOMER_TYPES } from './partner-list';

const opt = z.string().nullable().optional();
const schema = z.object({
  name: z.string().trim().min(1, 'required'), code: opt,
  ice: iceSchema, identifiantFiscal: opt, rc: opt,
  email: optionalEmailSchema, phone: phoneSchema, city: opt, paymentTermId: opt, notes: opt, isActive: z.boolean(),
  type: z.string().nullable().optional(), priceListId: opt, creditLimit: nonNegative,
  contacts: z.array(z.object({ id: opt, name: z.string().min(1, 'required'), role: opt, phone: phoneSchema, email: optionalEmailSchema })),
  addresses: z.array(z.object({ id: opt, kind: z.string(), line1: z.string().min(1, 'required'), line2: opt, city: z.string().min(1, 'required'), postalCode: opt, country: z.string() })),
});
type Values = z.infer<typeof schema>;

export function PartnerEditor({ kind, id }: { kind: 'customers' | 'suppliers'; id: string }) {
  const t = useTranslations('partners');
  const tc = useTranslations('common');
  const isNew = id === 'new';
  const isCustomer = kind === 'customers';
  const endpoint = `/partners/${kind}`;
  const can = useCan();
  const router = useRouter();
  const confirm = useConfirm();
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const readOnly = !can('Partners.Manage');
  const [refunding, setRefunding] = useState(false);
  const { data: credit } = useCustomerCredit(isCustomer && !isNew ? id : null);
  const { data } = useQuery({ queryKey: [endpoint, id], queryFn: () => api.get<Values & { id: string }>(`${endpoint}/${id}`), enabled: !isNew });
  const { data: terms = [] } = useQuery({ queryKey: ['/settings/payment-terms'], queryFn: () => api.get<{ id: string; name: string }[]>('/settings/payment-terms') });
  const { data: lists = [] } = useQuery({ queryKey: ['/catalog/price-lists'], queryFn: () => api.get<{ id: string; name: string }[]>('/catalog/price-lists'), enabled: isCustomer });
  const form = useForm<Values>({ resolver: zodResolver(schema), defaultValues: { name: '', isActive: true, type: isCustomer ? 'DentalOffice' : null, creditLimit: 0, contacts: [], addresses: [] } });
  const contacts = useFieldArray({ control: form.control, name: 'contacts' });
  const addresses = useFieldArray({ control: form.control, name: 'addresses' });
  // Keep what the user already typed when the record arrives (or is refetched) after the form became editable.
  useEffect(() => { if (data) form.reset(data, { keepDirtyValues: true }); }, [data, form]);

  const submit = form.handleSubmit(async (values) => {
    try {
      const body = { ...values, id: isNew ? null : id, email: values.email || null, type: isCustomer ? values.type : null };
      const saved = isNew ? await api.post<{ id: string }>(endpoint, body) : await api.put<{ id: string }>(`${endpoint}/${id}`, body);
      await queryClient.invalidateQueries({ queryKey: [endpoint] });
      toast.success(tc('saved'));
      if (isNew) router.replace(`${endpoint}/${saved.id}`);
    } catch (e) {
      onError(e, form);
    }
  });

  return (
    <Form {...form}>
      <form onSubmit={submit} noValidate>
        <PageHeader title={isNew ? t(`${kind}.new`) : (data?.name ?? '…')} description={data?.code ?? undefined} actions={
          <>
            <Button variant="outline" size="sm" asChild><Link href={endpoint}><ArrowLeft className="size-4 rtl:-scale-x-100" />{tc('back')}</Link></Button>
            {!isNew && can('Payments.View') && (
              <Button variant="outline" size="sm" asChild><Link href={`${endpoint}/${id}/statement`}><FileText className="size-4" />{t('statement.open')}</Link></Button>
            )}
            {isCustomer && !!credit && credit.availableCredit > 0 && can('Payments.Disburse') && (
              <Button type="button" variant="outline" size="sm" onClick={() => setRefunding(true)}><Banknote className="size-4" />{t('refund')}</Button>
            )}
            {!isNew && !readOnly && (
              <Button type="button" variant="outline" size="sm" className="text-destructive" onClick={async () => {
                if (!(await confirm({ title: tc('confirmDelete'), destructive: true }))) return;
                try { await api.delete(`${endpoint}/${id}`); await queryClient.invalidateQueries({ queryKey: [endpoint] }); router.push(endpoint); } catch (e) { onError(e); }
              }}><Trash2 className="size-4" />{tc('delete')}</Button>
            )}
            {!readOnly && <Button type="submit" size="sm" disabled={form.formState.isSubmitting}>{form.formState.isSubmitting && <Loader2 className="size-4 animate-spin" />}{tc('save')}</Button>}
          </>
        } />
        <fieldset disabled={readOnly} className="grid gap-4 xl:grid-cols-3">
          <Card className="xl:col-span-2">
            <CardHeader><CardTitle className="text-base">{t('identity')}</CardTitle></CardHeader>
            <CardContent className="grid gap-4 sm:grid-cols-2">
              <TextField control={form.control} name="name" required label={tc('name')} className="sm:col-span-2" />
              {isCustomer && <SelectField control={form.control} name="type" label={t('type')} options={CUSTOMER_TYPES.map((x) => ({ value: x, label: t(`types.${x}`) }))} />}
              <TextField control={form.control} name="ice" label={t('ice')} ltr />
              <TextField control={form.control} name="identifiantFiscal" label={t('if')} ltr />
              <TextField control={form.control} name="rc" label={t('rc')} ltr />
              <TextField control={form.control} name="phone" label={t('phone')} ltr />
              <TextField control={form.control} name="email" label={t('email')} ltr />
              <TextField control={form.control} name="city" label={t('city')} />
              <TextareaField control={form.control} name="notes" label={tc('notes')} className="sm:col-span-2" />
            </CardContent>
          </Card>
          <Card>
            <CardHeader><CardTitle className="text-base">{t('commercial')}</CardTitle></CardHeader>
            <CardContent className="flex flex-col gap-4">
              <SelectField control={form.control} name="paymentTermId" label={t('paymentTerm')} allowEmpty options={terms.map((x) => ({ value: x.id, label: x.name }))} />
              {isCustomer && (
                <>
                  <SelectField control={form.control} name="priceListId" label={t('priceList')} allowEmpty placeholder={t('defaultList')} options={lists.map((x) => ({ value: x.id, label: x.name }))} />
                  <NumberField control={form.control} name="creditLimit" label={t('creditLimit')} />
                  {!isNew && <CustomerCreditSummary customerId={id} className="flex-col items-start gap-y-1" />}
                </>
              )}
              <SwitchField control={form.control} name="isActive" label={tc('active')} />
            </CardContent>
          </Card>
          <Card className="xl:col-span-3">
            <CardHeader className="flex flex-row items-center justify-between">
              <CardTitle className="text-base">{t('contacts')}</CardTitle>
              {!readOnly && <Button type="button" variant="outline" size="sm" onClick={() => contacts.append({ name: '', role: '', phone: '', email: '' })}><Plus className="size-4" />{tc('add')}</Button>}
            </CardHeader>
            <CardContent className="flex flex-col gap-3">
              {contacts.fields.map((f, i) => (
                <div key={f.id} className="flex flex-wrap items-end gap-3 rounded-lg border p-3">
                  <TextField control={form.control} name={`contacts.${i}.name`} required label={tc('name')} className="min-w-48 flex-1" />
                  <TextField control={form.control} name={`contacts.${i}.role`} label={t('role')} className="w-44" />
                  <TextField control={form.control} name={`contacts.${i}.phone`} label={t('phone')} ltr className="w-44" />
                  <TextField control={form.control} name={`contacts.${i}.email`} label={t('email')} ltr className="w-56" />
                  {!readOnly && <Button type="button" variant="ghost" size="icon" className="text-destructive size-9" onClick={() => contacts.remove(i)} aria-label={tc('delete')}><Trash2 className="size-4" /></Button>}
                </div>
              ))}
            </CardContent>
          </Card>
          <Card className="xl:col-span-3">
            <CardHeader className="flex flex-row items-center justify-between">
              <CardTitle className="text-base">{t('addresses')}</CardTitle>
              {!readOnly && <Button type="button" variant="outline" size="sm" onClick={() => addresses.append({ kind: 'Billing', line1: '', line2: '', city: '', postalCode: '', country: 'MA' })}><Plus className="size-4" />{tc('add')}</Button>}
            </CardHeader>
            <CardContent className="flex flex-col gap-3">
              {addresses.fields.map((f, i) => (
                <div key={f.id} className="flex flex-wrap items-end gap-3 rounded-lg border p-3">
                  <SelectField control={form.control} name={`addresses.${i}.kind`} label={t('addressKind')} className="w-40" options={['Billing', 'Shipping', 'Other'].map((k) => ({ value: k, label: t(`kinds.${k}`) }))} />
                  <TextField control={form.control} name={`addresses.${i}.line1`} required label={t('line1')} className="min-w-56 flex-1" />
                  <TextField control={form.control} name={`addresses.${i}.city`} required label={t('city')} className="w-40" />
                  <TextField control={form.control} name={`addresses.${i}.postalCode`} label={t('postalCode')} ltr className="w-28" />
                  {!readOnly && <Button type="button" variant="ghost" size="icon" className="text-destructive size-9" onClick={() => addresses.remove(i)} aria-label={tc('delete')}><Trash2 className="size-4" /></Button>}
                </div>
              ))}
            </CardContent>
          </Card>
        </fieldset>
      </form>
      {refunding && <RefundDialog customerId={id} available={credit?.availableCredit ?? 0} onClose={() => setRefunding(false)} />}
    </Form>
  );
}
