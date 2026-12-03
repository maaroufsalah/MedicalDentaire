'use client';

import { useQuery } from '@tanstack/react-query';
import { Mail } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { StatusBadge, type Tone } from '@/components/data/status-badge';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import { api } from '@/lib/api-client';
import { useFormat } from '@/lib/format';
import type { MailDocumentSlug } from './send-email';

export type MailHistoryItem = {
  id: string; at: string; to: string; cc: string | null; subject: string; status: 'Queued' | 'Sent' | 'Failed'; attempts: number; lastError: string | null;
  sentAt: string | null; userName: string | null; purpose: 'Document' | 'Dunning' | 'Test'; dunningLevel: number | null; language: 'Fr' | 'Ar'; attachments: string[];
};

export const mailStatusTone: Record<MailHistoryItem['status'], Tone> = { Queued: 'info', Sent: 'success', Failed: 'danger' };

/** Table of sent e-mails (documents and reminders), shared by the document pages and the customer's « Relances » tab. */
export function MailHistoryTable({ items, extra }: { items: MailHistoryItem[]; extra?: (item: MailHistoryItem) => React.ReactNode }) {
  const t = useTranslations('mail.history');
  const fmt = useFormat();
  return (
    <div className="overflow-x-auto rounded-md border">
      <Table>
        <TableHeader>
          <TableRow>
            <TableHead>{t('date')}</TableHead>
            <TableHead>{t('to')}</TableHead>
            <TableHead>{t('subject')}</TableHead>
            <TableHead>{t('status')}</TableHead>
            <TableHead>{t('by')}</TableHead>
          </TableRow>
        </TableHeader>
        <TableBody>
          {items.map((m) => (
            <TableRow key={m.id}>
              <TableCell className="whitespace-nowrap">{fmt.dateTime(m.at)}</TableCell>
              <TableCell className="max-w-56 truncate text-xs" dir="ltr" title={[m.to, m.cc].filter(Boolean).join(' · ')}>{m.to}{m.cc ? <span className="text-muted-foreground"> · Cc {m.cc}</span> : null}</TableCell>
              <TableCell>
                <div className="max-w-80 truncate" title={m.subject}>{m.subject}</div>
                <div className="text-muted-foreground text-xs">
                  {m.purpose === 'Dunning' && m.dunningLevel ? t('level', { level: String(m.dunningLevel) }) : t(`purposes.${m.purpose}`)}
                  {' · '}{t(`languages.${m.language}`)}
                  {m.attachments.length > 0 && <> · <span dir="ltr">{m.attachments.join(', ')}</span></>}
                </div>
                {extra?.(m)}
              </TableCell>
              <TableCell>
                <StatusBadge tone={mailStatusTone[m.status]}>{t(`statuses.${m.status}`)}</StatusBadge>
                {m.status !== 'Sent' && m.attempts > 0 && <div className="text-muted-foreground mt-1 text-xs">{t('attempts', { count: String(m.attempts) })}</div>}
                {m.lastError && <div className="text-destructive mt-1 max-w-56 truncate text-xs" title={m.lastError} dir="ltr">{m.lastError}</div>}
              </TableCell>
              <TableCell className="whitespace-nowrap">{m.userName ?? '—'}</TableCell>
            </TableRow>
          ))}
        </TableBody>
      </Table>
    </div>
  );
}

/** « E-mails envoyés » card of a document: hidden while nothing was ever sent. Queued e-mails refresh until they leave. */
export function EmailHistory({ type, id }: { type: MailDocumentSlug; id: string }) {
  const t = useTranslations('mail.history');
  const { data } = useQuery({
    queryKey: ['/mail/history', type, id],
    queryFn: () => api.get<MailHistoryItem[]>(`/mail/documents/${type}/${id}/history`),
    refetchInterval: (q) => (q.state.data?.some((m) => m.status === 'Queued') ? 5_000 : false),
  });
  if (!data || data.length === 0) return null;
  return (
    <Card className="mt-4">
      <CardHeader><CardTitle className="flex items-center gap-2 text-base"><Mail className="size-4" />{t('title')}</CardTitle></CardHeader>
      <CardContent><MailHistoryTable items={data} /></CardContent>
    </Card>
  );
}
