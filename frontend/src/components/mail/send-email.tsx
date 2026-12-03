'use client';

import { useQuery, useQueryClient } from '@tanstack/react-query';
import { Loader2, Mail, Paperclip, Plus } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useState } from 'react';
import { toast } from 'sonner';
import { Button } from '@/components/ui/button';
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Textarea } from '@/components/ui/textarea';
import { api } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';
import { useCan } from '@/lib/session';

/** Route slugs of /api/mail/documents/{type}/{id}/… */
export type MailDocumentSlug = 'quote' | 'invoice' | 'credit-note' | 'customer-statement' | 'purchase-order';
export type MailLanguage = 'Fr' | 'Ar';

type Suggestion = { name: string; email: string };
type Draft = { enabled: boolean; language: MailLanguage; to: string[]; suggestions: Suggestion[]; subject: string; body: string; attachment: string };

/** Splits "a@x.ma; b@y.ma" into addresses. */
export const splitAddresses = (value: string) => value.split(/[,;]/).map((a) => a.trim()).filter(Boolean);

/** Whether the user may send e-mails and whether sending is enabled in the settings (send buttons are disabled otherwise). */
export function useMailStatus() {
  const can = useCan();
  const allowed = can('Mail.Send');
  const { data } = useQuery({ queryKey: ['/mail/status'], queryFn: () => api.get<{ enabled: boolean }>('/mail/status'), enabled: allowed, staleTime: 60_000 });
  return { allowed, enabled: data?.enabled ?? false, loaded: !!data };
}

/**
 * « Envoyer par e-mail »: hidden without the Mail.Send permission, disabled with a hint while sending is off.
 * Opens the dialog prefilled from the template (recipients, subject, body, PDF in the chosen language).
 */
export function SendEmailButton({ type, id, label, period, disabled }: {
  type: MailDocumentSlug; id: string; label?: string; period?: { from?: string; to?: string }; disabled?: boolean;
}) {
  const t = useTranslations('mail');
  const status = useMailStatus();
  const [open, setOpen] = useState(false);
  if (!status.allowed) return null;
  const off = !status.enabled;
  return (
    <>
      <span title={off && status.loaded ? t('disabledHint') : undefined} className="inline-flex">
        <Button type="button" variant="outline" size="sm" disabled={off || disabled} onClick={() => setOpen(true)}>
          <Mail className="size-4" />{label ?? t('send')}
        </Button>
      </span>
      {open && <SendEmailDialog type={type} id={id} period={period} onClose={() => setOpen(false)} />}
    </>
  );
}

