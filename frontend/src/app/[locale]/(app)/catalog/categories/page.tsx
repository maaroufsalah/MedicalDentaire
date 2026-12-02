'use client';

import { useTranslations } from 'next-intl';
import { NamedCrud } from '@/components/catalog/named-crud';
import { PageHeader } from '@/components/layout/page-header';
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';

export default function CategoriesPage() {
  const t = useTranslations('catalog');
  return (
    <>
      <PageHeader title={t('categoriesTitle')} description={t('categoriesHint')} />
      <Tabs defaultValue="categories">
        <TabsList>
          <TabsTrigger value="categories">{t('tabs.categories')}</TabsTrigger>
          <TabsTrigger value="units">{t('tabs.units')}</TabsTrigger>
        </TabsList>
        <TabsContent value="categories"><NamedCrud kind="categories" /></TabsContent>
        <TabsContent value="units"><NamedCrud kind="units" /></TabsContent>
      </Tabs>
    </>
  );
}
