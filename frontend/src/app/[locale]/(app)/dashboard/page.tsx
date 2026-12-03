'use client';

import { useQuery } from '@tanstack/react-query';
import { ShieldOff } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useEffect } from 'react';
import { DashboardSkeleton, DashboardView } from '@/components/dashboard/dashboard-view';
import type { Dashboard } from '@/components/dashboard/types';
import { StateMessage } from '@/components/data/query-state';
import { PageHeader } from '@/components/layout/page-header';
import { useRouter } from '@/i18n/navigation';
import { api, ApiError } from '@/lib/api-client';
import { useCan, useSession } from '@/lib/session';

export default function DashboardPage() {
  const t = useTranslations('dashboard');
  const tc = useTranslations('common');
  const { data: user } = useSession();
  const can = useCan();
  const router = useRouter();
  // A driver has no dashboard: his home is « Ma tournée ».
  const driverHome = !!user && !can('Dashboard.View') && can('Deliveries.Drive');
  useEffect(() => {
    if (driverHome) router.replace('/deliveries/my-route');
  }, [driverHome, router]);
  const query = useQuery({ queryKey: ['/dashboard'], queryFn: () => api.get<Dashboard>('/dashboard'), refetchInterval: 5 * 60_000, enabled: !!user && !driverHome });

  if (!user || driverHome) return <DashboardSkeleton />;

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
