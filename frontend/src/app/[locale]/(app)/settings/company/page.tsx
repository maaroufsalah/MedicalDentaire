'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { Loader2 } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useEffect } from 'react';
import { useForm } from 'react-hook-form';
import { toast } from 'sonner';
import { z } from 'zod';
import { TextField } from '@/components/forms/fields';
import { PageHeader } from '@/components/layout/page-header';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Form } from '@/components/ui/form';
import { api } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';
import { useCan } from '@/lib/session';

const opt = z.string().trim().optional().nullable();
const schema = z.object({
  legalName: z.string().trim().min(1, 'required'),
  tradeName: opt, ice: z.string().trim().regex(/^(\d{15})?$/, 'invalid').optional().nullable(), identifiantFiscal: opt, rc: opt, patente: opt, cnss: opt,
  address: opt, city: opt, phone: opt, email: z.string().trim().email('email').optional().nullable().or(z.literal('')), website: opt, bankName: opt, rib: opt,
  currency: z.string(), internalBarcodePrefix: z.string().regex(/^2\d$/, 'invalid'), logoFileId: z.string().nullable().optional(),
});
type Values = z.infer<typeof schema>;

export default function CompanyPage() {
  const t = useTranslations('settings.company');
  const tc = useTranslations('common');
  const can = useCan();
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const { data } = useQuery({ queryKey: ['/settings/company'], queryFn: () => api.get<Values>('/settings/company') });
  const form = useForm<Values>({ resolver: zodResolver(schema) });
  useEffect(() => { if (data) form.reset(data); }, [data, form]);
  const readOnly = !can('Settings.Manage');

  const submit = form.handleSubmit(async (values) => {
    try {
      await api.put('/settings/company', values);
      await queryClient.invalidateQueries({ queryKey: ['/settings/company'] });
      toast.success(tc('saved'));
    } catch (e) {
      onError(e, form);
    }
  });

  const f = (name: keyof Values, ltr = false) => <TextField control={form.control} name={name} label={t(name)} ltr={ltr} disabled={readOnly} />;

  return (
    <>
      <PageHeader title={t('title')} description={t('hint')} />
      <Form {...form}>
        <form onSubmit={submit} className="grid gap-4 lg:grid-cols-2" noValidate>
          <Card>
            <CardHeader><CardTitle className="text-base">{t('identity')}</CardTitle></CardHeader>
            <CardContent className="grid gap-4 sm:grid-cols-2">
              <div className="sm:col-span-2">{f('legalName')}</div>
              {f('tradeName')}{f('ice', true)}{f('identifiantFiscal', true)}{f('rc', true)}{f('patente', true)}{f('cnss', true)}
            </CardContent>
          </Card>
          <Card>
            <CardHeader><CardTitle className="text-base">{t('contact')}</CardTitle></CardHeader>
            <CardContent className="grid gap-4 sm:grid-cols-2">
              <div className="sm:col-span-2">{f('address')}</div>
              {f('city')}{f('phone', true)}{f('email', true)}{f('website', true)}{f('bankName')}{f('rib', true)}
              {f('internalBarcodePrefix', true)}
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
    </>
  );
}
