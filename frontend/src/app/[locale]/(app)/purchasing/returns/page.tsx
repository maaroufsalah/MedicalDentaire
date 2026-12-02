'use client';

import { useTranslations } from 'next-intl';
import { DocumentList } from '@/components/documents/document-list';
import { PageHeader } from '@/components/layout/page-header';

export default function SupplierReturnsPage() {
  const t = useTranslations('purchasing');
  return (
    <>
      <PageHeader title={t('returns.title')} description={t('returns.hint')} />
      <DocumentList endpoint="/purchasing/returns" href="/purchasing/returns" partnerLabel={t('supplier')} showAmount={false} referenceLabel={t('returns.receipt')} statuses={['Draft', 'Validated']} />
    </>
  );
}
