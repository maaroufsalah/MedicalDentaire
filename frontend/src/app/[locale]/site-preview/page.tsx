'use client';

import { useQuery } from '@tanstack/react-query';
import { useTranslations } from 'next-intl';
import { useSyncExternalStore } from 'react';
import { SiteView } from '@/components/site/site-view';
import { PREVIEW_KEY, type ShowcaseContent, type ShowcaseSettings } from '@/components/site/types';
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
  if (!data) return null;

  let content: ShowcaseContent = data.content;
  try {
    if (raw) content = (JSON.parse(raw) as { content: ShowcaseContent }).content ?? content;
  } catch {
    // A corrupt draft falls back to the saved content.
  }

  return (
    <>
      <div role="status" className="bg-foreground text-background sticky top-0 z-50 px-4 py-2 text-center text-xs font-medium">{t('previewBanner')}</div>
      <SiteView branding={data.branding} company={data.company} content={content} signedIn preview />
    </>
  );
}
