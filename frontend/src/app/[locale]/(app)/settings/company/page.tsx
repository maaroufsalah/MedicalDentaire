'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { Loader2 } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useEffect } from 'react';
import { useForm } from 'react-hook-form';
import { toast } from 'sonner';
import { z } from 'zod';
import { NumberField, SelectField, TextField } from '@/components/forms/fields';
import { PageHeader } from '@/components/layout/page-header';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Form, FormControl, FormField, FormItem, FormLabel, FormMessage } from '@/components/ui/form';
import { Input } from '@/components/ui/input';
import { AppearanceCard } from './appearance-card';
import { BrandingCard } from './branding-card';
import { revalidateShowcase } from '@/lib/showcase-actions';
import { SECTORS } from '@/components/site/types';
import { api } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';
import { iceSchema, nonNegative, optionalEmailSchema, phoneSchema, ribSchema } from '@/lib/validation';
import { useCan } from '@/lib/session';

const opt = z.string().trim().optional().nullable();
const schema = z.object({
  legalName: z.string().trim().min(1, 'required'),
  tradeName: opt, ice: iceSchema, identifiantFiscal: opt, rc: opt, patente: opt, cnss: opt,
  address: opt, city: opt, phone: phoneSchema, email: optionalEmailSchema, website: opt, bankName: opt, rib: ribSchema,
  currency: z.string(), internalBarcodePrefix: z.string().regex(/^2\d$/, 'invalid'), logoFileId: z.string().nullable().optional(),
  shareCapital: nonNegative.nullable().optional(),
  sector: z.string().nullable().optional(),
  brandColor: z.string().trim().regex(/^(#[0-9a-fA-F]{6})?$/, 'invalid').nullable().optional(),
  faviconFileId: z.string().nullable().optional(),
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
  // Keep what the user already typed when the record arrives (or is refetched) after the form became editable.
  useEffect(() => { if (data) form.reset(data, { keepDirtyValues: true }); }, [data, form]);
  const readOnly = !can('Settings.Manage');

  const submit = form.handleSubmit(async (values) => {
    try {
      await api.put('/settings/company', values);
      await queryClient.invalidateQueries({ queryKey: ['/settings/company'] });
      // Name, colours and legal mentions appear on the public pages: refresh their cache.
      await revalidateShowcase();
      toast.success(tc('saved'));
    } catch (e) {
      onError(e, form);
    }
  });

  const ts = useTranslations('settings.sectors');

  const f = (name: keyof Values, ltr = false) => <TextField control={form.control} name={name} label={t(name)} ltr={ltr} disabled={readOnly} required={name === 'legalName'} />;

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
              <NumberField control={form.control} name="shareCapital" label={t('shareCapital')} description={t('shareCapitalHint')} disabled={readOnly} />
            </CardContent>
          </Card>
          {/* Logo slots have their own endpoints: kept apart from the form so an upload does not reset unsaved edits. */}
          <BrandingCard readOnly={readOnly} companyName={data?.tradeName || data?.legalName || ''} />
          <AppearanceCard readOnly={readOnly} />
          <Card className="lg:col-span-2">
            <CardHeader>
              <CardTitle className="text-base">{t('branding')}</CardTitle>
              <p className="text-muted-foreground text-sm">{t('brandingHint')}</p>
            </CardHeader>
            <CardContent className="grid gap-4 sm:grid-cols-2">
              <SelectField control={form.control} name="sector" label={t('sector')} disabled={readOnly}
                options={SECTORS.map((code) => ({ value: code, label: ts(code) }))} />
              <FormField control={form.control} name="brandColor" render={({ field }) => (
                <FormItem>
                  <FormLabel>{t('brandColor')}</FormLabel>
                  <div className="flex items-center gap-2">
                    <input type="color" aria-label={t('brandColor')} disabled={readOnly} value={field.value || '#0F766E'}
                      onChange={(e) => field.onChange(e.target.value.toUpperCase())} className="border-input h-9 w-12 shrink-0 cursor-pointer rounded-md border bg-transparent p-1" />
                    <FormControl><Input dir="ltr" placeholder="#0F766E" disabled={readOnly} {...field} value={field.value ?? ''} onChange={(e) => field.onChange(e.target.value || null)} /></FormControl>
                  </div>
                  <p className="text-muted-foreground text-xs">{t('brandColorHint')}</p>
                  <FormMessage />
                </FormItem>
              )} />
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
