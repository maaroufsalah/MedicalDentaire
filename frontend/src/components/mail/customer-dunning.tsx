'use client';

import { useQuery } from '@tanstack/react-query';
import { useTranslations } from 'next-intl';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Skeleton } from '@/components/ui/skeleton';
import { api } from '@/lib/api-client';
import { MailHistoryTable, type MailHistoryItem } from './email-history';

type Item = { mail: MailHistoryItem; invoices: string[] };

/** Tiers → client → onglet « Relances »: reminders sent to the customer, with the invoices each one listed. */
export function CustomerDunningHistory({ customerId }: { customerId: string }) {
  const t = useTranslations('mail.dunning');
  const { data, isLoading } = useQuery({
    queryKey: ['/sales/dunning', 'customer', customerId],
    queryFn: () => api.get<Item[]>(`/sales/dunning/customers/${customerId}`),
  });
  const invoices = new Map((data ?? []).map((x) => [x.mail.id, x.invoices]));
  return (
    <Card>
      <CardHeader><CardTitle className="text-base">{t('historyTitle')}</CardTitle></CardHeader>
      <CardContent>
        {isLoading ? <Skeleton className="h-32 w-full" />
          : !data?.length ? <p className="text-muted-foreground py-6 text-center text-sm">{t('historyEmpty')}</p>
          : <MailHistoryTable items={data.map((x) => x.mail)} extra={(m) => <div className="text-muted-foreground text-xs" dir="ltr">{invoices.get(m.id)?.join(', ')}</div>} />}
      </CardContent>
    </Card>
  );
}
