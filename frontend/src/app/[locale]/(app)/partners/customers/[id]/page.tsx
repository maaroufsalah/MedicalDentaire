'use client';

import { useTranslations } from 'next-intl';
import { use } from 'react';
import { CustomerDunningHistory } from '@/components/mail/customer-dunning';
import { PartnerEditor } from '@/components/partners/partner-editor';
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { useCan } from '@/lib/session';

export default function Page({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  const t = useTranslations('mail.customerTabs');
  const can = useCan();
  if (id === 'new' || !can('Sales.Dunning')) return <PartnerEditor kind="customers" id={id} />;
  // « Fiche » keeps the customer form as it was; « Relances » lists the reminders sent to this customer.
  return (
    <Tabs defaultValue="profile">
      <TabsList className="mb-2">
        <TabsTrigger value="profile">{t('profile')}</TabsTrigger>
        <TabsTrigger value="dunning">{t('dunning')}</TabsTrigger>
      </TabsList>
      <TabsContent value="profile"><PartnerEditor kind="customers" id={id} /></TabsContent>
      <TabsContent value="dunning"><CustomerDunningHistory customerId={id} /></TabsContent>
    </Tabs>
  );
}
