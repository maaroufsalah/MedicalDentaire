'use client';

import { Plus } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { DocumentList } from '@/components/documents/document-list';
import { PageHeader } from '@/components/layout/page-header';
import { Button } from '@/components/ui/button';
import { Link } from '@/i18n/navigation';
import { useCan } from '@/lib/session';

export default function PurchaseOrdersPage() {
  const t = useTranslations('purchasing');
  const can = useCan();
  return (
    <>
      <PageHeader title={t('orders.title')} description={t('orders.hint')} actions={can('Purchasing.ManageOrders') && <Button size="sm" asChild><Link href="/purchasing/orders/new"><Plus className="size-4" />{t('orders.new')}</Link></Button>} />
      <DocumentList endpoint="/purchasing/orders" href="/purchasing/orders" partnerLabel={t('supplier')} showProgress progressLabel={t('received')}
        statuses={['Draft', 'Confirmed', 'PartiallyReceived', 'Received', 'Closed', 'Cancelled']} />
    </>
  );
}
