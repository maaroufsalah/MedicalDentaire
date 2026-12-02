'use client';

import { Plus } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { DocumentList } from '@/components/documents/document-list';
import { PageHeader } from '@/components/layout/page-header';
import { PermissionGate } from '@/components/layout/permission-gate';
import { Button } from '@/components/ui/button';
import { Switch } from '@/components/ui/switch';
import { useListParams } from '@/hooks/use-list-params';
import { Link } from '@/i18n/navigation';
import { useCan } from '@/lib/session';

export default function InvoicesPage() {
  const t = useTranslations('sales');
  const can = useCan();
  const [params, setParams] = useListParams();
  return (
    <PermissionGate permission="Sales.View">
      <PageHeader title={t('invoices.title')} description={t('invoices.hint')} actions={can('Sales.Invoice') && <Button size="sm" variant="outline" asChild><Link href="/sales/invoices/new"><Plus className="size-4" />{t('invoices.new')}</Link></Button>} />
      <DocumentList endpoint="/sales/invoices" href="/sales/invoices" partnerLabel={t('customer')} showBalance showProgress progressLabel={t('settled')} empty={t('invoices.empty')}
        statuses={['Draft', 'Issued', 'PartiallyPaid', 'Paid', 'Cancelled']}
        toolbar={
          <label className="flex items-center gap-2 text-sm">
            <Switch checked={params.overdue === 'true'} onCheckedChange={(v) => setParams({ overdue: v ? 'true' : undefined })} />
            {t('invoices.overdueOnly')}
          </label>
        } />
    </PermissionGate>
  );
}
