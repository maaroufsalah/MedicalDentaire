import { cookies, headers } from 'next/headers';
import { cache } from 'react';
import type { PublicSite } from '@/components/site/types';
import { SHOWCASE_TAG } from './site-tags';

const apiUrl = process.env.API_URL ?? 'http://localhost:5080';

/** Host name the visitor typed (behind Nginx: X-Forwarded-Host). It selects the tenant. */
export async function requestHost() {
  const h = await headers();
  return (h.get('x-forwarded-host') ?? h.get('host') ?? '').split(',')[0]?.trim() ?? '';
}

/**
 * Public site of the tenant serving this host, rendered on the server. Cached by host for five minutes and
 * dropped at once when an administrator saves (tag). Null when the API is unreachable or the host unknown:
 * callers then fall back to neutral defaults rather than failing the page.
 */
export const getPublicSite = cache(async (): Promise<PublicSite | null> => {
  const host = await requestHost();
  try {
    const response = await fetch(`${apiUrl}/api/public/site?host=${encodeURIComponent(host)}`, {
      next: { revalidate: 300, tags: [SHOWCASE_TAG] },
      headers: { Accept: 'application/json' },
    });
    return response.ok ? ((await response.json()) as PublicSite) : null;
  } catch {
    return null;
  }
});

/** A refreshable session exists (non-secret marker cookie): show « Accéder à mon espace » instead of « Se connecter ». */
export async function hasSession() {
  const jar = await cookies();
  return jar.has('md_at') || jar.has('md_session');
}
