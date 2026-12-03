'use client';

import { useTranslations } from 'next-intl';
import { toast } from 'sonner';
import { api, ApiError } from '@/lib/api-client';
import { useErrorText } from '@/lib/errors';
import { beep } from '@/lib/scan/feedback';
import type { ScanResult } from '@/lib/scan/gs1';
import type { VariantInfo } from '@/lib/types';

/** Resolves a scan to a variant with the GS1 lot / expiry / serial it carried; beeps either way. */
export function useScanVariant() {
  const t = useTranslations('scan');
  const errorText = useErrorText();
  return async ({ code, gs1 }: ScanResult): Promise<{ variant: VariantInfo; lot?: string; expiry?: string; serial?: string } | null> => {
    try {
      const variant = await api.get<VariantInfo>(`/catalog/lookup/${encodeURIComponent(code)}`);
      beep('ok');
      return { variant, lot: gs1?.lot, expiry: gs1?.expiry, serial: gs1?.serial };
    } catch (e) {
      beep('error');
      // A refused lookup (no catalogue access) must not read as « unknown code »: the product may well exist.
      if (e instanceof ApiError && e.status === 403) toast.error(errorText('FORBIDDEN'));
      else toast.error(t('unknown', { code }));
      return null;
    }
  };
}
