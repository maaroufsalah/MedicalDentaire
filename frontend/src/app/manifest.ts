import type { MetadataRoute } from 'next';
import { logosOf } from '@/components/site/brand-mark';
import { publicFileUrl } from '@/components/site/types';
import { getPublicSite } from '@/lib/site-server';

/**
 * Web app manifest of the tenant serving this host (phone shortcut, PWA): its name and its application icons from
 * Paramètres → Société → Identité visuelle. Nothing product-specific: without settings the API answers a neutral name.
 */
export default async function manifest(): Promise<MetadataRoute.Manifest> {
  const branding = (await getPublicSite())?.branding;
  const logos = branding ? logosOf(branding) : null;
  const icons: MetadataRoute.Manifest['icons'] = [];
  if (logos?.appIcon180) icons.push({ src: publicFileUrl(logos.appIcon180), sizes: '180x180', type: 'image/png' });
  if (logos?.appIcon512) icons.push({ src: publicFileUrl(logos.appIcon512), sizes: '512x512', type: 'image/png', purpose: 'any' });
  return {
    name: branding?.name ?? '',
    short_name: branding?.name ?? '',
    start_url: '/',
    display: 'standalone',
    theme_color: branding?.color ?? undefined,
    icons,
  };
}
