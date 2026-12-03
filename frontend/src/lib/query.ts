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

/**
 * Everything that shows what a customer or supplier still owes: payments and the open documents offered for allocation,
 * invoice and credit-note balances, partner statements and credit, dunning, accounting reports, cash sessions and the dashboard.
 * Any flow that records, cancels or allocates money, or issues an invoice or a credit note, calls this so that the next
 * screen (typically the next « Nouvel encaissement ») never allocates against a balance from before the change.
 */
export function invalidateBalances(queryClient: QueryClient, ...areas: string[]) {
  // A closed allocation dialog would otherwise reopen on its cached (stale) open documents and auto-allocate against
  // them while the refetch is in flight: drop them so it waits for fresh balances.
  queryClient.removeQueries({ queryKey: ['/payments/open-documents'], type: 'inactive' });
  return invalidateAreas(queryClient, '/payments', '/sales/invoices', '/sales/credit-notes', '/sales/customers', '/sales/dunning', '/sales/orders',
    '/purchasing/invoices', '/purchasing/credit-notes', '/partners', '/accounting', '/cash/sessions', '/deliveries/remittances', '/dashboard', ...areas);
}
