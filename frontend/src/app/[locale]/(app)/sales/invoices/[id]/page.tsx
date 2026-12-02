'use client';

import { use } from 'react';
import { SalesDocumentPage } from '@/components/sales/sales-document-page';

export default function Page({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  return <SalesDocumentPage kind="invoice" id={id} />;
}
