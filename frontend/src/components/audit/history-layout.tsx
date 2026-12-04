import { use } from 'react';
import { RecordHistory } from '@/components/audit/activity';

/**
 * Layout of a record / document page that adds its « Historique » below the page, so every detail page gets the same
 * history without touching the page itself. Not shown while creating a record (id « new »).
 */
export function historyLayout(segment: string) {
  return function HistoryLayout({ children, params }: { children: React.ReactNode; params: Promise<{ id: string }> }) {
    const { id } = use(params);
    return (
      <>
        {children}
        {id !== 'new' && <RecordHistory segment={segment} id={id} className="mt-6" />}
      </>
    );
  };
}
