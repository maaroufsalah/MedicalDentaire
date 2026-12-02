'use client';

import { useTranslations } from 'next-intl';
import { DocumentList } from '@/components/documents/document-list';
import { PageHeader } from '@/components/layout/page-header';
import { PermissionGate } from '@/components/layout/permission-gate';

export default function CreditNotesPage() {
  const t = useTranslations('sales');
  return (
    <PermissionGate permission="Sales.View">
      <PageHeader title={t('creditNotes.title')} description={t('creditNotes.listHint')} />
      <DocumentList endpoint="/sales/credit-notes" href="/sales/credit-notes" partnerLabel={t('customer')} referenceLabel={t('invoice')} empty={t('creditNotes.empty')} statuses={['Draft', 'Issued', 'Cancelled']} />
    </PermissionGate>
  );
}
