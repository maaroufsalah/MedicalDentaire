'use client';

import { zodResolver } from '@hookform/resolvers/zod';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { Loader2, RotateCcw, Send } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { toast } from 'sonner';
import { z } from 'zod';
import { StatusBadge } from '@/components/data/status-badge';
import { NumberField, SelectField, SwitchField, TextField } from '@/components/forms/fields';
import { PageHeader } from '@/components/layout/page-header';
import { PermissionGate } from '@/components/layout/permission-gate';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { Form } from '@/components/ui/form';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { Textarea } from '@/components/ui/textarea';
import { api } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';
import { useCan } from '@/lib/session';
import { optionalEmailSchema } from '@/lib/validation';

type Security = 'None' | 'StartTls' | 'Ssl';
type Settings = {
  enabled: boolean; host: string | null; port: number; security: Security; username: string | null; hasPassword: boolean;
  senderName: string | null; senderAddress: string | null; replyTo: string | null; dunningLevelDays: number[];
};
type Template = { key: string; language: 'Fr' | 'Ar'; subject: string; body: string; isDefault: boolean; placeholders: string[] };

const opt = z.string().trim().max(200).nullable().optional();
const schema = z.object({
  enabled: z.boolean(),
  host: z.string().trim().max(200).regex(/^[A-Za-z0-9.-]*$/, 'invalid').nullable().optional(),
  port: z.number({ error: 'number' }).int('invalid').min(1, 'invalid').max(65535, 'invalid'),
  security: z.enum(['None', 'StartTls', 'Ssl']),
  username: opt,
  password: z.string().max(500).nullable().optional(),
  clearPassword: z.boolean(),
  senderName: opt,
  senderAddress: optionalEmailSchema,
  replyTo: optionalEmailSchema,
}).superRefine((v, ctx) => {
  if (v.enabled && !v.host) ctx.addIssue({ code: 'custom', path: ['host'], message: 'required' });
  if (v.enabled && !v.senderAddress) ctx.addIssue({ code: 'custom', path: ['senderAddress'], message: 'required' });
});
type Values = z.infer<typeof schema>;

const useSettings = () => useQuery({ queryKey: ['/mail/settings'], queryFn: () => api.get<Settings>('/mail/settings') });

/** Payload of PUT /mail/settings from the stored settings and the changed part. */
function payload(s: Settings, patch: Partial<Values> & { dunningLevelDays?: number[] }) {
  return {
    enabled: s.enabled, host: s.host, port: s.port, security: s.security, username: s.username, password: null, clearPassword: false,
    senderName: s.senderName, senderAddress: s.senderAddress, replyTo: s.replyTo, dunningLevelDays: s.dunningLevelDays, ...patch,
  };
}

/** Paramètres → E-mail: SMTP server (sending disabled by default), message templates FR/AR and reminder levels. */
export default function EmailSettingsPage() {
  const t = useTranslations('mail.settings');
  return (
    <PermissionGate permission="Settings.View">
      <PageHeader title={t('title')} description={t('hint')} />
      <Tabs defaultValue="smtp">
        <TabsList>
          <TabsTrigger value="smtp">{t('tabs.smtp')}</TabsTrigger>
          <TabsTrigger value="templates">{t('tabs.templates')}</TabsTrigger>
          <TabsTrigger value="dunning">{t('tabs.dunning')}</TabsTrigger>
        </TabsList>
        <TabsContent value="smtp"><SmtpForm /></TabsContent>
        <TabsContent value="templates"><Templates /></TabsContent>
        <TabsContent value="dunning"><DunningLevels /></TabsContent>
      </Tabs>
    </PermissionGate>
  );
}

