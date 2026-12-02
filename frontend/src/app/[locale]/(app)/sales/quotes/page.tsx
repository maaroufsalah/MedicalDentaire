'use client';

import { Plus } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { DocumentList } from '@/components/documents/document-list';
import { PageHeader } from '@/components/layout/page-header';
import { PermissionGate } from '@/components/layout/permission-gate';
import { Button } from '@/components/ui/button';
import { Link } from '@/i18n/navigation';
import { useCan } from '@/lib/session';

export default function QuotesPage() {
  const t = useTranslations('sales');
  const can = useCan();
  return (
    <PermissionGate permission="Sales.View">
      <PageHeader title={t('quotes.title')} description={t('quotes.hint')} actions={can('Sales.ManageQuotes') && <Button size="sm" asChild><Link href="/sales/quotes/new"><Plus className="size-4" />{t('quotes.new')}</Link></Button>} />
      <DocumentList endpoint="/sales/quotes" href="/sales/quotes" partnerLabel={t('customer')} empty={t('quotes.empty')}
        statuses={['Draft', 'Sent', 'Accepted', 'Rejected', 'Expired', 'Converted']} />
    </PermissionGate>
  );
}
