'use client';

import { Plus } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { DocumentList } from '@/components/documents/document-list';
import { PageHeader } from '@/components/layout/page-header';
import { PermissionGate } from '@/components/layout/permission-gate';
import { Button } from '@/components/ui/button';
import { Link } from '@/i18n/navigation';
import { useCan } from '@/lib/session';

export default function SupplierCreditNotesPage() {
  const t = useTranslations('purchasing');
  const can = useCan();
  return (
    <PermissionGate permission="Purchasing.View">
      <PageHeader title={t('creditNotes.title')} description={t('creditNotes.hint')} actions={can('Purchasing.ManageInvoices') && (
        <Button size="sm" asChild><Link href="/purchasing/credit-notes/new"><Plus className="size-4" />{t('creditNotes.new')}</Link></Button>
      )} />
      <DocumentList endpoint="/purchasing/credit-notes" href="/purchasing/credit-notes" partnerLabel={t('supplier')} referenceLabel={t('creditNotes.supplierRef')}
        showBalance empty={t('creditNotes.empty')} statuses={['Draft', 'Validated', 'Cancelled']} />
    </PermissionGate>
  );
}
