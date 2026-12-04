'use client';

import { Languages } from 'lucide-react';
import { useLocale, useTranslations } from 'next-intl';
import { Button } from '@/components/ui/button';
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuTrigger } from '@/components/ui/dropdown-menu';
import { setLocaleCookie } from '@/lib/locale-cookie';
import { localeDirection, routing } from '@/i18n/routing';
import { api } from '@/lib/api-client';
import { cn } from '@/lib/utils';

/** Each language written in itself: the list must be readable whatever the current language. */
const NAMES: Record<string, string> = { fr: 'Français', ar: 'العربية', en: 'English' };

/**
 * Language menu used everywhere (public site, sign-in, ERP, POS): a « translate » icon opening the three languages,
 * the active one in bold.
 */
export function LocaleSwitcher({ persist = true, className }: { persist?: boolean; className?: string }) {
  const t = useTranslations('shell');
  const locale = useLocale();

  // Same URL in every language: store the choice (cookie, and the profile when signed in) then reload, so the
  // server renders the page again with the new language, direction and metadata.
  const change = async (next: string) => {
    if (next === locale) return;
    setLocaleCookie(next);
    if (persist) await api.put('/auth/me/preferences', { locale: next }).catch(() => undefined);
    window.location.reload();
  };

  return (
    <DropdownMenu dir={localeDirection(locale)} modal={false}>
      <DropdownMenuTrigger asChild>
        <Button variant="ghost" size="icon" className={className} aria-label={t('language')} title={t('language')}>
          <Languages className="size-4" aria-hidden />
        </Button>
      </DropdownMenuTrigger>
      <DropdownMenuContent align="end" className="min-w-36">
        {routing.locales.map((l) => (
          <DropdownMenuItem key={l} lang={l} aria-current={l === locale ? 'true' : undefined}
            className={cn(l === locale ? 'font-bold' : 'text-muted-foreground')} onSelect={() => void change(l)}>
            {NAMES[l]}
          </DropdownMenuItem>
        ))}
      </DropdownMenuContent>
    </DropdownMenu>
  );
}