function SendEmailDialog({ type, id, period, onClose }: { type: MailDocumentSlug; id: string; period?: { from?: string; to?: string }; onClose: () => void }) {
  const t = useTranslations('mail');
  const tc = useTranslations('common');
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const [language, setLanguage] = useState<MailLanguage>('Fr');
  const [to, setTo] = useState('');
  const [cc, setCc] = useState('');
  const [subject, setSubject] = useState('');
  const [body, setBody] = useState('');
  const [busy, setBusy] = useState(false);
  const draft = useQuery({
    queryKey: ['/mail/draft', type, id, language, period?.from, period?.to],
    queryFn: () => api.get<Draft>(`/mail/documents/${type}/${id}/draft`, { lang: language, from: period?.from, to: period?.to }),
  });

  // A new language reloads the template; the recipients typed so far are kept (state adjusted while rendering, no effect).
  const [source, setSource] = useState<Draft>();
  if (draft.data && draft.data !== source) {
    setSource(draft.data);
    setSubject(draft.data.subject);
    setBody(draft.data.body);
    if (!to) setTo(draft.data.to.join(', '));
  }

  const addRecipient = (email: string) => {
    const list = splitAddresses(to);
    if (!list.some((a) => a.toLowerCase() === email.toLowerCase())) setTo([...list, email].join(', '));
  };

  const send = async () => {
    setBusy(true);
    try {
      await api.post(`/mail/documents/${type}/${id}/send`, {
        language, to: splitAddresses(to), cc: splitAddresses(cc), subject, body, periodFrom: period?.from || null, periodTo: period?.to || null,
      });
      await queryClient.invalidateQueries({ queryKey: ['/mail/history', type, id] });
      toast.success(t('queued'));
      onClose();
    } catch (e) {
      onError(e);
      setBusy(false);
    }
  };

  const data = draft.data;
  return (
    <Dialog open onOpenChange={(open) => !open && onClose()}>
      <DialogContent className="max-h-[90dvh] overflow-y-auto sm:max-w-2xl">
        <DialogHeader>
          <DialogTitle>{t('dialogTitle')}</DialogTitle>
          <DialogDescription>{t('dialogHint')}</DialogDescription>
        </DialogHeader>
        {draft.isError ? (
          <p className="text-destructive text-sm" role="alert">{tc('loadError')}</p>
        ) : !data ? (
          <div className="flex justify-center py-10"><Loader2 className="text-muted-foreground size-6 animate-spin" /></div>
        ) : (
          <div className="flex flex-col gap-4">
            {!data.enabled && <p className="bg-warning-subtle text-warning rounded-md px-3 py-2 text-sm" role="note">{t('disabledHint')}</p>}
            <div className="flex flex-col gap-2 sm:w-48">
              <Label>{t('language')}</Label>
              <Select value={language} onValueChange={(v) => setLanguage(v as MailLanguage)}>
                <SelectTrigger className="w-full"><SelectValue /></SelectTrigger>
                <SelectContent>{(['Fr', 'Ar'] as const).map((l) => <SelectItem key={l} value={l}>{t(`languages.${l}`)}</SelectItem>)}</SelectContent>
              </Select>
            </div>
            <div className="flex flex-col gap-2">
              <Label htmlFor="mail-to">{t('to')}</Label>
              <Input id="mail-to" dir="ltr" value={to} onChange={(e) => setTo(e.target.value)} placeholder="contact@exemple.ma" />
              <p className="text-muted-foreground text-xs">{data.suggestions.length === 0 ? t('noRecipient') : t('recipientsHint')}</p>
              {data.suggestions.length > 0 && (
                <div className="flex flex-wrap gap-2">
                  {data.suggestions.map((s) => (
                    <Button key={s.email} type="button" variant="secondary" size="sm" className="h-7 text-xs" onClick={() => addRecipient(s.email)}>
                      <Plus className="size-3" />{s.name} <span dir="ltr" className="text-muted-foreground">{s.email}</span>
                    </Button>
                  ))}
                </div>
              )}
            </div>
            <div className="flex flex-col gap-2">
              <Label htmlFor="mail-cc">{t('cc')}</Label>
              <Input id="mail-cc" dir="ltr" value={cc} onChange={(e) => setCc(e.target.value)} />
            </div>
            <div className="flex flex-col gap-2">
              <Label htmlFor="mail-subject">{t('subject')}</Label>
              <Input id="mail-subject" value={subject} onChange={(e) => setSubject(e.target.value)} maxLength={300} dir={language === 'Ar' ? 'rtl' : 'ltr'} />
            </div>
            <div className="flex flex-col gap-2">
              <Label htmlFor="mail-body">{t('body')}</Label>
              <Textarea id="mail-body" rows={10} value={body} onChange={(e) => setBody(e.target.value)} maxLength={10000} dir={language === 'Ar' ? 'rtl' : 'ltr'} />
            </div>
            <p className="text-muted-foreground flex items-center gap-2 text-sm">
              <Paperclip className="size-4 shrink-0" />{t('attachment', { name: data.attachment, language: t(`languages.${language}`) })}
            </p>
          </div>
        )}
        <DialogFooter>
          <Button variant="outline" onClick={onClose}>{tc('cancel')}</Button>
          <Button disabled={busy || !data?.enabled || splitAddresses(to).length === 0 || !subject.trim() || !body.trim()} onClick={send}>
            {busy ? <Loader2 className="size-4 animate-spin" /> : <Mail className="size-4" />}{t('sendAction')}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
