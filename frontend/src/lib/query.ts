import type { QueryClient } from '@tanstack/react-query';

/**
 * Invalidates every query whose endpoint (first key element) is one of `areas` or lies under it:
 * `'/stock'` refreshes `/stock/levels`, `/stock/valuation`, `/stock/movements`…
 * React Query only matches keys element by element, so `{ queryKey: ['/stock'] }` alone never reaches
 * `['/stock/levels', …]`, and screens kept showing the state from before a validation until the cache expired.
 */
export function invalidateAreas(queryClient: QueryClient, ...areas: string[]) {
  return queryClient.invalidateQueries({
    predicate: ({ queryKey: [endpoint] }) => typeof endpoint === 'string' && areas.some((a) => endpoint === a || endpoint.startsWith(`${a}/`)),
  });
}
