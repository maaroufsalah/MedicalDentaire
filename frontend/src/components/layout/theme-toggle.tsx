'use client';

import { Moon, Sun } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useTheme } from 'next-themes';
import { Button } from '@/components/ui/button';
import { api } from '@/lib/api-client';
import { setThemeCookie, toTheme } from '@/lib/theme';

/**
 * One click switches light ↔ dark (no menu). The icon shows the mode it switches to: moon in light mode, sun in dark
 * mode — chosen by CSS on the html class, so the server render and the first paint agree. The choice is kept in a
 * cookie (server render of the next visit) and, when signed in, on the profile (follows the user to another device).
 */
export function ThemeToggle({ persist = true, className }: { persist?: boolean; className?: string }) {
  const t = useTranslations('shell.theme');
  const { resolvedTheme, setTheme } = useTheme();

  const toggle = () => {
    const next = toTheme(resolvedTheme) === 'dark' ? 'light' : 'dark';
    setTheme(next);
    setThemeCookie(next);
    if (persist) void api.put('/auth/me/preferences', { theme: next }).catch(() => undefined);
  };

  return (
    <Button variant="ghost" size="icon" className={className} onClick={toggle} title={t('label')}>
      <Moon className="size-4 dark:hidden" aria-hidden />
      <Sun className="hidden size-4 dark:block" aria-hidden />
      <span className="sr-only dark:hidden">{t('toDark')}</span>
      <span className="sr-only hidden dark:inline">{t('toLight')}</span>
    </Button>
  );
}
