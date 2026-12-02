'use client';

import { useQuery } from '@tanstack/react-query';
import { ShieldOff } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { DashboardSkeleton, DashboardView } from '@/components/dashboard/dashboard-view';
import type { Dashboard } from '@/components/dashboard/types';
import { StateMessage } from '@/components/data/query-state';
import { PageHeader } from '@/components/layout/page-header';
import { api, ApiError } from '@/lib/api-client';
import { useSession } from '@/lib/session';

export default function DashboardPage() {
  const t = useTranslations('dashboard');
  const tc = useTranslations('common');
  const { data: user } = useSession();
  const query = useQuery({ queryKey: ['/dashboard'], queryFn: () => api.get<Dashboard>('/dashboard'), refetchInterval: 5 * 60_000 });

  let body: React.ReactNode;
  if (query.data) body = <DashboardView data={query.data} />;
  else if (query.isError) {
    body = query.error instanceof ApiError && query.error.status === 403
      ? <StateMessage icon={ShieldOff} title={tc('forbidden')} />
      : <StateMessage title={tc('loadError')} onRetry={() => void query.refetch()} />;
  } else body = <DashboardSkeleton />;

  return (
    <>
      <PageHeader title={t('title')} description={user ? t('welcome', { name: user.fullName }) : undefined} />
      {body}
    </>
  );
}
