'use client';

import { useLocale, useTranslations } from 'next-intl';
import { Tooltip, TooltipContent, TooltipTrigger } from '@/components/ui/tooltip';
import { Link, usePathname } from '@/i18n/navigation';
import { navigation } from '@/lib/navigation';
import { useCan } from '@/lib/session';
import { cn } from '@/lib/utils';

export function SidebarNav({ rail }: { rail: boolean }) {
  const t = useTranslations('nav');
  const pathname = usePathname();
  const can = useCan();
  const tooltipSide = useLocale() === 'ar' ? 'left' : 'right';

  return (
    <nav className="flex flex-col gap-4 px-2">
      {navigation.map((section) => {
        const items = section.items.filter((item) => can(item.permission));
        if (items.length === 0) return null;
        return (
          <div key={section.key} className="flex flex-col gap-0.5">
            {!rail && (
              <div className="text-muted-foreground px-2 pb-1 text-[11px] font-semibold tracking-wide uppercase">
                {t(`sections.${section.key}`)}
              </div>
            )}
            {items.map((item) => {
              const active = item.href === '/' ? pathname === '/' : pathname.startsWith(item.href);
              const Icon = item.icon;
              const link = (
                <Link
                  key={item.key}
                  href={item.href}
                  data-active={active || undefined}
                  className={cn(
                    'text-foreground/80 hover:bg-muted flex h-9 items-center gap-3 rounded-md px-2 text-sm transition-colors',
                    'data-[active]:bg-primary-subtle data-[active]:text-accent-foreground data-[active]:font-medium',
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
