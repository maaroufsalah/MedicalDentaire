'use client';

import { ChevronsLeft, Menu } from 'lucide-react';
import { useTheme } from 'next-themes';
import { useLocale, useTranslations } from 'next-intl';
import { useEffect, useState, useSyncExternalStore } from 'react';
import { Button } from '@/components/ui/button';
import { Sheet, SheetContent, SheetTitle } from '@/components/ui/sheet';
import { BrandMark } from '@/components/site/brand-mark';
import { readLocaleCookie, setLocaleCookie } from '@/lib/locale-cookie';
import { readThemeCookie, setThemeCookie } from '@/lib/theme';
import { useSession } from '@/lib/session';
import { cn } from '@/lib/utils';
import { AppearanceControl, usePaletteSync } from './appearance';
import { GlobalSearch } from './global-search';
import { LocaleSwitcher } from './locale-switcher';
import { SidebarNav } from './sidebar-nav';
import { ThemeToggle } from './theme-toggle';
import { UserMenu } from './user-menu';

const RAIL_KEY = 'md.sidebar.rail';
const RAIL_EVENT = 'md:rail';

// Collapsed/expanded state lives in localStorage (a per-device convenience), read without hydration mismatch.
function readRail() {
  try {
    return localStorage.getItem(RAIL_KEY) === '1';
  } catch {
    return false;
  }
}

function subscribeRail(callback: () => void) {
  window.addEventListener(RAIL_EVENT, callback);
  return () => window.removeEventListener(RAIL_EVENT, callback);
}

/**
 * The signed-in user's saved language wins over the browser language: when no language was chosen on this device
 * (no cookie, e.g. a session that outlived it), apply the preference once and render again.
 */
function useApplyPreferredLocale() {
  const locale = useLocale();
  const { data: user } = useSession();
  useEffect(() => {
    if (!user?.locale || user.locale === locale || readLocaleCookie()) return;
    setLocaleCookie(user.locale);
    window.location.reload();
  }, [user?.locale, locale]);
}

/** Same for the theme: a light / dark choice saved on the profile applies on a device that has none yet. */
function useApplyPreferredTheme() {
  const { data: user } = useSession();
  const { setTheme } = useTheme();
  useEffect(() => {
    if ((user?.theme !== 'light' && user?.theme !== 'dark') || readThemeCookie()) return;
    setTheme(user.theme);
    setThemeCookie(user.theme);
  }, [user?.theme, setTheme]);
}

export function AppShell({ children }: { children: React.ReactNode }) {
  useApplyPreferredLocale();
  useApplyPreferredTheme();
  usePaletteSync();
  const t = useTranslations('shell');
  const locale = useLocale();
  const rail = useSyncExternalStore(subscribeRail, readRail, () => false);
  const [mobileOpen, setMobileOpen] = useState(false);
  const [appearanceOpen, setAppearanceOpen] = useState(false);

  const toggleRail = () => {
    try {
      localStorage.setItem(RAIL_KEY, rail ? '0' : '1');
    } catch {
      /* storage unavailable: the toggle simply does not persist */
    }
    window.dispatchEvent(new Event(RAIL_EVENT));
  };

  return (
    <div className="min-h-dvh">
      {/* Desktop sidebar: logical `start` placement puts it on the right in Arabic. */}
      <aside
        data-sidebar
        className={cn(
          'bg-sidebar text-sidebar-foreground border-sidebar-border fixed inset-y-0 start-0 z-30 hidden flex-col border-e transition-[width] duration-200 lg:flex',
          rail ? 'w-16' : 'w-64',
        )}
      >
        <div className="border-sidebar-border flex h-14 items-center gap-2 border-b px-3">
          <Brand compact={rail} onSidebar />
        </div>
        <div className="flex-1 overflow-y-auto py-3">
          <SidebarNav rail={rail} />
        </div>
        <div className="border-sidebar-border border-t p-2">
          <Button variant="ghost" size="sm" className="w-full justify-start gap-2" onClick={toggleRail} aria-label={t('collapse')}>
            <ChevronsLeft className={cn('size-4 transition-transform rtl:-scale-x-100', rail && 'rotate-180')} />
            {!rail && <span>{t('collapse')}</span>}
          </Button>
        </div>
      </aside>

      <Sheet open={mobileOpen} onOpenChange={setMobileOpen}>
        <SheetContent data-sidebar side={locale === 'ar' ? 'right' : 'left'}
          className="bg-sidebar text-sidebar-foreground border-sidebar-border w-72 p-0">
          <SheetTitle className="sr-only">{t('menu')}</SheetTitle>
          <div className="border-sidebar-border flex h-14 items-center border-b px-3">
            <Brand onSidebar />
          </div>
          <div className="overflow-y-auto py-3" onClick={() => setMobileOpen(false)}>
            <SidebarNav rail={false} />
          </div>
        </SheetContent>
      </Sheet>

      <div className={cn('flex min-h-dvh flex-col transition-[padding] duration-200', rail ? 'lg:ps-16' : 'lg:ps-64')}>
        <header className="bg-background/90 sticky top-0 z-20 flex h-14 items-center gap-2 border-b px-3 backdrop-blur sm:px-4">
          <Button variant="ghost" size="icon" className="lg:hidden" onClick={() => setMobileOpen(true)} aria-label={t('menu')}>
            <Menu className="size-5" />
          </Button>
          <div className="shrink-0 lg:hidden">
            <Brand compact />
          </div>
          <GlobalSearch />
          <div className="ms-auto flex shrink-0 items-center gap-1">
            <LocaleSwitcher />
            <ThemeToggle />
            {/* Phones reach Apparence from the user menu: the bar keeps its room for search. */}
            <AppearanceControl open={appearanceOpen} onOpenChange={setAppearanceOpen} className="hidden sm:inline-flex" />
            <UserMenu onAppearance={() => setAppearanceOpen(true)} />
          </div>
        </header>
        <main className="w-full min-w-0 flex-1 p-3 sm:p-5 2xl:px-8">{children}</main>
      </div>
    </div>
  );
}

/**
 * Tenant identity from its settings, never a hard-coded product or customer name: the main logo (dark-background logo
 * in dark mode) when there is room, the symbol (else the first letter) in the collapsed sidebar and the phone header.
 */
function Brand({ compact = false, onSidebar = false }: { compact?: boolean; onSidebar?: boolean }) {
  const t = useTranslations('app');
  const { data: user } = useSession();
  const name = user?.companyName || user?.tenantName || t('name');
  const branding = { name, logoId: user?.logoFileId ?? null, logos: user?.logos ?? null };
  return (
    <div className="flex items-center gap-2 overflow-hidden">
      <BrandMark branding={branding} variant={compact ? 'symbol' : 'horizontal'} tone={onSidebar ? 'sidebar' : 'auto'}
        className={compact ? undefined : 'max-w-[150px]'} />
    </div>
  );
}
