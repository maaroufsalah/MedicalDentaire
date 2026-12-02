'use client';

import { Plus } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { DocumentList } from '@/components/documents/document-list';
import { PageHeader } from '@/components/layout/page-header';
import { Button } from '@/components/ui/button';
import { Link } from '@/i18n/navigation';
import { useCan } from '@/lib/session';

export default function SupplierInvoicesPage() {
  const t = useTranslations('purchasing');
  const can = useCan();
  return (
    <>
      <PageHeader title={t('invoices.title')} description={t('invoices.hint')} actions={can('Purchasing.ManageInvoices') && <Button size="sm" asChild><Link href="/purchasing/invoices/new"><Plus className="size-4" />{t('invoices.new')}</Link></Button>} />
      <DocumentList endpoint="/purchasing/invoices" href="/purchasing/invoices" partnerLabel={t('supplier')} showBalance referenceLabel={t('invoices.supplierRef')}
        statuses={['Draft', 'Validated', 'PartiallyPaid', 'Paid', 'Cancelled']} />
    </>
  );
}
