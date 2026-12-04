import type { Metadata } from 'next';
import { redirect } from 'next/navigation';
import { setRequestLocale } from 'next-intl/server';
import { SiteView } from '@/components/site/site-view';
import { pick, publicFileUrl } from '@/components/site/types';
import { getPublicSite, hasSession, requestHost } from '@/lib/site-server';

export async function generateMetadata({ params }: { params: Promise<{ locale: string }> }): Promise<Metadata> {
  const { locale } = await params;
  const site = await getPublicSite();
  if (!site?.content) return {};
  const name = site.branding.name;
  const seoTitle = pick(site.content.seo.title, locale);
  const description = pick(site.content.seo.description, locale) || pick(site.content.hero.text, locale);
  const image = site.content.seo.imageId ?? site.content.hero.imageId;
  const host = await requestHost();
  return {
    // Absolute: the layout's template would append the name a second time.
    title: { absolute: seoTitle ? `${seoTitle} · ${name}` : name },
    description,
    alternates: { canonical: '/' },
    openGraph: {
      title: seoTitle || name, description, siteName: name, type: 'website', locale: locale === 'ar' ? 'ar_MA' : 'fr_MA',
      images: image && host ? [{ url: `https://${host}${publicFileUrl(image)}` }] : undefined,
    },
  };
}

/**
 * Public homepage of the tenant serving this host. Rendered on the server from cached API data (revalidated when
 * the administrator saves). A tenant that switched its site off sends visitors to the sign-in page.
 */
export default async function HomePage({ params }: { params: Promise<{ locale: string }> }) {
  const { locale } = await params;
  setRequestLocale(locale);
  const [site, signedIn] = await Promise.all([getPublicSite(), hasSession()]);
  if (!site?.content) redirect(signedIn ? '/dashboard' : '/login');
  return (
    <SiteView branding={site.branding} company={site.company} content={site.content} catalog={site.catalog} services={site.services} signedIn={signedIn} />
  );
}
