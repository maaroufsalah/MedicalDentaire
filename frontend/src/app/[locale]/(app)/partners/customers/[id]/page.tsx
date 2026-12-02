'use client';

import { use } from 'react';
import { PartnerEditor } from '@/components/partners/partner-editor';

export default function Page({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  return <PartnerEditor kind="customers" id={id} />;
}
