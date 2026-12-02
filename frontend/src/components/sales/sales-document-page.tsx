'use client';

import { useQuery } from '@tanstack/react-query';
import { QueryState } from '@/components/data/query-state';
import { PermissionGate } from '@/components/layout/permission-gate';
import { api } from '@/lib/api-client';
import { SalesDocumentEditor, type SalesKind } from './sales-document-editor';
import type { SalesDoc } from './types';

const ENDPOINT: Record<SalesKind, string> = { quote: '/sales/quotes', order: '/sales/orders', invoice: '/sales/invoices' };
const CREATE: Record<SalesKind, string> = { quote: 'Sales.ManageQuotes', order: 'Sales.ManageOrders', invoice: 'Sales.Invoice' };

/** Route body of /sales/{quotes|orders|invoices}/[id]; `new` opens an empty editor. */
export function SalesDocumentPage({ kind, id }: { kind: SalesKind; id: string }) {
  const endpoint = ENDPOINT[kind];
  const query = useQuery({ queryKey: [endpoint, id], queryFn: () => api.get<SalesDoc>(`${endpoint}/${id}`), enabled: id !== 'new' });
  if (id === 'new') return <PermissionGate permission={CREATE[kind]}><SalesDocumentEditor kind={kind} /></PermissionGate>;
  return (
    <PermissionGate permission="Sales.View">
      <QueryState query={query}>{(doc) => <SalesDocumentEditor key={`${doc.id}-${doc.status}`} kind={kind} doc={doc} />}</QueryState>
    </PermissionGate>
  );
}
