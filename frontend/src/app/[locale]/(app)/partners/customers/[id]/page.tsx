'use client';

import { useTranslations } from 'next-intl';
import { use } from 'react';
import { RecordHistory } from '@/components/audit/activity';
import { CustomerDunningHistory } from '@/components/mail/customer-dunning';
import { PartnerEditor } from '@/components/partners/partner-editor';
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { useCan } from '@/lib/session';

export default function Page({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  const t = useTranslations('mail.customerTabs');
  const ta = useTranslations('activity');
  const can = useCan();
  if (id === 'new') return <PartnerEditor kind="customers" id={id} />;
  // « Fiche » keeps the customer form as it was; « Relances » lists the reminders sent; « Historique » every action on the customer.
  return (
    <Tabs defaultValue="profile">
      <TabsList className="mb-2">
        <TabsTrigger value="profile">{t('profile')}</TabsTrigger>
        {can('Sales.Dunning') && <TabsTrigger value="dunning">{t('dunning')}</TabsTrigger>}
        <TabsTrigger value="history">{ta('historyTitle')}</TabsTrigger>
      </TabsList>
      <TabsContent value="profile"><PartnerEditor kind="customers" id={id} /></TabsContent>
      {can('Sales.Dunning') && <TabsContent value="dunning"><CustomerDunningHistory customerId={id} /></TabsContent>}
      <TabsContent value="history"><RecordHistory segment="customers" id={id} defaultOpen /></TabsContent>
    </Tabs>
  );
}
