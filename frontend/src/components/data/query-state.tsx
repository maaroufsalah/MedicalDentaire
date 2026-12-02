'use client';

import type { UseQueryResult } from '@tanstack/react-query';
import { AlertTriangle, RefreshCw, ShieldOff } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { Button } from '@/components/ui/button';
import { Skeleton } from '@/components/ui/skeleton';
import { ApiError } from '@/lib/api-client';

/** Full-width message block used for error, forbidden and not-found states. */
export function StateMessage({ icon: Icon = AlertTriangle, title, description, onRetry }: {
  icon?: typeof AlertTriangle; title: string; description?: string; onRetry?: () => void;
}) {
  const t = useTranslations('common');
  return (
    <div className="bg-card flex flex-col items-center gap-3 rounded-xl border px-6 py-12 text-center" role="alert">
      <Icon className="text-muted-foreground size-8" />
      <div className="font-medium">{title}</div>
      {description && <p className="text-muted-foreground max-w-md text-sm">{description}</p>}
      {onRetry && <Button variant="outline" size="sm" onClick={onRetry}><RefreshCw className="size-4" />{t('retry')}</Button>}
    </div>
  );
}

/** Skeleton shaped like a document page: header fields then a lines table. */
export function DocumentSkeleton() {
  return (
    <div className="flex flex-col gap-4" aria-busy="true">
      <Skeleton className="h-8 w-64" />
      <Skeleton className="h-28 w-full rounded-xl" />
      <Skeleton className="h-64 w-full rounded-xl" />
    </div>
  );
}

/**
 * Loading / error / forbidden / not-found states of a detail query; renders `children` with the data.
 * Detail pages used to render nothing while loading or on error.
 */
export function QueryState<T>({ query, children, skeleton }: { query: UseQueryResult<T>; children: (data: T) => React.ReactNode; skeleton?: React.ReactNode }) {
  const t = useTranslations('common');
  if (query.data !== undefined) return <>{children(query.data)}</>;
  if (query.isError) {
    const status = query.error instanceof ApiError ? query.error.status : 0;
    if (status === 403) return <StateMessage icon={ShieldOff} title={t('forbidden')} />;
    if (status === 404) return <StateMessage title={t('notFound')} />;
    return <StateMessage title={t('loadError')} onRetry={() => void query.refetch()} />;
  }
  return <>{skeleton ?? <DocumentSkeleton />}</>;
}
