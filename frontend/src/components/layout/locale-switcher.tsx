'use client';

import { Languages } from 'lucide-react';
import { useLocale, useTranslations } from 'next-intl';
import { Button } from '@/components/ui/button';
import { DropdownMenu, DropdownMenuContent, DropdownMenuRadioGroup, DropdownMenuRadioItem, DropdownMenuTrigger } from '@/components/ui/dropdown-menu';
import { setLocaleCookie } from '@/lib/locale-cookie';
import { routing } from '@/i18n/routing';
import { api } from '@/lib/api-client';

const NAMES: Record<string, string> = { fr: 'Français', ar: 'العربية', en: 'English' };

export function LocaleSwitcher({ persist = true }: { persist?: boolean }) {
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
    <DropdownMenu>
      <DropdownMenuTrigger asChild>
        <Button variant="ghost" size="sm" className="gap-1.5" aria-label={t('language')}>
          <Languages className="size-4" />
          <span className="text-xs font-semibold uppercase">{locale}</span>
        </Button>
      </DropdownMenuTrigger>
      <DropdownMenuContent align="end">
        <DropdownMenuRadioGroup value={locale} onValueChange={(v) => void change(v)}>
          {routing.locales.map((l) => (
            <DropdownMenuRadioItem key={l} value={l} lang={l}>
              {NAMES[l]}
            </DropdownMenuRadioItem>
          ))}
        </DropdownMenuRadioGroup>
      </DropdownMenuContent>
    </DropdownMenu>
  );
}
