'use client';

import { useQuery, useQueryClient } from '@tanstack/react-query';
import { Loader2, Mail } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useState } from 'react';
import { toast } from 'sonner';
import { Button } from '@/components/ui/button';
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Switch } from '@/components/ui/switch';
import { Textarea } from '@/components/ui/textarea';
import { api } from '@/lib/api-client';
import { useApiErrorHandler } from '@/lib/errors';
import { useFormat } from '@/lib/format';
import { type MailLanguage, splitAddresses } from './send-email';

type Suggestion = { name: string; email: string };
type Invoice = { invoiceId: string; number: string; dueDate: string; daysOverdue: number; balance: number; lastLevel: number | null };
type Group = { customerId: string; customerName: string; level: number; to: string[]; suggestions: Suggestion[]; subject: string; body: string; invoices: Invoice[]; total: number };
type Preview = { enabled: boolean; levels: number; groups: Group[] };
type Edit = { to: string; cc: string; subject: string; body: string };

/**
 * « Envoyer les relances »: one e-mail per customer grouping its selected overdue invoices, at the suggested level
 * (or a level forced for all), in FR or AR, optionally with the statement PDF. Each e-mail can be edited before sending.
 */
export function DunningDialog({ invoiceIds, onClose, onSent }: { invoiceIds: string[]; onClose: () => void; onSent: () => void }) {
  const t = useTranslations('mail.dunning');
  const tm = useTranslations('mail');
  const tc = useTranslations('common');
  const fmt = useFormat();
  const queryClient = useQueryClient();
  const onError = useApiErrorHandler();
  const [language, setLanguage] = useState<MailLanguage>('Fr');
  const [level, setLevel] = useState<string>('auto');
  const [attachStatement, setAttachStatement] = useState(true);
  const [edits, setEdits] = useState<Record<string, Edit>>({});
  const [busy, setBusy] = useState(false);
  const preview = useQuery({
    queryKey: ['/sales/dunning/preview', invoiceIds, language, level],
    queryFn: () => api.post<Preview>('/sales/dunning/preview', { invoiceIds, language, level: level === 'auto' ? null : Number(level) }),
  });

  // Template changes (language, level) replace subject and body; recipients typed so far are kept.
  const [source, setSource] = useState<Preview>();
  if (preview.data && preview.data !== source) {
    setSource(preview.data);
    setEdits(Object.fromEntries(preview.data.groups.map((g) => [g.customerId, {
      to: edits[g.customerId]?.to ?? g.to.join(', '), cc: edits[g.customerId]?.cc ?? '', subject: g.subject, body: g.body,
    }])));
  }

  const patch = (id: string, change: Partial<Edit>) => setEdits((e) => ({ ...e, [id]: { ...e[id]!, ...change } }));
  const groups = preview.data?.groups ?? [];
  const ready = groups.length > 0 && groups.every((g) => edits[g.customerId] && splitAddresses(edits[g.customerId]!.to).length > 0);

  const send = async () => {
    setBusy(true);
    try {
      const result = await api.post<{ emails: number; invoices: number }>('/sales/dunning/send', {
        language, attachStatement,
        groups: groups.map((g) => {
          const e = edits[g.customerId]!;
          return { customerId: g.customerId, invoiceIds: g.invoices.map((i) => i.invoiceId), level: g.level, to: splitAddresses(e.to), cc: splitAddresses(e.cc), subject: e.subject, body: e.body };
        }),
      });
      await queryClient.invalidateQueries({ queryKey: ['/sales/dunning'] });
      toast.success(t('sent', { emails: String(result.emails), invoices: String(result.invoices) }));
      onSent();
    } catch (e) {
      onError(e);
      setBusy(false);
    }
  };

  return (
    <Dialog open onOpenChange={(open) => !open && onClose()}>
      <DialogContent className="max-h-[90dvh] overflow-y-auto sm:max-w-3xl">
        <DialogHeader>
          <DialogTitle>{t('dialogTitle')}</DialogTitle>
          <DialogDescription>{t('dialogHint', { count: String(groups.length) })}</DialogDescription>
        </DialogHeader>
        <div className="flex flex-wrap items-end gap-4">
          <div className="flex flex-col gap-2">
            <Label>{tm('language')}</Label>
            <Select value={language} onValueChange={(v) => setLanguage(v as MailLanguage)}>
              <SelectTrigger className="w-40"><SelectValue /></SelectTrigger>
              <SelectContent>{(['Fr', 'Ar'] as const).map((l) => <SelectItem key={l} value={l}>{tm(`languages.${l}`)}</SelectItem>)}</SelectContent>
            </Select>
          </div>
          <div className="flex flex-col gap-2">
            <Label>{t('level')}</Label>
            <Select value={level} onValueChange={setLevel}>
              <SelectTrigger className="w-48"><SelectValue /></SelectTrigger>
              <SelectContent>
                <SelectItem value="auto">{t('levelSuggested')}</SelectItem>
                {Array.from({ length: preview.data?.levels ?? 3 }, (_, i) => <SelectItem key={i} value={String(i + 1)}>{t('levelOption', { level: String(i + 1) })}</SelectItem>)}
              </SelectContent>
            </Select>
          </div>
          <label className="flex h-9 items-center gap-3 text-sm"><Switch checked={attachStatement} onCheckedChange={setAttachStatement} />{t('attachStatement')}</label>
        </div>
        {preview.isError ? (
          <p className="text-destructive text-sm" role="alert">{tc('loadError')}</p>
        ) : !preview.data ? (
          <div className="flex justify-center py-10"><Loader2 className="text-muted-foreground size-6 animate-spin" /></div>
        ) : (
          <div className="flex flex-col gap-4">
            {!preview.data.enabled && <p className="bg-warning-subtle text-warning rounded-md px-3 py-2 text-sm" role="note">{tm('disabledHint')}</p>}
            {groups.map((g) => {
              const e = edits[g.customerId];
              if (!e) return null;
              return (
                <div key={g.customerId} className="flex flex-col gap-3 rounded-lg border p-3">
                  <div className="flex flex-wrap items-baseline justify-between gap-2">
                    <span className="font-medium">{g.customerName}</span>
                    <span className="text-sm">{t('levelOption', { level: String(g.level) })} · {t('total')} <span className="tabular font-semibold">{fmt.money(g.total)}</span></span>
                  </div>
                  <p className="text-muted-foreground text-xs" dir="ltr">{g.invoices.map((i) => i.number).join(', ')}</p>
                  <div className="grid gap-3 sm:grid-cols-2">
                    <div className="flex flex-col gap-1">
                      <Label htmlFor={`to-${g.customerId}`}>{tm('to')}</Label>
                      <Input id={`to-${g.customerId}`} dir="ltr" value={e.to} onChange={(x) => patch(g.customerId, { to: x.target.value })} aria-invalid={splitAddresses(e.to).length === 0} />
                      {g.suggestions.length === 0 && <p className="text-warning text-xs">{tm('noRecipient')}</p>}
                    </div>
                    <div className="flex flex-col gap-1">
                      <Label htmlFor={`cc-${g.customerId}`}>{tm('cc')}</Label>
                      <Input id={`cc-${g.customerId}`} dir="ltr" value={e.cc} onChange={(x) => patch(g.customerId, { cc: x.target.value })} />
                    </div>
                  </div>
                  <div className="flex flex-col gap-1">
                    <Label htmlFor={`subject-${g.customerId}`}>{tm('subject')}</Label>
                    <Input id={`subject-${g.customerId}`} value={e.subject} onChange={(x) => patch(g.customerId, { subject: x.target.value })} dir={language === 'Ar' ? 'rtl' : 'ltr'} />
                  </div>
                  <div className="flex flex-col gap-1">
                    <Label htmlFor={`body-${g.customerId}`}>{tm('body')}</Label>
                    <Textarea id={`body-${g.customerId}`} rows={groups.length > 1 ? 6 : 10} value={e.body} onChange={(x) => patch(g.customerId, { body: x.target.value })} dir={language === 'Ar' ? 'rtl' : 'ltr'} />
                  </div>
                </div>
              );
            })}
          </div>
        )}
        <DialogFooter>
          <Button variant="outline" onClick={onClose}>{tc('cancel')}</Button>
          <Button disabled={busy || !ready || !preview.data?.enabled} onClick={send}>
            {busy ? <Loader2 className="size-4 animate-spin" /> : <Mail className="size-4" />}{t('sendCount', { count: String(groups.length) })}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
