'use client';

import { useQuery } from '@tanstack/react-query';
import { useTranslations } from 'next-intl';
import { useSyncExternalStore } from 'react';
import { SiteView } from '@/components/site/site-view';
import { PREVIEW_KEY, type CategorySite, type PublicService, type ShowcaseContent, type ShowcaseSettings } from '@/components/site/types';
import { api } from '@/lib/api-client';

const subscribe = (onChange: () => void) => {
  window.addEventListener('storage', onChange);
  return () => window.removeEventListener('storage', onChange);
};

/**
 * Preview of the public homepage with the unsaved draft of « Paramètres → Site vitrine » (handed over through
 * local storage), or the saved content when there is no draft. Needs the site permission; nothing is published.
 */
export default function SitePreviewPage() {
  const t = useTranslations('settings.showcase');
  const raw = useSyncExternalStore(subscribe, () => localStorage.getItem(PREVIEW_KEY), () => null);
  const { data } = useQuery({ queryKey: ['/settings/showcase'], queryFn: () => api.get<ShowcaseSettings>('/settings/showcase') });
  const { data: categories = [] } = useQuery({
    queryKey: ['/settings/showcase/categories'], queryFn: () => api.get<CategorySite[]>('/settings/showcase/categories'),
  });
  if (!data) return null;

  // Catalogue and services are saved records, not part of the draft: the preview shows what is visible today.
  // Featured products are only listed by the public API, so the preview leaves them out.
  const catalog = {
    categories: categories.filter((c) => c.isVisibleOnSite).sort((a, b) => a.siteOrder - b.siteOrder).map((c) => ({
      id: c.id, name: c.name, nameAr: c.nameAr, description: c.siteDescription, descriptionAr: c.siteDescriptionAr, imageId: c.imageFileId,
    })),
    featured: [],
    showPrices: data.showPrices,
  };
  const services: PublicService[] = data.services.filter((s) => s.isVisible).sort((a, b) => a.sortOrder - b.sortOrder)
    .map((s, i) => ({ ...s, id: s.id ?? `template-${i}` }));
  // Same rule as the public API: legal identifiers stay hidden until the administrator publishes them.
  const company = data.showLegalMentions ? data.company : { ...data.company, ice: null, rc: null, identifiantFiscal: null };

  let content: ShowcaseContent = data.content;
  try {
    if (raw) content = (JSON.parse(raw) as { content: ShowcaseContent }).content ?? content;
  } catch {
    // A corrupt draft falls back to the saved content.
  }

  return (
    <>
      <div role="status" className="bg-foreground text-background sticky top-0 z-50 px-4 py-2 text-center text-xs font-medium">{t('previewBanner')}</div>
      <SiteView branding={data.branding} company={company} content={content} catalog={catalog} services={services} signedIn preview />
    </>
  );
}
