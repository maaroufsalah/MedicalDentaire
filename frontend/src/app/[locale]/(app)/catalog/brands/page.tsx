'use client';

import { useTranslations } from 'next-intl';
import { NamedCrud } from '@/components/catalog/named-crud';
import { PageHeader } from '@/components/layout/page-header';

export default function BrandsPage() {
  const t = useTranslations('nav');
  return (
    <>
      <PageHeader title={t('brands')} />
      <NamedCrud kind="brands" />
    </>
  );
}
