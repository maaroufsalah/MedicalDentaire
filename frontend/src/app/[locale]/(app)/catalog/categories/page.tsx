'use client';

import { useTranslations } from 'next-intl';
import { NamedCrud } from '@/components/catalog/named-crud';
import { PageHeader } from '@/components/layout/page-header';
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { Link } from '@/i18n/navigation';
import { useCan } from '@/lib/session';

export default function CategoriesPage() {
  const t = useTranslations('catalog');
  const can = useCan();
  return (
    <>
      <PageHeader title={t('categoriesTitle')} description={t('categoriesHint')} />
      <Tabs defaultValue="categories">
        <TabsList>
          <TabsTrigger value="categories">{t('tabs.categories')}</TabsTrigger>
          <TabsTrigger value="units">{t('tabs.units')}</TabsTrigger>
        </TabsList>
        <TabsContent value="categories">
          {can('Showcase.Manage') && (
            <p className="text-muted-foreground mb-3 text-xs">
              {t.rich('siteHint', { link: (chunks) => <Link href="/settings/showcase" className="text-primary underline-offset-4 hover:underline">{chunks}</Link> })}
            </p>
          )}
          <NamedCrud kind="categories" />
        </TabsContent>
        <TabsContent value="units"><NamedCrud kind="units" /></TabsContent>
      </Tabs>
    </>
  );
}
