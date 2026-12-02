'use client';

import { ShieldOff } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { StateMessage } from '@/components/data/query-state';
import { useCan, useSession } from '@/lib/session';

/** Page-level guard: the menu already hides the entry, this covers direct URLs and bookmarks. */
export function PermissionGate({ permission, children }: { permission: string; children: React.ReactNode }) {
  const t = useTranslations('common');
  const session = useSession();
  const can = useCan();
  if (!session.data) return null;
  if (!can(permission)) return <StateMessage icon={ShieldOff} title={t('forbidden')} />;
  return <>{children}</>;
}
