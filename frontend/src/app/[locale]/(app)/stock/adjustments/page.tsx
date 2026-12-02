'use client';

import { Plus } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { PageHeader } from '@/components/layout/page-header';
import { OperationList } from '@/components/stock/operation-list';
import { Button } from '@/components/ui/button';
import { Link } from '@/i18n/navigation';

export default function AdjustmentsPage() {
  const t = useTranslations('stock');
  return (
    <>
      <PageHeader title={t('adjustmentsTitle')} description={t('adjustmentsHint')} actions={<Button size="sm" asChild><Link href="/stock/adjustments/new"><Plus className="size-4" />{t('newAdjustment')}</Link></Button>} />
      <OperationList endpoint="/stock/adjustments" href="/stock/adjustments" />
    </>
  );
}
