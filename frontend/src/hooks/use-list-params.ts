'use client';

import { useSearchParams } from 'next/navigation';
import { useCallback, useMemo } from 'react';
import { usePathname, useRouter } from '@/i18n/navigation';

export type ListParams = { page: number; pageSize: number; sortBy?: string; sortDir?: 'asc' | 'desc'; q?: string } & Record<string, string | number | undefined>;

/**
 * List state (page, sort, search, filters) lives in the URL, so a filtered list can be shared,
 * reloaded or reached with the back button exactly as it was.
 */
export function useListParams(defaults: Partial<ListParams> = {}) {
  const search = useSearchParams();
  const router = useRouter();
  const pathname = usePathname();

  const params = useMemo<ListParams>(() => {
    const out: ListParams = { page: 1, pageSize: 20, ...defaults } as ListParams;
    search.forEach((value, key) => {
      out[key] = key === 'page' || key === 'pageSize' ? Number(value) : value;
    });
    return out;
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [search]);

  const set = useCallback(
    (patch: Partial<ListParams>) => {
      const next = new URLSearchParams(search.toString());
      // Any filter change goes back to the first page.
      if (!('page' in patch)) next.delete('page');
      for (const [key, value] of Object.entries(patch)) {
        if (value === undefined || value === '' || value === null) next.delete(key);
        else next.set(key, String(value));
      }
      const qs = next.toString();
      router.replace(qs ? `${pathname}?${qs}` : pathname, { scroll: false });
    },
    [search, router, pathname],
  );

  return [params, set] as const;
}
