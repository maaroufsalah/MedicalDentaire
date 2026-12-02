'use client';

import { Plus } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { PageHeader } from '@/components/layout/page-header';
import { OperationList } from '@/components/stock/operation-list';
import { Button } from '@/components/ui/button';
import { Link } from '@/i18n/navigation';

export default function TransfersPage() {
  const t = useTranslations('stock');
  return (
    <>
      <PageHeader title={t('transfersTitle')} description={t('transfersHint')} actions={<Button size="sm" asChild><Link href="/stock/transfers/new"><Plus className="size-4" />{t('newTransfer')}</Link></Button>} />
      <OperationList endpoint="/stock/transfers" href="/stock/transfers" targetLabel={t('toWarehouse')} />
    </>
  );
}
