'use client';

import { Store } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { PageHeader } from '@/components/layout/page-header';
import { PermissionGate } from '@/components/layout/permission-gate';
import { TicketHistory } from '@/components/pos/ticket-history';
import { Button } from '@/components/ui/button';
import { Link, useRouter } from '@/i18n/navigation';

/** Caisse → Tickets: counter tickets and invoices, reprint, convert a ticket into an invoice, start a return at the till. */
export default function TicketsPage() {
  const t = useTranslations('pos.history');
  const router = useRouter();
  return (
    <PermissionGate permission="Cash.Pos">
      <PageHeader title={t('title')} description={t('hint')} actions={
        <Button size="sm" asChild><Link href="/cash/pos"><Store className="size-4" />{t('goToPos')}</Link></Button>
      } />
      {/* A return refunds from an open drawer, so it is finished on the till. */}
      <TicketHistory onReturn={(ticket) => router.push(`/cash/pos?return=${ticket.id}`)} />
    </PermissionGate>
  );
}
