'use client';

import { use } from 'react';
import { RecordHistory } from '@/components/audit/activity';
import { PartnerEditor } from '@/components/partners/partner-editor';

export default function Page({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  return (
    <>
      <PartnerEditor kind="suppliers" id={id} />
      {id !== 'new' && <RecordHistory segment="suppliers" id={id} className="mt-6" />}
    </>
  );
}
