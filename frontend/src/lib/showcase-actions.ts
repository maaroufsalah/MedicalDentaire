'use server';

import { updateTag } from 'next/cache';
import { SHOWCASE_TAG } from './site-tags';

/**
 * Drops the cached public pages (homepage, sign-in branding) after an administrator changed the site or the
 * company identity, so the next visitor sees the new version at once. Harmless if called by anyone: it only
 * forces a refetch of public data.
 */
export async function revalidateShowcase() {
  updateTag(SHOWCASE_TAG);
}
