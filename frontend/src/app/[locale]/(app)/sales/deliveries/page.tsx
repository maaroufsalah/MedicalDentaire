'use client';

import { useTranslations } from 'next-intl';
import { DocumentList } from '@/components/documents/document-list';
import { PageHeader } from '@/components/layout/page-header';
import { PermissionGate } from '@/components/layout/permission-gate';

export default function DeliveriesPage() {
  const t = useTranslations('sales');
  return (
    <PermissionGate permission="Sales.View">
      <PageHeader title={t('deliveries.title')} description={t('deliveries.hint')} />
      <DocumentList endpoint="/sales/deliveries" href="/sales/deliveries" partnerLabel={t('customer')} showAmount={false} showProgress progressLabel={t('deliveries.picked')}
        referenceLabel={t('order')} empty={t('deliveries.empty')} statuses={['Draft', 'Validated', 'Returned', 'Cancelled']} />
    </PermissionGate>
  );
}
