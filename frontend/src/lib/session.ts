'use client';

import { useQuery } from '@tanstack/react-query';
import { ApiError, api } from './api-client';

export type SessionUser = {
  id: string;
  tenantId: string;
  email: string;
  fullName: string;
  locale: string;
  theme: string;
  tenantName: string;
  permissions: string[];
  /** Name the tenant shows (trade name, else legal name): ERP header. */
  companyName: string;
  logoFileId: string | null;
  /** Logo of each use, fallbacks applied by the API (main, dark background, symbol…). */
  logos?: import('@/components/site/types').BrandLogos | null;
  /** Palette to show (own pick when allowed, else the tenant default). */
  palette?: string;
  /** Own pick, null when following the tenant default. */
  preferredPalette?: string | null;
  defaultPalette?: string;
  /** False: the tenant imposes its palette, the Apparence entries are hidden. */
  allowUserPalette?: boolean;
};

/** A 5xx or a network failure: the API is (re)starting or unreachable, worth retrying. */
export function isTransient(error: unknown) {
  return !(error instanceof ApiError) || error.status >= 500;
}

/**
 * The session drives the whole menu, so it must survive an API restart: a booting API answers
 * 500 for several seconds (longer than the default 3 quick retries), after which the query used
 * to stay in error with an empty menu until a manual reload. Here transient failures are retried
 * for about a minute, and the query refetches on focus / reconnect while it is in error.
 */
export function useSession() {
  return useQuery({
    queryKey: ['session'],
    queryFn: () => api.get<SessionUser>('/auth/me'),
    staleTime: 5 * 60_000,
    retry: (count, error) => isTransient(error) && count < 15,
    retryDelay: (attempt) => Math.min(1000 * 2 ** attempt, 5000),
    refetchOnWindowFocus: (query) => query.state.status === 'error',
    refetchOnReconnect: true,
  });
}

/** UI-side permission check (hides what the API would refuse anyway). */
export function useCan() {
  const { data } = useSession();
  const set = new Set(data?.permissions ?? []);
  return (permission?: string) => !permission || set.has(permission);
}