function SmtpForm() {
  const t = useTranslations('mail.settings');
  const tc = useTranslations('common');
  const can = useCan();
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const readOnly = !can('Settings.Manage');
  const { data } = useSettings();
  const [testing, setTesting] = useState(false);
  const form = useForm<Values>({ resolver: zodResolver(schema), defaultValues: { enabled: false, port: 587, security: 'StartTls', clearPassword: false } });
  useEffect(() => { if (data) form.reset({ ...data, password: '', clearPassword: false }); }, [data, form]);

  const submit = form.handleSubmit(async (v) => {
    if (!data) return;
    try {
      await api.put('/mail/settings', payload(data, {
        ...v, password: v.password || null, senderAddress: v.senderAddress || null, replyTo: v.replyTo || null, host: v.host || null,
      }));
      await Promise.all(['/mail/settings', '/mail/status'].map((k) => queryClient.invalidateQueries({ queryKey: [k] })));
      toast.success(tc('saved'));
    } catch (e) {
      onError(e, form);
    }
  });

  return (
    <Form {...form}>
      <form onSubmit={submit} className="grid gap-4 lg:grid-cols-2" noValidate>
        <Card className="lg:col-span-2">
          <CardContent className="pt-6">
            <SwitchField control={form.control} name="enabled" label={t('enabled')} description={t('enabledHint')} disabled={readOnly} />
          </CardContent>
        </Card>
        <Card>
          <CardHeader><CardTitle className="text-base">{t('server')}</CardTitle></CardHeader>
          <CardContent className="grid gap-4 sm:grid-cols-2">
            <TextField control={form.control} name="host" label={t('host')} ltr placeholder="smtp.exemple.ma" disabled={readOnly} className="sm:col-span-2" />
            <NumberField control={form.control} name="port" label={t('port')} disabled={readOnly} />
            <SelectField control={form.control} name="security" label={t('security')} disabled={readOnly}
              options={(['None', 'StartTls', 'Ssl'] as const).map((s) => ({ value: s, label: t(`securities.${s}`) }))} />
            <TextField control={form.control} name="username" label={t('username')} ltr disabled={readOnly} />
            <TextField control={form.control} name="password" label={t('password')} type="password" ltr disabled={readOnly}
              description={data?.hasPassword ? t('passwordSet') : t('passwordNone')} />
            {data?.hasPassword && !readOnly && <SwitchField control={form.control} name="clearPassword" label={t('clearPassword')} className="sm:col-span-2" />}
          </CardContent>
        </Card>
        <Card>
          <CardHeader><CardTitle className="text-base">{t('sender')}</CardTitle></CardHeader>
          <CardContent className="grid gap-4">
            <TextField control={form.control} name="senderName" label={t('senderName')} disabled={readOnly} />
            <TextField control={form.control} name="senderAddress" label={t('senderAddress')} ltr placeholder="ventes@exemple.ma" disabled={readOnly} />
            <TextField control={form.control} name="replyTo" label={t('replyTo')} ltr disabled={readOnly} />
          </CardContent>
        </Card>
        {!readOnly && (
          <div className="flex flex-wrap gap-2 lg:col-span-2">
            <Button type="submit" disabled={form.formState.isSubmitting}>{form.formState.isSubmitting && <Loader2 className="size-4 animate-spin" />}{tc('save')}</Button>
            <Button type="button" variant="outline" onClick={() => setTesting(true)} disabled={!data?.host}><Send className="size-4 rtl:-scale-x-100" />{t('test')}</Button>
          </div>
        )}
      </form>
      {testing && <TestDialog onClose={() => setTesting(false)} />}
    </Form>
  );
}

