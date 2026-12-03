'use client';

import { useTranslations } from 'next-intl';
import { toast } from 'sonner';
import { type EditLine, lineProblem } from './lines-editor';

export type DateOrderCode = 'dueBeforeDate' | 'validUntilBeforeDate' | 'expectedBeforeDate';

/** ISO dates compare as strings; an empty second date is always fine. */
export const isBefore = (second: string | null | undefined, first: string | null | undefined) => !!second && !!first && second < first;

/**
 * Pre-save checks mirroring the API validators of document editors, so the user sees the problem
 * next to the field (focused) instead of a round trip. Returns false when saving must stop.
 */
export function useDocumentCheck() {
  const tv = useTranslations('validation');
  return ({ lines, date, second, secondCode, secondId }: { lines?: EditLine[]; date?: string; second?: string | null; secondCode?: DateOrderCode; secondId?: string }) => {
    if (secondCode && isBefore(second, date)) {
      toast.error(tv(secondCode));
      if (secondId) document.getElementById(secondId)?.focus();
      return false;
    }
    const bad = (lines ?? []).findIndex((l) => lineProblem(l) !== null);
    if (bad >= 0) {
      toast.error(tv(lineProblem(lines![bad]!)!));
      document.getElementById(`line-qty-${bad}`)?.focus();
      return false;
    }
    return true;
  };
}
