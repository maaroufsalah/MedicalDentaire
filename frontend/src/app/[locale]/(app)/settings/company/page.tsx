'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { ImageUp, Loader2, Trash2 } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useEffect, useMemo, useRef, useState } from 'react';
import { useForm } from 'react-hook-form';
import { toast } from 'sonner';
import { z } from 'zod';
import { NumberField, SelectField, TextField } from '@/components/forms/fields';
import { PageHeader } from '@/components/layout/page-header';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Form, FormControl, FormField, FormItem, FormLabel, FormMessage } from '@/components/ui/form';
import { Input } from '@/components/ui/input';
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
const LOGO_TYPES = ['image/png', 'image/jpeg'];
const LOGO_MAX_BYTES = 500 * 1024;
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

  // The logo has its own endpoints: kept apart from the form so an upload does not reset unsaved edits.
  const [logo, setLogo] = useState<string | null | undefined>(undefined);
  const logoFileId = logo === undefined ? (data?.logoFileId ?? null) : logo;
  const [favicon, setFavicon] = useState<string | null | undefined>(undefined);
  const faviconFileId = favicon === undefined ? (data?.faviconFileId ?? null) : favicon;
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
          <div className="grid gap-4">
            <LogoCard asset="logo" fileId={logoFileId} readOnly={readOnly} onChange={setLogo} />
            <LogoCard asset="favicon" fileId={faviconFileId} readOnly={readOnly} onChange={setFavicon} />
          </div>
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

/**
 * Logo (documents, ERP header, sign-in, public site) or favicon (browser tab): uploaded on its own (validated
 * server-side), previewed, removable. Both are public files.
 */
function LogoCard({ asset, fileId, readOnly, onChange }: { asset: 'logo' | 'favicon'; fileId: string | null; readOnly: boolean; onChange: (fileId: string | null) => void }) {
  const key = asset === 'logo' ? 'logoFileId' : 'faviconFileId';
  const t = useTranslations('settings.company');
  const onError = useApiErrorHandler();
  const input = useRef<HTMLInputElement>(null);
  const [busy, setBusy] = useState(false);
  const { data: blob } = useQuery({ queryKey: ['/files', fileId], queryFn: () => api.get<Blob>(`/files/${fileId}`), enabled: !!fileId });
  const preview = useMemo(() => (blob && fileId ? URL.createObjectURL(blob) : null), [blob, fileId]);
  useEffect(() => () => {
    if (preview) URL.revokeObjectURL(preview);
  }, [preview]);

  const upload = async (file: File) => {
    if (!LOGO_TYPES.includes(file.type)) return toast.error(t('logoType'));
    if (file.size > LOGO_MAX_BYTES) return toast.error(t('logoSize'));
    setBusy(true);
    try {
      const form = new FormData();
      form.append('file', file);
      onChange((await api.post<Record<string, string | null>>(`/settings/company/${asset}`, form))[key] ?? null);
      toast.success(t('logoSaved'));
      await revalidateShowcase();
    } catch (e) {
      onError(e);
    } finally {
      setBusy(false);
      if (input.current) input.current.value = '';
    }
  };

  const remove = async () => {
    setBusy(true);
    try {
      onChange((await api.delete<Record<string, string | null>>(`/settings/company/${asset}`))[key] ?? null);
      await revalidateShowcase();
    } catch (e) {
      onError(e);
    } finally {
      setBusy(false);
    }
  };

  return (
    <Card>
      <CardHeader><CardTitle className="text-base">{t(key)}</CardTitle></CardHeader>
      <CardContent className="flex flex-wrap items-center gap-4">
        <div className="bg-muted flex h-24 w-40 items-center justify-center overflow-hidden rounded-lg border">
          {/* eslint-disable-next-line @next/next/no-img-element -- object URL of an authenticated download, not optimisable */}
          {preview ? <img src={preview} alt={t(key)} className="max-h-full max-w-full object-contain" /> : <span className="text-muted-foreground text-xs">{t('noLogo')}</span>}
        </div>
        <div className="flex flex-col gap-2">
          <p className="text-muted-foreground text-xs">{t(asset === 'logo' ? 'logoHint' : 'faviconHint')}</p>
          {!readOnly && (
            <div className="flex flex-wrap gap-2">
              <input ref={input} type="file" accept={LOGO_TYPES.join(',')} className="hidden" onChange={(e) => e.target.files?.[0] && void upload(e.target.files[0])} />
              <Button type="button" variant="outline" size="sm" disabled={busy} onClick={() => input.current?.click()}>
                {busy ? <Loader2 className="size-4 animate-spin" /> : <ImageUp className="size-4" />}{fileId ? t('replaceLogo') : t('uploadLogo')}
              </Button>
              {fileId && <Button type="button" variant="outline" size="sm" className="text-destructive" disabled={busy} onClick={() => void remove()}><Trash2 className="size-4" />{t('removeLogo')}</Button>}
            </div>
          )}
        </div>
      </CardContent>
    </Card>
  );
}