function TestDialog({ onClose }: { onClose: () => void }) {
  const t = useTranslations('mail.settings');
  const tc = useTranslations('common');
  const onError = useApiErrorHandler();
  const [to, setTo] = useState('');
  const [busy, setBusy] = useState(false);
  const send = async () => {
    setBusy(true);
    try {
      await api.post('/mail/settings/test', { to: to.trim() });
      toast.success(t('testSent', { to: to.trim() }));
      onClose();
    } catch (e) {
      onError(e);
      setBusy(false);
    }
  };
  return (
    <Dialog open onOpenChange={(open) => !open && onClose()}>
      <DialogContent>
        <DialogHeader>
          <DialogTitle>{t('testTitle')}</DialogTitle>
          <DialogDescription>{t('testHint')}</DialogDescription>
        </DialogHeader>
        <div className="flex flex-col gap-2">
          <Label htmlFor="mail-test-to">{t('testTo')}</Label>
          <Input id="mail-test-to" type="email" dir="ltr" value={to} onChange={(e) => setTo(e.target.value)} autoFocus />
        </div>
        <DialogFooter>
          <Button variant="outline" onClick={onClose}>{tc('cancel')}</Button>
          <Button disabled={busy || !to.includes('@')} onClick={send}>{busy ? <Loader2 className="size-4 animate-spin" /> : <Send className="size-4 rtl:-scale-x-100" />}{t('testSend')}</Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}

function templateLabel(key: string, t: ReturnType<typeof useTranslations<'mail.settings'>>) {
  return key.startsWith('Dunning.') ? t('templateKeys.dunning', { level: key.slice('Dunning.'.length) }) : t(`templateKeys.${key}` as 'templateKeys.Quote');
}

function Templates() {
  const t = useTranslations('mail.settings');
  const tc = useTranslations('common');
  const can = useCan();
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const readOnly = !can('Settings.Manage');
  const { data = [] } = useQuery({ queryKey: ['/mail/templates'], queryFn: () => api.get<Template[]>('/mail/templates') });
  const keys = [...new Set(data.map((x) => x.key))];
  const [key, setKey] = useState('Invoice');
  const [language, setLanguage] = useState<'Fr' | 'Ar'>('Fr');
  const current = data.find((x) => x.key === key && x.language === language);
  const [subject, setSubject] = useState('');
  const [body, setBody] = useState('');
  const [busy, setBusy] = useState(false);
  const [source, setSource] = useState<Template>();
  if (current && current !== source) {
    setSource(current);
    setSubject(current.subject);
    setBody(current.body);
  }

  const save = async () => {
    setBusy(true);
    try {
      const list = await api.put<Template[]>('/mail/templates', { items: [{ key, language, subject, body }] });
      queryClient.setQueryData(['/mail/templates'], list);
      toast.success(tc('saved'));
    } catch (e) {
      onError(e);
    } finally {
      setBusy(false);
    }
  };
  const reset = async () => {
    setBusy(true);
    try {
      const list = await api.delete<Template[]>(`/mail/templates/${key}/${language}`);
      queryClient.setQueryData(['/mail/templates'], list);
      toast.success(t('resetDone'));
    } catch (e) {
      onError(e);
    } finally {
      setBusy(false);
    }
  };

  return (
    <Card>
      <CardContent className="flex flex-col gap-4 pt-6">
        <div className="flex flex-wrap items-end gap-3">
          <div className="flex flex-col gap-2">
            <Label>{t('template')}</Label>
            <Select value={key} onValueChange={setKey}>
              <SelectTrigger className="w-60"><SelectValue /></SelectTrigger>
              <SelectContent>{keys.map((k) => <SelectItem key={k} value={k}>{templateLabel(k, t)}</SelectItem>)}</SelectContent>
            </Select>
          </div>
          <Tabs value={language} onValueChange={(v) => setLanguage(v as 'Fr' | 'Ar')}>
            <TabsList>
              <TabsTrigger value="Fr">{t('languages.Fr')}</TabsTrigger>
              <TabsTrigger value="Ar">{t('languages.Ar')}</TabsTrigger>
            </TabsList>
          </Tabs>
          {current && <StatusBadge tone={current.isDefault ? 'neutral' : 'info'}>{current.isDefault ? t('isDefault') : t('customized')}</StatusBadge>}
        </div>
        <div className="flex flex-col gap-2">
          <Label htmlFor="tpl-subject">{t('subject')}</Label>
          <Input id="tpl-subject" value={subject} onChange={(e) => setSubject(e.target.value)} maxLength={300} disabled={readOnly} dir={language === 'Ar' ? 'rtl' : 'ltr'} />
        </div>
        <div className="flex flex-col gap-2">
          <Label htmlFor="tpl-body">{t('body')}</Label>
          <Textarea id="tpl-body" rows={12} value={body} onChange={(e) => setBody(e.target.value)} maxLength={10000} disabled={readOnly} dir={language === 'Ar' ? 'rtl' : 'ltr'} />
        </div>
        {current && (
          <div className="text-sm">
            <span className="text-muted-foreground">{t('placeholders')} </span>
            {current.placeholders.map((p) => <code key={p} className="bg-muted me-1 rounded px-1 text-xs" dir="ltr">{`{${p}}`}</code>)}
            <p className="text-muted-foreground mt-1 text-xs">{t('placeholdersHint')}</p>
          </div>
        )}
        {!readOnly && (
          <div className="flex flex-wrap gap-2">
            <Button disabled={busy || !subject.trim() || !body.trim()} onClick={save}>{tc('save')}</Button>
            <Button variant="outline" disabled={busy || current?.isDefault} onClick={reset}><RotateCcw className="size-4" />{t('reset')}</Button>
          </div>
        )}
      </CardContent>
    </Card>
  );
}

function DunningLevels() {
  const t = useTranslations('mail.settings');
  const tc = useTranslations('common');
  const can = useCan();
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const readOnly = !can('Settings.Manage');
  const { data } = useSettings();
  const [value, setValue] = useState('');
  const [busy, setBusy] = useState(false);
  const [source, setSource] = useState<Settings>();
  if (data && data !== source) {
    setSource(data);
    setValue(data.dunningLevelDays.join(', '));
  }
  const days = value.split(/[,;]/).map((x) => x.trim()).filter(Boolean).map(Number);
  const valid = days.length >= 1 && days.length <= 5 && days.every((d, i) => Number.isInteger(d) && d >= 0 && d <= 3650 && (i === 0 || d > days[i - 1]!));

  const save = async () => {
    if (!data) return;
    setBusy(true);
    try {
      await api.put('/mail/settings', payload(data, { dunningLevelDays: days }));
      await Promise.all(['/mail/settings', '/mail/templates', '/sales/dunning'].map((k) => queryClient.invalidateQueries({ queryKey: [k] })));
      toast.success(tc('saved'));
    } catch (e) {
      onError(e);
    } finally {
      setBusy(false);
    }
  };

  return (
    <Card>
      <CardContent className="flex max-w-2xl flex-col gap-4 pt-6">
        <div className="flex flex-col gap-2">
          <Label htmlFor="dunning-days">{t('dunningDays')}</Label>
          <Input id="dunning-days" dir="ltr" className="w-60" value={value} onChange={(e) => setValue(e.target.value)} disabled={readOnly} aria-invalid={!valid} />
          {!valid && <p className="text-destructive text-sm">{t('dunningDaysInvalid')}</p>}
          <p className="text-muted-foreground text-sm">{t('dunningDaysHint')}</p>
        </div>
        {valid && (
          <ul className="text-sm">
            {days.map((d, i) => <li key={i}>{t('levelFrom', { level: String(i + 1), days: String(d) })}</li>)}
          </ul>
        )}
        <p className="text-muted-foreground text-sm">{t('dunningRule')}</p>
        {!readOnly && <div><Button disabled={busy || !valid} onClick={save}>{tc('save')}</Button></div>}
      </CardContent>
    </Card>
  );
}
