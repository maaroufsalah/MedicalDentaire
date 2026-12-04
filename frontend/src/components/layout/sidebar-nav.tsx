'use client';

import { RefreshCw, WifiOff } from 'lucide-react';
import { useLocale, useTranslations } from 'next-intl';
import { Button } from '@/components/ui/button';
import { Skeleton } from '@/components/ui/skeleton';
import { Tooltip, TooltipContent, TooltipTrigger } from '@/components/ui/tooltip';
import { Link, usePathname } from '@/i18n/navigation';
import { navigation } from '@/lib/navigation';
import { useCan, useSession } from '@/lib/session';
import { cn } from '@/lib/utils';

export function SidebarNav({ rail }: { rail: boolean }) {
  const t = useTranslations('nav');
  const pathname = usePathname();
  const tShell = useTranslations('shell');
  const session = useSession();
  const can = useCan();
  const tooltipSide = useLocale() === 'ar' ? 'left' : 'right';

  // Without the session the menu would render empty: show its loading / error state instead.
  if (!session.data) {
    if (session.isError && !session.isFetching) {
      return (
        <div className="flex flex-col items-center gap-2 px-3 py-6 text-center" role="alert">
          <WifiOff className="text-muted-foreground size-5" />
          {!rail && <p className="text-muted-foreground text-xs">{tShell('sessionError')}</p>}
          <Button variant="outline" size="sm" onClick={() => session.refetch()} aria-label={tShell('retry')}>
            <RefreshCw className="size-3.5" />
            {!rail && tShell('retry')}
          </Button>
        </div>
      );
    }
    return (
      <div className="flex flex-col gap-2 px-2" aria-busy="true" aria-label={tShell('loadingMenu')}>
        {Array.from({ length: 8 }, (_, i) => (
          <Skeleton key={i} className="h-8 w-full" />
        ))}
      </div>
    );
  }

  return (
    <nav className="flex flex-col gap-4 px-2">
      {navigation.map((section) => {
        const items = section.items.filter((item) => can(item.permission));
        if (items.length === 0) return null;
        return (
          <div key={section.key} className="flex flex-col gap-0.5">
            {!rail && (
              <div className="text-sidebar-muted-foreground px-2 pb-1 text-[11px] font-semibold tracking-wide uppercase">
                {t(`sections.${section.key}`)}
              </div>
            )}
            {items.map((item) => {
              const active = pathname === item.href || pathname.startsWith(item.href + '/');
              const Icon = item.icon;
              const link = (
                <Link
                  key={item.key}
                  href={item.href}
                  data-active={active || undefined}
                  className={cn(
                    'text-sidebar-foreground/80 hover:bg-sidebar-accent flex h-9 items-center gap-3 rounded-md px-2 text-sm transition-colors',
                    'data-[active]:bg-sidebar-active data-[active]:text-sidebar-active-foreground data-[active]:font-medium',
                    rail && 'justify-center px-0',
                  )}
                >
                  <Icon className="size-4 shrink-0" />
                  {!rail && <span className="truncate">{t(item.key)}</span>}
                </Link>
              );
              return rail ? (
                <Tooltip key={item.key}>
                  <TooltipTrigger asChild>{link}</TooltipTrigger>
                  <TooltipContent side={tooltipSide}>{t(item.key)}</TooltipContent>
                </Tooltip>
              ) : (
                link
              );
            })}
          </div>
        );
      })}
    </nav>
  );
}
